using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using AwAUI.UI;

namespace Deadline;

public partial class MainPage
{
    public PlanStore Store { get; set; } = new FilePlanStore(FilePlanStore.DefaultPath);
    public bool Demo { get; set; }
    IDisposable? _tick;
    bool _canSave = true;
    Plan? _undoPlan;

    protected override void OnMount()
    {
        try
        {
            if (Demo)
                LoadExample();
            else
                CurrentPlan = Store.Load() ?? CurrentPlan;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            _canSave = false;
            Message = "无法读取已保存的计划，请检查本地存储后重试。";
        }

        UpdateClock();
    }

    protected override void OnUnmount()
    {
        _tick?.Dispose();
        _tick = null;
        ClearDrag();
    }

    // 每次读取系统时钟，以便从休眠或后台恢复后直接校正倒计时。
    void UpdateClock()
    {
        Now = DateTimeOffset.Now;
        if (IsMounted)
            _tick = Root?.Clock?.Schedule(TimeSpan.FromSeconds(1), UpdateClock);
    }

    void OnTitleChanged(string? value) => TaskTitle = value ?? "";
    void OnMinutesChanged(string? value) => TaskMinutes = value ?? "";

    void ToggleTheme() => Commit(CurrentPlan with { Dark = !CurrentPlan.Dark }, keepUndo: true);

    void CloseSuggestion()
    {
        Previewing = false;
        Message = "";
    }

    void OpenDeadlineEditor()
    {
        SetDeadlineDraft(CurrentPlan.Deadline.LocalDateTime);
        EditingDeadline = true;
        Previewing = false;
    }

    void SetDeadlineDraft(DateTime localDate)
    {
        Message = "";
        DraftDate = localDate.Date;
        DraftTime = localDate.ToString("HH:mm", CultureInfo.InvariantCulture);
    }

    void CancelDeadline()
    {
        EditingDeadline = false;
        Message = "";
    }

    /// <summary>将日历与时分合成当地时间，拒绝非法时间及夏令时跳过的时刻。</summary>
    void SaveDeadline()
    {
        if (DraftDate is not DateTime day ||
            !TimeOnly.TryParseExact(DraftTime.Trim(), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var time))
        {
            Message = "请选择日期，并用 24 小时制填写时间，例如 09:30。";
            return;
        }

        var local = DateTime.SpecifyKind(day.Date + time.ToTimeSpan(), DateTimeKind.Unspecified);
        if (TimeZoneInfo.Local.IsInvalidTime(local))
        {
            Message = "本地时区没有这个时刻，请换一个时间。";
            return;
        }

        if (Commit(CurrentPlan with { Deadline = new DateTimeOffset(local) }))
            EditingDeadline = false;
    }

    void AdjustTime(int minutes)
    {
        if (DraftDate is not DateTime day || !TimeOnly.TryParse(DraftTime, CultureInfo.InvariantCulture, out var time))
        {
            Message = "请先选择日期并填入有效时间。";
            return;
        }
        SetDeadlineDraft((day.Date + time.ToTimeSpan()).AddMinutes(minutes));
    }

