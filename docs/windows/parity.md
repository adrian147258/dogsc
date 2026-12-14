# DogSC 非官方 Windows 移植对标记录

Windows 起点为 [Beta 3](https://github.com/adrian147258/dogsc/tree/22a76d56117b48da4cdc0c98a53705823c1f6d22)。以神烦老狗的 [v0.1.2](https://github.com/laogou717/dogsc/tree/e207d11b111c5e58152238fb64115b2009850547) 为仓库内基准。用 git rev-parse 分别核对两仓库，Sources 树均为 `518f047d4b77d40cfe06f88db2ce584b6ca2e696`，本仓库 README.upstream.md 与上游 README.md 的 blob 均为 `cecb965a83c8b88cdc4537e5b8ca82c691aec01b`。另锁定 [上游 0.3.1 (24)](https://github.com/laogou717/dogsc/tree/532241918aa390b93f94ccc7608ec8f4ce234999) 的 README 和 Sources，新增项计入同一分母。保留 MIT、署名与非官方提示，不改 Swift 或发行流程。

## 验收规则

下列权重和阈值是本分支建议。功能和交互按行内以「、」分开的检查点等分，需两端相同输入、可复现步骤与通过证据才计该点。性能各行需所有指定档通过，速度至少达到可比基准的 90%，掉帧率差不超过 2 个百分点，帧间隔 P95 不超过对照的 1.1 倍。UI 按同逻辑窗口、字体比例和状态截图对比，控件位置和尺寸偏差不超过 5%，无截断且可操作。P4 要求帧数和尺寸一致、时长及音画偏差均不超过 1 帧。相同无损参照下 SSIM 差不超过 0.005 且 PSNR 差不超过 0.5 dB，人工审查不得有新增黑边、错色或明显细节损失。每项需保存版本、硬件、日志或截图、实测值与日期。待测、缺失、仅静态检查或仅 Linux 核心测试均不计已通过。总分母 100，目标 90。未建立 Mac 和 Windows 配对实测，当前不报告相似度。没有平台豁免。

2026-12-14，Windows 实现检查点 `bb29eb3`。先看末列。「核心」表示云端合成素材通过对应测试子集。「静态」表示核查了代码或 XAML。「待测」表示尚缺桌面或硬件证据。「缺」直接保留在分母。原版对照见 [v0.1.2 录制至关于](../../README.upstream.md) 和 [0.3.1 功能及快捷键](https://github.com/laogou717/dogsc/blob/532241918aa390b93f94ccc7608ec8f4ce234999/README.md#功能)。

|编号|权重|参考点和复测内容|起点检查和证据位置|分支实现与验证状态|
|---|---:|---|---|---|
|R1|4|显示器、窗口、区域、倒计时与来源锁定、暂停续录和恢复|CaptureEngine / RecordingPause，实机待测|保留桌面复制和 GDI。录制、恢复与跨屏待测，见 fps、motion-pause 和 capture-recovery|
|R2|4|麦克风、系统声、双路同步与音量、静音|仅麦克风和总音量，实机待测|SystemLoopback、RecordingMedia 已接入。核心通过 440/880 Hz 混音与总静音。WASAPI、麦克风、实时时差待测，缺独立轨音量|
|R3|4|摄像头同录、独立素材、相机布局与运动、单录相机与提词器、手机或平板采集|CameraMotion.swift，缺失|RecordingDevices、CameraTrack 已接入。核心通过相机拼接、重排、变速和画中画取样。设备和备忘录提词待测，缺原生 iOS 直连和专用提词器|
|R4|3|录制标记快捷键、按源时间保存与跳转、删除与撤销|RecordingMarker.swift，缺失|TimelineCommands、TimelineEdits 已接入。核心通过标记保存、映射、裁短与恢复。快捷键冲突和撤销待测|
|R5|3|备忘录编辑阅读与恢复、排除辅助窗、录制中另开工程、停止后进入编辑|RecorderMemo / EditorWindows，部分，待测|录制条可打开编辑器，保存后可切换。memo 与 ui 待测。辅助窗排除范围与原作有差异|
|E1|5|分割与裁剪、波纹删除与重排、变速与恢复、缩略图和波形、吸附、撤销重做|EditorApp / EditorTimelineAppearance，待测|editor、export-correctness 核心通过重排、变速、映射和音频。缩略图、波形与拖拽待测|
|E2|4|开场、自动缩放与跟随、手动焦点预览、3D 透视与虚化、平缓推进|AutoZoomPlanner / ScreenMotion，部分，待测|SpatialFocus 支持径向、线性虚化。核心通过投影、弹簧端点和指针跟随。目标构图与过渡待测，缺独立缓推|
|E3|4|光标形态和点击、平滑和静止隐藏、校准、跨切点过渡|EditorEffects / StableFollow，部分，待测|motion-stability 和 effects-core 通过。手形素材及跨切点路径有差异，视觉待测|
|E4|4|比例与裁切、位置边距、圆角阴影、壁纸渐变和动态背景、外框和预设|SceneLayout / EditorInspectorAppearance，部分，待测|SpatialInspector 四边裁切和布局已接入。核心通过几何与竖屏检查，缺动态背景及部分样机|
|E5|3|贴图层级动画和衔接、柔化与突出、随运镜投影、聚光|EditorEffects，部分，待测|effects-core 通过层级、透明贴图、动画、柔化和突出。缺复杂相邻衔接和相机联动|
|E6|4|复制缩放、屏幕 3D、相机运动、贴图、柔化、属性粘贴、指针优先与边缘吸附|EditorEffectTransfer.swift，缺失|parity 核心覆盖五类、深拷贝、吸附、属性保时长和越界拒绝。指针和 UI 撤销待测|
|E7|3|项目保存重开、素材自包含与收藏、旧项目、工程包互通|独立 .dogscwin 格式，部分，待测|ProjectFolder 核心通过迁移、相对路径副本搬移与重开。缺跨项目收藏与 .dogscproject 互通|
|N1|3|定格帧、多段素材合轨、视频叠加与蒙版、美颜校准、分离与人声压低和响度|上游 0.3.1 功能表，缺失|已有相机叠加、取景轮廓和延迟。缺定格、多素材合轨、通用视频蒙版与缩放、美颜、音频分离、压低与响度自适应|
|N2|3|本机识别与双语字幕、SRT 导入导出、HTML 动效与文字、CLI 助手与 MCP 和操作撤销|上游 0.3.1 功能表，缺失|Subtitles 核心通过双行 SRT 和绘制。时间按成片定位。缺本地识别、翻译、HTML、画布文字和 CLI/MCP 智能剪辑、音效配音与撤销|
|U1|4|录制条、设备状态和交互、备忘录、权限和失败引导|docs/images/recorder.png，待测|静态。设备默认关闭、错误提示、录制时标记与返回入口。待 parity-ui 及拒绝权限场景|
|U2|5|明暗编辑器、时间线、检查器、画布、键盘拖拽、紧凑窗口与高 DPI|docs/images/editor.png 和 motion.png，待测|静态。新增裁切、聚焦、摄像头、字幕和预览控件。待 visual、dialog、ui 与双端截图|
|U3|3|导出面板、格式切换、阶段进度和预计剩余、取消与完成|docs/images/export.png，部分，待测|静态。EditorPolishWindows、EditorWindows 提供 MP4/M4A、三档、进度和 ETA。待 parity-ui 与 dialog|
|U4|2|设置和关于、更新与源码反馈、作者支持入口、快捷键速查、中英文|Updates，部分，待测|静态。ProjectActions 提供关于、原作、源码、反馈、原作者自愿支持和 Ctrl+/。保留更新，缺完整设置与英文|
|X1|6|MP4 原始和 1080p/1440p/4K、30/60 FPS、H.264/HEVC 和三档质量、字幕和声音同步、取消重试|StudioRenderer，部分，待测|ExportPipeline 核心输出 H.264、HEVC 与多分辨率。高分辨率见下表。缺全组合真机、字幕同步与 GPU 实测|
|X2|3|M4A 音频、变速与重排、音量、无音轨和取消|AudioOnlyExportPipeline.swift，缺失|export-correctness 核心通过 M4A 双音调顺序、速度、静音、无轨拒绝、同名保护与取消。待实机|
|P1|7|持续采集 1080p30/60 与 4K60，掉帧、重复帧、帧间隔、音画漂移和资源|CaptureSmoothnessTests，待测|CaptureSmoothnessTests、capture-performance.txt 已有记录点。云端无桌面，未测|
|P2|7|预览 1080p30/60 与 4K60，首帧、跳转、帧间隔、慢帧追赶和同步|PlaybackRateTests，待测|RenderSnapshot、播放缩放和界面刷新优化。PlaybackRateTests 已加首帧和 P95 统计。未测|
|P3|8|等质同硬件软件编码耗时与帧率、硬件编码分列|Benchmark，待测|仅 Linux CPU 新旧版合成样例。硬件请求回退 CPU。未测两端实机|
|P4|4|尺寸帧数时长、同源 SSIM/PSNR、音画误差、细节和色彩|ExportCorrectnessTests，待测|仅 clean 与输入比较 SSIM/PSNR，另有 FFprobe 和音调抽样。未测同源双端画质与漂移|

## 改动前核心测量

Linux Debian 13，AMD EPYC 9V74、cgroup 限额 2 CPU，Mono 6.12.0.199、libgdiplus，FFmpeg 7.1.5，未使用 GPU。Windows/tests/Benchmark.cs 直接调用生产导出器。同一份 testsrc2 + 440 Hz AAC，1280×720、30 fps、3 秒，libx264 veryfast CRF 18、yuv420p，计时含校验工程和文件提交，排除造素材与导出后探测。每场景预热 1 次后轮流跑 3 次，单位秒。

|场景|1|2|3|中位数|
|---|---:|---:|---:|---:|
|clean 无外框、阴影、边距或效果|1.597|1.952|1.537|1.597|
|default 默认窗口与阴影|1.672|1.755|1.431|1.672|
|motion 重排、2× 和 0.5×、手动缩放|2.278|1.927|2.439|2.278|

## 实施后证据

Windows 实现使用桌面复制与 GDI 采集、WPF 桌面控件和 FFmpeg 编解码。按需打开默认播放端点的 [WASAPI 共享模式环回](https://learn.microsoft.com/en-us/windows/win32/coreaudio/loopback-recording) 和 [FFmpeg DirectShow 音视频输入](https://ffmpeg.org/ffmpeg-devices.html#dshow)。系统声与相机采用分段文件，暂停时关闭，下次继续重新打开。麦克风和系统声合成后只有总音量控制。原始分段需要单独保存，「收集项目与素材」只复制当前工程引用的素材。设备断开、片段边界和长录漂移仍可能出现问题。DirectShow 可接入兼容视频设备，原生手机采集仍然待实现。

每组导出使用同一份合成素材、同机、同编码器、同预设、同 CRF。每个场景每版预热一次，交替先后顺序测 4 次，以下为中位数秒。两轮参见[首次结果](export-cpu-first.json)和[优化后结果](export-cpu.json)。二者保留全部用时、输入哈希和流信息。计算时长降幅前需 FFprobe 所列视频参数一致。

|场景|22a76d5 → 9e6bb3a|22a76d5 → 8c80c62|第二轮解读|
|---|---|---|---|
|clean|1.5475 → 0.8935|1.571 → 0.804|少用 48.82% 时间，均为 90 帧|
|default|1.7395 → 1.495|1.496 → 1.4305|少用 4.38% 时间，均为 90 帧，波动较大|
|motion|1.9175 → 1.9465|2.070 → 1.646|旧版 89 帧 2.966667 秒，改版 90 帧 3 秒。不同帧数，排除速度比较|

clean 对输入逐帧比较的 SSIM 从 0.996282 到 0.997171，PSNR 从 43.855608 到 46.712343 dB。文件由 1,480,438 增至 1,548,068 字节。default 从 766,259 增至 795,991 字节。压缩后体积不同。带边框或运镜的输出没有无损成片参照，不与原始输入做像素评分。两轮改版 motion 第四次成片的 SHA-256 同为 `f454fce8a71c03adee748fdd82541a1ef97746091552d7d6da9629a3e711a2f7`。这只验证该样例更换帧缓冲区前后的确定性。短片结果受进程启动、缓存和共享环境波动影响，无法外推为实际桌面或与 Mac 相比的性能。

### EXE 入口

Roslyn 3.11、C# 5、.NET Framework 4.8 引用程序集，含 WPF 源文件，编译为 x64 WinExe。通过 Mono 运行 `ReplicaProgram.Main` 的六个非界面入口，结果见[运行摘要](core-verification.txt)。包含 editor、parity、export-correctness、motion-stability、effects-core 和 export-performance。另用静态检查核对 61 个命名元素、57 个 C# 查找、11 个主题资源引用。没有在 Linux 运行 WPF 窗口、Windows PowerShell 构建脚本、真实设备采集、Mac 应用或原生安装包。

附加测试仅各运行一次。均为 CPU libx264 veryfast CRF 18，含音轨。默认画框使用静态合成，运动场景含缩放与独立光标。每次校验尺寸、音轨、时长、帧率及总帧数。编码吞吐量为总帧数除以导出秒数。

|素材|帧数|秒|帧/秒|
|---|---:|---:|---:|
|1080p60，3 秒|180|5.930|30.35|
|1080p60，3 秒，运动|180|6.875|26.18|
|4K30，3 秒|90|11.580|7.77|
|4K60，3 秒|180|21.852|8.24|
|1080p60，30 秒|1800|53.079|33.91|
|720p30，3 秒，申请硬件后回退 CPU|90|2.725|33.03|

## 复跑

所有命令从仓库根目录执行。Windows PowerShell 5.1 需要 x64 Windows 10/11、.NET Framework 4.8，先将经核对的 FFmpeg 与 ffprobe 放在 Windows/tools。仓库本地的 setup-tools.ps1 固定了下载地址和 SHA-256。Python 3 和 Git 仅用于辅助检查与对比，需能读取起点提交。

```powershell
# 构建、6 项核心、WPF、新旧交互和截图，不启动桌面录制
.\Windows\verify-parity.ps1
# 仅核心可加 -CoreOnly。以下采集步骤限隔离的测试桌面
.\Windows\verify-parity.ps1 -Capture
# 直接从正常桌面入口启动
Start-Process .\Windows\bin\DogSC.Windows.exe
# 完整版本与起点的交替 CPU 样例
python Windows/tests/compare-export.py
python Windows/tests/check-ui.py
# 导出长片示例。可将 --1080p 换成 --4k，省略 --60fps 即 30 fps
$bin = Resolve-Path .\Windows\bin
Start-Process "$bin\DogSC.Windows.exe" -Wait -ArgumentList '--export-performance-test --1080p --60fps --long --motion'
Get-Content "$bin\export-performance-results.txt"
```

导出测试另有 `--hevc` 和 `--hardware`。两者缺省为 H.264 软件编码，开启硬件时看日志 `actual`，回退时计入 CPU 组并标注探测成本。每次另存结果，避免上次日志被盖掉。验证脚本把平台版本、驱动和测试结果存入 Windows/bin/verification-*。图片和成片位置见各项日志。CPU 配对测试把素材和 measurements.json 保存在打印出的临时目录。

Linux 需预装 Mono、libgdiplus、FFmpeg 7+、ffprobe、Python 3、Git、Roslyn 的 csc.exe 和微软 .NET Framework 4.8 引用程序集。对比脚本另需 mcs，或将 MCS_EXE 设为其绝对路径。

```bash
NET48=/path/to/v4.8 CSC_EXE=/path/to/csc.exe bash Windows/tests/verify-core.sh
python3 Windows/tests/check-ui.py
python3 Windows/tests/compare-export.py
```

## 实机验收清单

1. 仅用空白测试账户、合成视频、受控彩色卡片与双音调。关闭通知和私人窗口。记录两端提交、系统、CPU、内存、GPU、驱动、电源、缩放、屏幕刷新率、编解码器版本与参数。使用相同逻辑尺寸和状态保存明暗截图，覆盖 1320×880、980×680，100%、150%、200% 缩放。对照固定版本的录制、编辑、运镜、导出页面和控件动作，逐项记录位置、尺寸、键盘焦点、文字截断、拖拽、取消及重试。
2. 从正常 EXE 入口新建录制。分别测试屏幕、区域、窗口、设备、关麦、单麦、系统声、双音源及同录相机。检查权限拒绝、设备断开、更换默认播放设备、静音后恢复、热键冲突、连续暂停三次、暂停中停止、打开旧项目、异常停止后重开、备忘录排除。检查录制目录的 capture-backend.txt、capture-performance.txt、分段与项目文件。默认自动化不打开相机、麦克风或系统声，需另做上述组合。
3. 使用同一输入、同一项目动作表测试标记、分割、变速、重排、缩放、3D、相机、裁切、贴图、聚焦、SRT 和移动后重开，再导出 MP4 和 M4A。以同一时刻闪白与脉冲同步的素材，在起点、暂停接缝、段落边缘、结尾测音画差。导出期间取消、重试，确认源文件和同名文件未被覆盖。
4. P1、P2 用 1080p30、1080p60、4K60 的动态逐帧编号素材和静止段各跑 60 秒，另做 10 分钟漂移测试。动态段按帧号差计漏帧和重复，静止补帧单列。用呈现追踪记录首帧、随机跳转、帧间隔 P95、CPU/GPU、工作集和音画误差。preview-timing.txt 记录 640×360@60 的界面帧提交耗时和数量，不能替代实际屏幕呈现或其他分辨率实测。检查慢渲染下进度、0.5 倍速和暂停清晰度。
5. P3、P4 固定输入 SHA-256、剪辑、输出尺寸、帧率、时长、像素格式、色域、画质参数、编码器和硬件。按 1080p30/60、4K60，各测 3 秒、30 秒，分别跑无效果、默认、运动，分列 H.264/HEVC 和 CPU/各硬件后端。预热 1 次、交替 4 次取中位数，保留每次时间、大小和完整 FFprobe 数据。不同硬件、编码器或画质无法匹配时只列观察值，不能计入同条件得分。Mac 与 Windows 无同机同编码器数据时此项保持未测。
6. 同步、尺寸、帧率和色彩空间一致后，用同一无损参考和逐帧编号核对质量。保留以下命令输出及字幕、细线和快速动作抽帧。每个检查点另记日期、编号、对照版本、步骤、预期、实测、证据文件、通过与否及原因，按表头规则汇总。

```text
ffprobe -v error -show_streams -show_format -of json output.mp4
ffmpeg -i reference.mkv -i output.mp4 -lavfi ssim -an -f null -
ffmpeg -i reference.mkv -i output.mp4 -lavfi psnr -an -f null -
```
