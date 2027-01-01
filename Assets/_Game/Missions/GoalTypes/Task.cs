// AI: Track a mission task and supply its active map marker with objective details.
#nullable enable
using System;
using UnityEngine;

public enum TaskState
{
    Inactive,   // task has not yet started
    InProgress,
    Completed,
    Failed
}

public class Task
{
    private readonly TaskSO _data;
    public T TypedData<T>() => (T)(object)_data;

    // public setter allows for the player to assign the task to someone else,
    // though we'll probably eventually want a setter function, as there may be
    // things to do when assigning a new host (like updating UI, etc).
    public CharacterEntity? Host { get; set; }

    public virtual float RemainingSeconds => float.PositiveInfinity;
    public string Name => _data.Name;
    public string Description => _data.Description;
    public string StartMessage => _data.StartMessage;
    public string SuccessMessage => _data.SuccessMessage;
    public string FailureMessage => _data.FailureMessage;

    public Action<Task>? OnTaskStarted;
    public event Action<Task>? OnTaskCompleted;
    public event Action<Task>? OnTaskTick;

    public GameObject? MinimapIconObject { get; private set; }

    public Task(TaskSO data) => _data = data;

    public TaskState State = TaskState.Inactive;

    protected void Complete(bool success = true)
    {
        MinimapIconObject?.SetActive(false);

        State = success ? TaskState.Completed : TaskState.Failed;
        OnTaskCompleted?.Invoke(this);
    }

    public virtual void Start()
    {
        if (_data.MinimapIcon != null)
        {
            MinimapIconObject = UnityEngine.Object.Instantiate(_data.MinimapIcon, _data.Location, _data.MinimapIcon.transform.rotation);
            if (MinimapIconObject.TryGetComponent<MissionMapMarker>(out var objective))
            {
                objective.Bind(this);
            }
            else if (MinimapIconObject.TryGetComponent<MapMarker>(out var marker))
            {
                marker.SetDetails(Name, Description);
            }
        }

        State = TaskState.InProgress;
        OnTaskStarted?.Invoke(this);
    }

    public virtual void ManualUpdate()
    {
        OnTaskTick?.Invoke(this);
    }
}
