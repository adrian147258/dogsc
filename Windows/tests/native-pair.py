"""Offline evidence check. Inputs are operator records, never proof of the hardware itself."""
import argparse
import hashlib
import json
import math
import re
import statistics
import subprocess
import sys
import tempfile
from fractions import Fraction
from pathlib import Path

BETA = "22a76d56117b48da4cdc0c98a53705823c1f6d22"
MAC = "532241918aa390b93f94ccc7608ec8f4ce234999"
MACHINE = "machine os cpu gpu driver power".split()
META = MACHINE + "platform revision encoder encoder_version parameters acceleration quality".split()
FORMAT = "codec_name width height pix_fmt color_range color_space color_transfer color_primaries".split()


def require(ok, why):
    if not ok:
        raise ValueError(why)


def sha(path):
    result = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1024 * 1024), b""):
            result.update(block)
    return result.hexdigest()


def run(*args):
    return subprocess.check_output(args, stderr=subprocess.STDOUT).decode("utf-8", "replace")


def probe(path):
    info = json.loads(run("ffprobe", "-v", "error", "-show_streams", "-of", "json", path))
    streams = info["streams"]
    video = next((s for s in streams if s["codec_type"] == "video"), None)
    require(video and "avg_frame_rate" in video, "Missing timed video stream")
    # FFV1 in Matroska often omits duration and nb_frames. Count decoded frames
    # and measure the last video timestamp instead of using audio/container time.
    if not all(k in video for k in ("duration", "nb_frames")):
        frames = json.loads(run("ffprobe", "-v", "error", "-select_streams", "v:0",
            "-show_entries", "frame=best_effort_timestamp_time,duration_time", "-of", "json", path))["frames"]
        video["nb_frames"] = len(frames)
        video["duration"] = (float(frames[-1]["best_effort_timestamp_time"])
                             - float(frames[0]["best_effort_timestamp_time"])
                             + float(frames[-1].get("duration_time", 1/float(Fraction(video["avg_frame_rate"])))))
    spec = {k: video.get(k) for k in FORMAT}
    spec.update(fps=str(Fraction(video["avg_frame_rate"])), frames=int(video["nb_frames"]),
                audio=[(s["codec_name"], s.get("sample_rate"), s.get("channels"))
                       for s in streams if s["codec_type"] == "audio"])
    return spec, float(video["duration"])


def metrics(reference, target):
    out = {}
    for name, pattern in [("ssim", r"All:([0-9.]+)"), ("psnr", r"average:([0-9.]+|inf)")]:
        report = run("ffmpeg", "-nostats", "-i", reference, "-i", target,
                     "-lavfi", "[0:v]setpts=PTS-STARTPTS[a];[1:v]setpts=PTS-STARTPTS[b];[a][b]"+name,
                     "-an", "-f", "null", "-")
        match = re.search(pattern, report)
        require(match, "Missing "+name)
        out[name] = match[1] if match[1] == "inf" else float(match[1])
    return out


def record(base, entry):
    for field in META:
        value = entry[field]
        require(isinstance(value, str) and value.strip().lower() not in ("", "unknown", "todo", "tbd", "?"),
                "Missing "+field)
    require(re.fullmatch("[0-9a-f]{40}", entry["revision"]), "Full commit required")
    require(entry["acceleration"] in ("CPU", "GPU"), "Record actual CPU/GPU path")
    require(entry["inputs"], "No input media")
    result = {k: entry[k] for k in META}
    result["input_hashes"] = [sha(base / f) for f in entry["inputs"]]
    result["edits_hash"] = sha(base / entry["edits"])
    require((base / entry["edits"]).stat().st_size > 0, "Missing edit recipe")
    runs = entry["runs"]
    require(len(runs) == 5, "Supply warm-up then 4 timed exports")
    result["runs"] = []
    for path, seconds in runs:
        require(math.isfinite(seconds) and seconds > 0, "Invalid wall time")
        file = (base / path).resolve()
        stream, duration = probe(file)
        require(stream["codec_name"] in ("h264", "hevc"), "Unsupported codec family")
        require(stream["frames"] > 0 and Fraction(stream["fps"]) > 0, "Invalid time base")
        require(result.setdefault("spec", stream) == stream, "Output format changed between trials")
        result["runs"].append(dict(seconds=seconds, duration=duration, sha256=sha(file), bytes=file.stat().st_size))
    result["median_s"] = statistics.median(r[1] for r in runs[1:])
    return result


def matching(a, b, group):
    require(group in ("windows", "native"), "Use windows or native")
    require(a["platform"] == ("Windows" if group == "windows" else "macOS") and b["platform"] == "Windows",
            "Wrong platforms for group")
    require(a["revision"] == (BETA if group == "windows" else MAC), "Wrong reference revision")
    require(b["revision"] not in (MAC, BETA), "Supply the refactored version")
    keys = ["input_hashes", "edits_hash", "quality", "spec", "acceleration"]
    if group == "windows":
        keys += MACHINE + ["encoder", "encoder_version", "parameters"]
    for key in keys:
        require(a[key] == b[key], "Unmatched "+key)


