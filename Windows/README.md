# DogSC Windows · 原版风格适配版

本版按仓库内的原版截图和 SwiftUI 源码重做，替换了第一版的简单录屏表单。默认入口为浅银色编辑器，新建录制打开独立浮条。原版 macOS 源码保留，Windows 实现在本目录。

## 非官方开发分支

本分支基于 Beta 3，保留神烦老狗的 MIT 版权声明。下面原有的设备和界面实测描述来自旧版。当前分支的已测范围、复测步骤与剩余差距见[对标表](../docs/windows/parity.md)。桌面操作需 Windows 10/11 x64、.NET Framework 4.8 和 FFmpeg 工具。

1. 在新建录制浮条中点选麦克风、摄像头与系统声音。三者默认关闭。系统声音包括默认播放设备的全部声音，可能包含通知。选择「设备」可单录 DirectShow 视频源，提词可打开备忘录。同录的摄像头单独保存为 `camera.mp4`。双路同录时主素材保留混音与两条独立音轨，原分段另存。检查素材后再清理分段。
2. 录制中用 `Ctrl+Alt+M` 或「◆ 标记」。快捷键冲突时用按钮。暂停会释放快捷键。点「编辑器」可回到已有项目，屏幕或区域录制可能录入编辑器。停止后点时间线菱形跳转，右键删除，`Ctrl+Z` 恢复。
3. 选择缩放、屏幕 3D、摄像头运动、贴图或柔化。用 `Ctrl+C` 复制、`Ctrl+V` 粘贴到指针所在时间或播放头。`Ctrl+Shift+V` 保留目标时间范围，仅粘贴同类属性。`Ctrl+/` 打开快捷键速查。
4. 在画面布局裁切四边，在缩放或 3D 参数中调整聚焦。摄像头可另选同步视频，调整镜像、大小和延迟。字幕支持 SRT、双行文本、时间调整和烧录。修改剪辑后需复核成片时间上的字幕。播放可选 100%、75%、50%，暂停恢复原素材细节。
5. 在项目菜单选择「收集项目与素材…」创建可整体移动的副本。日常保存仍引用外部文件。导出视频可选 H.264／HEVC、三档画质和可选硬件探测。有音轨时可导出 AAC 的 M4A。保留文件名冲突保护与取消清理。
6. 在仓库根目录执行 `powershell -NoProfile -File .\Windows\verify-parity.ps1` 可构建并验证。先按下方构建说明准备工具。桌面采集测试需显式加 `-Capture`，只在隔离的测试桌面运行。

### 素材、提词与字幕

- 点击「素材」可多选追加或插入视频、叠加画中画或添加声音。主轨决定成片长度。插入定格时主轨画面保持、主声音静音。副轨和字幕沿用成片时间，重排后请核对对齐。首次播放或改动音频后需要生成预览混音。
- 在主片段或独立轨点「收藏原素材到本机」，从其他工程的「素材 → 跨项目收藏库」重新加入。收藏保存整份文件，可能包含未剪掉的声音和画面。副本按内容去重，位于 `%LOCALAPPDATA%\DogSC.Windows\Library`。取消收藏仅隐藏条目，既有工程仍依赖副本。跨设备请使用「收集项目与素材…」。普通保存保留引用。含扩展功能的 v3 工程应使用新版打开，修改旧工程建议先另存。
- 录制条打开备忘录，输入讲稿后切到「阅读」。用滚动、调速、镜像或上下逐行提词。收起或切回编辑会暂停。在无法排除辅助窗的系统上，录制时自动隐藏。提词器不监听麦克风。
- 新录制同时打开麦克风和系统声时保留两路独立声音，可分别调整。相机支持镜像、取景、蒙版、磨皮和提亮。导出前检查肤色相近的背景和同期声。
- 字幕页可用已安装的 Windows 桌面识别器转写编辑后的混音，或用第二份 SRT 对齐双语。动效页可导入 `Windows/examples/title.dmhtml`。支持自包含的文字、参数和部分关键帧，拒绝外链和脚本。双击预览中的文字即可编辑。

### 复测开发分支

从仓库根目录运行，实机采集务必使用无私人内容的隔离桌面。默认验证不启动桌面捕捉。额外选项和记录解释见[对标表](../docs/windows/parity.md)。

