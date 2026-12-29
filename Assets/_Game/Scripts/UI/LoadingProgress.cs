// AI: LoadingProgress estimates display steps between confirmed milestones without delaying gameplay.
using System;
using SaintAveline.Persistence;

namespace SaintAveline.UI
{
    public sealed class LoadingProgress
    {
        private const double _catchUpSeconds = 0.035;
        private readonly Random _random = new();
        private readonly double _startupSeconds;
        private int _confirmed;
        private int _limit;
        private double _secondsPerStep;
        private double _nextStep;

        public int Percent { get; private set; }
        public int SceneMilestone { get; }

        public LoadingProgress(LoadingHistory history, bool restoring, double now)
        {
            double loading = LoadingHistory.Median(history.SceneLoading, 10);
            // AI: Synchronous session setup shares the activation window but has its own timing samples.
            var session = restoring ? history.SessionRestore : history.SessionCreation;
            _startupSeconds = LoadingHistory.Median(history.SceneActivation, 29) + LoadingHistory.Median(session, 1);
            SceneMilestone = Math.Clamp((int)Math.Round(100 * (loading / (loading + _startupSeconds))), 1, 99);
            StartStage(0, SceneMilestone, loading, now);
        }

        public void BeginActivation(double now)
        {
            StartStage(SceneMilestone, 100, _startupSeconds, now);
        }

        private void StartStage(int confirmed, int end, double duration, double now)
        {
            _confirmed = confirmed;
            _limit = end - 1;
            _secondsPerStep = duration / (end - confirmed);
            _nextStep = Percent < confirmed ? now : now + StepInterval();
        }

        public int Advance(double now)
        {
            if (Percent >= _limit || now < _nextStep)
            {
                return Percent;
            }

            Percent++;
            double interval = Percent < _confirmed ? _catchUpSeconds : StepInterval();
            // AI: Preserve elapsed time across slow frames, but draw at most one step per frame.
            _nextStep += interval;
            return Percent;
        }

        private double StepInterval()
        {
            // AI: The interval grows from half to one and a half times the average, with 15% jitter.
            double fraction = (Percent - _confirmed + 0.5) / (_limit + 1 - _confirmed);
            return _secondsPerStep * (0.5 + fraction) * (0.85 + 0.3 * _random.NextDouble());
        }
    }
}
