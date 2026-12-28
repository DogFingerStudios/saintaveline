// AI: ScheduleEntryDrawer shows only the time controls that apply to each schedule entry.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [CustomPropertyDrawer(typeof(ScheduleEntry))]
    internal sealed class ScheduleEntryDrawer : PropertyDrawer
    {
        private static float Line => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var reference = (ScheduleTime)property.FindPropertyRelative(nameof(ScheduleEntry.Reference)).intValue;
            int extra = reference switch
            {
                ScheduleTime.Fixed => 2,
                ScheduleTime.Daylight => 1,
                _ => 0
            };
            return property.isExpanded ? (6 + extra) * Line : Line;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var row = position;
            row.height = EditorGUIUtility.singleLineHeight;
            SerializedProperty Field(string name) => property.FindPropertyRelative(name);
            var reference = (ScheduleTime)Field(nameof(ScheduleEntry.Reference)).intValue;
            var activity = (ScheduleActivity)Field(nameof(ScheduleEntry.Activity)).intValue;
            int offset = Field(nameof(ScheduleEntry.OffsetMinutes)).intValue;
            string time = reference switch
            {
                ScheduleTime.Fixed => $"{Field(nameof(ScheduleEntry.Hour)).intValue:00}:{Field(nameof(ScheduleEntry.Minute)).intValue:00}",
                ScheduleTime.Daylight => $"{Field(nameof(ScheduleEntry.DaylightPercent)).intValue}% daylight",
                _ => reference.ToString()
            };
            string shift = offset == 0 ? "" : $" {offset:+0;-0} min";
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, $"{time}{shift}   {activity}", true);
            if (property.isExpanded)
            {
                void Draw(string name)
                {
                    row.y += Line;
                    EditorGUI.PropertyField(row, Field(name));
                }
                Draw(nameof(ScheduleEntry.Reference));
                switch (reference)
                {
                    case ScheduleTime.Fixed:
                        Draw(nameof(ScheduleEntry.Hour));
                        Draw(nameof(ScheduleEntry.Minute));
                        break;
                    case ScheduleTime.Daylight:
                        Draw(nameof(ScheduleEntry.DaylightPercent));
                        break;
                }
                Draw(nameof(ScheduleEntry.OffsetMinutes));
                Draw(nameof(ScheduleEntry.Activity));
                Draw(nameof(ScheduleEntry.ShelterPreference));
                Draw(nameof(ScheduleEntry.MinimumStaySeconds));
            }
            EditorGUI.EndProperty();
        }
    }
}
#endif
