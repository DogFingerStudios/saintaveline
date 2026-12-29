// AI: LoadingCpuCapture ranks main-thread CPU markers for one activation in the Unity Editor.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace SaintAveline.UI
{
    internal sealed class LoadingCpuCapture : IDisposable
    {
        private const string _menu = "Tools/Saint Aveline/Profile Next Game Load";
        private const string _key = "SaintAveline.ProfileNextLoad";
        private readonly bool _ownsRecording;
        private int _first = -1;

        [MenuItem(_menu)]
        private static void Arm()
        {
            SessionState.SetBool(_key, true);
            Debug.Log("[Loading] CPU profiling armed for the next gameplay transition in Play Mode.");
        }

        private LoadingCpuCapture()
        {
            _ownsRecording = !ProfilerDriver.enabled;
            if (_ownsRecording)
            {
                ProfilerDriver.enabled = true;
            }
        }

        internal static LoadingCpuCapture Start()
        {
            if (!SessionState.GetBool(_key, false))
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
            try
            {
                _first = ProfilerDriver.lastFrameIndex + 1;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Loading] Could not locate activation frame. {error.Message}");
            }
        }

        public void Dispose()
        {
            try
            {
                if (_ownsRecording)
                {
                    ProfilerDriver.enabled = false;
                }
                if (_first >= 0)
                {
                    Report();
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Loading] CPU profile unavailable. {error.Message}");
            }
        }

        private void Report()
        {
            int first = Math.Max(_first, ProfilerDriver.firstFrameIndex);
            int last = ProfilerDriver.lastFrameIndex;
            if (first > _first)
            {
                Debug.LogWarning("[Loading] Older frames expired. Ranking only the retained activation frames.");
            }
            int slowest = -1;
            float peak = 0;
            for (int i = first; i <= last; i++)
            {
                using var frame = ProfilerDriver.GetRawFrameDataView(i, 0);
                if (frame.valid && frame.frameTimeMs > peak)
                {
                    peak = frame.frameTimeMs;
                    slowest = i;
                }
            }
            if (slowest < 0)
            {
                Debug.LogWarning("[Loading] No CPU frames available. Enable CPU Usage in the Unity Profiler and retry.");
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

            var text = new StringBuilder($"[Loading] Slowest captured activation frame {slowest + 1}: {peak:F2} ms. Main thread by self time:");
            foreach (var pair in costs.OrderByDescending(entry => entry.Value).Take(10))
            {
                text.AppendLine().Append($"{pair.Key}: {pair.Value:F2} ms");
            }
            Debug.Log(text.ToString());
        }
    }
}
#endif
