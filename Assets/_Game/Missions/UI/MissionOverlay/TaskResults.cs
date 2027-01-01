// AI: Keep objective results in callback order until the mission update settles.
using System.Collections.Generic;

internal sealed class TaskResults
{
    private readonly HashSet<Task> _seen = new();
    private readonly Queue<Task> _queue = new();
    private Task _last;
    private int _ready;

    public bool Record(Task task)
    {
        if (!_seen.Add(task))
        {
            return false;
        }

        _queue.Enqueue(task);
        _last = task;
        return true;
    }

    public void Resolve()
    {
        _ready = _queue.Count;
        _last = null;
    }

    public Task Next()
    {
        if (_ready == 0)
        {
            return null;
        }

        _ready--;
        return _queue.Dequeue();
    }

    public string FinalMessage(MissionState state)
    {
        return (state, _last?.State) switch
        {
            (MissionState.Completed, TaskState.Completed) => _last.SuccessMessage,
            (MissionState.Failed, TaskState.Failed) => _last.FailureMessage,
            _ => null
        };
    }

    public void Clear()
    {
        _seen.Clear();
        _queue.Clear();
        _ready = 0;
        _last = null;
    }
}