```powershell
.\Windows\verify-parity.ps1 -CoreOnly
.\Windows\verify-parity.ps1 -PreviewMatrix -Speech
# 下面一行会进行真实采集，仅用于专门的测试显示器和隔离账户
.\Windows\verify-parity.ps1 -Capture -CaptureMatrix
```

## 运行

双击 `Windows/bin/DogSC.Windows.exe`。环境：Windows 10/11 x64、.NET Framework 4.8。保留 `Windows/Editor.xaml`、`Windows/EditorTheme.xaml`、`Windows/tools`、`Windows/bin` 的目录关系；原版字体位于仓库的 `Resources/Fonts`。无需管理员权限。

本次更新：统一编辑器、录制浮条和导出窗口样式；背景分类、壁纸／渐变缩略图、场景预设图卡、颜色胶囊、实际光标预览、贴图素材列表与参数分组；基础音频波形和画面／波形切换。右侧设置使用细滚动条，贴图与柔化按原版布局组织。

## 已实现

|部分|当前实现|
|---|---|
|界面|原版浅银／石墨配色、随附字体、左侧工具栏、中央预览、右侧属性面板、底部独立轨道；明暗切换|
|录制浮条|显示器、窗口、指定显示器上的区域框选；30／60／90 FPS 自选并记住设置，默认 60 FPS；3 秒倒计时；选择 DirectShow 麦克风；暂停／继续、暂停时直接停止保存；保存后进入编辑器|
|录制性能|显示器／区域优先桌面复制（静止补帧）；窗口持续捕获；NVIDIA／AMD／Intel 硬件编码探测；独立高精度光标采样、后台任务停止、编码并行队列及兼容回退，状态显示实际编码方式|
|备忘录|原版银白悬浮面板、编辑／阅读、字号 16–40、背景不透明度 55%–100%、自动保存、拖动与调整大小；录制排除与区域选择时收起|
|预览|播放／暂停、拖动定位、逐帧前后；暂停读取素材原始像素，播放按显示区域与缩放倍率解码，合成画布适配屏幕实际像素（含 DPI）；画面与导出共用合成逻辑|
|时间线|真实缩略图、分割、两端裁剪、删除、左右重排、0.5／1／1.5／2 倍速；撤销／重做|
|运镜|自动缩放轨道、鼠标跟随、手动缩放片段、范围／倍率／焦点／过渡时长编辑|
|屏幕 3D|初始状态和独立动画轨道；位置、大小、X／Y 倾斜、Z 旋转、透视、进入／返回过渡与曲线；移动、两端调整、分割、删除、撤销／重做；屏幕、外框、光标、柔化统一投影，背景与贴图保持平面；预览和导出共用逻辑|
|独立光标|新录制单独保存鼠标轨迹；自动形态、箭头／手形／文本／十字／圆点等样式、隐藏、大小、移动平滑、静止隐藏、时间校准、摆动；涟漪／光晕／双环／微闪点击反馈|
|贴图|PNG 透明图片与 JPG；预览中拖动／缩放，位置、旋转、透明度、圆角、描边、阴影、层级；独立时间线；进入／退出动画、曲线和时长；背景虚化／隐藏录屏；图片嵌入项目|
|柔化|局部模糊和突出区域，绑定素材坐标并跟随运镜；位置、尺寸、强度／暗度、圆角、时间范围和进出过渡；独立时间线|
|画面|留白、位置、大小、圆角、描边、阴影、点阵／纯色／渐变／自定义图片背景，浅色／深色窗口外框|
|画布|适应素材、16:9、4:3、1:1、9:16，竖屏按短边分辨率导出|
|开场|淡入与轻微放大|
|音频|已有音轨跟随裁剪、重排和变速；音量设置；麦克风采集入口|
|导出|原版风格文件名、保存位置、预览与分辨率面板；MP4，720p／1080p／1440p／4K，30／60／90 FPS，默认选择与素材帧率接近的档位；进度与取消|
|项目|保存／重开 Windows `.dogscwin`，兼容上一版原型项目；项目引用原素材，不复制大视频|

快捷键：空格播放／暂停，方向键逐帧，Ctrl+B 分割，Delete 删除选中片段，Ctrl+Z 撤销，Ctrl+Y 重做，Ctrl+O 打开，Ctrl+S 保存。拖入视频或 Windows 项目也可打开。

