// AI: LoadingTimings separates scene and session work and tracks the largest gap between loader frames.
using System;

namespace SaintAveline.Persistence
{
    public sealed class LoadingTimings
    {
        private readonly double _start;
        private double _lastFrame;
        private double _activationStart;
        private double _maxGap;
        private bool _inActivation;
        private string _gapStage;

        public bool Restoring { get; }
        public double LoadSeconds { get; private set; }
        public double ActivationSeconds { get; private set; }
        public double SessionSeconds { get; private set; }
        public double MaxFrameGap => _maxGap;
        public double ActivationFrameGap { get; private set; }

        public LoadingTimings(double start, bool restoring)
        {
            _start = _lastFrame = start;
            Restoring = restoring;
        }

        public void Frame(double now)
        {
            double gap = now - _lastFrame;
            if (_inActivation)
            {
                ActivationFrameGap = Math.Max(ActivationFrameGap, gap);
            }
            if (gap > _maxGap)
            {
                _maxGap = gap;
                _gapStage = _inActivation ? "activation and startup" : "scene loading";
            }
            _lastFrame = now;
        }

        public void BeginActivation(double now)
        {
            _inActivation = true;
            _activationStart = now;
            LoadSeconds = now - _start;
        }

        public void SessionReady(double duration)
        {
            SessionSeconds = duration;
        }

        public void Complete(double now)
        {
            // AI: The destination runs session setup inside the activation and startup interval.
            ActivationSeconds = Math.Max(0, now - _activationStart - SessionSeconds);
        }

        public override string ToString()
        {
            string session = Restoring ? "restore" : "creation";
            return $"[Loading] Total {LoadSeconds + ActivationSeconds + SessionSeconds:F3}s. " +
                $"Scene loading {LoadSeconds:F3}s, activation and startup {ActivationSeconds:F3}s, " +
                $"session {session} {SessionSeconds:F6}s. Longest frame gap {_maxGap:F3}s during {_gapStage}.";
        }
    }
}
