// AI: Configure mission HUD timing and advance pages independently of rendering.
using System;
using UnityEngine;

[Serializable]
internal sealed class NoticeTiming
{
    [Header("Minimum hold in seconds")]
    [Min(0)] public float MissionStarted = 5f;
    [Min(0)] public float MissionComplete = 5f;
    [Min(0)] public float MissionFailed = 6f;
    [Min(0)] public float TaskComplete = 3f;
    [Min(0)] public float TaskFailed = 4f;
    [Min(0)] public float NewObjective = 3f;
    [Min(0)] public float FinishedRow = 3f;
    [Min(0)] public float FinalTracker = .9f;
    [Header("Reading and transitions")]
    [Min(1)] public float CharactersPerSecond = 18f;
    [Min(0)] public float FadeIn = .18f;
    [Min(0)] public float FadeOut = .35f;
    [Min(0)] public float PageCrossfade = .3f;
    [Min(0)] public float SlideDistance = 12f;
    [Min(0)] public float RowFade = .25f;
    [Min(0)] public float TrackerFade = .4f;

    public float MissionHold(MissionState state) => state switch
    {
        MissionState.InProgress => MissionStarted,
        MissionState.Completed => MissionComplete,
        MissionState.Failed => MissionFailed,
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    public static float Fade(float elapsed, float duration)
    {
        if (duration <= 0f)
        {
            return elapsed < 0f ? 0f : 1f;
        }
        float t = Math.Clamp(elapsed / duration, 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}

internal sealed class NoticeClock
{
    private readonly NoticeTiming _timing;
    private float[] _holds = Array.Empty<float>();
    private float _elapsed;

    public int Page { get; private set; }
    public float Alpha { get; private set; }
    public float Blend { get; private set; }
    public float Slide => (1f - Alpha) * _timing.SlideDistance;
    public bool Active => Page < _holds.Length;

    public NoticeClock(NoticeTiming timing)
    {
        _timing = timing;
    }

    public void Start(string[] pages, float minimum, int titleLength)
    {
        _holds = new float[pages.Length];
        for (int i = 0; i < pages.Length; i++)
        {
            int characters = pages[i].Length + (i == 0 ? titleLength : 0);
            _holds[i] = Math.Max(minimum, characters / Math.Max(1f, _timing.CharactersPerSecond));
        }
        Page = 0;
        _elapsed = Alpha = Blend = 0;
    }

    public void Cancel()
    {
        _holds = Array.Empty<float>();
        Page = 0;
        _elapsed = Alpha = Blend = 0;
    }

    public void Advance(float delta)
    {
        if (delta <= 0f || !Active)
        {
            return;
        }
        _elapsed += delta;
        while (Active)
        {
            bool last = Page == _holds.Length - 1;
            float entry = Page == 0 ? _timing.FadeIn : 0f;
            float transition = last ? _timing.FadeOut : _timing.PageCrossfade;
            float end = entry + _holds[Page];
            if (_elapsed < end + transition)
            {
                float progress = NoticeTiming.Fade(_elapsed - end, transition);
                Alpha = NoticeTiming.Fade(_elapsed, entry) * (last ? 1f - progress : 1f);
                Blend = last ? 0f : progress;
                return;
            }
            _elapsed -= end + transition;
            Page++;
        }
        Cancel();
    }
}
