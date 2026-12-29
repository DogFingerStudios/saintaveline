// AI: LoadingHistory keeps per-machine load durations separate from player saves.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    [Serializable]
    public sealed class LoadingHistory
    {
        private const int _version = 2;
        private const int _capacity = 10;
        public int Version;
        public List<double> SceneLoading = new();
        public List<double> Navigation = new();
        public List<double> SceneActivation = new();
        public List<double> SessionCreation = new();
        public List<double> SessionRestore = new();

        public static string FilePath => Path.Combine(Application.persistentDataPath, "loading-history.json");

        public static LoadingHistory Read(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var history = JsonUtility.FromJson<LoadingHistory>(File.ReadAllText(path));
                    if (history?.Version == _version)
                    {
                        history.SceneLoading = Clean(history.SceneLoading);
                        history.Navigation = Clean(history.Navigation);
                        history.SceneActivation = Clean(history.SceneActivation);
                        history.SessionCreation = Clean(history.SessionCreation);
                        history.SessionRestore = Clean(history.SessionRestore);
                        return history;
                    }
                }
            }
            catch (Exception error) when (SaveCatalog.IsReadError(error))
            {
                Debug.LogWarning($"[Loading] Cannot read {path}. Using defaults. {error.Message}");
            }
            return new LoadingHistory { Version = _version };
        }

        private static List<double> Clean(List<double> samples)
        {
            samples ??= new List<double>();
            samples.RemoveAll(value => !(value > 0 && value < double.PositiveInfinity));
            if (samples.Count > _capacity)
            {
                samples.RemoveRange(0, samples.Count - _capacity);
            }
            return samples;
        }

        public static double Median(List<double> samples, double fallback)
        {
            if (samples.Count == 0)
            {
                return fallback;
            }
            var sorted = samples.ToArray();
            Array.Sort(sorted);
            int middle = sorted.Length / 2;
            return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
        }

        public string DescribeMedians(bool restoring)
        {
            var session = restoring ? SessionRestore : SessionCreation;
            return $"Medians (seconds): loading {FormatMedian(SceneLoading)}, " +
                $"activation and startup {FormatMedian(SceneActivation)}, navigation {FormatMedian(Navigation)}, session {FormatMedian(session)}.";
        }

        private static string FormatMedian(List<double> samples)
        {
            return samples.Count == 0 ? "unavailable" : Median(samples, 0).ToString("F6");
        }

        public void Record(string path, LoadingTimings timings)
        {
            Add(SceneLoading, timings.LoadSeconds);
            Add(Navigation, timings.NavigationSeconds);
            Add(SceneActivation, timings.ActivationSeconds);
            Add(timings.Restoring ? SessionRestore : SessionCreation, timings.SessionSeconds);
            try
            {
                AtomicFile.Write(path, JsonUtility.ToJson(this, true));
            }
            catch (Exception error)
            {
                // AI: A diagnostic write must never interrupt a successful load.
                Debug.LogWarning($"[Loading] Cannot save {path}. {error.Message}");
            }
        }

        private static void Add(List<double> samples, double seconds)
        {
            samples.Add(seconds);
            Clean(samples);
        }
    }
}
