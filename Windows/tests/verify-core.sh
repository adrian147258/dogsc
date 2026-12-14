#!/usr/bin/env bash
# Opt-in Linux verification with preinstalled Mono, libgdiplus, FFmpeg 7+,
# Roslyn csc.exe and the Microsoft .NET Framework 4.8 reference assemblies.
set -euo pipefail
cd "$(dirname "$0")/../.."
: "${NET48:?Set NET48 to the directory with the v4.8 reference DLLs}"
: "${CSC_EXE:?Set CSC_EXE to Roslyn csc.exe}"
result=$(mktemp -d)
mkdir -p "$result/Windows/bin" "$result/Windows/tools"
ln -s "$PWD/Resources" "$result/Resources"
result="$result/Windows"
echo "Verification output: $result"
for name in ffmpeg ffprobe; do
    ln -s "$(command -v "$name")" "$result/tools/$name.exe"
done
refs=()
for lib in mscorlib System System.Core System.Data System.Xml System.Speech System.Windows.Forms System.Drawing System.Web.Extensions System.Xaml WindowsBase PresentationCore PresentationFramework; do
    refs+=("-r:$NET48/$lib.dll")
done
exe="$result/bin/DogSC.Windows.exe"
mono "$CSC_EXE" -langversion:5 -unsafe -optimize+ -platform:x64 -target:winexe \
    -main:DogSC.Replica.ReplicaProgram -nostdlib -noconfig -codepage:65001 "${refs[@]}" \
    -resource:Windows/examples/title.dmhtml,DogSC.Example.dmhtml \
    -resource:Resources/Support/AppreciationCode.jpg,DogSC.AppreciationCode.jpg \
    "-out:$exe" Windows/*.cs
for test in editor timeline parity export-correctness motion-stability effects-core export-performance; do
    log="$result/bin/$test-results.txt"
    if [[ $test == editor ]]; then log="$result/bin/editor-test/results.txt"; fi
    if ! mono "$exe" "--$test-test"; then
        cat "$log" >&2
        exit 1
    fi
    grep '^PASS' "$log"
done
