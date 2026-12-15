# DogSC 非官方 Windows 移植对标记录

Windows 起点为 [Beta 3](https://github.com/adrian147258/dogsc/tree/22a76d56117b48da4cdc0c98a53705823c1f6d22)。以神烦老狗的 [v0.1.2](https://github.com/laogou717/dogsc/tree/e207d11b111c5e58152238fb64115b2009850547) 为仓库内基准。用 git rev-parse 分别核对两仓库，Sources 树均为 `518f047d4b77d40cfe06f88db2ce584b6ca2e696`，本仓库 README.upstream.md 与上游 README.md 的 blob 均为 `cecb965a83c8b88cdc4537e5b8ca82c691aec01b`。另锁定 [上游 0.3.1 (24)](https://github.com/laogou717/dogsc/tree/532241918aa390b93f94ccc7608ec8f4ce234999) 的 README 和 Sources，新增项计入同一分母。保留 MIT、署名与非官方提示，不改 Swift 或发行流程。

## 验收规则

下列权重和阈值是本分支建议。功能和交互按行内以「、」分开的检查点等分，需两端相同输入、可复现步骤与通过证据才计该点。性能各行需所有指定档通过，速度至少达到可比基准的 90%，掉帧率差不超过 2 个百分点，帧间隔 P95 不超过对照的 1.1 倍。UI 按同逻辑窗口、字体比例和状态截图对比，控件位置和尺寸偏差不超过 5%，无截断且可操作。P4 要求帧数和尺寸一致、时长及音画偏差均不超过 1 帧。相同无损参照下 SSIM 差不超过 0.005 且 PSNR 差不超过 0.5 dB，人工审查不得有新增黑边、错色或明显细节损失。每项需保存版本、硬件、日志或截图、实测值与日期。待测、缺失、仅静态检查或仅 Linux 核心测试均不计已通过。总分母 100，目标 90。未建立 Mac 和 Windows 配对实测，当前不报告相似度。没有平台豁免。

2026-12-15，第三轮实现检查点 `08bb872`。先看末列。「核心」表示云端合成素材通过对应测试子集。「静态」表示核查了代码或 XAML。「待测」表示尚缺桌面或硬件证据。「缺」直接保留在分母。原版对照见 [v0.1.2 录制至关于](../../README.upstream.md) 和 [0.3.1 功能及快捷键](https://github.com/laogou717/dogsc/blob/532241918aa390b93f94ccc7608ec8f4ce234999/README.md#功能)。

|编号|权重|参考点和复测内容|起点检查和证据位置|分支实现与验证状态|
|---|---:|---|---|---|
|R1|4|显示器、窗口、区域、倒计时与来源锁定、暂停续录和恢复|CaptureEngine / RecordingPause，实机待测|保留桌面复制和 GDI。录制、恢复与跨屏待测，见 fps、motion-pause 和 capture-recovery|
|R2|4|麦克风、系统声、双路同步与音量、静音|仅麦克风和总音量，实机待测|原录制保留混音和麦克风、系统声两条独立流。timeline 核心通过暂停拼接后分别静音与频率检测。实机输入和漂移待测|
|R3|4|摄像头同录、独立素材、相机布局与运动、单录相机与提词器、手机或平板采集|CameraMotion.swift，缺失|CameraTrack 和 CameraBeauty 已接入取景、蒙版、提亮与磨皮。相机拼接、运动和合成色块通过。阅读页加入逐行、滚动与镜像提词。真人效果、设备与窗口排除待测，缺语音跟读与 iOS 原生直连|
|R4|3|录制标记快捷键、按源时间保存与跳转、删除与撤销|RecordingMarker.swift，缺失|TimelineCommands、TimelineEdits 已接入。核心通过标记保存、映射、裁短与恢复。快捷键冲突和撤销待测|
|R5|3|备忘录编辑阅读与恢复、排除辅助窗、录制中另开工程、停止后进入编辑|RecorderMemo / EditorWindows，部分，待测|录制条可打开编辑器，保存后可切换。memo 与 ui 待测。辅助窗排除范围与原作有差异|
|E1|5|分割与裁剪、波纹删除与重排、变速与恢复、缩略图和波形、吸附、撤销重做|EditorApp / EditorTimelineAppearance，待测|主轨插入、分割、定格、多个文件与独立视频/音频素材已接入。核心通过混合比例和时间映射。多轨拖拽和波形待测|
|E2|4|开场、自动缩放与跟随、手动焦点预览、3D 透视与虚化、平缓推进|AutoZoomPlanner / ScreenMotion，部分，待测|SpatialFocus 支持径向和线性虚化，手动缩放可整段缓推。核心通过投影、弹簧端点、缓推与跟随，目标构图和过渡待测|
|E3|4|光标形态和点击、平滑和静止隐藏、校准、跨切点过渡|EditorEffects / StableFollow，部分，待测|motion-stability 和 effects-core 通过。手形素材及跨切点路径有差异，视觉待测|
|E4|4|比例与裁切、位置边距、圆角阴影、壁纸渐变和动态背景、外框和预设|SceneLayout / EditorInspectorAppearance，部分，待测|四边裁切、流光动态背景与画框已接入，核心通过几何、动态背景和竖屏检查。缺部分样机与视频壁纸|
|E5|3|贴图层级动画和衔接、柔化与突出、随运镜投影、聚光|EditorEffects，部分，待测|effects-core 通过层级、透明贴图、动画、柔化和突出。缺复杂相邻衔接和相机联动|
|E6|4|复制缩放、屏幕 3D、相机运动、贴图、柔化、属性粘贴、指针优先与边缘吸附|EditorEffectTransfer.swift，缺失|parity 核心覆盖五类、深拷贝、吸附、属性保时长和越界拒绝。指针和 UI 撤销待测|
|E7|3|项目保存重开、素材自包含与收藏、旧项目、工程包互通|独立 .dogscwin 格式，部分，待测|ProjectFolder 兼容 v2，扩展工程用 v3。MediaLibrary 收藏、移动重开、跨工程去重、取消收藏后项目可用及旧工程升级通过。缺 Mac 工程互通|
|N1|3|定格帧、多段素材合轨、视频叠加与蒙版、美颜校准、分离与人声压低和响度|上游 0.3.1 功能表，缺失|MediaTimeline、LayerRenderer、AudioTimeline、CameraBeauty 已接入。timeline 核心通过混合画幅、主轨定格与副轨定格模型、蒙版、音画分离、背景压低、响度处理和美颜。设备与视觉听感待测|
|N2|3|本机识别与双语字幕、SRT 导入导出、HTML 动效与文字、CLI 助手与 MCP 和操作撤销|上游 0.3.1 功能表，缺失|Windows 离线听写已接入，缺语言包实测。双语 SRT 对齐和受限 HTML 文字动效通过核心测试。缺自动翻译、完整 Web 动效、AI 助手与 MCP|
|U1|4|录制条、设备状态和交互、备忘录、权限和失败引导|docs/images/recorder.png，待测|静态。设备默认关闭、错误提示、录制时标记与返回入口。待 parity-ui 及拒绝权限场景|
|U2|5|明暗编辑器、时间线、检查器、画布、键盘拖拽、紧凑窗口与高 DPI|docs/images/editor.png 和 motion.png，待测|静态检查通过。新增素材、多轨、相机取景、动效、声音和听写。visual、dialog、parity-ui 以及双端截图待测|
|U3|3|导出面板、格式切换、阶段进度和预计剩余、取消与完成|docs/images/export.png，部分，待测|静态。EditorPolishWindows、EditorWindows 提供 MP4/M4A、三档、进度和 ETA。待 parity-ui 与 dialog|
|U4|2|设置和关于、更新与源码反馈、作者支持入口、快捷键速查、中英文|Updates，部分，待测|静态。ProjectActions 提供关于、原作、源码、反馈、原作者自愿支持和 Ctrl+/。保留更新，缺完整设置与英文|
|X1|6|MP4 原始和 1080p/1440p/4K、30/60 FPS、H.264/HEVC 和三档质量、字幕和声音同步、取消重试|StudioRenderer，部分，待测|MP4 核心通过多素材、定格、视频叠加、标题、画幅和多分辨率。实机全组合与 GPU 未测|
|X2|3|M4A 音频、变速与重排、音量、无音轨和取消|AudioOnlyExportPipeline.swift，缺失|M4A 核心通过重排、变速、音量、混音、人声压低、无轨拒绝与取消，实机待测|
|P1|7|持续采集 1080p30/60 与 4K60，掉帧、重复帧、帧间隔、音画漂移和资源|CaptureSmoothnessTests，待测|CaptureCadence 已验证合成帧号回读及漏帧检测。-CaptureMatrix 采集实测与长时漂移待测|
|P2|7|预览 1080p30/60 与 4K60，首帧、跳转、帧间隔、慢帧追赶和同步|PlaybackRateTests，待测|复用帧缓存。短多轨跳转及连续解码核心通过。-PreviewMatrix 提供九档 WPF 计时与跳转测试。实机未测|
|P3|8|等质同硬件软件编码耗时与帧率、硬件编码分列|Benchmark，待测|Linux CPU 同机和多轨测量见第三轮记录。Windows 同机及 Mac 和 Windows 体验对比均待测|
|P4|4|尺寸帧数时长、同源 SSIM/PSNR、音画误差、细节和色彩|ExportCorrectnessTests，待测|无效果对输入、拼接前后成片的 SSIM/PSNR，另有 FFprobe 和片尾音调抽样。未测同源双端画质与漂移|

## 第三轮检查点

截至 2026-12-15，应用与测试代码到 `08bb872`。**24 项共 100 权重，仍缺双端实机证据，无法认定达到 90%。** 录制、编辑、界面、预览和导出均无平台豁免。本轮确认的是合成素材的核心行为和有限的 Linux CPU 测量。

### 实现和可靠性

- `a771e9c` 对短静态拼接用一个 FFmpeg 滤镜图。最多 8 段，合计不超过 12,582,912 个源像素，并限制命令行长度。复杂画面及大工程仍逐段解码。累计帧边界、音视频时长和帧率分别校验。修复了主片段裁短后同源分离音轨缺声和 v2 工程升级时末尾舍入容差问题。
- `cd044e5` 复用预览画布与 WPF 写入表面。满足上述规模条件且已混音或无声音的片段用同一个视频解码时钟。已检查从开头、定格中间和变速段起播的每一帧。采集进度读取脱离 UI 调度。实际首帧、掉帧、同步仍待设备验证。
- `f089e5e` 处理了一个不能仅靠帧数发现的失败。旧多轨样例中，视频和音轨均为 3 秒，最后一次试验主声音却在约 2.66 秒中断。[原始异常](montage.json) 保留供审计，排除其速度结论。独立重放旧压低滤镜 32 次，1 次提前失声。将人声压低的两路输入按 1,024 个采样点对齐，控制轨尾部加静音后再按工程时长裁切。临时隔离试验连续 160 次解码结果相同。可复跑的 EXE 基准每次检查插入段 880 Hz 和片尾 440 Hz。仍需长期和真人声音测试。
- `9c8559d` 在备忘录阅读页加入逐行、自动滚动、镜像与调速。收起、编辑时停止，继续使用窗口排除与不支持时隐藏。无语音跟读及偏稿提示。`4f5d1fc` 加入跨工程本地音视频收藏，按内容去重，取消收藏保留工程所需文件。收藏会复制原文件全部内容，并占用本地磁盘。移动原件和取消收藏后重开工程通过，管理界面待测。
- [第三轮日志](core-round3.txt) 包含以 Roslyn C# 5 和 .NET Framework 4.8 引用程序集编译全部 Windows 源码、通过 Mono 调用正常 EXE 七个无界面测试入口，以及 XAML 静态检查和配对规则自测。合成 H.264 帧编号已经历编码和回读，正确识别故意制造的漏帧、重复和静止。云端没有运行 WPF 桌面、Windows 采集或 macOS 原版。

### 同机 Linux 核心测量

Debian 13 x64，AMD EPYC 9V74，容器限 2 CPU、8 GiB，Mono 6.12、FFmpeg 7.1.5。以下均为 1280×720、30 fps、3 秒、H.264 libx264 veryfast、CRF 18、yuv420p 和 AAC。预热一次，另测四次取中位数。前两行是 [Beta 3 与 cd044e5 的交替测试](export-r3.json)，后两行在 Beta 3 没有等价操作，使用 [5fb985b 与修复后的 f089e5e](montage-fixed.json) 的完整 EXE 顺序分批测量。分批更易受主机负载影响。各组原始耗时、文件大小、输入和输出哈希在记录中，绝对耗时不能外推到原生系统。

|场景|之前 / 秒|之后 / 秒|耗时变化|校验与限制|
|---|---:|---:|---:|---|
|无效果|1.2920|0.6960|−46.13%|90 帧。对有损输入的 SSIM 0.996282 → 0.997171，PSNR 43.856 → 46.712 dB。体积增加约 4.6%|
|默认画框|1.3145|1.1715|−10.88%|90 帧，体积增加约 3.9%。没有同源无损画框参考|
|拼接、竖屏、定格和 2 倍速|1.3154|0.9170|−30.28%|90 帧。新旧成片互比 SSIM 0.996681，PSNR 45.322 dB。540,893 → 568,231 字节。早先另两次优化版中位数为 1.084 和 1.069 秒|
|以上再加圆形叠加、标题、混音和人声压低|2.0643|1.7517|−15.15%|90 帧，修复后五份 MP4 与旧版成功输出 SHA-256 一致|

另测 Beta 3 运镜重排为 89 帧、2.966667 秒，改版为 90 帧、3 秒，**不比较速度**。1080p60 多轨样例单次 4.645 秒、180 帧、38.75 帧/秒。以上结果不能证明相对原作速度或等质达标。P4 仍需两端与同一份无损成片参照比较、核对同步偏差及目视复核。

### 复跑新增项目

从仓库根目录执行，环境准备见后文。每次 EXE 测量后先保存结果，日志中的 Artifacts 目录保留本轮媒体。重复选项产生 5 份输出。比较多轨新旧版本时要用两个独立目录和相同 FFmpeg。

```powershell
$exe = Resolve-Path .\Windows\bin\DogSC.Windows.exe
Start-Process $exe -Wait -ArgumentList '--export-performance-test --montage --repeat'
Copy-Item .\Windows\bin\export-performance-results.txt montage.txt
Start-Process $exe -Wait -ArgumentList '--export-performance-test --layers --repeat'
Copy-Item .\Windows\bin\export-performance-results.txt layers.txt
Start-Process $exe -Wait -ArgumentList '--export-performance-test --layers --1080p --60fps'
.\Windows\verify-parity.ps1 -PreviewMatrix
# 以下命令会进行真实屏幕采集，限隔离测试账户，关闭通知和私人应用
.\Windows\verify-parity.ps1 -Capture -CaptureMatrix
```

`-PreviewMatrix` 对 1080p30、1080p60 和 4K60 各播放 100%、75%、50% 三档，合成素材 4 秒，记录跳转、首帧、提交量和 WPF 合成事件 P95。保持窗口可见。回调不代表物理屏幕刷新，静音测试无法验证同步。`-CaptureMatrix` 每档录制 50 秒动态加 10 秒静止，输出 WPF 提交的帧编号和成片读回的编号、重复、遗漏、帧变化 P95、编码进程 CPU 占用。仅在原生像素足够的主屏运行，要求测试窗口保持前台。未能覆盖全部规格会报告失败并保留结果。合成画面较简单，不代表游戏或真实长会话。启动、原生设备、10 分钟漂移与两端复核仍需按末尾清单完成。

### 原生对比的两种记录

`Windows/tests/native-pair.py` 使用 Python 3 和 PATH 中的 FFmpeg、ffprobe，在本地核对记录。运行 `python Windows/tests/native-pair.py --self-test` 检查两种规则、拒绝项、FFV1 与 MP4 读回及画质指标。生成模板时使用 UTF-8，PowerShell 5.1 可用下列写法。

```powershell
python Windows/tests/native-pair.py --template windows | Set-Content -Encoding UTF8 A.json
python Windows/tests/native-pair.py --template native | Set-Content -Encoding UTF8 B.json
# 填入真实记录并保存后执行
python Windows/tests/native-pair.py A.json
python Windows/tests/native-pair.py B.json
```

- A 组为 Windows Beta 3 与重构的同机回归。必须匹配机型、系统、CPU、GPU、驱动、电源、编码器版本与参数。原生 Windows 还可用 compare-export.py 在同机交替跑三种固定 CPU 场景。
- B 组为 macOS v0.3.1 与 Windows 重构的整机体验对照。允许实际硬件、编码器实现不同，需分别列出。结论仅针对这两台机器，不能把整机差异归因为代码效率。
- 两组分别填实际应用的完整提交、素材列表、剪辑动作单、质量目标、实际编码器及日志参数。每份素材和剪辑单都计算哈希，使用相对清单目录的路径。每个 runs 项是成片路径和实测秒数，按预热、四次计时排序。按编码家族、分辨率、帧率、时长、像素与色彩信息、声音规格和实际 CPU 或 GPU 流程分组。硬件回退记入 CPU，不能与 GPU 混算。fps 为字符串，如 60 或 60000/1001。每对独立建档。
- 可在顶层加 `lossless` 指向同尺寸、同时间基准的无损参照，如 FFV1 MKV。程序对两边最后一次输出分别计算 SSIM、PSNR。设备和编码器字段由操作者依据日志填报，程序不能自动核验硬件真实性。未知色彩标记、同步、画面细节、截图及环境证据仍需人工审核，脚本不产生相似度得分。

## 第二轮检查点

恢复基线为 Windows Beta 3 `22a76d56117b48da4cdc0c98a53705823c1f6d22`。第一轮到 `a26e6aa`，第二轮从 `660d4c6` 开始。恢复后在素材页可追加或插入视频、添加独立声音或视频、插入定格。选中主轨片段可单独调音或分离，摄像头可调蒙版与取景。声音页可调节新录制的两路输入并开启背景压低。字幕页选择本机离线听写或第二语言 SRT。动效页可导入 `Windows/examples/title.dmhtml`，双击画布文字编辑。使用前备份工程。新版读取旧项目，使用扩展功能后的 v3 工程应使用新版打开。

独立轨与字幕使用成片时间，主轨变化后应核对对齐。定格固定主画面并使该段主音轨静音，独立声音继续。多轨首次预览需等待混音生成。美颜使用颜色范围和边缘保护，可能同时改变肤色相近的背景。离线听写使用已安装的 Windows 桌面识别引擎，平台脚本加 `-Speech` 验证。云端只测试了混音转 16 kHz 单声道 PCM。HTML 仅支持自包含 XML 格式文字、参数和部分 CSS 起止关键帧。拒绝外链与可执行脚本。

**第二轮 Linux 核心回归** 通过完整 EXE 的七个无界面入口，新增 `--timeline-test`，覆盖范围见 [第二轮日志](core-round2.txt)。脚本 `python Windows/tests/compare-export.py --round-one` 的第一轮到第二轮同机对照见 [原始测量](export-round2.json)。720p30、3 秒、libx264 veryfast CRF 18，预热一次后各四次。无效果中位数 0.784 → 0.806 秒，默认窗口 1.390 → 1.357 秒，运镜 1.6595 → 1.748 秒。每组第 4 次输出哈希相同。两组耗时有所增加，不能认为整体提速。

**实机待测分两组**。A 组在同一台 Windows 上用默认 compare-export.py 对比 Beta 3 与重构，控制同编码器、硬件及设置，用于检查回归。B 组对比两端原生应用，匹配素材哈希、编辑动作、目标质量、分辨率、帧率、时长和编码格式家族，记录实际硬件、驱动、编码器、CPU/GPU 及加速情况。不同平台的绝对耗时仅描述整机体验，硬件和实际编码器不一致时不能归因于代码效率。两组目前均无原生配对数据，Linux 数字不计入得分。

## 第一轮历史数据

下文为第一轮基线、实现及复测流程，当前分支以表格末列及第三轮说明为准。

### 改动前核心测量

Linux Debian 13，AMD EPYC 9V74、cgroup 限额 2 CPU，Mono 6.12.0.199、libgdiplus，FFmpeg 7.1.5，未使用 GPU。Windows/tests/Benchmark.cs 直接调用生产导出器。同一份 testsrc2 + 440 Hz AAC，1280×720、30 fps、3 秒，libx264 veryfast CRF 18、yuv420p，计时含校验工程和文件提交，排除造素材与导出后探测。每场景预热 1 次后轮流跑 3 次，单位秒。

|场景|1|2|3|中位数|
|---|---:|---:|---:|---:|
|clean 无外框、阴影、边距或效果|1.597|1.952|1.537|1.597|
|default 默认窗口与阴影|1.672|1.755|1.431|1.672|
|motion 重排、2× 和 0.5×、手动缩放|2.278|1.927|2.439|2.278|

### 第一轮实施后证据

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
# 构建、7 项核心、WPF、新旧交互和截图，不启动桌面录制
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
5. P3、P4 固定输入 SHA-256、剪辑、输出尺寸、帧率、时长、像素格式、色域、画质参数、编码器和硬件。按 1080p30/60、4K60，各测 3 秒、30 秒，分别跑无效果、默认、运动，分列 H.264/HEVC 和 CPU/各硬件后端。预热 1 次、交替 4 次取中位数，保留每次时间、大小和完整 FFprobe 数据。A 组要求硬件与实际编码器一致。B 组要求目标质量、编码格式家族和工作负荷相同，按实际硬件后端分列报告整机体验，不能替代 A 组。
6. 同步、尺寸、帧率和色彩空间一致后，用同一无损参考和逐帧编号核对质量。保留以下命令输出及字幕、细线和快速动作抽帧。每个检查点另记日期、编号、对照版本、步骤、预期、实测、证据文件、通过与否及原因，按表头规则汇总。

```text
ffprobe -v error -show_streams -show_format -of json output.mp4
ffmpeg -i reference.mkv -i output.mp4 -lavfi ssim -an -f null -
ffmpeg -i reference.mkv -i output.mp4 -lavfi psnr -an -f null -
```