安装版的新录制素材存放在“文档/DogSC/recordings/日期时间/”；ZIP 便携版存放在程序目录的 `Windows/recordings/日期时间/`。旧版文件不会自动迁移。项目引用原始视频和自定义背景路径，移动或删除素材会影响重开。导出使用新文件名，不覆盖已有视频。

左侧「光标」调整新录制的独立光标，编辑不会改写原始视频。旧录制和导入视频中的光标已成为画面像素，不能无损替换或隐藏，需重新录制。鼠标位置与点击按裁剪、重排和变速映射到编辑时间；光标时间偏差可用「光标延后 / 毫秒」校准。

左侧「贴图」→「导入贴图」添加图片；左侧「柔化」→「添加柔化区域」，可切换「柔化／突出」。拖动预览选框移动，右下角调整尺寸；时间线拖动整段或两端控制出现时间。多张贴图使用分层轨道，可上下滚动查看；「置底／下移／上移／置顶」改变叠放顺序。贴图原始图片直接嵌入 `.dogscwin`，删除外部图片后仍可重开，但录屏素材仍需保留。预览和导出共用光标、贴图与柔化合成代码。

录制浮条下方的「帧率」可选择 30、60、90 FPS；倒计时和录制期间锁定设置。最后的选择保存到 `%LOCALAPPDATA%/DogSC.Windows/recording-fps.txt`。鼠标采样由独立线程按 30／60／90 次／秒运行，独立于界面与视频编码；浮条状态每秒最多更新 4 次，避免高帧率文字刷新触发布局与阴影重绘。项目保留素材帧率，播放预览最高跟随到 90 FPS，导出也可选 90 FPS。该设置是目标帧率；实际独立画面的数量与屏幕刷新率、捕获速度、编码和渲染负载有关，高帧率文件可能包含重复画面，不能保证所有设备满帧。

显示器／区域优先使用带静止补帧的桌面复制；窗口使用 GDI 持续捕获。启动前通过合成画面检测 NVIDIA NVENC、AMD AMF、Intel QSV；同显卡可尝试直接传递 GPU 帧，否则使用兼容传输。硬件编码不可用时回退至最多 4 个线程、且不超过逻辑处理器四分之一的软件编码。硬件进程采用正常调度优先级，CPU 回退采用较低优先级；兼容捕获保持 4 帧有界队列。硬件支持取决于实际显卡和驱动，Intel 路径尚未在对应机器上实测。

录制状态显示「显卡编码」或「CPU 编码」，悬停可查看完整后端。每次录制目录里有 `capture-backend.txt` 和 `capture-performance.txt`，记录实际后端、目标帧率、重复／丢弃帧数与录制进程 CPU 用时。重复帧也可能只是屏幕内容未更新，不能单凭该数字认定卡顿。若后端启动失败，`capture-attempts.txt` 保留失败原因。

原始视频采用分段 MP4，每 0.5 秒提交一段；异常结束时，完整提交的片段通常仍可读取，未提交的尾段可能丢失。停止录制的并发请求共用一次保存任务，文件校验通过后才进入编辑器。编码器停止超时会终止进程并校验已提交的素材；失败时保留素材和诊断，不把失败当作成功。`capture-stop.txt` 记录停止过程，`capture-save-error.txt` 记录保存错误。已实测 30／60／90 FPS 录制、保存、重新打开和导出，以及强制中断编码后的素材解码；长时间与高负载稳定性仍需后续验证。

备忘录从录制浮条右侧便笺按钮，或编辑器的项目菜单 →「备忘录」打开。显示时不抢输入焦点；点击正文后可输入、粘贴和撤销，阅读模式仍能选中复制。拖动标题移动，拖动右下角改变大小；关闭按钮或 Esc 仅收起窗口。文稿、字号、背景不透明度和位置自动保存到 `%LOCALAPPDATA%/DogSC.Windows/memo.json`，独立于视频项目；输入停止 300 ms 后保存，收起、失去焦点和退出时立即保存。保存时保留上一份 `.bak`。

Windows 10 2004 及以上使用系统窗口捕获排除；本机已用实际 GDI 捕获验证：备忘录在本机可见，但不进入视频。系统不支持或排除设置失败时，开始录制自动收起，停止后恢复；框选区域时也暂时收起。不同系统／显示驱动、混合 DPI 尚未逐一验证。此机制与原版按录制应用过滤窗口的实现不同，Windows 的捕获排除也可能影响其他录屏工具。

