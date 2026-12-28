// AI: GameTimeControllerEditor previews lighting, controls island time and saves or loads wildlife routines in Play Mode.
using SaintAveline.Shared;
using System.Collections.Generic;
using System.IO;
using SaintAveline;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEngine;
using Clock = SaintAveline.GameTimeController;

[CustomEditor(typeof(Clock))]
public sealed class GameTimeControllerEditor : Editor
{
    // AI: Keep the preview tied to the scene clock across Inspector selection changes.
    private static Clock _owner;
    private static GameClock _preview;
    private static EnvironmentController _environment;
    private static Material _sky;
    private static int _renderDepth;

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var clock = (Clock)target;
        if (!Application.isPlaying)
        {
            DrawPreview(clock);
            return;
        }
        if (!clock.isActiveAndEnabled || Clock.Instance != clock)
        {
            return;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Live clock", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Week {clock.CurrentWeek}, day {clock.CurrentDay}    {clock.CurrentHour:00}:{clock.CurrentMinute:00}");
        if (clock.TryGetComponent<SaintAveline.EnvironmentController>(out var environment))
        {
            EditorGUILayout.LabelField($"Elevation {environment.SolarElevation:F1}°    Direct light transmission {environment.DirectTransmission:P0}");
        }
        if (GUILayout.Button(clock.IsRunning ? "Pause time" : "Resume time"))
        {
            if (clock.IsRunning)
            {
                clock.PauseTime();
            }
            else
            {
                clock.ResumeTime();
            }
        }
        DrawTime(clock.CurrentHour * 60 + clock.CurrentMinute, clock.MinutesPerDay,
            clock.Sunrise, clock.Sunset, minute => Seek(clock, minute));
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Wildlife checkpoint", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Save routines"))
            {
                string path = EditorUtility.SaveFilePanel("Save wildlife routines", Application.persistentDataPath,
                    "wildlife-routines", "json");
                Checkpoint(path, file => File.WriteAllText(file, clock.CaptureRoutineCheckpoint()));
            }
            if (GUILayout.Button("Load routines"))
            {
                string path = EditorUtility.OpenFilePanel("Load wildlife routines", Application.persistentDataPath, "json");
                Checkpoint(path, file => clock.RestoreRoutineCheckpoint(File.ReadAllText(file)));
            }
        }
    }

    private static void Checkpoint(string path, System.Action<string> operation)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }
        try
        {
            operation(path);
        }
        catch (System.Exception error)
        {
            Debug.LogError($"[Wildlife] Could not process {path}. {error.Message}");
        }
    }

    private static void DrawTime(int current, int length, int sunrise, int sunset, System.Action<int> seek)
    {
        EditorGUI.BeginChangeCheck();
        int minute = EditorGUILayout.IntSlider(current, 0, length - 1);
        if (EditorGUI.EndChangeCheck())
        {
            seek(minute);
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Sunrise"))
            {
                seek(sunrise);
            }
            if (GUILayout.Button("Noon"))
            {
                seek((sunrise + sunset) / 2);
            }
            if (GUILayout.Button("Sunset"))
            {
                seek(sunset);
            }
            if (GUILayout.Button("Midnight"))
            {
                seek(0);
            }
        }
    }

    private static void Seek(Clock clock, int minute)
    {
        clock.PauseTime();
        clock.SetTime(minute / 60, minute % 60);
    }

    private static void DrawPreview(Clock clock)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Edit Mode Preview", EditorStyles.boldLabel);
        if (!clock.isActiveAndEnabled || clock.gameObject.scene != SceneManager.GetActiveScene() ||
            PrefabStageUtility.GetCurrentPrefabStage() != null || EditorApplication.isPlayingOrWillChangePlaymode ||
            !clock.TryGetComponent<EnvironmentController>(out var environment) || !environment.CanPreview)
        {
            if (_owner == clock)
            {
                StopPreview();
            }
            EditorGUILayout.HelpBox("Select an active scene clock with an enabled Environment Controller, sun and sky shader.", UnityEditor.MessageType.Info);
            return;
        }

        bool active = _owner == clock;
        bool enabled = EditorGUILayout.Toggle("Enable Preview", active);
        if (!enabled)
        {
            if (active)
            {
                StopPreview();
            }
            return;
        }

        if (!active || _environment != environment || !_sky || _sky.shader != environment.PreviewShader)
        {
            StopPreview();
            _owner = clock;
            _environment = environment;
            _preview = clock.CreateClock();
            _sky = new Material(environment.PreviewShader)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            RenderPipelineManager.beginContextRendering += BeginRender;
            RenderPipelineManager.endContextRendering += EndRender;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += ValidatePreview;
            AssemblyReloadEvents.beforeAssemblyReload += StopPreview;
            SceneView.RepaintAll();
        }
        else if (GUI.changed)
        {
            int previous = (int)_preview.MinuteOfDay;
            _preview = clock.CreateClock();
            _preview.SetMinute(Mathf.Min(previous, _preview.MinutesPerDay - 1));
            SceneView.RepaintAll();
        }

        int minute = (int)_preview.MinuteOfDay;
        EditorGUILayout.LabelField($"Preview time   {minute / 60:00}:{minute % 60:00}");
        DrawTime(minute, _preview.MinutesPerDay, _preview.Sunrise, _preview.Sunset, SeekPreview);
        if (GUILayout.Button("Reset Preview"))
        {
            _preview = clock.CreateClock();
            SceneView.RepaintAll();
        }
        EditorGUILayout.HelpBox("Enable Scene Lighting and Skybox in the Scene view. Reset returns to the configured start time.", UnityEditor.MessageType.Info);
    }

    private static void SeekPreview(int minute)
    {
        _preview.SetMinute(minute);
        SceneView.RepaintAll();
    }

    // AI: URP reads ambient colors before the first camera callback. Scope changes to the Scene view render.
    private static void BeginRender(ScriptableRenderContext context, List<Camera> cameras)
    {
        if (_renderDepth > 0)
        {
            _renderDepth++;
            return;
        }
        if (cameras.Count != 1 || cameras[0].cameraType != CameraType.SceneView ||
            !_environment || !_environment.CanPreview || !_sky ||
            _environment.gameObject.scene != SceneManager.GetActiveScene() ||
            PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            return;
        }
        _renderDepth = 1;
        try
        {
            _environment.BeginPreview(_preview, _sky);
        }
        catch
        {
            StopPreview();
            throw;
        }
    }

    private static void EndRender(ScriptableRenderContext context, List<Camera> cameras)
    {
        if (_renderDepth > 0 && --_renderDepth == 0 && _environment)
        {
            _environment.EndPreview();
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        StopPreview();
    }

    private static void ValidatePreview()
    {
        if (!_owner || !_owner.isActiveAndEnabled || !_environment || !_environment.CanPreview ||
            _owner.gameObject.scene != SceneManager.GetActiveScene())
        {
            StopPreview();
        }
    }

    private static void StopPreview()
    {
        if (_preview == null)
        {
            return;
        }
        RenderPipelineManager.beginContextRendering -= BeginRender;
        RenderPipelineManager.endContextRendering -= EndRender;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.update -= ValidatePreview;
        AssemblyReloadEvents.beforeAssemblyReload -= StopPreview;
        if (_environment)
        {
            _environment.EndPreview();
        }
        _renderDepth = 0;
        _preview = null;
        _owner = null;
        _environment = null;
        DestroyImmediate(_sky);
        _sky = null;
        SceneView.RepaintAll();
    }
}
