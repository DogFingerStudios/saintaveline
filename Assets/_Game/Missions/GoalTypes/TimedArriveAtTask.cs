// AI: Track arrival before a deadline and expose remaining time to the HUD and map.
using System;
using UnityEngine;

public class TimedArriveAtTask : Task
{
    private TimedArriveAtTaskSO Data => this.TypedData<TimedArriveAtTaskSO>();
    public float ArrivedDistance => Data.ArrivedDistance;
    public float TimeLimit => Data.TimeLimit;
    public Transform ChracterTransform => Host!.transform;

    private float _timeLeft = 0f;
    public override float RemainingSeconds => _timeLeft;
    public string TimeLeftFormatted => TimeSpan.FromSeconds(_timeLeft).ToString(@"mm\:ss");

    public TimedArriveAtTask(TimedArriveAtTaskSO data)
        : base(data)
    {
        _timeLeft = data.TimeLimit;
    }

    public override void ManualUpdate()
    {
        base.ManualUpdate(); 

        _timeLeft -= Time.deltaTime;
        if (_timeLeft <= 0f)
        {
            base.Complete(false);
            return;
        }

        var distanceToTarget = Vector3.Distance(ChracterTransform.position, Data.Location);
        if (distanceToTarget <= ArrivedDistance)
        {
            base.Complete();
        }
    }
}
    