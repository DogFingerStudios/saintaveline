// AI: BirdActivityInspector edits scheduled and manual flock commands outside play and live ECS commands during play.
#if UNITY_EDITOR
using SaintAveline.Wildlife;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

namespace SaintAveline.Birds
{
    [CustomEditor(typeof(BirdSpawnerAuthoring))]
    public sealed class BirdActivityInspector : ActivityInspector
    {
        private Entity _owner;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var command = serializedObject.FindProperty("_visits.Activity");
            var mask = serializedObject.FindProperty("_allowedActivities");
            bool playing = Live(out var manager);
            if (!playing)
            {
                _owner = Entity.Null;
            }
            if (playing && (!manager.Exists(_owner) || !manager.HasComponent<BirdSpawner>(_owner)))
            {
                _owner = FindOwner(manager);
            }
            bool active = playing && manager.Exists(_owner);
            var group = active ? manager.GetComponentData<AnimalGroup>(_owner) : default;
            var allowed = active ? group.Decision.Allowed : (HabitatUse)mask.intValue;
            var activity = active ? (group.Plan.Enabled ? BirdActivity.Scheduled : group.Decision.FlightOnly ? BirdActivity.FlightOnly :
                BirdIntent.Command(group.Decision.Command)) : (BirdActivity)command.intValue;
            using (new EditorGUI.DisabledScope(playing && !active))
            {
                EditorGUI.BeginChangeCheck();
                allowed = (HabitatUse)EditorGUILayout.EnumFlagsField("Allowed Activities", allowed);
                activity = (BirdActivity)EditorGUILayout.EnumPopup("Activity", activity);
                var policy = BirdIntent.Policy(activity, allowed);
                Explain(policy);
                if (EditorGUI.EndChangeCheck())
                {
                    if (active)
                    {
                        group.Plan.Select(activity == BirdActivity.Scheduled);
                        group.Decision = policy;
                        manager.SetComponentData(_owner, group);
                    }
                    else
                    {
                        mask.intValue = (int)allowed;
                        command.intValue = (int)activity;
                    }
                }
            }
            if (playing)
            {
                EditorGUILayout.HelpBox(active ? "Live commands reset when Play Mode ends." :
                    "No unique active flock found. Check the spawner, SubScene, position and seed.", MessageType.Info);
            }
            DrawPropertiesExcluding(serializedObject, "_allowedActivities");
            serializedObject.ApplyModifiedProperties();
            if (active)
            {
                Status(manager, _owner);
            }
        }

        private Entity FindOwner(EntityManager manager)
        {
            using var query = manager.CreateEntityQuery(typeof(BirdSpawner), typeof(AnimalGroup));
            using var owners = query.ToEntityArray(Allocator.Temp);
            var found = Entity.Null;
            var source = (BirdSpawnerAuthoring)target;
            foreach (var owner in owners)
            {
                var area = manager.GetComponentData<BirdSpawner>(owner);
                if (area.Species.Value == serializedObject.FindProperty("_species").objectReferenceValue &&
                    area.Seed == serializedObject.FindProperty("_seed").intValue &&
                    Vector3.Distance(area.Center, source.transform.position) < 0.01f)
                {
                    if (found != Entity.Null)
                    {
                        return Entity.Null;
                    }
                    found = owner;
                }
            }
            return found;
        }

        protected override void ReadMembers(EntityManager manager, Entity owner)
        {
            var group = manager.GetComponentData<AnimalGroup>(owner);
            var claim = manager.GetComponentData<HabitatReservation>(owner);
            var area = manager.GetComponentData<BirdSpawner>(owner);
            string site = claim.Managed ? Site(manager, claim.Site) : "Local flight area";
            string reason = group.Uses == HabitatUse.None ? "No permitted activity" : null;
            if (claim.Managed && claim.Site == Entity.Null && reason == null)
            {
                var registry = manager.World.GetExistingSystemManaged<HabitatRegistrySystem>();
                reason = registry?.Explain(group.Search(area.Center, area.Count)) ?? "Loading habitats";
            }
            using var query = manager.CreateEntityQuery(typeof(Animal), typeof(BirdIntent), typeof(LocalTransform));
            using var birds = query.ToEntityArray(Allocator.Temp);
            foreach (var id in birds)
            {
                var bird = manager.GetComponentData<Animal>(id);
                if (bird.Population != owner)
                {
                    continue;
                }
                var intent = manager.GetComponentData<BirdIntent>(id);
                string individual = intent.State.HasRequest ? intent.State.Pending.Use.ToString() :
                    intent.IndividualVisit ? intent.State.Current.Use.ToString() : "None";
                string progress;
                if (manager.IsComponentEnabled<BirdDeparture>(id))
                {
                    progress = "Taking off";
                }
                else if (manager.IsComponentEnabled<BirdApproach>(id))
                {
                    progress = "Landing";
                }
                else if (intent.State.Active)
                {
                    progress = intent.State.Current.Use.ToString();
                }
                else if (group.Decision.FlightOnly && !intent.State.HasRequest)
                {
                    progress = "Flying";
                }
                else if (intent.State.HasRequest && claim.Managed &&
                    (intent.State.Pending.Use & claim.Area.Activities) == 0)
                {
                    progress = "Waiting — requested habitat";
                }
                else if (reason != null)
                {
                    progress = "Waiting — " + reason;
                }
                else if (!claim.Contains(manager.GetComponentData<LocalTransform>(id).Position))
                {
                    progress = "Traveling";
                }
                else if (intent.LandingBlocked)
                {
                    progress = "Waiting — no clear landing spot";
                }
                else
                {
                    progress = area.Visits.Surfaces.value == 0 ? "Waiting — no landing layers" : "Flying near site";
                }
                Report(bird.Slot, progress, site, individual);
            }
        }
    }
}
#endif
