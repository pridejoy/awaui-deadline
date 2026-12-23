using System;
using System.Text;
using AwAUI.Svg;

namespace Deadline;

internal static class PlannerIcons
{
    public static readonly SvgDocument Timer = Draw(
        "M9 2h6 M12 2v3 M19 5l2 2 M19.8 6.2l-2 2 M12 9v4l3 2 M20 13a8 8 0 1 1-16 0a8 8 0 1 1 16 0");
    public static readonly SvgDocument Pencil = Draw(
        "M4 16L16 4q1.5-1.5 3 0l1 1q1.5 1.5 0 3L8 20l-5 1z M14 6l4 4");
    public static readonly SvgDocument List = Draw("M9 6h12 M9 12h12 M9 18h12 M3 5l1 1 2-2 M3 12h2 M3 18h2");
    public static readonly SvgDocument Timeline = Draw("M3 4v16h18 M7 6h5 M10 11h7 M15 16h6");
    public static readonly SvgDocument Adjust = Draw("M3 7h4m4 0h10 M3 17h10m4 0h4 M7 7a2 2 0 1 0 4 0a2 2 0 1 0-4 0 M13 17a2 2 0 1 0 4 0a2 2 0 1 0-4 0");

    static SvgDocument Draw(string path) => SvgDocument.Parse(
        $"<svg viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='{path}'/></svg>");

    /// <summary>将进度绘成表盘刻度，首尾两种状态分别显示空圈和满圈。</summary>
    public static SvgDocument Progress(int percent)
    {
        var svg = new StringBuilder("<svg viewBox='0 0 100 100' stroke-width='3.4' stroke-linecap='round'>");
        const int marks = 48;
        var filled = Math.Round(percent * marks / 100.0);
        for (var i = 0; i < marks; i++)
        {
            var angle = i * 2 * Math.PI / marks;
            var x = Math.Sin(angle);
            var y = -Math.Cos(angle);
            var color = i < filled ? "#75f3dc" : "#52688e";
            svg.Append(FormattableString.Invariant(
                $"<path stroke='{color}' d='M{50 + 37 * x:F2} {50 + 37 * y:F2}L{50 + 46 * x:F2} {50 + 46 * y:F2}'/>"));
        }
        return SvgDocument.Parse(svg.Append("</svg>").ToString());
    }
}
