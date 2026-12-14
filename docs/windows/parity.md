# DogSC 非官方 Windows 移植对标记录

Windows 起点为 [Beta 3](https://github.com/adrian147258/dogsc/tree/22a76d56117b48da4cdc0c98a53705823c1f6d22)。以神烦老狗的 [v0.1.2](https://github.com/laogou717/dogsc/tree/e207d11b111c5e58152238fb64115b2009850547) 为仓库内基准。用 git rev-parse 分别核对两仓库，Sources 树均为 `518f047d4b77d40cfe06f88db2ce584b6ca2e696`，本仓库 README.upstream.md 与上游 README.md 的 blob 均为 `cecb965a83c8b88cdc4537e5b8ca82c691aec01b`。另锁定 [上游 0.3.1 (24)](https://github.com/laogou717/dogsc/tree/532241918aa390b93f94ccc7608ec8f4ce234999) 的 README 和 Sources，新增项计入同一分母。保留 MIT、署名与非官方提示，不改 Swift 或发行流程。

## 验收规则

下列权重和阈值是本分支建议。功能和交互按行内以「、」分开的检查点等分，需两端相同输入、可复现步骤与通过证据才计该点。性能各行需所有指定档通过，速度至少达到可比基准的 90%，掉帧率差不超过 2 个百分点，帧间隔 P95 不超过对照的 1.1 倍。UI 按同逻辑窗口、字体比例和状态截图对比，控件位置和尺寸偏差不超过 5%，无截断且可操作。每项需保存版本、硬件、日志或截图、实测值与日期。待测、缺失、仅静态检查或仅 Linux 核心测试均不计已通过。总分母 100，目标 90。未建立 Mac 和 Windows 配对实测，当前不报告相似度。没有平台豁免。

|编号|权重|参考点和复测内容|起点检查和证据位置|
|---|---:|---|---|
|R1|4|显示器、窗口、区域、倒计时与来源锁定、暂停续录和恢复|CaptureEngine / RecordingPause，实机待测|
|R2|4|麦克风、系统声、双路同步与音量、静音|仅麦克风和总音量，实机待测|
|R3|4|摄像头同录、独立素材、相机布局与运动、单录相机与提词器、手机或平板采集|CameraMotion.swift，缺失|
|R4|3|录制标记快捷键、按源时间保存与跳转、删除与撤销|RecordingMarker.swift，缺失|
|R5|3|备忘录编辑阅读与恢复、排除辅助窗、录制中另开工程、停止后进入编辑|RecorderMemo / EditorWindows，部分，待测|
|E1|5|分割与裁剪、波纹删除与重排、变速与恢复、缩略图和波形、吸附、撤销重做|EditorApp / EditorTimelineAppearance，待测|
|E2|4|开场、自动缩放与跟随、手动焦点预览、3D 透视与虚化、平缓推进|AutoZoomPlanner / ScreenMotion，部分，待测|
|E3|4|光标形态和点击、平滑和静止隐藏、校准、跨切点过渡|EditorEffects / StableFollow，部分，待测|
|E4|4|比例与裁切、位置边距、圆角阴影、壁纸渐变和动态背景、外框和预设|SceneLayout / EditorInspectorAppearance，部分，待测|
|E5|3|贴图层级动画和衔接、柔化与突出、随运镜投影、聚光|EditorEffects，部分，待测|
|E6|4|复制缩放、屏幕 3D、相机运动、贴图、柔化、属性粘贴、指针优先与边缘吸附|EditorEffectTransfer.swift，缺失|
|E7|3|项目保存重开、素材自包含与收藏、旧项目、工程包互通|独立 .dogscwin 格式，部分，待测|
|N1|3|定格帧、多段素材合轨、视频叠加与蒙版、美颜校准、分离与人声压低和响度|上游 0.3.1 功能表，缺失|
|N2|3|本机识别与双语字幕、SRT 导入导出、HTML 动效与文字、CLI 助手与 MCP 和操作撤销|上游 0.3.1 功能表，缺失|
|U1|4|录制条、设备状态和交互、备忘录、权限和失败引导|docs/images/recorder.png，待测|
|U2|5|明暗编辑器、时间线、检查器、画布、键盘拖拽、紧凑窗口与高 DPI|docs/images/editor.png 和 motion.png，待测|
|U3|3|导出面板、格式切换、阶段进度和预计剩余、取消与完成|docs/images/export.png，部分，待测|
|U4|2|设置和关于、更新与源码反馈、作者支持入口、中英文|Updates，部分，待测|
|X1|6|MP4 原始和 1080p/1440p/4K、30/60 FPS、H.264/HEVC 和三档质量、字幕和声音同步、取消重试|StudioRenderer，部分，待测|
|X2|3|M4A 音频、变速与重排、音量、无音轨和取消|AudioOnlyExportPipeline.swift，缺失|
|P1|7|持续采集 1080p30/60 与 4K60，掉帧、重复帧、帧间隔、音画漂移和资源|CaptureSmoothnessTests，待测|
|P2|7|预览 1080p30/60 与 4K60，首帧、跳转、帧间隔、慢帧追赶和同步|PlaybackRateTests，待测|
|P3|8|等质同硬件软件编码耗时与帧率、硬件编码分列|Benchmark，待测|
|P4|4|尺寸帧数时长、同源 SSIM/PSNR、音画误差、细节和色彩|ExportCorrectnessTests，待测|

## 改动前核心测量

Linux Debian 13，AMD EPYC 9V74、cgroup 限额 2 CPU，Mono 6.12.0.199、libgdiplus，FFmpeg 7.1.5，未使用 GPU。Windows/tests/Benchmark.cs 直接调用生产导出器。同一份 testsrc2 + 440 Hz AAC，1280×720、30 fps、3 秒，libx264 veryfast CRF 18、yuv420p，计时含校验工程和文件提交，排除造素材与导出后探测。每场景预热 1 次后轮流跑 3 次，单位秒。

|场景|1|2|3|中位数|
|---|---:|---:|---:|---:|
|clean 无外框、阴影、边距或效果|1.597|1.952|1.537|1.597|
|default 默认窗口与阴影|1.672|1.755|1.431|1.672|
|motion 重排、2× 和 0.5×、手动缩放|2.278|1.927|2.439|2.278|