## 与原版的差异

这是适配开发版，尚未完整移植所有功能：

- 摄像头、系统声、独立输入同步、相机美颜和本地听写尚待实机验证。原生 iPhone／iPad 直连、语音跟读提词和自动翻译尚未实现。
- 新录制的原始视频不含光标，独立光标由编辑器合成。Windows 光标使用矢量形状绘制，自动检测箭头、文本、指示手、十字与禁止形态；部分手形与 macOS 原版素材有外观差异。移动平滑与摆动是 Windows 实现，并非原版完整光标运动引擎的逐行移植。
- 贴图与柔化参照原版默认参数、坐标体系、层级、动画曲线和合成顺序。尚未移植相邻贴图的复杂衔接过渡和摄像头联动；模糊使用 CPU 三次盒式近似高斯，阴影与光晕使用 Windows 绘制，细节可能与 Core Image 不同。复杂模糊和多层大图会增加预览／导出的计算量。
- 自动缩放使用原版默认分组参数与 `springProgress` 弹簧公式；跟随和部分分组行为仍是 Windows 实现，并非整个 RecorderCore 的逐行等价移植。
- 不兼容 macOS `.dogscproject`；Windows 项目格式独立。
- 手动缩放按编辑时间保存。修改录屏片段范围或顺序时，自动轨道重新生成；手动轨道保留时间位置并裁到总时长以内。
- 录制使用桌面复制／GDI 与 FFmpeg，目标帧率可选 30／60／90 FPS。高清预览比旧版固定 800／960 像素的预览消耗更多 CPU；低配置、高分辨率或复杂项目下可能掉帧。暂停后恢复原始素材细节，最大化／调整窗口后重新生成清晰预览。鼠标采样扣除首段编码进度估算的启动延迟，仍未实现原版完整硬件时间戳同步。
- 麦克风枚举与采集已接入，但未在用户的实际麦克风上采集声音测试。预览音频通过 Windows MediaPlayer 播放，高负载下可能与 CPU 视频预览有偏差；导出使用独立音视频时间线。
- 尚未验证长时间录制、HDR、受保护窗口、混合 DPI、休眠恢复与高负载 4K 稳定性。安装程序暂未签名。

## 暂停与继续

录制开始后浮条出现「暂停」。暂停期间画面、麦克风和鼠标轨迹不采集，计时停止；点击「继续」可重复恢复，也可在暂停状态直接停止。设置在整次录制期间锁定。停止后将分段拼接成一个 `source.mp4`，保存包含独立鼠标轨迹的项目；鼠标平滑不会跨越暂停接缝。

`segments/` 内的分段作为恢复素材保留，最终视频不重新编码。按视频轨道时长拼接，处理 AAC 编码延迟与接缝时间戳。显示器／区域使用 DXGI 按 HMONITOR 定位正确输出和静止补帧，窗口使用持续 GDI 捕获；支持 NVIDIA 编码与跨显卡回退。继续失败时保留已录分段，仍可停止保存。

以上功能包含在 Windows Beta 2；旧 Release 的功能以其发布说明为准。

## 原版参考

- `docs/images/editor.png`、`recorder.png`、`export.png`、`motion.png`
- `Sources/DogSCApp/EditorDesignTokens.swift`：配色、字体层级和圆角
- `Sources/DogSCApp/EditorWorkspaceLayout.swift`、`EditorWorkspaceSurface.swift`：布局
- `Sources/DogSCApp/RecorderSurfaceStyle.swift`：录制浮条
- `Sources/DogSCApp/RecorderMemo.swift`：备忘录布局、交互、字号／不透明度和持久化行为
- `Sources/RecorderCore/AutoZoomPlanner.swift`：点击分组、提前量和保持段
- `Sources/RecorderCore/ZoomAnimation.swift`：弹簧公式
- `Sources/RecorderCore/ProjectModel.swift`：默认参数
- `Sources/RecorderCore/OverlayTimeline.swift`、`ElementMotion.swift`：贴图／柔化模型、默认值与动画曲线
- `Sources/RecorderCore/CursorRenderGeometry.swift`、`Sources/DogSCApp/SharedFrameOverlayRenderer.swift`：点击反馈几何与叠加合成
- `Sources/DogSCApp/EditorOverlayInspector.swift`：效果属性与层级操作

