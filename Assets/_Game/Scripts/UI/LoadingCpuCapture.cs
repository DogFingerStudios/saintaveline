// AI: LoadingCpuCapture ranks main-thread CPU markers for one activation in the Unity Editor.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace SaintAveline.UI
{
    public sealed class LoadingCpuCapture : IDisposable
    {
        private const string _menu = "Tools/Saint Aveline/Profile Next Game Load";
        private const string _key = "SaintAveline.ProfileNextLoad";
        private readonly bool _ownsRecording;
        private readonly string _release;
        private readonly string _ready;
        private readonly ProfilerMarker _releaseMarker;
        private readonly ProfilerMarker _readyMarker;
        private static LoadingCpuCapture _pending;
        private double _deadline;
        private int _finishFrame;
        private double _gapMs;
        private bool _stopped;

        [MenuItem(_menu)]
        private static void Arm()
        {
            SessionState.SetBool(_key, true);
            Debug.Log("[Loading] CPU profiling armed for the next gameplay transition in Play Mode.");
        }

        private LoadingCpuCapture()
        {
            // AI: Never match an earlier load when the Profiler already holds several transitions.
            string prefix = "SaintAveline.Load." + Guid.NewGuid().ToString("N");
            _release = prefix + ".Release";
            _ready = prefix + ".Ready";
            _releaseMarker = new ProfilerMarker(_release);
            _readyMarker = new ProfilerMarker(_ready);
            _ownsRecording = !ProfilerDriver.enabled;
            if (_ownsRecording)
            {
                ProfilerDriver.enabled = true;
            }
            EditorApplication.playModeStateChanged += OnPlayStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
        }

        internal static LoadingCpuCapture Start()
        {
            if (_pending != null || !SessionState.GetBool(_key, false))
            {
                return null;
            }
            SessionState.EraseBool(_key);
            try
            {
                return new LoadingCpuCapture();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Loading] Could not start CPU profiling. {error.Message}");
                return null;
            }
        }

        internal void BeginActivation()
        {
            _releaseMarker.Begin();
            _releaseMarker.End();
        }

        internal void Ready(double gapSeconds)
        {
            if (_stopped)
            {
                return;
            }
            _gapMs = gapSeconds * 1000;
            _readyMarker.Begin();
            _readyMarker.End();
            // AI: Profiler frames arrive after the measured game frame. Keep recording during delivery.
            _pending = this;
            _finishFrame = Time.frameCount + 4;
            _deadline = EditorApplication.timeSinceStartup + 3;
            EditorApplication.update += Collect;
        }

        public void Dispose()
        {
            // AI: A completed capture stays alive until Collect receives the activation frames.
            if (_pending != this)
            {
                Stop();
            }
        }

        private void OnPlayStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                Stop();
            }
        }

        private void Stop()
        {
            if (_stopped)
            {
                return;
            }
            _stopped = true;
            EditorApplication.update -= Collect;
            EditorApplication.playModeStateChanged -= OnPlayStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            _pending = null;
            if (_ownsRecording)
            {
                ProfilerDriver.enabled = false;
            }
        }

        private void Collect()
        {
            if (Time.frameCount < _finishFrame && EditorApplication.timeSinceStartup < _deadline)
            {
                return;
            }
            try
            {
                Report();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Loading] CPU profile unavailable. {error.Message}");
            }
            finally
            {
                Stop();
            }
        }

        public static bool MatchesGap(double frameMs, double gapMs)
        {
            return frameMs > 0 && gapMs > 0 && Math.Abs(frameMs - gapMs) <= Math.Max(10, gapMs * 0.2);
        }

        private void Report()
        {
            // AI: Search the recorded samples themselves. The editor frame index can lag or reset.
            int first = Math.Max(0, ProfilerDriver.firstFrameIndex);
            int last = ProfilerDriver.lastFrameIndex;
            int slowest = -1;
            float peak = 0;
            bool foundReady = false;
            bool foundRelease = false;
            for (int i = last; i >= first; i--)
            {
                using var frame = ProfilerDriver.GetRawFrameDataView(i, 0);
                if (!frame.valid)
                {
                    continue;
                }
                int ready = frame.GetMarkerId(_ready);
                int release = frame.GetMarkerId(_release);
                for (int j = frame.sampleCount - 1; j > 0; j--)
                {
                    int marker = frame.GetSampleMarkerId(j);
                    foundReady |= ready >= 0 && marker == ready;
                    if (release >= 0 && marker == release)
                    {
                        foundRelease = true;
                        break;
                    }
                }
                if (foundReady && frame.frameTimeMs > peak)
                {
                    peak = frame.frameTimeMs;
                    slowest = i;
                }
                if (foundRelease)
                {
                    break;
                }
            }
            if (!foundReady || !foundRelease || slowest < 0 || !MatchesGap(peak, _gapMs))
            {
                Debug.LogWarning($"[Loading] Incomplete CPU capture. Activation gap {_gapMs:F1} ms, " +
                    $"largest candidate {peak:F1} ms, release={foundRelease}, ready={foundReady}. " +
                    "Check the local Unity Profiler CPU Usage module and frame history. No ranking reported.");
                return;
            }

            using var tree = ProfilerDriver.GetHierarchyFrameDataView(slowest, 0,
                HierarchyFrameDataView.ViewModes.Default, HierarchyFrameDataView.columnDontSort, false);
            if (!tree.valid)
            {
                Debug.LogWarning("[Loading] No CPU hierarchy for the slowest frame.");
                return;
            }

            // AI: Aggregate self time across call paths without charging nested work to its parents.
            var costs = new Dictionary<string, double>();
            var pending = new Stack<int>();
            var children = new List<int>();
            pending.Push(tree.GetRootItemID());
            while (pending.Count > 0)
            {
                int item = pending.Pop();
                children.Clear();
                tree.GetItemChildren(item, children);
                foreach (int child in children)
                {
                    pending.Push(child);
                    string name = tree.GetItemName(child);
                    costs.TryGetValue(name, out double previous);
                    costs[name] = previous + tree.GetItemColumnDataAsSingle(child, HierarchyFrameDataView.columnSelfTime);
                }
            }

            var text = new StringBuilder($"[Loading] Slowest captured activation frame {slowest + 1}: {peak:F2} ms (activation gap {_gapMs:F2} ms). Main thread by self time:");
            foreach (var pair in costs.OrderByDescending(entry => entry.Value).Take(10))
            {
                text.AppendLine().Append($"{pair.Key}: {pair.Value:F2} ms");
            }
            Debug.Log(text.ToString());
        }
    }
}
#endif
