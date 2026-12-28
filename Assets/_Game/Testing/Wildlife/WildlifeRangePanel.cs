// AI: WildlifeRange controls live test flocks and draws their damage colliders and player detection ranges.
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
        private sealed class RangeFlock
        {
            public readonly Entity Owner;
            public readonly AnimalGroup Initial;
            public readonly string Name;

            public RangeFlock(EntityManager manager, Entity owner)
            {
                Owner = owner;
                Initial = manager.GetComponentData<AnimalGroup>(owner);
                Name = Initial.Species.Value.name;
            }

            public void Respawn(World world, AnimalGroup group, int count)
            {
                var manager = world.EntityManager;
                var settings = manager.GetComponentData<BirdSpawner>(Owner);
                group.Population.Count = count;
                settings.Population = group.Population;
                manager.SetComponentData(Owner, settings);
                manager.SetComponentData(Owner, group);

                // AI: Each range flock uses one route. Release its old capacity even when resetting to zero.
                var route = manager.GetComponentData<FlockRoute>(Owner);
                route.Count = count;
                manager.SetComponentData(Owner, route);
                var claim = manager.GetComponentData<HabitatReservation>(Owner);
                world.GetExistingSystemManaged<HabitatRegistrySystem>().Release(ref claim);
                manager.SetComponentData(Owner, claim);
                if (manager.HasComponent<BirdHabitatPlan>(Owner))
                {
                    manager.SetComponentData(Owner, default(BirdHabitatPlan));
                }
                world.GetExistingSystemManaged<WildlifeThreatSystem>().ResetAlarm(Owner);
                if (manager.HasComponent<FlockGuide>(Owner))
                {
                    manager.SetComponentData(Owner, default(FlockGuide));
                }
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

        private readonly List<RangeFlock> _flocks = new List<RangeFlock>();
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
        private const int _maxBirdsPerFlock = 12;
        private float _nextSample;
        private string _stats;
        private string _distances;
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
            }
            foreach (var ring in _overlays)
            {
                ring.enabled = false;
            }
        }

        private bool HasFlock(Entity owner)
        {
            foreach (var flock in _flocks)
            {
                if (flock.Owner == owner)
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
            for (int i = _flocks.Count - 1; i >= 0; i--)
            {
                if (!owners.Contains(_flocks[i].Owner))
                {
                    _flocks.RemoveAt(i);
                }
            }
            foreach (var owner in owners)
            {
                if (!HasFlock(owner))
                {
                    _flocks.Add(new RangeFlock(manager, owner));
                }
            }
            _subject = Entity.Null;
            if (_flocks.Count == 0)
            {
                _stats = "Loading flocks…";
                return;
            }
            _selected = Mathf.Min(_selected, _flocks.Count - 1);
            var selected = _flocks[_selected];
            int hits = 0;
            int count = 0;
            float total = 0;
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
                if (animal.Slot == 0)
                {
                    _subject = id;
                }
            }
            _stats = $"{selected.Name} × {count}    Hits {hits}    Damage {total:0.##}";
        }

        private void Overlay(Vector3 center, float radius, Color color, Quaternion rotation, float width)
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
            _distances = "Waiting for a bird";
            if (_ranges && _world.IsCreated && _world.EntityManager.HasComponent<AnimalThreat>(_subject))
            {
                var manager = _world.EntityManager;
                Vector3 position = manager.GetComponentData<LocalTransform>(_subject).Position;
                var ranges = _threats.PlayerRanges(manager.GetComponentData<AnimalThreat>(_subject));
                Overlay(position, ranges.x, Color.cyan, Quaternion.identity, 0.05f);
                Overlay(position, ranges.y, Color.magenta, Quaternion.identity, 0.09f);
                _distances = $"#1   Cyan sight {ranges.x:0.0} m    Pink hearing {ranges.y:0.0} m";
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
            float scale = Mathf.Min(1, Mathf.Min(Screen.width / 340f, Screen.height / 440f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.color = new Color(0.045f, 0.08f, 0.1f, 0.94f);
            GUI.DrawTexture(new Rect(12, 12, 316, _open ? 414 : _ranges ? 78 : 56), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(24, 18, 292, 22), $"Home   Wildlife range     •     Fear {(_threats.ReactionsEnabled ? "on" : "off")}");
            GUI.Label(new Rect(24, 40, 292, 22), _stats);
            if (_ranges)
            {
                GUI.Label(new Rect(24, 62, 292, 22), _distances);
            }
            if (_open && _flocks.Count > 0)
            {
                DrawFlockControls();
            }
            GUI.matrix = matrix;
        }

        private void DrawFlockControls()
        {
            var manager = _world.EntityManager;
            float width = 292f / _flocks.Count;
            for (int i = 0; i < _flocks.Count; i++)
            {
                if (GUI.Toggle(new Rect(24 + width * i, 92, width - 2, 28), i == _selected, _flocks[i].Name, GUI.skin.button))
                {
                    _selected = i;
                }
            }
            var flock = _flocks[_selected];
            if (!manager.HasComponent<AnimalGroup>(flock.Owner))
            {
                return;
            }
            var group = manager.GetComponentData<AnimalGroup>(flock.Owner);
            int count = group.Population.Count;
            GUI.Label(new Rect(24, 132, 160, 24), $"Population    {count}");
            if (GUI.Button(new Rect(190, 126, 60, 28), "−") && count > 0)
            {
                flock.Respawn(_world, group, count - 1);
            }
            if (GUI.Button(new Rect(254, 126, 60, 28), "+") && count < _maxBirdsPerFlock)
            {
                flock.Respawn(_world, group, count + 1);
            }
            int current = System.Array.IndexOf(_commands, BirdActivities.Current(group));
            int next = GUI.SelectionGrid(new Rect(24, 166, 290, 148), current, _labels, 2);
            if (next >= 0 && next != current)
            {
                BirdActivities.Select(ref group, _commands[next], group.Decision.Allowed);
                manager.SetComponentData(flock.Owner, group);
            }
            _threats.ReactionsEnabled = GUI.Toggle(new Rect(24, 328, 78, 24), _threats.ReactionsEnabled, "Fear");
            _hitboxes = GUI.Toggle(new Rect(102, 328, 96, 24), _hitboxes, "Hitboxes");
            _ranges = GUI.Toggle(new Rect(198, 328, 118, 24), _ranges, "Detection");
            if (GUI.Button(new Rect(24, 362, 290, 28), "Reset both flocks"))
            {
                foreach (var item in _flocks)
                {
                    if (manager.HasComponent<BirdSpawner>(item.Owner))
                    {
                        item.Respawn(_world, item.Initial, item.Initial.Population.Count);
                    }
                }
            }
            GUI.Label(new Rect(24, 395, 292, 24), "Press Home to resume player control");
        }
    }
}
