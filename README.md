# 交稿倒计时

一个用 AwAUI 写的桌面任务计划工具。设定截止时间并填入任务工时，应用会从当前时刻按顺序排入待办，显示预计完成时间和余量。越过截止线的工时会标红。

![Windows 上的交稿倒计时。时间轴显示四项待办，最后一项有一段超出截止线。](docs/screenshot.jpg)

## 运行

需要 .NET 10 SDK。在仓库根目录执行下面的命令。

```sh
dotnet run --project src/Deadline/Deadline.csproj
```

## 试一下

1. 点击「使用示例」，右侧会显示哪段工时超出截止时间。
2. 用行内箭头调整顺序，或点省略号修改任务和工时。
3. 勾选一项已完成的任务，预计完成时间和进度会随之更新。
4. 点「修改截止时间」可输入本地日期和时刻，格式为 `yyyy-MM-dd HH:mm`。

计划自动保存在本机的 `AwauiDeadline/plan.json`（Windows 为 `%LOCALAPPDATA%` 下）。

## 实现

- C#、`.awaui` 单文件组件和 CSS。时间轴由 AwAUI 元素直接绘制。
- 第三方依赖为 AwAUI 0.3.8 的桌面宿主、Markup、Shadcn、Tailwind 和 Lucide 图标，Debug 构建包含 DevTools。数据读写使用 .NET 自带的 `System.Text.Json`。
- AI 工具使用 OpenAI Codex，辅助编写、调试及验证。
