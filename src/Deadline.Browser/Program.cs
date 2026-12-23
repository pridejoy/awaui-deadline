using System.IO;
using System.Runtime.InteropServices.JavaScript;
using AwAUI.Browser;
using AwAUI.Shadcn;
using AwAUI.UI;
using Deadline;

return await BrowserAppBuilder.Create()
    .UseShadcnTheme()
    .UseFallbackFont("fonts/NotoSansSC-Regular.ttf", preload: true)
    .RunAsync<BrowserApplication>(args);

sealed class BrowserApplication : Application
{
    protected override Node CreateMainView() => new MainPage { Store = new BrowserPlanStore() };
}

/// <summary>在当前站点的本地存储中读写计划，存储被禁用或空间不足时交给界面提示。</summary>
sealed partial class BrowserPlanStore : PlanStore
{
    const string Key = "awaui-deadline-plan";

    [JSImport("globalThis.localStorage.getItem")]
    private static partial string? GetItem(string key);

    [JSImport("globalThis.localStorage.setItem")]
    private static partial void SetItem(string key, string value);

    protected override string? Read()
    {
        try { return GetItem(Key); }
        catch (JSException ex) { throw new IOException("Cannot read browser storage.", ex); }
    }

    protected override void Write(string json)
    {
        try { SetItem(Key, json); }
        catch (JSException ex) { throw new IOException("Cannot write browser storage.", ex); }
    }
}
