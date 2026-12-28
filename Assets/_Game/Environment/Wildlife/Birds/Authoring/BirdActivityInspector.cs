// AI: BirdActivityInspector reports route decisions, individual needs and edits scheduled and manual flock commands outside play and live ECS commands during play.
#if UNITY_EDITOR
using System.Collections.Generic;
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
        private int _hits;
        private int _struck;
        private readonly Dictionary<Entity, (HabitatReservation Claim, string Site, string Reason)> _routes = new();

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
                if (manager.HasComponent<FlockDispersal>(_owner))
                {
                    var route = manager.GetComponentData<FlockRoute>(_owner);
                    var phase = manager.GetComponentData<FlockDispersal>(_owner).Phase;
                    int count = route.Dispersed ? manager.GetBuffer<FlockPart>(_owner, true).Length : 1;
                    EditorGUILayout.LabelField("Flock groups", $"{count} — {phase}" + (route.Draining ? " (finishing visits)" : ""));
                }
                Status(manager, _owner);
                EditorGUILayout.LabelField("Flock hits", $"{_hits} hits on {_struck} birds");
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

        private static string RouteReason(in BirdHabitatPlan plan, in FlockRoute route, in HabitatReservation claim)
        {
            if (route.Draining)
            {
                return "Finishing visits";
            }
            if (plan.Serving != HabitatUse.None)
            {
                return $"Critical need — {plan.Serving}";
            }
            if (plan.Early != HabitatUse.None)
            {
                return $"Early departure — {plan.Early}";
            }
            if (plan.Phase == DispersalPhase.Gathering && !claim.Open)
            {
                return "Gathering";
            }
            return claim.Open ? "" : "Waiting for departure";
        }

        protected override void ReadMembers(EntityManager manager, Entity owner)
        {
            var group = manager.GetComponentData<AnimalGroup>(owner);
            var area = manager.GetComponentData<BirdSpawner>(owner);
            _routes.Clear();
            _hits = 0;
            _struck = 0;
            using var query = manager.CreateEntityQuery(typeof(Animal), typeof(BirdIntent), typeof(LocalTransform));
            using var birds = query.ToEntityArray(Allocator.Temp);
            foreach (var id in birds)
            {
                var bird = manager.GetComponentData<Animal>(id);
                if (bird.Population != owner)
                {
                    continue;
                }
                if (!_routes.TryGetValue(bird.Group, out var destination))
                {
                    var route = manager.GetComponentData<FlockRoute>(bird.Group);
                    var reservation = manager.GetComponentData<HabitatReservation>(bird.Group);
                    string label = reservation.Managed ? Site(manager, reservation.Site) : "Local flight area";
                    string waiting = group.Uses == HabitatUse.None ? "No permitted activity" : null;
                    if (reservation.Managed && reservation.Site == Entity.Null && waiting == null)
                    {
                        var registry = manager.World.GetExistingSystemManaged<HabitatRegistrySystem>();
                        waiting = registry?.Explain(group.Search(area.Center, route.Count)) ?? "Loading habitats";
                    }
                    if (reservation.Managed && reservation.Site != Entity.Null)
                    {
                        string reasonLabel = RouteReason(manager.GetComponentData<BirdHabitatPlan>(bird.Group), route, reservation);
                        if (reasonLabel.Length > 0)
                        {
                            label += $" ({reasonLabel})";
                        }
                    }
                    destination = (reservation, route.Dispersed ? $"Group {route.Index + 1} — {label}" : label, waiting);
                    _routes.Add(bird.Group, destination);
                }
                var (claim, site, reason) = destination;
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
                var damage = manager.GetComponentData<AnimalDamage>(id);
                _hits += damage.Hits;
                _struck += damage.Hits > 0 ? 1 : 0;
                Report(bird.Slot, Progress(manager, id, progress), site, individual, manager.GetComponentData<AnimalNeeds>(id),
                    $"\nHits {damage.Hits}   Damage {damage.Total:0.##}");
            }
        }
    }
}
#endif
