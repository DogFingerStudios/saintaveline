// AI: Track a single enabled choice across pointer selection, keyboard navigation and rebinding.
using System;

internal sealed class ChoiceSelection
{
    private int _count;
    private Func<int, bool> _enabled;

    private Action<int> _confirm;
    private int _openedFrame;

    public int Index { get; private set; } = -1;

    public void Bind(int count, Func<int, bool> enabled, Action<int> confirm = null, int openedFrame = -1)
    {
        _count = count;
        _enabled = enabled;
        _confirm = confirm;
        _openedFrame = openedFrame;
        Index = -1;
        Move(1);
    }

    public void Confirm(int index, int frame)
    {
        if (_confirm == null || frame == _openedFrame || !Select(index))
        {
            return;
        }

        // AI: A callback can immediately bind the next menu on this same panel.
        var confirm = _confirm;
        _confirm = null;
        confirm(index);
    }

    public bool Select(int index)
    {
        if (index < 0 || index >= _count || !_enabled(index))
        {
            return false;
        }

        Index = index;
        return true;
    }

    public void Move(int direction)
    {
        int start = Index < 0 && direction < 0 ? 0 : Index;
        for (int step = 1; step <= _count; step++)
        {
            if (Select((start + direction * step + _count) % _count))
            {
                return;
            }
        }

        Index = -1;
    }
}
