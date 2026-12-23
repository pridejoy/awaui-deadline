using System;
using AwAUI.Platform;
using AwAUI.UI;

namespace Deadline;

public partial class MainPage
{
    Element? _handle;
    Element? _dropRow;
    long _pointerId;
    Guid _draggedId;
    int _dragFrom;

    /// <summary>只在抓手上捕获指针，滚动或点击行内按钮时不会触发排序。</summary>
    void BeginDrag(PointerEvent e, Guid taskId)
    {
        if (_handle is not null || e.Button == PointerButtons.Right || e.CurrentTarget is null)
            return;

        _draggedId = taskId;
        _dragFrom = Array.FindIndex(CurrentPlan.Tasks, task => task.Id == taskId);
        _pointerId = e.PointerId;
        _handle = e.CurrentTarget;
        _handle.SetPointerCapture(_pointerId);
        _handle.Parent?.SetStyleOverride("background-color", "rgba(72, 132, 245, 0.18)");
        e.PreventDefault();
    }

    /// <summary>按屏幕坐标命中目标行。只在跨行时移动指示线，松开指针才提交。</summary>
    int DropIndex(PointerEvent e)
    {
        var list = _handle?.Parent?.Parent;
        if (list is null)
            return -1;

        var point = e.Position;
        var bounds = list.GetBoundingClientRect();
        if (point.X < bounds.Left || point.X > bounds.Right ||
            point.Y < bounds.Top || point.Y > bounds.Bottom)
            return -1;

        for (var index = 0; index < list.Children.Count; index++)
        {
            if (point.Y <= list.Children[index].GetBoundingClientRect().Bottom)
                return index;
        }
        return list.Children.Count - 1;
    }

    void TrackDrag(PointerEvent e)
    {
        if (_handle is null || e.PointerId != _pointerId)
            return;

        var target = DropIndex(e);
        var row = target < 0 || target == _dragFrom ? null : _handle.Parent?.Parent?.Children[target];
        if (_dropRow == row)
            return;

        _dropRow?.ClearStyleOverrides();
        _dropRow = row;
        var edge = target < _dragFrom ? "border-top" : "border-bottom";
        row?.SetStyleOverride(edge, "2px solid #5486ff");
    }

    void FinishDrag(PointerEvent e)
    {
        if (_handle is null || e.PointerId != _pointerId)
            return;

        var target = DropIndex(e);
        ClearDrag();
        if (target >= 0)
            MoveTask(_draggedId, target - _dragFrom);
    }

    void ClearDrag()
    {
        _dropRow?.ClearStyleOverrides();
        _handle?.Parent?.ClearStyleOverrides();
        if (_handle?.HasPointerCapture(_pointerId) == true)
            _handle.ReleasePointerCapture(_pointerId);
        _handle = null;
        _dropRow = null;
    }
}
