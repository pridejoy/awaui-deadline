# 交稿倒计时

距离交稿还有 3 小时，手里的任务加起来却要 3 小时 15 分钟。先从哪项工作里省时间？

用 AwAUI 和 C# 写的交稿计划工具。填入截止时间和任务工时，时间轴就会标出超时的部分。你可以拖动任务调整先后顺序，或预留一段交稿时间，逐项查看建议工时，再决定是否采用。

## 下载

不用装 .NET SDK，直接到 [Releases](https://github.com/pridejoy/awaui-deadline/releases) 下载 Windows x64 NativeAOT 单文件便携版 `Deadline.exe`（免安装、无需 .NET 运行时），双击即可运行。每个版本由 GitHub Actions 在推送 `v*` 标签时自动构建发布。

## Windows 桌面版

![Windows 桌面版显示四项待办、任务进度表盘和越过截止线的最后一项任务](docs/screenshot.jpg)

安装 .NET 10 SDK 后，在仓库根目录运行桌面版。

```sh
dotnet run --project src/Deadline
```

想直接体验上图的超时场景，可以打开独立的临时计划。关闭演示窗口后，原计划仍在。

```sh
dotnet run --project src/Deadline -- --demo
```

## 浏览器版

![浏览器深色模式下，预留五分钟交稿，逐项预览调整前后的工时](docs/browser.png)

在仓库根目录发布 WebAssembly 版本，用任意静态服务器托管输出的 `wwwroot`。下面的示例使用 Python 3。

```sh
dotnet publish src/Deadline.Browser -c Release -o src/Deadline.Browser/bin/site
python -m http.server 8080 --bind 127.0.0.1 --directory src/Deadline.Browser/bin/site/wwwroot
```

在浏览器打开 [交稿倒计时](http://127.0.0.1:8080/)，点击「使用示例」。首次启动需要加载 .NET 运行时和中文字体。

## 试一遍交稿流程

1. 点右上角的截止日期打开月历，输入本地时间，或直接选「明天 10:00」。
2. 添加任务和预计分钟数。拖动行首的六点抓手或使用上下箭头排序，双击名称或点铅笔就能编辑。
3. 时间轴从现在排起。待办按完整预计工时计算，勾选完成后退出排程。橙线代表截止时刻，红色部分代表超时。
4. 超时时点「工时建议」，可预留 0、5、15 或 30 分钟。每项待办至少保留一分钟，剩余时间按可缩减工时的比例分配。确认实际能做到后点「应用建议」，也可以撤销。
5. 右上角可切换深浅主题。计划和主题一同保存在当前设备上。

桌面版数据位于系统本地应用数据目录下的 `AwauiDeadline/plan.json`，Windows 上的路径为 `%LOCALAPPDATA%\AwauiDeadline\plan.json`。浏览器版使用当前站点的本地存储。两端各自保存计划。

## 实现与素材

- [AwAUI 0.3.8](https://github.com/AwAUI/AwAUI) 提供 Desktop、Browser、Markup、Shadcn、Tailwind 和 Lucide 图标。桌面 Debug 构建可用 F12 拾取元素、Ctrl+Shift+I 打开 DevTools。
- 两端共用 [Deadline.UI](src/Deadline.UI) 的 `.awaui` 组件、CSS 和 C# 排程逻辑。进度表盘与时间轴由应用绘制，计划由 `System.Text.Json` 序列化。
- 浏览器端使用 [Noto Sans SC](https://fonts.google.com/noto/specimen/Noto+Sans+SC)（GB2312 常用字子集，约 2.2 MB，覆盖全部界面文案与常用汉字），随附 [SIL Open Font License 1.1](src/Deadline.Browser/wwwroot/fonts/OFL.txt)。
- 使用 OpenAI Codex 辅助开发、调试和验证。

#AwAUI24H
