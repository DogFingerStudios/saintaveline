// AI: ActivityInspector shows awareness, transition timing, decision counts, habitat preferences, needs, decisions, grazing steps, damage, live group counts, destinations and individual progress in the Unity Editor.
#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.Entities;
using UnityEditor;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public abstract class ActivityInspector : Editor
    {
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private readonly Dictionary<DecisionReason, int> _reasons = new Dictionary<DecisionReason, int>();
        private readonly Dictionary<string, int> _destinations = new Dictionary<string, int>();
        private readonly List<(int Slot, string Text)> _members = new List<(int, string)>();
        private int _hits;
        private int _struck;
        protected virtual string HitLabel => "Hits";
        private double _refresh;
        private int _index;
        private Entity _last;

        public override bool RequiresConstantRepaint()
        {
            return Application.isPlaying;
        }

        protected static void Explain(ActivityDecision policy)
        {
            if (policy.Choices == HabitatUse.None && !policy.FlightOnly)
            {
                EditorGUILayout.HelpBox("No permitted activity. Enable the requested action or select Automatic with an allowed action.", MessageType.Warning);
            }
        }

        protected static string Site(EntityManager manager, Entity site)
        {
            return manager.Exists(site) && manager.HasComponent<HabitatLabel>(site)
                ? manager.GetComponentData<HabitatLabel>(site).Name.ToString() : "None";
        }

        protected static bool Live(out EntityManager manager)
        {
            var world = World.DefaultGameObjectInjectionWorld;
            bool live = Application.isPlaying && world != null && world.IsCreated;
            manager = live ? world.EntityManager : default;
            return live;
        }

        protected static string Progress(EntityManager manager, Entity id, string normal)
        {
            var threat = manager.GetComponentData<AnimalThreat>(id);
            return threat.Active || threat.Awareness > 0 ? threat.Status : normal;
        }

        protected void Report(int slot, string activity, string destination, string individual, in AnimalNeeds needs, in AnimalDamage damage)
        {
            _hits += damage.Hits;
            _struck += damage.Hits > 0 ? 1 : 0;
            _reasons.TryGetValue(needs.Reason, out int decisions);
            _reasons[needs.Reason] = decisions + 1;
            _counts.TryGetValue(activity, out int count);
            _counts[activity] = count + 1;
            _destinations.TryGetValue(destination, out int visitors);
            _destinations[destination] = visitors + 1;
            string health = damage.MaxHealth > 0 ? $"   Health {damage.Remaining:0.##}/{damage.MaxHealth:0.##}" : "";
            _members.Add((slot, $"Member {slot + 1} — {activity}\nDestination — {destination}\nOverride — {individual}\nDecision — {needs.Reason}" +
                $"\nHunger {needs.Hunger:P0}   Thirst {needs.Thirst:P0}   Fatigue {needs.Fatigue:P0}\nHits {damage.Hits}   Damage {damage.Total:0.##}{health}"));
        }

        protected abstract void ReadMembers(EntityManager manager, Entity owner);

        private static string TimeLabel(int minute) => $"{minute / 60:00}:{minute % 60:00}";

        private static void ScheduleStatus(in SchedulePlan plan)
        {
            if (!plan.Enabled)
            {
                return;
            }
            var clock = AnimalScheduleSystem.Clock;
            var asset = plan.Asset.Value;
            if (!asset || clock == null)
            {
                EditorGUILayout.HelpBox(!asset ? "Assign a species or group schedule." : "Waiting for the game clock.", MessageType.Warning);
                return;
            }
            int now = (int)clock.MinuteOfDay;
            var window = plan.Window;
            EditorGUILayout.LabelField("Schedule", asset.name);
            EditorGUILayout.LabelField("Game time", TimeLabel(now));
            if (window.Current == HabitatUse.None)
            {
                EditorGUILayout.HelpBox("No permitted schedule entries.", MessageType.Warning);
                return;
            }
            EditorGUILayout.LabelField("Scheduled activity", window.Current.ToString());
            if (window.PreferredHabitat != HabitatKind.Any)
            {
                EditorGUILayout.LabelField("Preferred habitat", window.PreferredHabitat.ToString());
            }
            int next = (now + window.MinutesLeft) % clock.MinutesPerDay;
            string day = next <= now ? " tomorrow" : "";
            string target = window.NextHabitat == HabitatKind.Any ? "" : $" ({window.NextHabitat})";
            EditorGUILayout.LabelField("Next transition", $"{window.Next}{target} at {TimeLabel(next)}{day}", EditorStyles.wordWrappedLabel);
            float seconds = AnimalScheduleSystem.SecondsUntil?.Invoke(window.MinutesLeft) ?? float.NaN;
            string eta = float.IsPositiveInfinity(seconds) ? "clock paused" :
                float.IsNaN(seconds) ? "clock rate unavailable" : $"{seconds:F0} simulation seconds";
            EditorGUILayout.LabelField("Time remaining", $"{window.MinutesLeft} game min, {eta}", EditorStyles.wordWrappedLabel);
        }

        protected virtual void ShowHits(EntityManager manager, Entity owner, int hits, int struck, int count)
        {
            var losses = PopulationLosses.Read(manager, owner);
            if (manager.HasComponent<AnimalGroup>(owner))
            {
                var configured = manager.GetComponentData<AnimalGroup>(owner).Population.Count;
                EditorGUILayout.LabelField("Survivors", $"{count} of {configured}   Deaths {losses.Deaths}");
            }
            EditorGUILayout.LabelField(HitLabel, $"{hits + losses.Damage.Hits} hits on {struck + losses.Deaths} animals");
        }

        protected void Status(EntityManager manager, Entity owner)
        {
            if (!manager.Exists(owner))
            {
                return;
            }
            if (manager.HasComponent<AnimalGroup>(owner))
            {
                ScheduleStatus(manager.GetComponentData<AnimalGroup>(owner).Plan);
            }
            if (_last != owner || EditorApplication.timeSinceStartup >= _refresh)
            {
                _refresh = EditorApplication.timeSinceStartup + 0.4;
                _last = owner;
                _reasons.Clear();
                _counts.Clear();
                _destinations.Clear();
                _members.Clear();
                _hits = 0;
                _struck = 0;
                ReadMembers(manager, owner);
                _members.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Current Activity", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Members", _members.Count.ToString());
            ShowHits(manager, owner, _hits, _struck, _members.Count);
            foreach (var pair in _counts)
            {
                EditorGUILayout.LabelField($"{pair.Value}  {pair.Key}", EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.LabelField("Decision reasons", EditorStyles.boldLabel);
            foreach (var pair in _reasons)
            {
                EditorGUILayout.LabelField($"{pair.Value}  {pair.Key}", EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.LabelField("Destinations", EditorStyles.boldLabel);
            foreach (var pair in _destinations)
            {
                EditorGUILayout.LabelField($"{pair.Value}  {pair.Key}", EditorStyles.wordWrappedLabel);
            }
            if (_members.Count > 0)
            {
                _index = EditorGUILayout.IntSlider("Inspect member", Mathf.Clamp(_index, 1, _members.Count), 1, _members.Count);
                EditorGUILayout.HelpBox(_members[_index - 1].Text, MessageType.Info);
            }
        }
    }

    public abstract class GroundActivityInspector : ActivityInspector
    {
        [System.Flags]
        private enum GroundPermissions
        {
            None = 0,
            Feed = HabitatUse.Feed,
            Rest = HabitatUse.Rest,
            Sleep = HabitatUse.Sleep,
            Drink = HabitatUse.Drink
        }

        protected void DrawControls()
        {
            var mask = serializedObject.FindProperty("_activities");
            var command = serializedObject.FindProperty("_activity");
            var allowed = (GroundPermissions)EditorGUILayout.EnumFlagsField("Allowed Activities",
                (GroundPermissions)(mask.intValue & (int)ActivityDecision.Ground));
            mask.intValue = (int)allowed & (int)ActivityDecision.Ground;
            EditorGUILayout.PropertyField(command);
            Explain(ActivityDecision.ForGround((HabitatUse)mask.intValue, (GroundActivity)command.intValue));
        }

        protected void ReadAnimal(EntityManager manager, GroundAnimal animal)
        {
            Entity id = animal.MemberEntity;
            if (!manager.Exists(id))
            {
                return;
            }
            var claim = manager.GetComponentData<HabitatReservation>(id);
            var traveler = manager.GetComponentObject<GroundTraveler>(id);
            string progress = traveler.Traveling && claim.Open ? "Grazing step" :
                traveler.CurrentActivity != HabitatUse.None ? traveler.CurrentActivity.ToString() :
                traveler.Traveling ? "Traveling" :
                claim.Open && claim.Site != Entity.Null ? "Standing up" : "Waiting — " + (traveler.WaitingReason ?? "Looking for a site");
            Report(manager.GetComponentData<Animal>(id).Slot, Progress(manager, id, progress), Site(manager, claim.Site),
                traveler.ActivityOverride?.ToString() ?? "None", manager.GetComponentData<AnimalNeeds>(id),
                manager.GetComponentData<AnimalDamage>(id));
        }
    }

    [CustomEditor(typeof(HerdAuthoring))]
    public sealed class HerdInspector : GroundActivityInspector
    {
        protected override string HitLabel => "Herd hits";

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawControls();
            DrawPropertiesExcluding(serializedObject, "_activities", "_activity");
            serializedObject.ApplyModifiedProperties();
            if (Live(out var manager))
            {
                Status(manager, ((HerdAuthoring)target).Owner);
            }
        }

        protected override void ReadMembers(EntityManager manager, Entity owner)
        {
            foreach (Transform child in ((HerdAuthoring)target).transform)
            {
                if (child.TryGetComponent<GroundAnimal>(out var animal))
                {
                    ReadAnimal(manager, animal);
                }
            }
        }
    }

    [CustomEditor(typeof(GroundAnimal))]
    public sealed class GroundAnimalInspector : GroundActivityInspector
    {
        public override void OnInspectorGUI()
        {
            var animal = (GroundAnimal)target;
            serializedObject.Update();
            var herd = animal.transform.parent ? animal.transform.parent.GetComponent<HerdAuthoring>() : null;
            var individual = serializedObject.FindProperty("_overrideActivities");
            if (herd)
            {
                EditorGUILayout.PropertyField(individual, new GUIContent("Override Activity"));
            }
            if (!herd || individual.boolValue)
            {
                DrawControls();
                if (herd && serializedObject.FindProperty("_activity").intValue == (int)GroundActivity.Scheduled)
                {
                    EditorGUILayout.HelpBox("Scheduled follows the herd command. Set Scheduled on the herd to run its routine.", MessageType.Info);
                }
            }
            DrawPropertiesExcluding(serializedObject, "_activities", "_activity", "_overrideActivities");
            serializedObject.ApplyModifiedProperties();
            if (Live(out var manager))
            {
                Status(manager, animal.MemberEntity);
            }
        }

        protected override void ReadMembers(EntityManager manager, Entity owner)
        {
            ReadAnimal(manager, (GroundAnimal)target);
        }
    }
}
#endif