def evaluate(base, case):
    group = case["group"]
    files = [(base / pair[0]).resolve() for label in ("reference", "candidate") for pair in case[label]["runs"]]
    require(len(set(files)) == 10, "Use distinct output files for the ten trials")
    a, b = (record(base, case[label]) for label in ("reference", "candidate"))
    matching(a, b, group)
    spec = a["spec"]
    fps = float(Fraction(spec["fps"]))
    target = case["target"]
    require(all(spec[k] == target[k] for k in ("height", "width", "fps", "codec_name")), "Unmatched target")
    require(abs(spec["frames"] - target["seconds"] * fps) < .5, "Wrong frame count")
    for r in a["runs"] + b["runs"]:
        require(abs(r["duration"] - target["seconds"]) <= 1/fps, "Video duration outside one frame")
    out = dict(group=group, reference=a, candidate=b, speed_ratio=a["median_s"]/b["median_s"],
               review="Operator-declared metadata. Check hardware logs, color tags, A/V sync and visual details. No score.")
    if "lossless" in case:
        source = (base / case["lossless"]).resolve()
        out["lossless_sha256"] = sha(source)
        stream, duration = probe(source)
        require(stream["codec_name"] in ("ffv1", "rawvideo", "png", "huffyuv", "utvideo"), "Lossless reference required")
        require(all(stream[k] == spec[k] for k in ("height", "width", "frames", "fps")) and
                abs(duration-target["seconds"]) <= 1/fps, "Reference time or dimensions differ")
        for side, video in [(a, files[4]), (b, files[9])]:
            side["last_vs_lossless"] = metrics(source, video)
    return out


def self_test():
    # Metadata fixtures exercise validation only. No fabricated native results are emitted.
    a = {k: "test" for k in META}
    a.update(platform="Windows", revision=BETA, input_hashes=["a"], edits_hash="b", spec={"frames": 90})
    b = dict(a, revision="c"*40)
    matching(a, b, "windows")
    m = dict(a, platform="macOS", revision=MAC, machine="different", encoder="different")
    matching(m, b, "native")
    for ref, group, key in [(a, "windows", k) for k in ("driver", "machine", "encoder", "parameters")] + [
            (m, "native", k) for k in ("input_hashes", "edits_hash", "quality", "spec", "acceleration", "platform")]:
        try:
            matching(ref, dict(b, **{key: "changed"}), group)
        except ValueError:
            continue
        raise RuntimeError("Unexpected match: "+key)
    with tempfile.TemporaryDirectory() as tmp:
        base = Path(tmp)
        ref = base / "test.mkv"
        run("ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc2=s=160x90:r=30:d=1",
            "-c:v", "ffv1", ref)
        spec, duration = probe(ref)
        require(spec["frames"] == 30 and abs(duration-1) < .002, "Matroska probe")
        run("ffmpeg", "-v", "error", "-i", ref, "-c:v", "libx264", base / "sample.mp4")
        encoded, duration = probe(base / "sample.mp4")
        require(encoded["fps"] == "30" and encoded["frames"] == 30, "MP4 probe")
        require(metrics(ref, base / "sample.mp4")["ssim"] > .9, "SSIM")
    print("PASS: group rules, rejection cases, FFV1/MP4 probe and video metrics. No native measurements.")


def template(group):
    result = dict(group=group, target=dict(width=1920, height=1080, seconds=3, fps="60", codec_name="h264"))
    for label in ("reference", "candidate"):
        row = {key: "" for key in META}
        row.update(platform="macOS" if label == "reference" and group == "native" else "Windows",
                   inputs=["source.mp4"], edits="edits.txt",
                   runs=[[label+"-"+str(i)+".mp4", 0] for i in range(5)])
        result[label] = row
    result["reference"]["revision"] = MAC if group == "native" else BETA
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path, nargs="?")
    parser.add_argument("--self-test", action="store_true")
    parser.add_argument("--template", choices=["windows", "native"])
    args = parser.parse_args()
    if args.self_test:
        self_test()
    elif args.template:
        print(json.dumps(template(args.template), indent=2))
    elif args.manifest:
        try:
            path = args.manifest.resolve()
            case = json.loads(path.read_text(encoding="utf-8-sig"))
            print(json.dumps(evaluate(path.parent, case), indent=2, ensure_ascii=False, allow_nan=False))
        except (ValueError, KeyError, TypeError, IndexError, OSError, ZeroDivisionError, subprocess.CalledProcessError) as exc:
            sys.exit("Cannot compare: "+str(exc))
    else:
        parser.error("Provide a local manifest or --self-test")