Windows 主要代码：`Editor.xaml`（界面）、`EditorApp.cs`（交互）、`EditorCore.cs`（模型／运镜／共享合成和导出）、`EditorWindows.cs`（录制、导出、测试入口）、`RecorderMemo.cs`（备忘录与专用验证）、`CaptureEngine.cs`（硬件捕获／编码、回退和性能验证）、`EditorEffects.cs`（独立光标／贴图／柔化模型与渲染）、`EditorEffectsUI.cs`（效果属性、分层轨道与画布交互）。`DogSC.Windows.cs` 保留前版 FFmpeg／区域选择等基础实现，旧表单不再是入口。

## 构建与验证

```powershell
# tools 已存在时不必重复下载
powershell -NoProfile -ExecutionPolicy Bypass -File .\Windows\setup-tools.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\Windows\build.ps1

# 剪辑、重排、变速、运镜、音轨、取消、竖屏、1080p60
Start-Process .\Windows\bin\DogSC.Windows.exe -ArgumentList '--editor-test' -WindowStyle Hidden -Wait
Get-Content .\Windows\bin\editor-test\results.txt

# 2560px 细线素材缩放清晰度、实际 UI 命令、播放与独立测试窗口录制
Start-Process .\Windows\bin\DogSC.Windows.exe -ArgumentList '--ui-test' -WindowStyle Hidden -Wait
Get-Content .\Windows\bin\editor-test\interface-results.txt
Get-Content .\Windows\bin\editor-test\preview-quality-results.txt

# 备忘录保存／恢复／阅读／字号／透明度／区域收起／实际捕获排除
Start-Process .\Windows\bin\DogSC.Windows.exe -ArgumentList '--memo-test' -WindowStyle Hidden -Wait
Get-Content .\Windows\bin\memo-results.txt

# 三个档位的实际窗口录制、项目帧率保存和 720p 成片导出
Start-Process .\Windows\bin\DogSC.Windows.exe -ArgumentList '--fps-test' -WindowStyle Hidden -Wait
Get-Content .\Windows\bin\fps-results.txt

# 独立光标、剪辑／变速后的轨迹、透明贴图、层级、柔化、项目嵌入图片、实际成片及 UI
Start-Process .\Windows\bin\DogSC.Windows.exe -ArgumentList '--effects-test' -WindowStyle Hidden -Wait
Get-Content .\Windows\bin\effects-results.txt

# 大尺寸合成窗口：旧／新录制进程 CPU 用时、分辨率与屏幕区域坐标
Start-Process .\Windows\bin\DogSC.Windows.exe -ArgumentList '--capture-perf-test' -WindowStyle Hidden -Wait
Get-Content .\Windows\bin\capture-performance-results.txt
```

测试视频由仓库自带 `Resources/Onboarding/SoftLight.png` 生成。录制验证只捕获独立文字测试窗口，不录制桌面或麦克风。界面图为 `Windows/bin/editor-preview.png`、`recorder-preview.png`、`export-preview-v2.png`。

备忘录测试使用 `Windows/bin/memo-test/随机目录/` 中的独立文稿，不改动真实文稿。捕获测试仅框住自建不透明测试窗口，先确认未排除的备忘录能被录到，再验证排除后的像素与背景一致。预览图为 `Windows/bin/memo-preview.png`；捕获结果位于测试目录的 `capture-results.txt`。

代码沿用原项目 MIT License，保留神烦老狗的版权声明。字体遵循 `Resources/Fonts/LICENSE.txt`；FFmpeg 及其包含组件遵循自身许可，见 `Windows/tools/FFmpeg-LICENSE.txt` 与保留的构建压缩包。这不是原作者官方 Windows 发行版。

安装与更新（Windows Beta 3）：`Windows/build-installer.ps1` 使用 Inno Setup 6 生成当前版本安装程序，安装到当前用户目录。安装版在启动时检查更新，也可从项目菜单手动检查；选择下载后校验 GitHub 发布的文件大小和 SHA-256，确认保存项目后关闭应用并启动安装。旧 ZIP 版录屏和项目不会自动迁移或删除，安装版的新录屏存放于“文档/DogSC/recordings”，备忘录和帧率偏好继续使用当前用户的本地设置目录。下载和校验失败会保留现有版本。更新文件目前无独立代码签名，SHA-256 用于校验下载内容与 GitHub 发布信息一致，不能替代发布者签名；GitHub 不可访问时无法检查或下载更新。完整的跨版本在线升级还需在下一版发布后实测。

