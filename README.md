# LibVLCSharpIOT · 料场视频联动与球机中控平台

面向钢铁料场 365 天连续运行的 Windows 桌面程序：把多路 RTSP 监控视频按宫格铺满显示，并提供大华 / 海康威视球机的云台操控。

## 它做什么

- **多路视频联动**：默认 13 宫格，可选传统 4 / 6 / 8 / 9 / 12 / 16 / 25 宫格或自定义宫格；按 Tab 切换不同大机画面。
- **逐条配置**：在「设置」中为每个 Tab 逐条填写设备名称与 RTSP 地址，一一对应并持久化；支持分段动态流（如 500 米按每 100 米分段，每段 2 条动态地址），按大机走行米数自动切换。
- **名称与页面自定义**：主界面项目名称（默认「涟钢料场视频监控」）、各 Tab 显示名称（默认「2#~5#堆取料机」）均可在「设置」中修改并长期沿用；Tab 页面数量可动态增减（1~32 个，如 4、6、8），确认后按新数量生成页面并沿用已有配置。
- **登录保护**：进入「设置」需输入登录密码，默认 `Stock@2026`，配置在 `App.config` 的 `VideoSettingsPassword` 项，修改该项后登录密码实时同步变更。
- **画面铺满**：每一路视频按所在小格子的实际宽高比铺满单元宫，仅保留 1~2px 边框，不出现拉伸黑边。
- **断网隔离与长稳**：单路断网只隔离该路并自动重连，不影响同 Tab 其他画面；播放并发闸门、代次保护、线程安全健康状态、Redis 连接池与告警节流、日志轮转、全局异常兜底与心跳防重复启动。
- **中控平台**：摄像头清单全部来自「设置」中当前大机的流媒体设备（程序无硬编码摄像头）；可多选球机并逐台指定大华或海康，确认后未选设备下次不再显示，支持「撤回重选」；授权登录 IP / 端口 / 账号 / 密码首次确认后锁定，支持「撤回授权」重填；两类球机无缝切换，统一控制上下左右、斜向、变倍、焦距、光圈。
- **操作说明**：「设置」与「中控平台」窗口右上角各有 `?`，提供面向现场操作人员的白话使用步骤。
- **本地测试流**：无需现场 RTSP 即可一键填充本地测试视频（AVI）并播放验证。

## 技术与运行条件

- .NET Framework 4.6.2、x64、WPF（WinForms 中控平台窗体）
- LibVLCSharp 3.9.3 + VideoLAN.LibVLC.Windows 3.0.21
- 大华 NetSDKCS（`packages/NetSDKCS/native/*.dll` 会自动复制到输出目录）
- 海康威视云台需现场提供 `HCNetSDK.dll` 及配套依赖；缺失时仅提示明确错误，不影响大华与主程序

## 构建与运行

用 Visual Studio 2022 打开 `LibVLCSharpIOT.sln`，或在项目根目录执行：

```bat
MSBuild StockYard\LibVLCSharpLg.csproj /p:Configuration=Debug /p:Platform=AnyCPU
StockYard\bin\Debug\LibVLCSharpIOT.exe
```

无界面完整自测（29 项，含播放、故障隔离、配置持久化、动态名称与 Tab 数量、密码验证、中控平台与长稳检查）：

```bat
StockYard\bin\Debug\LibVLCSharpIOT.exe --selftest
```

`.vscode/launch.json` 已提供「运行」「等待 VS 附加断点」「完整自测」三项配置。

## 配置持久化与换项目

配置同时保存到 `%LOCALAPPDATA%\LibVLCSharpIOT\` 与程序目录，取较新者；换项目时，可在程序目录放置 `VideoSettings.default.xml` 作为新项目的默认 RTSP 模板，或在「设置」中修改后保存，下次启动自动带出新项目地址。

## 目录结构

```text
StockYard/
├─ MainWindow.xaml(.cs)          WPF 主窗口、宫格播放、动态流与健康监控
├─ SettingsWindow.xaml(.cs)      设置窗口（逐条地址、宫格、分段动态流、测试流）
├─ RealPlayAndPTZD.Designer.cs   中控平台 WinForms 布局
├─ RealPlayAndPTZD.cs            球机选择、授权、预览与云台操作
├─ HelpWindow / OperationHelp    操作说明弹窗与文案
└─ common/                       视频设置、布局引擎、中控持久化、大华/海康控制器、Redis、自测
```
