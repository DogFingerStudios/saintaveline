using UnityEditor;
using UnityEngine;
using Clock = SaintAveline.GameTimeController;

[CustomEditor(typeof(Clock))]
public sealed class GameTimeControllerEditor : Editor
{
    public override bool RequiresConstantRepaint() => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var clock = (Clock)target;
        if (!Application.isPlaying || !clock.isActiveAndEnabled || Clock.Instance != clock)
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
        EditorGUI.BeginChangeCheck();
        int minute = EditorGUILayout.IntSlider(clock.CurrentHour * 60 + clock.CurrentMinute, 0, clock.MinutesPerDay - 1);
        if (EditorGUI.EndChangeCheck())
        {
            Seek(clock, minute);
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Sunrise"))
            {
                Seek(clock, clock.Sunrise);
            }
            if (GUILayout.Button("Noon"))
            {
                Seek(clock, (clock.Sunrise + clock.Sunset) / 2);
            }
            if (GUILayout.Button("Sunset"))
            {
                Seek(clock, clock.Sunset);
            }
            if (GUILayout.Button("Midnight"))
            {
                Seek(clock, 0);
            }
        }
    }

    private static void Seek(Clock clock, int minute)
    {
        clock.PauseTime();
        clock.SetTime(minute / 60, minute % 60);
    }
}
