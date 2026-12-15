"""Compare production CPU renderers on the same synthetic input. No desktop capture."""
import argparse
import hashlib
import json
import os
import platform
import re
from pathlib import Path
import shutil
import statistics
import subprocess
import tempfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--round-one', action='store_true', help='compare with a26e6aa instead of Beta 3')
options = parser.parse_args()
BASE = ('a26e6aa9fe387645574b876a0cdf3ea96a5f9b5b' if options.round_one else
        '22a76d56117b48da4cdc0c98a53705823c1f6d22')
ROOT = Path(__file__).resolve().parents[2]
OUT = Path(tempfile.mkdtemp(prefix='dogsc-benchmark-'))
(OUT / 'bin').mkdir()
(OUT / 'tools').mkdir()
print(OUT, flush=True)


def run(*args):
    return subprocess.run(args, check=True, text=True, stdout=subprocess.PIPE,
                          stderr=subprocess.STDOUT, cwd=ROOT).stdout.strip()


def compile_version(version):
    paths = []
    files = ['DogSC.Windows', 'EditorCore', 'EditorEffects', 'ScreenMotion', 'StableFollow']
    if version == 'before' and options.round_one:
        files.extend(['ExportPipeline', 'TimelineEdits', 'CameraTrack', 'SpatialFocus', 'Subtitles'])
    for name in files:
        path = 'Windows/' + name + '.cs'
        if version == 'before':
            (OUT / (name + '.cs')).write_bytes(subprocess.check_output(
                ['git', 'show', BASE + ':' + path], cwd=ROOT))
            paths.append(OUT / (name + '.cs'))
        else:
            paths.append(ROOT / path)
    if version == 'after':
        paths.extend(ROOT / 'Windows' / (name + '.cs') for name in
                     ['MotionTitle', 'CameraBeauty', 'MediaTimeline', 'AudioTimeline', 'LayerRenderer', 'ExportPipeline', 'TimelineEdits', 'CameraTrack', 'SpatialFocus', 'Subtitles'])
    output = OUT / 'bin' / (version + '.exe')
    if os.name == 'nt':
        compiler = [str(Path(os.environ['WINDIR']) / 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'), '-codepage:65001']
    elif 'MCS_EXE' in os.environ:
        compiler = ['mono', os.environ['MCS_EXE']]
    else:
        compiler = ['mcs']
    subprocess.run(compiler + ['-nologo', '-unsafe', '-optimize+', '-platform:x64', '-main:Benchmark',
        '-r:System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll',
        '-out:' + str(output), ROOT / 'Windows/tests/Benchmark.cs'] + paths, check=True, cwd=ROOT)
    return [output] if os.name == 'nt' else ['mono', output]


for tool in ['ffmpeg', 'ffprobe']:
    target = OUT / 'tools' / (tool + '.exe')
    if os.name == 'nt':
        shutil.copy2(ROOT / 'Windows/tools' / target.name, target)
    else:
        target.symlink_to(shutil.which(tool))
ffmpeg, ffprobe = [OUT / 'tools' / (tool + '.exe') for tool in ('ffmpeg', 'ffprobe')]
programs = {version: compile_version(version) for version in ('before', 'after')}
report = {'base': BASE, 'head': run('git', 'rev-parse', 'HEAD'),
          'platform': platform.platform(), 'ffmpeg': run(ffmpeg, '-version').splitlines()[0],
          'encoder': 'CPU libx264 veryfast CRF 18 yuv420p', 'cases': {}}
for step in range(5):
    for scene in ['clean', 'default', 'motion']:
        group = report['cases'].setdefault(scene, {})
        for version in (['before', 'after'] if step % 2 == 0 else ['after', 'before']):
            tag = version + str(step)
            result = run(*programs[version], OUT, scene, tag)
            print(result, flush=True)
            _, _, elapsed, size = result.split(',')
            case = group.setdefault(version, {'times': [], 'bytes': int(size)})
            video = OUT / (scene + '-' + tag + '.mp4')
            stream = json.loads(run(ffprobe, '-v', 'error', '-select_streams', 'v:0',
                '-show_entries', 'stream=codec_name,width,height,avg_frame_rate,nb_frames,duration,pix_fmt',
                '-of', 'json', video))['streams'][0]
            if case.setdefault('stream', stream) != stream:
                raise RuntimeError('Stream format changed within one test case')
            if step:
                case['times'].append(float(elapsed))
            else:
                case['warmup'] = float(elapsed)
for scene, group in report['cases'].items():
    for version, case in group.items():
        case['median'] = round(statistics.median(case['times']), 4)
        case['sha256'] = hashlib.sha256((OUT / (scene + '-' + version + '4.mp4')).read_bytes()).hexdigest()
        if scene == 'clean':
            for metric, pattern in [('ssim', r'All:([\d.]+)'), ('psnr', r'average:([\d.]+)')]:
                line = run(ffmpeg, '-hide_banner', '-i', OUT / 'fixture.mp4',
                    '-i', OUT / (scene + '-' + version + '4.mp4'),
                    '-lavfi', metric, '-an', '-f', 'null', '-')
                case[metric] = float(re.search(pattern, line).group(1))
    before, after = (group[v] for v in ('before', 'after'))
    group['identical_files'] = before['sha256'] == after['sha256']
    group['same_frame_count'] = before['stream']['nb_frames'] == after['stream']['nb_frames']
    group['time_reduction_pct'] = (round(100*(1-after['median']/before['median']), 2)
                                   if before['stream'] == after['stream'] else None)
report['fixture_sha256'] = hashlib.sha256((OUT / 'fixture.mp4').read_bytes()).hexdigest()
(OUT / 'measurements.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
print('Results in', OUT)
