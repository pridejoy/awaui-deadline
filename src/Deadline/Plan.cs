using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Deadline;

internal sealed record PlanTask(Guid Id, string Title, int Minutes, bool Done = false);

internal sealed record Plan(DateTimeOffset Deadline, PlanTask[] Tasks);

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
}

internal sealed class PlanStore(string filePath)
{
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AwauiDeadline", "plan.json");

    /// <summary>读取本地计划。初次运行时返回空值，损坏的计划交给界面报告。</summary>
    public Plan? Load()
    {
        try
        {
            using var stream = File.OpenRead(filePath);
            var plan = JsonSerializer.Deserialize(stream, PlanJsonContext.Default.Plan);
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
    public void Save(Plan plan)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        var temporaryPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = File.Create(temporaryPath))
                JsonSerializer.Serialize(stream, plan, PlanJsonContext.Default.Plan);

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
