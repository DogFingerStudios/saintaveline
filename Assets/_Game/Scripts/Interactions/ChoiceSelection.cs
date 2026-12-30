// AI: Track a single enabled choice across pointer selection, keyboard navigation and rebinding.
using System;

internal sealed class ChoiceSelection
{
    private int _count;
    private Func<int, bool> _enabled;

    public int Index { get; private set; } = -1;

    public void Bind(int count, Func<int, bool> enabled)
    {
        _count = count;
        _enabled = enabled;
        Index = -1;
        Move(1);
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
