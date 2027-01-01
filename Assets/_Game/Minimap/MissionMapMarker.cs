// AI: Show active objectives and highlight timed tasks approaching their deadline.
using UnityEngine;

public sealed class MissionMapMarker : MapMarker
{
    [SerializeField, Min(0)] private float _warningSeconds = 15f;
    private Task _task;

    protected override MarkerCategory DefaultCategory => MarkerCategory.Mission;
    public override bool IsVisible => base.IsVisible && _task?.State == TaskState.InProgress;
    protected override bool IsAlert => base.IsAlert ||
        (_warningSeconds > 0 && _task != null && _task.RemainingSeconds <= _warningSeconds);

    public void Bind(Task task)
    {
        _task = task;
        SetDetails(task.Name, task.Description);
    }
}
