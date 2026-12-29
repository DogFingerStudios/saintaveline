// AI: LoadingBenchmark compares one disabled subsystem per Editor load using disposable scene copies.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SaintAveline.Persistence;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaintAveline.UI
{
    [InitializeOnLoad]
    internal sealed class LoadingBenchmark : SceneLoader.GameLoad
    {
        private const string _command = "Tools/Saint Aveline/Benchmark Game Loading";
        private const string _folderKey = "SaintAveline.LoadBenchmark.Folder";
        private const string _prefix = "Assets/LoadBenchmark_";
        private static LoadingBenchmark _suite;
        private readonly string _source;
        private readonly string _path;
        private readonly Queue<LoadingBenchmarkCase> _cases;
        private readonly StringBuilder _results = new("[Loading] Benchmark results in seconds. Positive delta means faster than baseline.");
        private string _label;
        private double? _baseline;
        private bool _returning = true;

        static LoadingBenchmark()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    Cleanup();
                }
            };
        }

        [MenuItem(_command, true)]
        private static bool Available()
        {
            return EditorApplication.isPlaying && !EditorApplication.isPaused && _suite == null &&
                string.IsNullOrEmpty(SessionState.GetString(_folderKey, "")) &&
                !SceneLoader.IsLoading && SceneManager.GetActiveScene().name == "MainMenu";
        }

        [MenuItem(_command)]
        private static void Run()
        {
            var menu = UnityEngine.Object.FindFirstObjectByType<MainMenuController>();
            if (!menu || !Available())
            {
                return;
            }
            try
            {
                _suite = new LoadingBenchmark();
                MenuReady(menu);
            }
            catch (Exception error)
            {
                Abort(error.Message);
            }
        }

        private LoadingBenchmark()
        {
            _source = File.ReadAllText("Assets/_Game/Scenes/Game.unity");
            _cases = new Queue<LoadingBenchmarkCase>(LoadingBenchmarkCase.Create(_source,
                AssetDatabase.AssetPathToGUID("Assets/_Game/Environment/Wildlife/Movement/Ground/GroundNavigationSurface.cs"),
                AssetDatabase.AssetPathToGUID("Assets/_Game/Environment/SettlementDetail.cs")));
            string guid = AssetDatabase.CreateFolder("Assets", "LoadBenchmark_" + Guid.NewGuid().ToString("N"));
            string folder = AssetDatabase.GUIDToAssetPath(guid);
            if (!folder.StartsWith(_prefix, StringComparison.Ordinal))
            {
                throw new IOException("Cannot create temporary benchmark folder.");
            }
            SessionState.SetString(_folderKey, guid);
            _path = folder + "/Game.unity";
        }

        internal static void MenuReady(MainMenuController menu)
        {
            if (_suite == null || !_suite._returning)
            {
                return;
            }
            _suite._returning = false;
            if (_suite._cases.Count == 0)
            {
                Debug.Log(_suite._results.ToString());
                Cleanup();
                return;
            }
            try
            {
                var trial = _suite._cases.Dequeue();
                string copy = trial.Prepare(_suite._source, out int changed);
                _suite._label = trial.Name;
                File.WriteAllText(_suite._path, copy);
                AssetDatabase.ImportAsset(_suite._path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                Debug.Log($"[Loading] Benchmark {trial.Name}: {changed} flags disabled.");
                menu.StartBenchmark(_suite, Abort);
            }
            catch (Exception error)
            {
                Abort(error.Message);
            }
        }

        internal override LoadingCpuCapture StartCapture() => null;

        internal override AsyncOperation Load()
        {
            return EditorSceneManager.LoadSceneAsyncInPlayMode(_path, new LoadSceneParameters(LoadSceneMode.Single));
        }

        internal override void Record(LoadingHistory history, LoadingTimings timings)
        {
            double activation = timings.ActivationSeconds + timings.SessionSeconds;
            _baseline ??= timings.StartupSeconds;
            string row = $"{_label}: scene {timings.LoadSeconds:F3}, activation {activation:F3}, " +
                $"navigation {timings.NavigationSeconds:F3}, startup {timings.StartupSeconds:F3}, " +
                $"activation gap {timings.ActivationFrameGap:F3}, navigation gap {timings.NavigationFrameGap:F3}, " +
                $"delta {_baseline.Value - timings.StartupSeconds:+0.000;-0.000;0.000}";
            _results.AppendLine().Append(row);
            Debug.Log("[Loading] Benchmark " + row);
            _returning = true;
            SceneManager.LoadScene("MainMenu");
        }

        internal override void Failed()
        {
            // AI: Wait until the temporary scene has unloaded before removing its asset.
            _suite = null;
            Debug.LogWarning("[Loading] Benchmark interrupted. Stop Play Mode to clean up the temporary scene.");
        }

        private static void Abort(string reason)
        {
            Debug.LogWarning($"[Loading] Benchmark stopped. {reason}");
            Cleanup();
        }

        private static void Cleanup()
        {
            _suite = null;
            string guid = SessionState.GetString(_folderKey, "");
            if (string.IsNullOrEmpty(guid))
            {
                return;
            }
            string folder = AssetDatabase.GUIDToAssetPath(guid);
            if (folder.StartsWith(_prefix, StringComparison.Ordinal))
            {
                AssetDatabase.DeleteAsset(folder + "/Game.unity");
                if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length == 0)
                {
                    AssetDatabase.DeleteAsset(folder);
                }
            }
            SessionState.EraseString(_folderKey);
        }
    }
}
#endif
