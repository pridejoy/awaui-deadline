using AwAUI;
using AwAUI.Desktop;
using AwAUI.Shadcn;

namespace Deadline;

public static class Program
{
    public static int Main(string[] args)
    {
        var demo = System.Array.Exists(args, arg => arg == "--demo");
        return AwAppBuilder.Create()
#if DEBUG
            // DevTools 只进 Debug 构建（见 csproj），Release 与发布输出里没有它：
            // F12 拾取元素，Ctrl+Shift+I / Cmd+Option+I 开关面板，--devtools 启动即打开
            .UseDevToolsPanel()
#endif
            // 注册 shadcn/ui 样式并声明为应用主题，构建器因此不再套用默认的 Fluent
            .UseShadcnTheme()
            .Run(args, _ => new MainPage { Demo = demo }, window =>
            {
                window.Title = demo ? "交稿倒计时 · 演示模式（临时计划）" : "交稿倒计时";
                window.Size = new Size(1180, 756);
                window.MinWidth = 540;
                window.MinHeight = 520;
            });
    }
}