    /// <summary>校验表单，用同一个入口新增或更新任务。</summary>
    void SaveTask()
    {
        var title = TaskTitle.Trim();
        if (title.Length is < 1 or > 48)
        {
            Message = "任务名称需为 1 到 48 个字符。";
            return;
        }

        if (!int.TryParse(TaskMinutes.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
            || minutes is < 1 or > 1440)
        {
            Message = "请输入 1 到 1440 之间的整数分钟。";
            return;
        }

        var tasks = CurrentPlan.Tasks;
        if (EditingTaskId is Guid id)
        {
            tasks = Array.ConvertAll(tasks, task =>
                task.Id == id ? task with { Title = title, Minutes = minutes } : task);
        }
        else
        {
            tasks = [.. tasks, new PlanTask(Guid.NewGuid(), title, minutes)];
        }

        if (Commit(CurrentPlan with { Tasks = tasks }))
            ResetTaskEditor();
    }

    void EditTask(PlanTask task)
    {
        Previewing = false;
        EditingTaskId = task.Id;
        TaskTitle = task.Title;
        TaskMinutes = task.Minutes.ToString(CultureInfo.InvariantCulture);
        Message = "";
    }

    void ResetTaskEditor()
    {
        EditingTaskId = null;
        TaskTitle = "";
        TaskMinutes = "";
        Message = "";
    }

    void ToggleDone(Guid id)
    {
        var tasks = Array.ConvertAll(CurrentPlan.Tasks, task =>
            task.Id == id ? task with { Done = !task.Done } : task);
        Commit(CurrentPlan with { Tasks = tasks });
    }

    /// <summary>拖动和上下箭头共用插入式排序，保持其他任务的相对顺序。</summary>
    void MoveTask(Guid id, int offset)
    {
        var tasks = (PlanTask[])CurrentPlan.Tasks.Clone();
        var from = Array.FindIndex(tasks, task => task.Id == id);
        var to = from + offset;
        if (from < 0 || to < 0 || to >= tasks.Length || from == to)
            return;

        var moved = tasks[from];
        if (to > from)
            Array.Copy(tasks, from + 1, tasks, from, to - from);
        else
            Array.Copy(tasks, to, tasks, to + 1, from - to);
        tasks[to] = moved;
        Commit(CurrentPlan with { Tasks = tasks });
    }

    void DeleteTask(Guid id)
    {
        var tasks = Array.FindAll(CurrentPlan.Tasks, task => task.Id != id);
        if (Commit(CurrentPlan with { Tasks = tasks }, undoLabel: "已删除任务") && EditingTaskId == id)
            ResetTaskEditor();
    }

    void LoadExample()
    {
        var target = DateTimeOffset.Now.AddHours(3);
        var deadline = target.AddTicks(-(target.Ticks % TimeSpan.TicksPerMinute));
        Commit(CurrentPlan with
        {
            Deadline = deadline,
            Tasks =
            [
                new(Guid.NewGuid(), "确定作品选题", 15, Done: true),
                new(Guid.NewGuid(), "完成核心交互", 80),
                new(Guid.NewGuid(), "打磨布局与动效", 55),
                new(Guid.NewGuid(), "录制演示并写运行说明", 35),
                new(Guid.NewGuid(), "提交作品与仓库链接", 25),
            ]
        }, undoLabel: Demo ? "" : "已载入示例");
    }

    void ShowSuggestion()
    {
        if (EditingTaskId is not null)
        {
            Message = "请先保存或取消正在编辑的任务。";
            return;
        }
        var schedule = Schedule.Calculate(CurrentPlan, DateTimeOffset.Now);
        Reserve = schedule.Suggest(CurrentPlan, 5) is null ? 0 : 5;
        Previewing = true;
        EditingDeadline = false;
        Message = "";
    }

    /// <summary>确认时重新核对剩余整分钟，防止打开预览后时间流逝导致方案失效。</summary>
    void ApplySuggestion(PlanTask[] preview)
    {
        var now = DateTimeOffset.Now;
        var proposed = Schedule.Calculate(CurrentPlan, now).Suggest(CurrentPlan, Reserve);
        if (proposed is null || !preview.SequenceEqual(proposed))
        {
            Now = now;
            Message = "可用时间已变化，请核对更新后的建议。";
            return;
        }
        Commit(CurrentPlan with { Tasks = preview }, undoLabel: "已调整工时");
    }

    void UndoChange()
    {
        if (_undoPlan is null)
            return;

        if (EditingTaskId is not null)
        {
            Message = "请先保存或取消正在编辑的任务。";
            return;
        }
        Commit(_undoPlan with { Dark = CurrentPlan.Dark });
    }

    /// <summary>持久化成功后再替换可见的计划，保存失败时保留编辑内容。</summary>
    bool Commit(Plan plan, string undoLabel = "", bool keepUndo = false)
    {
        if (!_canSave)
        {
            Message = "当前计划无法写入。请检查本地文件后重新启动。";
            return false;
        }

        try
        {
            if (!Demo)
                Store.Save(plan);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Message = "保存失败，请检查本地存储后重试。";
            return false;
        }

        if (!keepUndo)
        {
            _undoPlan = undoLabel.Length == 0 ? null : CurrentPlan;
            UndoLabel = undoLabel;
            Previewing = false;
        }

        CurrentPlan = plan;
        Now = DateTimeOffset.Now;
        Message = "";
        return true;
    }

    static string Countdown(TimeSpan remaining)
    {
        var seconds = Math.Max(0, (long)Math.Ceiling(remaining.TotalSeconds));
        return $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";
    }

    static string Duration(TimeSpan duration)
    {
        if (duration > TimeSpan.Zero && duration < TimeSpan.FromMinutes(1))
            return "不足 1 分钟";
        var minutes = Math.Max(0, (long)duration.TotalMinutes);
        if (minutes < 60)
            return $"{minutes} 分钟";
        return minutes % 60 == 0 ? $"{minutes / 60} 小时" : $"{minutes / 60} 小时 {minutes % 60} 分";
    }

    static string FinishDay(DateTimeOffset finish, DateTimeOffset now)
    {
        var day = finish.LocalDateTime.Date;
        if (day == now.LocalDateTime.Date)
            return "今天";
        return day == now.LocalDateTime.Date.AddDays(1) ? "明天" : day.ToString("MM 月 dd 日");
    }

    static string BufferLabel(TimeSpan buffer)
    {
        var minutes = (long)Math.Abs(Math.Floor(buffer.TotalMinutes));
        if (minutes < 60)
            return $"{minutes} 分钟";
        return $"{minutes / 60}h {minutes % 60:D2}m";
    }

    static string ClockLabel(DateTimeOffset time, DateTimeOffset now)
    {
        var local = time.ToLocalTime();
        return local.ToString(local.Date == now.ToLocalTime().Date ? "HH:mm" : "MM/dd HH:mm");
    }

    static string PositionStyle(double fraction)
        => FormattableString.Invariant($"left:{Math.Clamp(fraction, 0, 1) * 100:0.###}%");

    static string BlockStyle(double start, double length, double scale)
        => FormattableString.Invariant($"left:{start / scale * 100:0.###}%;width:{length / scale * 100:0.###}%");
}
