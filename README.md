> **这是根据 [laogou717/dogsc（作者：神烦老狗）](https://github.com/laogou717/dogsc) 二次创作的非官方 Windows 版本。当前还不完善，尚未完整复刻 macOS 原版，欢迎体验与反馈。**
>
> 原作和本项目源码均采用 MIT，保留原作者版权声明。本项目不代表原作者的官方 Windows 发行版。

# DogSC · Windows Beta 4

录制屏幕和讲解，剪掉停顿，再加上画中画、鼠标跟随和字幕。你可以导出完整的 MP4 教程，也可以单独导出 M4A 音频。

**[下载安装版 EXE](https://github.com/adrian147258/dogsc/releases/download/v0.1.0-windows-beta.4/dogsc-v0.1.0-windows-beta.4-setup-x64.exe)** · [下载便携版 ZIP](https://github.com/adrian147258/dogsc/releases/download/v0.1.0-windows-beta.4/dogsc-v0.1.0-windows-beta.4-win-x64.zip) · [发布说明与校验值](https://github.com/adrian147258/dogsc/releases/tag/v0.1.0-windows-beta.4) · [反馈问题](https://github.com/adrian147258/dogsc/issues)

## Beta 4 有哪些变化

| 操作 | Beta 3 | Beta 4 |
| --- | --- | --- |
| 录制讲解 | 屏幕、窗口或区域录制，支持麦克风 | 增加系统声音、相机同录或单录、快捷标记和滚动提词 |
| 剪辑素材 | 在一个视频内分割、重排和变速 | 多选追加、在播放头插入视频、定格帧、画中画和独立音视频轨 |
| 调整声音 | 主要调节总音量 | 分开调整麦克风和系统声，支持分离音轨、淡入淡出、人声压低背景和响度处理 |
| 处理画面 | 自动缩放、鼠标跟随、屏幕 3D、贴图和局部柔化 | 增加四边裁切、聚焦、缓推、流光背景、相机蒙版、磨皮与提亮，可跨片段复制效果 |
| 添加字幕和文字 | 可以用图片贴图添加说明 | 本机听写、双语 SRT 对齐、字幕烧录和可编辑的文字动效 |
| 预览和导出 | 按实际时间播放，导出 MP4 | 三档预览质量、短多轨连续解码、HEVC、硬件编码探测和 M4A 导出 |
| 管理项目 | 项目引用原始素材 | 跨项目收藏、收集项目与素材，便于迁移到另一台电脑 |

## 安装与升级

**Windows 10/11 64 位，.NET Framework 4.8。** 两种下载包均包含 FFmpeg、ffprobe 和字体。安装程序尚未签名，Windows 可能提示未知发布者。

- **首次安装**　运行上方安装包，从开始菜单打开 dogsc。GitHub 附带的 Source code 供自行构建使用。
- **从 Beta 3 升级**　安装版启动后会自动检查更新，也可以在左上角项目菜单选择「检查更新」。先停止录制并保存工作，再选「下载更新」。程序校验大小和 SHA-256 后启动安装。更早的 Beta 1、2 用户请手动下载安装包。
- **便携版**　完整解压到新的可写目录，运行 `Start-DogSC.cmd` 或 `Windows/bin/DogSC.Windows.exe`。旧录屏不会自动迁移，请保留旧目录及原始素材。

> **打开旧工程后建议先另存副本。** Beta 4 可读取旧版 Windows 工程。使用扩展功能后，项目可能保存为 v3，Beta 3 无法打开该格式。

## Beta 4 使用指南

### 1. 录制屏幕、相机和声音

点击「新建录制」，选择显示器、窗口或区域，设置 30、60 或 90 FPS。倒计时结束后开始录制。可以暂停、继续，也可以在暂停时直接停止保存。

- 麦克风、摄像头和系统声音默认关闭。选择「设备」可单录 DirectShow 视频源。录屏时同时打开摄像头会单独保存 `camera.mp4`。
- 同时录入麦克风和系统声时，主素材保留混音和两条独立声音。系统声可能包含通知，录制前请检查播放设备。
- 按 `Ctrl+Alt+M` 或点击「◆ 标记」记下重点。停止后点击时间线上的菱形即可跳转。
- 打开备忘录，输入讲稿后切到「阅读」，可调速滚动、逐行移动或镜像。系统无法排除辅助窗时，录制期间会自动收起。

### 2. 拼接素材与混音

在「素材」中多选视频，追加到主轨或在播放头插入。按 `Ctrl+B` 分割，拖动调整顺序，也可裁短、变速或插入定格帧。添加叠加视频后可调整画中画位置、取景与圆形或方形蒙版。

主轨决定成片长度。定格期间主画面保持、主轨静音，独立声音继续播放。选择「分离为独立音轨」可以单独移动和调整声音。把旁白轨设为人声后，可开启背景压低。重排主轨后请复核独立轨和字幕的位置。

### 3. 调整画面、运镜与字幕

- 在画面布局中调整裁切、比例、边距、外框、阴影和背景。在「运镜」中设置自动跟随、手动缩放、缓推或屏幕 3D。摄像头另有镜像、延迟、磨皮与提亮。
- 新录制的光标可独立调整形态、大小、平滑、点击反馈和静止隐藏。已经录入视频像素的旧光标无法无损替换。
- 选中缩放、屏幕 3D、相机运动、贴图或柔化效果，按 `Ctrl+C` 复制、`Ctrl+V` 粘贴。`Ctrl+Shift+V` 只粘贴同类属性，保留目标时间范围。`Ctrl+/` 打开快捷键速查。
- 在「字幕」中导入 SRT，或用已安装的 Windows 桌面识别器转写编辑后的混音。双语字幕需要第二份 SRT。可调整时间、导出 SRT 或将字幕烧录到成片。
- 在「动效」中导入[文字动效示例](Windows/examples/title.dmhtml)，双击预览文字即可编辑。支持自包含文字、参数和部分 CSS 关键帧，拒绝外链与可执行脚本。

### 4. 预览和导出

播放时可选 100%、75% 或 50% 预览质量。多轨首次播放或修改声音后需要准备混音。降低预览质量不会改变导出分辨率。

点击「导出」生成带画面效果和字幕的成片。MP4 可选 H.264 或 HEVC、三档画质、原始尺寸或 720p 到 4K，以及 30、60 或 90 FPS。硬件编码探测失败时可回退 CPU。有声音的工程还可单独导出 M4A。导出窗口显示进度和预计剩余时间，支持取消与重试。

<details>
<summary>查看沿用功能的界面截图（拍摄于 Beta 3，未展示新版控件）</summary>

![Windows 编辑器：中央预览、右侧布局设置和时间线](docs/windows/editor.png)

![屏幕 3D：倾斜预览与独立时间线](docs/windows/screen3d.png)

![原版风格的倾斜控制板与角度读数](docs/windows/screen3d-controls.png)

![深色编辑器外观](docs/windows/editor-dark.png)

![暂停录制：继续或停止保存](docs/windows/recorder-paused.png)

![布局页：固定页签、紧凑位置板与普通参数行](docs/windows/inspector-layout.png)

![运镜页：范围标签、倾斜板与高级参数折叠](docs/windows/inspector-motion.png)

![原版风格的项目保存确认卡片](docs/windows/save-changes.png)

![饱和度、亮度、色相与 HEX 实时调色面板](docs/windows/color-palette.png)

![Windows 录制浮条：录制模式、麦克风、帧率与备忘录入口](docs/windows/recorder.png)

![背景分类、渐变缩略图及选中标记](docs/windows/background.png)

![独立光标形态与点击反馈预览](docs/windows/cursor.png)

![贴图素材预览与布局设置](docs/windows/sticker.png)

![局部柔化与突出设置](docs/windows/softening.png)

![Windows 导出窗口：文件名、分辨率、帧率及预览](docs/windows/export.png)

</details>

## 素材与项目保存在哪里

- **录制素材与初始项目**：安装版位于“文档/DogSC/recordings/日期时间-随机编号/”；ZIP 版位于程序所在目录的 `Windows/recordings/日期时间-随机编号/`。`source.mp4` 是原始视频，`project.dogscwin` 是编辑项目。
- **编辑改动**：使用 `Ctrl+S` 保存。停止录制已保存原素材，不需要额外点保存才能保留它。
- **导出视频**：以导出窗口显示的目标文件夹为准。
- **备忘录与帧率偏好**：当前用户的 `%LOCALAPPDATA%/DogSC.Windows/`。
- **跨项目收藏**　在片段或独立轨中选择「收藏原素材到本机」，在其他项目的「素材 → 跨项目收藏库」复用。收藏会将整份原文件复制到 `%LOCALAPPDATA%/DogSC.Windows/Library`。取消收藏仍保留已被工程引用的副本。

普通保存会引用原始视频、声音和自定义背景。换电脑前请选择项目菜单中的「收集项目与素材…」，再移动整个文件夹。Windows `.dogscwin` 和 macOS `.dogscproject` 目前不互通。

录制使用分段 MP4，异常中断后通常仍可读取已经完整提交的片段，尚未提交的尾段可能丢失。保存失败时保留素材与诊断文件，不把未完成文件当作成功保存。

## 验证情况与已知限制

[Beta 4 的 Windows 构建](https://github.com/adrian147258/dogsc/actions/runs/49722308517)已通过启动截图、更新检查和打包校验。多素材、音轨、字幕与导出等核心测试使用合成素材。详见[测试记录与复测方法](docs/windows/parity.md)。

在 Linux 云端使用同一 CPU 导出 3 秒 720p30 合成视频，H.264 libx264 veryfast、CRF 18，预热后各测四次。相比 Beta 3，无效果导出中位耗时从 1.292 秒降至 0.696 秒，默认画框从 1.315 秒降至 1.172 秒，文件分别增大约 4.6% 和 3.9%。Windows 实际速度还取决于硬件、分辨率和所用效果。

- 摄像头和系统声同步、长时间录制、混合 DPI、4K 硬件编码与预览流畅度仍需更多 Windows 设备验证。
- 暂不支持原生 iPhone／iPad 直连、语音跟读提词、自动翻译或完整网页动效。相邻贴图复杂过渡与相机联动仍有差距。

## 从源码构建

需要 Windows x64 与 .NET Framework 4.8。WPF 和 C# 编译器使用系统 .NET Framework；无需安装 Node.js 或 Xcode。

```powershell
git clone https://github.com/adrian147258/dogsc.git
cd dogsc

# 下载并校验第三方录屏组件
powershell -NoProfile -ExecutionPolicy Bypass -File .\Windows\setup-tools.ps1

# 编译 Windows 程序
powershell -NoProfile -ExecutionPolicy Bypass -File .\Windows\build.ps1

# 运行
.\Windows\bin\DogSC.Windows.exe

# 生成可分享 ZIP，仅复制运行依赖，不复制录屏与个人设置
powershell -NoProfile -ExecutionPolicy Bypass -File .\Windows\package.ps1
```

FFmpeg 二进制、生成的 EXE、录屏、测试输出与发行 ZIP 不提交进源码仓库。完整程序从 Release 下载；Windows 实现及构建脚本全部开源。

| 路径 | 内容 |
| --- | --- |
| `Windows/` | Windows C# / WPF 实现、界面与构建脚本 |
| `Sources/` | 保留的原作 macOS Swift 源码，供实现对照 |
| `Resources/` | 原版字体、图标与必要资源，保留各自来源与许可 |
| `docs/windows/` | 界面截图、对标报告与测试记录 |
| `README.upstream.md` | 保留的原作 README；其 macOS 功能描述不代表 Windows 已实现 |

更详细的实现差异与回归命令见 [Windows 开发说明](Windows/README.md)。

## 反馈与参与

欢迎提交 Issue 或 Pull Request。反馈请注明 Windows 版本、显卡、录制模式、分辨率、帧率与复现步骤。录制目录中的 `capture-backend.txt`、`capture-stop.txt`、`capture-performance.txt`、`capture-save-error.txt` 可辅助定位问题；启动异常见 `Windows/bin/last-error.txt`。提交前去掉个人路径和敏感内容，不必上传完整个人录屏。

## 致谢与许可

感谢 **神烦老狗** 开源 [DogSC](https://github.com/laogou717/dogsc)。Windows 版本参考原作源码、截图、参数与交互进行二次实现；原作版权声明完整保留。

**原作及 Windows 改编源码使用 [MIT License](LICENSE)。** 随附 FFmpeg / ffprobe 为 Gyan 的 GPL v3 构建，字体遵循自身许可，它们不会因本项目使用 MIT 而改变许可。

第三方版权、FFmpeg 构建配置、同版本主项目源码快照与外部库来源见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。Release 下载区同时提供 FFmpeg 主项目源码快照和校验值。
