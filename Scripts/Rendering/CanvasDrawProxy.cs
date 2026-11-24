using System;
using Godot;

namespace BabyMonkey;

public sealed partial class CanvasDrawProxy : Node2D
{
    private Action<CanvasItem> _drawCallback;

    public void SetDrawCallback(Action<CanvasItem> drawCallback)
    {
        _drawCallback = drawCallback;
    }

    public override void _Draw()
    {
        _drawCallback?.Invoke(this);
    }
}
