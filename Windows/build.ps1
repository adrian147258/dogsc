$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$out = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force $out | Out-Null
$wpf = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/WPF'
$polish = @((Join-Path $PSScriptRoot 'EditorPolish.cs'), (Join-Path $PSScriptRoot 'EditorPolishWindows.cs'), (Join-Path $PSScriptRoot 'EditorTimelineAppearance.cs'), (Join-Path $PSScriptRoot 'EditorInspectorAppearance.cs'))
$polish += @((Join-Path $PSScriptRoot 'ScreenMotion.cs'), (Join-Path $PSScriptRoot 'ScreenMotionUI.cs'), (Join-Path $PSScriptRoot 'RecordingPause.cs'), (Join-Path $PSScriptRoot 'MotionPauseTests.cs'))
$polish += @((Join-Path $PSScriptRoot 'DesktopDuplication.cs'), (Join-Path $PSScriptRoot 'VisualPolishTests.cs'), (Join-Path $PSScriptRoot 'InspectorRefinement.cs'), (Join-Path $PSScriptRoot 'AppDialogs.cs'), (Join-Path $PSScriptRoot 'DialogInteractionTests.cs'), (Join-Path $PSScriptRoot 'CaptureSmoothnessTests.cs'), (Join-Path $PSScriptRoot 'RecordingWork.cs'), (Join-Path $PSScriptRoot 'Updates.cs'), (Join-Path $PSScriptRoot 'UpdateTests.cs'), (Join-Path $PSScriptRoot 'PlaybackRateTests.cs'), (Join-Path $PSScriptRoot 'ExportPerformanceTests.cs'), (Join-Path $PSScriptRoot 'ExportCorrectnessTests.cs'), (Join-Path $PSScriptRoot 'StableFollow.cs'), (Join-Path $PSScriptRoot 'MotionStabilityTests.cs'))
$polish += (Join-Path $PSScriptRoot 'ExportPipeline.cs')
$polish += @((Join-Path $PSScriptRoot 'TimelineEdits.cs'), (Join-Path $PSScriptRoot 'TimelineCommands.cs'))
$polish += (Join-Path $PSScriptRoot 'ParityTests.cs')
$polish += @((Join-Path $PSScriptRoot 'CameraTrack.cs'), (Join-Path $PSScriptRoot 'CameraInspector.cs'))
$polish += @((Join-Path $PSScriptRoot 'SystemLoopback.cs'), (Join-Path $PSScriptRoot 'RecordingMedia.cs'), (Join-Path $PSScriptRoot 'RecordingDevices.cs'))
$polish += @((Join-Path $PSScriptRoot 'SpatialFocus.cs'), (Join-Path $PSScriptRoot 'SpatialInspector.cs'))
$polish += @((Join-Path $PSScriptRoot 'Subtitles.cs'), (Join-Path $PSScriptRoot 'SubtitleInspector.cs'))
$polish += @((Join-Path $PSScriptRoot 'ProjectFolder.cs'), (Join-Path $PSScriptRoot 'ProjectActions.cs'))
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /unsafe+ /utf8output /main:DogSC.Replica.ReplicaProgram "/out:$out/DogSC.Windows.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Xaml.dll "/r:$wpf/WindowsBase.dll" "/r:$wpf/PresentationCore.dll" "/r:$wpf/PresentationFramework.dll" (Join-Path $PSScriptRoot 'DogSC.Windows.cs') (Join-Path $PSScriptRoot 'EditorCore.cs') (Join-Path $PSScriptRoot 'EditorApp.cs') (Join-Path $PSScriptRoot 'EditorWindows.cs') (Join-Path $PSScriptRoot 'RecorderMemo.cs') (Join-Path $PSScriptRoot 'CaptureEngine.cs') (Join-Path $PSScriptRoot 'EditorEffects.cs') (Join-Path $PSScriptRoot 'EditorEffectsUI.cs') (Join-Path $PSScriptRoot 'EffectsTests.cs') (Join-Path $PSScriptRoot 'EffectsInterfaceTests.cs') $polish
if ($LASTEXITCODE -ne 0) { throw '编译失败' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../LICENSE') -Destination $out
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'DogSC.Windows.exe.config') -Destination $out
Write-Output "Built: $out/DogSC.Windows.exe"