预览与文字调整：播放按真实时间推进，渲染跟不上时跳过过期预览帧，保留片段手动变速；录制浮条的阴影独立于内容，弹窗、菜单和浮条使用适合各自背景的文字绘制与像素对齐。`--playback-rate-test` 使用合成视频、静音音频和 70 毫秒模拟逐帧延迟验证默认速度及手动 0.5 倍速。

导出会根据内容使用直接转码、静态画框复用或分段解码合成。重排与变速按片段读取，不再先转码整条临时时间线。`--export-performance-test` 测量合成视频导出耗时；`--export-correctness-test` 检查裁剪后的音画对齐、重排与变速、取消清理。复杂屏幕 3D、柔化以及高分辨率仍可能耗时较长，速度取决于机器与项目。

鼠标跟随优化：自动放大的焦点使用按时间连续的平滑处理，减轻采样间隔变化和细小鼠标抖动；剪辑与暂停分段分别处理，隐藏鼠标时保持焦点。点击效果按时间查找，减少长录屏播放或导出时的轨迹扫描；播放时复用固定背景与静止阴影。`--motion-stability-test` 检查不同采样率、静止与移动、分段、长轨迹及真实导出画面的鼠标跟随。受机器性能影响，高负载时预览仍可能跳帧。

Windows Beta 2 视觉收尾：位置与倾斜控制板参照原版重新排布，布局等普通参数使用上下式滑杆，运镜保留单行布局；修复屏幕 3D 页签残留禁用状态。默认窗口与 980 × 680 最小窗口已检查明暗外观，角度输入、撤销、暂停保存及光标／贴图／柔化交互已验证。

右侧设置面板进一步还原：固定画面页签、顶部编辑范围标签、紧凑布局位置板、分页面滚动恢复、颜色胶囊输入与高级参数折叠。布局参数／颜色修改和撤销、非法输入恢复、折叠状态及实时摘要已通过实际界面验证。

弹窗与交互统一：重命名、保存确认、录制和导出提示参照原版圆角卡片，支持回车 / Esc、默认焦点及空名称检查；菜单继承明暗外观、显示快捷键 / 当前选项。自定义调色面板支持饱和度 / 亮度、色相、HEX、即时预览与整次撤销，关闭保留当前颜色。导出关闭时取消任务，取消后可重试，完成后的打开文件夹按钮不再关闭窗口。系统文件选择器保留 Windows 原生窗口。

交互回归：运行 `Windows/bin/DogSC.Windows.exe --dialog-test`，结果在 `Windows/bin/dialog-results.txt`。测试只使用仓库图片生成的视频与独立项目，检查重命名、保存 / 丢弃 / 取消、颜色撤销、菜单主题及导出取消 / 重试 / 关闭。

录制流畅性优化：录制前停止编辑器播放、高清预览、缩略图和波形任务，录制期间收起编辑器，完成后恢复；鼠标轨迹移到独立高精度线程，保持 30 / 60 / 90 FPS 采样，压缩静止数据并保留点击和分段。NVIDIA 编码使用有界并行队列，不再强制逐帧等待输出；探测 NVIDIA / AMD / Intel 可用编码器并保留兼容和 CPU 回退，限制软件编码线程、减少连续诊断输出和无效的跨显卡尝试。保持原始尺寸、所选帧率、独立光标和暂停保存。新录制的项目和鼠标轨迹先在后台保存，再询问是否切换项目；取消切换不会丢失新录制。

录制回归：`--recording-work-test` 验证后台任务停止、界面阻塞时的独立采样及编辑器恢复；`--smoothness-test` 对比同分辨率 60 / 90 FPS 的短时录制进程 CPU 占用、测试窗口刷新间隔及实际解码重复帧；结果分别在 `Windows/bin/recording-work-results.txt`、`smoothness-results.txt`。测试仅录制自建不透明窗口覆盖的区域，不采集桌面其他内容。短时本机结果不能代表所有显卡、长录制或高负载 4K；Intel 硬件路径仍需在对应机器上实测。
