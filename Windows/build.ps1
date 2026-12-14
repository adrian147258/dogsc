$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$out = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force $out | Out-Null
$wpf = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/WPF'
$speech = @(
    (Join-Path $wpf 'System.Speech.dll')
    (Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8/System.Speech.dll')
    (Get-ChildItem "$env:WINDIR/Microsoft.NET/assembly/GAC_MSIL/System.Speech/*/System.Speech.dll" -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (-not $speech) { throw 'Missing System.Speech.dll from .NET Framework 4.8.' }
# The benchmark harness in tests/ is a separate program. Compile only this directory.
$sources = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /unsafe+ /utf8output /codepage:65001 `
    "/resource:$PSScriptRoot/examples/title.dmhtml,DogSC.Example.dmhtml" `
    "/resource:$PSScriptRoot/../Resources/Support/AppreciationCode.jpg,DogSC.AppreciationCode.jpg" `
    /main:DogSC.Replica.ReplicaProgram "/out:$out/DogSC.Windows.exe" `
    "/r:$speech" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Xaml.dll `
    "/r:$wpf/WindowsBase.dll" "/r:$wpf/PresentationCore.dll" "/r:$wpf/PresentationFramework.dll" $sources
if ($LASTEXITCODE -ne 0) { throw '编译失败' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../LICENSE') -Destination $out
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'DogSC.Windows.exe.config') -Destination $out
Write-Output "Built: $out/DogSC.Windows.exe"
