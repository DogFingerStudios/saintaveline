// AI: Control each test population’s senses and activities and display footstep ranges, individual awareness, hitboxes and detection ranges.
using System.Collections.Generic;
using SaintAveline.Birds;
using SaintAveline.Wildlife;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Testing
{
    public sealed partial class WildlifeRange
    {
        private abstract class RangeGroup
        {
            protected readonly AnimalGroup _initial;
            public Entity Owner { get; protected set; }
            public readonly string Name;
            private readonly int _maximum;
            public virtual int Limit(EntityManager manager, IReadOnlyList<RangeGroup> groups) => _maximum;

            protected RangeGroup(EntityManager manager, Entity owner, int maximum)
            {
                Owner = owner;
                _initial = manager.GetComponentData<AnimalGroup>(owner);
                Name = _initial.Species.Value.name;
                _maximum = maximum;
            }

            public virtual string Details => string.Empty;
            public abstract void DrawCommands(EntityManager manager, AnimalGroup group);
            public abstract void Resize(World world, AnimalGroup group, int count);

            public void DrawSenses(EntityManager manager)
            {
                var filter = WildlifeSenseFilter.Read(manager, Owner);
                var previous = GUI.changed;
                GUI.changed = false;
                filter.MuteHearing = !GUI.Toggle(new Rect(24, 358, 90, 24), !filter.MuteHearing, "Hearing");
                filter.MuteSight = !GUI.Toggle(new Rect(114, 358, 72, 24), !filter.MuteSight, "Sight");
                filter.MuteAlarms = !GUI.Toggle(new Rect(186, 358, 130, 24), !filter.MuteAlarms, "Group Alarms");
                if (GUI.changed)
                {
                    SetFilter(manager, filter);
                }
                GUI.changed |= previous;
            }

            private void SetFilter(EntityManager manager, WildlifeSenseFilter filter)
            {
                if (filter.MuteHearing || filter.MuteSight || filter.MuteAlarms)
                {
                    manager.AddComponentData(Owner, filter);
                    return;
                }
                manager.RemoveComponent<WildlifeSenseFilter>(Owner);
            }

            public void Reset(World world)
            {
                var manager = world.EntityManager;
                var owner = Owner;
                var filter = WildlifeSenseFilter.Read(manager, owner);
                Restore(world);
                if (owner != Owner && manager.Exists(Owner))
                {
                    SetFilter(manager, filter);
                }
            }

            protected virtual void Restore(World world)
            {
                Resize(world, _initial, _initial.Population.Count);
            }
        }

        private sealed class RangeFlock : RangeGroup
        {
            // AI: The range shares four 24-place bird habitats. Reserve room for the other flock on reset.
            public override int Limit(EntityManager manager, IReadOnlyList<RangeGroup> groups)
            {
                int available = base.Limit(manager, groups);
                foreach (var group in groups)
                {
                    if (group.Owner != Owner && manager.HasComponent<BirdSpawner>(group.Owner))
                    {
                        available -= manager.GetComponentData<BirdSpawner>(group.Owner).Count;
                    }
                }
                return available;
            }

            public RangeFlock(EntityManager manager, Entity owner) : base(manager, owner, 24)
            {
            }

            public override void DrawCommands(EntityManager manager, AnimalGroup group)
            {
                int current = System.Array.IndexOf(_commands, BirdActivities.Current(group));
                int next = GUI.SelectionGrid(new Rect(24, 166, 290, 148), current, _labels, 2);
                if (next >= 0 && next != current)
                {
                    BirdActivities.Select(ref group, _commands[next], group.Decision.Allowed);
                    manager.SetComponentData(Owner, group);
                }
            }

            public override void Resize(World world, AnimalGroup group, int count)
            {
                var manager = world.EntityManager;
                var settings = manager.GetComponentData<BirdSpawner>(Owner);
                group.Population.Count = count;
                settings.Population = group.Population;
                manager.SetComponentData(Owner, settings);
                manager.SetComponentData(Owner, group);

                world.GetExistingSystemManaged<WildlifeThreatSystem>().ResetAlarm(Owner);
                world.GetExistingSystemManaged<BirdSpawnSystem>().RequestRespawn(Owner);
            }
        }

        private static readonly BirdActivity[] _commands =
        {
            BirdActivity.Automatic, BirdActivity.FlightOnly, BirdActivity.Feed, BirdActivity.Hop,
            BirdActivity.Rest, BirdActivity.Preen, BirdActivity.Sleep, BirdActivity.Perch,
            BirdActivity.Drink, BirdActivity.Bathe
        };
        private static readonly string[] _labels = System.Array.ConvertAll(_commands,
            command => command == BirdActivity.FlightOnly ? "Flight Only" : command.ToString());

        private readonly List<RangeGroup> _groups = new List<RangeGroup>();
        private readonly Dictionary<LineRenderer, float> _angles = new Dictionary<LineRenderer, float>();
        private readonly List<LineRenderer> _overlays = new List<LineRenderer>();
        private readonly List<SphereCollider> _bodies = new List<SphereCollider>();
        private EntityQuery _owners;
        private EntityQuery _members;
        private WildlifeThreatSystem _threats;
        private bool _initialFear;
        private bool _open;
        private bool _hitboxes;
        private bool _ranges;
        private int _selected;
        private int _used;
        private float _nextSample;
        private string _stats;
        private string _distances;
        private string _awareness;
        private Entity _subject;

        private void InitializeControls()
        {
            var manager = _world.EntityManager;
            _owners = manager.CreateEntityQuery(typeof(BirdSpawner), typeof(AnimalGroup), typeof(FlockRoute));
            _members = manager.CreateEntityQuery(typeof(Animal), typeof(AnimalDamage), typeof(AnimalThreat), typeof(LocalTransform));
            _threats = _world.GetExistingSystemManaged<WildlifeThreatSystem>();
            _initialFear = _threats.ReactionsEnabled;
        }

        private void SetPanel(bool open)
        {
            _open = open;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        private void OnDisable()
        {
            if (_open)
            {
                SetPanel(false);
            }
            if (_threats != null && _world.IsCreated)
            {
                _threats.ReactionsEnabled = _initialFear;
                var manager = _world.EntityManager;
                foreach (var group in _groups)
                {
                    if (manager.HasComponent<WildlifeSenseFilter>(group.Owner))
                    {
                        manager.RemoveComponent<WildlifeSenseFilter>(group.Owner);
                    }
                }
            }
            foreach (var ring in _overlays)
            {
                ring.enabled = false;
            }
        }

        private bool HasGroup(Entity owner)
        {
            foreach (var selected in _groups)
            {
                if (selected.Owner == owner)
                {
                    return true;
                }
            }
            return false;
        }

        private void UpdateControls()
        {
            if (Input.GetKeyDown(KeyCode.Home))
            {
                SetPanel(!_open);
            }
            if (!_world.IsCreated || Time.unscaledTime < _nextSample)
            {
                return;
            }
            _nextSample = Time.unscaledTime + 0.1f;
            var manager = _world.EntityManager;
            using var owners = _owners.ToEntityArray(Allocator.Temp);
            for (int i = _groups.Count - 1; i >= 0; i--)
            {
                if (!manager.HasComponent<AnimalGroup>(_groups[i].Owner))
                {
                    _groups.RemoveAt(i);
                }
            }
            foreach (var owner in owners)
            {
                if (!HasGroup(owner))
                {
                    _groups.Add(new RangeFlock(manager, owner));
                }
            }
            if (_herd && _herd.isActiveAndEnabled && _herd.Owner != Entity.Null && !HasGroup(_herd.Owner))
            {
                _groups.Add(new RangeHerd(manager, _herd));
            }
            _subject = Entity.Null;
            if (_groups.Count == 0)
            {
                _stats = "Loading wildlife…";
                return;
            }
            _selected = Mathf.Min(_selected, _groups.Count - 1);
            var selected = _groups[_selected];
            var lost = PopulationLosses.Read(manager, selected.Owner).Damage;
            int hits = lost.Hits;
            int firstSlot = int.MaxValue;
            int count = 0;
            float total = lost.Total;
            using var members = _members.ToEntityArray(Allocator.Temp);
            foreach (var id in members)
            {
                var animal = manager.GetComponentData<Animal>(id);
                if (animal.Population != selected.Owner)
                {
                    continue;
                }
                count++;
                var damage = manager.GetComponentData<AnimalDamage>(id);
                hits += damage.Hits;
                total += damage.Total;
                if (animal.Slot < firstSlot)
                {
                    firstSlot = animal.Slot;
                    _subject = id;
                }
            }
            _stats = $"{selected.Name} × {count}{selected.Details}   Hits {hits}   Damage {total:0.##}";
        }

        private void Overlay(Vector3 center, float radius, Color color, Quaternion rotation, float width, float degrees = 360)
        {
            if (radius <= 0)
            {
                return;
            }
            var ring = _used < _overlays.Count ? _overlays[_used] : CreateRing(_overlays);
            _used++;
            ring.transform.SetPositionAndRotation(center, rotation);
            ring.transform.localScale = Vector3.one * radius;
            ring.widthMultiplier = width;
            if (!_angles.TryGetValue(ring, out float previous))
            {
                previous = 360;
            }
            if (previous != degrees)
            {
                _angles[ring] = degrees;
                bool sector = degrees < 360;
                int segments = ring.positionCount - (sector ? 2 : 0);
                for (int i = 0; i < ring.positionCount; i++)
                {
                    float angle = (i / (float)segments - 0.5f) * degrees * Mathf.Deg2Rad;
                    ring.SetPosition(i, i > segments ? Vector3.zero : new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)));
                }
            }
            Tint(ring, color);
            ring.enabled = true;
        }

        private void LateUpdate()
        {
            _used = 0;
            if (_hitboxes && Camera.main is Camera camera)
            {
                GetComponentsInChildren(false, _bodies);
                foreach (var body in _bodies)
                {
                    if (!body.enabled || !body.TryGetComponent<AnimalHitbox>(out _))
                    {
                        continue;
                    }
                    var center = body.transform.TransformPoint(body.center);
                    var scale = body.transform.lossyScale;
                    float radius = body.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                    Overlay(center, radius, Color.yellow, Quaternion.FromToRotation(Vector3.up, camera.transform.position - center), 0.014f);
                }
            }
            _awareness = string.Empty;
            _distances = "Waiting for a member";
            if (_ranges && _world.IsCreated && _world.EntityManager.HasComponent<AnimalThreat>(_subject))
            {
                var manager = _world.EntityManager;
                var pose = manager.GetComponentData<LocalTransform>(_subject);
                Vector3 position = pose.Position;
                var observer = manager.GetComponentData<AnimalThreat>(_subject);
                var owner = manager.GetComponentData<Animal>(_subject).Population;
                var ranges = _threats.PlayerRanges(owner, observer);
                _awareness = observer.Active ? observer.Status : $"{observer.Status}    Awareness {observer.Awareness:0%}";
                float angle = observer.Settings.FieldOfView;
                Vector3 forward = pose.Forward();
                var heading = Quaternion.Euler(0, Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 0);
                Overlay(position, ranges.x, Color.cyan, heading, 0.05f, angle);
                Overlay(position, ranges.y, Color.magenta, Quaternion.identity, 0.09f);
                var surface = WildlifeSignals.LastSurface ?? "Quiet";
                _distances = $"Sight {ranges.x:0.0} m / {angle:0}°    {surface} {ranges.y:0.0} m";
            }
            for (int i = _used; i < _overlays.Count; i++)
            {
                _overlays[i].enabled = false;
            }
        }

        private void DrawControls()
        {
            if (_world == null || !_world.IsCreated)
            {
                return;
            }
            var matrix = GUI.matrix;
            float scale = Mathf.Min(1, Mathf.Min(Screen.width / 340f, Screen.height / 492f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.color = new Color(0.045f, 0.08f, 0.1f, 0.94f);
            GUI.DrawTexture(new Rect(12, 12, 316, _open ? 466 : _ranges ? 100 : 56), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(24, 18, 292, 22), $"Home   Wildlife range     •     Fear {(_threats.ReactionsEnabled ? "on" : "off")}");
            GUI.Label(new Rect(24, 40, 292, 22), _stats);
            if (_ranges)
            {
                GUI.Label(new Rect(24, 62, 292, 22), _distances);
                GUI.Label(new Rect(24, _open ? 449 : 84, 292, 22), _awareness);
            }
            if (_open && _groups.Count > 0)
            {
                DrawGroupControls();
            }
            GUI.matrix = matrix;
        }

        private void DrawGroupControls()
        {
            var manager = _world.EntityManager;
            float width = 292f / _groups.Count;
            for (int i = 0; i < _groups.Count; i++)
            {
                if (GUI.Toggle(new Rect(24 + width * i, 92, width - 2, 28), i == _selected, _groups[i].Name, GUI.skin.button))
                {
                    _selected = i;
                }
            }
            var selected = _groups[_selected];
            if (!manager.HasComponent<AnimalGroup>(selected.Owner))
            {
                return;
            }
            var group = manager.GetComponentData<AnimalGroup>(selected.Owner);
            int count = group.Population.Count;
            int maximum = selected.Limit(manager, _groups);
            GUI.Label(new Rect(24, 132, 160, 24), $"Spawn count    {count} / {maximum}");
            if (GUI.Button(new Rect(190, 126, 60, 28), "−") && count > 0)
            {
                selected.Resize(_world, group, count - 1);
            }
            if (GUI.Button(new Rect(254, 126, 60, 28), "+") && count < maximum)
            {
                selected.Resize(_world, group, count + 1);
            }
            selected.DrawCommands(manager, group);
            _threats.ReactionsEnabled = GUI.Toggle(new Rect(24, 328, 78, 24), _threats.ReactionsEnabled, "Fear");
            _hitboxes = GUI.Toggle(new Rect(102, 328, 96, 24), _hitboxes, "Hitboxes");
            _ranges = GUI.Toggle(new Rect(198, 328, 118, 24), _ranges, "Detection");
            selected.DrawSenses(manager);
            if (GUI.Button(new Rect(24, 392, 290, 28), "Reset all wildlife"))
            {
                foreach (var item in _groups)
                {
                    if (manager.HasComponent<AnimalGroup>(item.Owner))
                    {
                        item.Reset(_world);
                    }
                }
            }
            GUI.Label(new Rect(24, 425, 292, 24), "Press Home to resume player control");
        }
    }
}
