using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Deadline;

internal sealed record PlanTask(Guid Id, string Title, int Minutes, bool Done = false);

internal sealed record Plan(DateTimeOffset Deadline, PlanTask[] Tasks, bool Dark = false);

internal sealed record ScheduledTask(PlanTask Task, DateTimeOffset Start, DateTimeOffset End);

internal sealed record Schedule(
    IReadOnlyList<ScheduledTask> Tasks,
    int CompletedCount,
    TimeSpan Work,
    DateTimeOffset Finish,
    TimeSpan Buffer,
    double DeadlinePosition,
    double ScaleMinutes)
{
    /// <summary>从当前时刻顺序排入未完成的任务，计算截止线和时间余量。</summary>
    public static Schedule Calculate(Plan plan, DateTimeOffset now)
    {
        var scheduled = new List<ScheduledTask>();
        var completed = 0;
        var cursor = now;

        foreach (var task in plan.Tasks)
        {
            if (task.Done)
            {
                completed++;
                continue;
            }

            var end = cursor.AddMinutes(task.Minutes);
            scheduled.Add(new ScheduledTask(task, cursor, end));
            cursor = end;
        }

        var work = cursor - now;
        var remainingMinutes = Math.Max(0, (plan.Deadline - now).TotalMinutes);
        // 时间轴同时容纳剩余时间和预计工时，超时的任务仍能完整显示。
        var scale = Math.Max(1, Math.Max(remainingMinutes, work.TotalMinutes));
        return new Schedule(scheduled, completed, work, cursor, plan.Deadline - cursor,
            remainingMinutes / scale, scale);
    }

    /// <summary>先为每项待办保留一分钟，再按各项可缩减的工时分摊剩余预算。</summary>
    public PlanTask[]? Suggest(Plan plan, int reserveMinutes)
    {
        var available = Math.Floor((Work + Buffer).TotalMinutes) - reserveMinutes;
        if (available < Tasks.Count || Tasks.Count == 0 || available >= Work.TotalMinutes)
            return null;

        var adjustable = Work.TotalMinutes - Tasks.Count;
        var budget = available - Tasks.Count;
        var result = (PlanTask[])plan.Tasks.Clone();
        var cumulative = 0;
        var allocated = 0;
        for (var index = 0; index < result.Length; index++)
        {
            var task = result[index];
            if (task.Done)
                continue;

            // 累计取整让每项误差小于一分钟，且合计恰好用完预算。
            cumulative += task.Minutes - 1;
            var total = (int)Math.Round(cumulative * budget / adjustable, MidpointRounding.AwayFromZero);
            result[index] = task with { Minutes = 1 + total - allocated };
            allocated = total;
        }

        return result;
    }
}

/// <summary>桌面与浏览器共用同一份 JSON 格式和完整性校验。</summary>
public abstract class PlanStore
{
    protected abstract string? Read();
    protected abstract void Write(string json);

    internal void Save(Plan plan) => Write(JsonSerializer.Serialize(plan, PlanJsonContext.Default.Plan));

    internal Plan? Load()
    {
        var json = Read();
        if (json is null)
            return null;

        var plan = JsonSerializer.Deserialize(json, PlanJsonContext.Default.Plan);
        if (plan is null || plan.Deadline == default || plan.Tasks is null)
            throw new JsonException("Missing plan or deadline.");

        var ids = new HashSet<Guid>();
        foreach (var task in plan.Tasks)
        {
            if (task is null || task.Id == Guid.Empty || !ids.Add(task.Id) ||
                string.IsNullOrWhiteSpace(task.Title) || task.Minutes is < 1 or > 1440)
                throw new JsonException("Invalid task in saved plan.");
        }

        return plan;
    }
}

internal sealed class FilePlanStore(string filePath) : PlanStore
{
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AwauiDeadline", "plan.json");

    protected override string? Read()
    {
        try
        {
            return File.ReadAllText(filePath);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    /// <summary>完整写入临时文件后替换计划，保留写入失败时的上一份数据。</summary>
    protected override void Write(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        var temporaryPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, json);

            File.Move(temporaryPath, filePath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Plan))]
internal partial class PlanJsonContext : JsonSerializerContext;
