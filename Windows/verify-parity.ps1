# Windows PowerShell 5.1, run from the checkout, with FFmpeg and ffprobe already provisioned.
[CmdletBinding()]
param([switch]$Capture, [switch]$CoreOnly, [switch]$Speech, [switch]$PreviewMatrix, [switch]$CaptureMatrix)
$ErrorActionPreference = 'Stop'
if ($CaptureMatrix -and -not $Capture) { throw 'Use -Capture -CaptureMatrix on a dedicated synthetic desktop.' }
if ($CoreOnly -and ($Capture -or $PreviewMatrix)) { throw 'Desktop checks cannot be combined with -CoreOnly.' }
foreach ($tool in @('ffmpeg','ffprobe')) {
    if (-not (Test-Path (Join-Path $PSScriptRoot "tools/$tool.exe"))) {
        throw "Missing Windows/tools/$tool.exe. See Windows/README.md."
    }
}
& (Join-Path $PSScriptRoot 'build.ps1')
$bin = Join-Path $PSScriptRoot 'bin'
$report = Join-Path $bin ('verification-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $report | Out-Null
$exe = Join-Path $bin 'DogSC.Windows.exe'
Get-CimInstance Win32_OperatingSystem | Select-Object Caption,Version,BuildNumber | Out-File "$report/platform.txt"
Get-CimInstance Win32_Processor | Select-Object Name,NumberOfLogicalProcessors | Out-File "$report/platform.txt" -Append
Get-CimInstance Win32_VideoController | Select-Object Name,DriverVersion,CurrentRefreshRate | Out-File "$report/platform.txt" -Append
& (Join-Path $PSScriptRoot 'tools/ffmpeg.exe') -version | Out-File "$report/ffmpeg.txt"
$tests = @('editor','timeline','parity','motion-stability','effects-core','export-correctness','export-performance')
if (-not $CoreOnly) { $tests += @('parity-ui','playback-rate','dialog','visual') }
if ($PreviewMatrix) { $tests += @('preview-matrix') }
if ($Speech) { $tests += @('speech') }
if ($Capture) {
    # Only use on an isolated desktop, with notifications and private apps closed.
    $tests += @('ui','memo','fps','motion-pause','pause-guard','recording-work','capture-recovery','smoothness')
}
if ($CaptureMatrix) { $tests += @('capture-matrix') }
foreach ($test in $tests) {
    $arguments = @("--${test}-test")
    if ($test -eq 'visual') { $arguments += '--snapshot-only' }
    $log = Join-Path $bin "$test-results.txt"
    if ($test -eq 'editor') { $log = Join-Path $bin 'editor-test/results.txt' }
    if ($test -eq 'ui') { $log = Join-Path $bin 'editor-test/interface-results.txt' }
    if (Test-Path $log) { Move-Item -LiteralPath $log -Destination "$report/previous-$test.txt" }
    $process = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    $null = $process.Handle
    if (-not $process.WaitForExit(600000)) {
        throw "$test timed out. Check the test window and stop any active recording before closing it."
    }
    if (Test-Path $log) { Copy-Item -LiteralPath $log -Destination "$report/${test}-results.txt" }
    if ($process.ExitCode -ne 0 -or -not (Test-Path $log) -or
        -not (Select-String -Path $log -Pattern 'PASS' -Quiet) -or (Select-String -Path $log -Pattern '^FAIL' -Quiet)) {
        throw "Failed $test ($($process.ExitCode)). Inspect $log and $bin/last-error.txt"
    }
    Write-Output "PASS $test"
}
if (-not $CoreOnly) { Copy-Item -LiteralPath "$bin/preview-timing.txt" -Destination $report }
Write-Output "Local results: $report"
