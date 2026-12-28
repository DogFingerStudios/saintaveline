// AI: Build one temporary NavMesh for the flat test floor and control a herd through its scene authoring component.
using System.Collections.Generic;
using SaintAveline.Wildlife;
using Unity.Entities;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Testing
{
    public sealed partial class WildlifeRange
    {
        [SerializeField] private HerdAuthoring _herd;
        [SerializeField] private GroundProfile _profile;
        private NavMeshData _data;
        private NavMeshDataInstance _instance;
        private bool _groundStarted;

        private void StartGround()
        {
            _groundStarted = true;
            // AI: Use a solid slab ending at the floor surface. No scene scan or readable mesh is required.
            var bounds = _floor.bounds;
            var source = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(bounds.size.x, 1, bounds.size.z),
                transform = Matrix4x4.Translate(bounds.center + Vector3.down * 0.5f)
            };
            bounds.Expand(Vector3.up * 8);
            _data = NavMeshBuilder.BuildNavMeshData(_profile.Settings, new List<NavMeshBuildSource> { source },
                bounds, Vector3.zero, Quaternion.identity);
            if (_data)
            {
                _instance = NavMesh.AddNavMeshData(_data);
            }
            var filter = new NavMeshQueryFilter { agentTypeID = _profile.AgentTypeID, areaMask = NavMesh.AllAreas };
            if (!_instance.valid || !NavMesh.SamplePosition(_herd.transform.position, out _, 2, filter))
            {
                Debug.LogError($"[Wildlife] {_herd.name} cannot spawn at {_herd.transform.position}. No {_profile.name} NavMesh on {_floor.name}.", _herd);
                return;
            }
            _herd.gameObject.SetActive(true);
            if (_herd.Owner != Entity.Null)
            {
                _groups.Add(new RangeHerd(_world.EntityManager, _herd));
            }
        }

        private void RemoveGround()
        {
            if (_instance.valid)
            {
                _instance.Remove();
            }
            if (_data)
            {
                Destroy(_data);
            }
        }

        private sealed class RangeHerd : RangeGroup
        {
            private static readonly GroundActivity[] _activities =
            {
                GroundActivity.Feed, GroundActivity.Drink, GroundActivity.Rest, GroundActivity.Sleep, GroundActivity.Automatic
            };
            private static readonly string[] _activityLabels = System.Array.ConvertAll(_activities, activity => activity.ToString());
            private static readonly string[] _gaits = System.Enum.GetNames(typeof(GroundGait));
            private readonly HerdAuthoring _source;
            private readonly GroundActivity _activity;
            private readonly GroundGait _gait;
            private readonly Pose[] _starts;

            public RangeHerd(EntityManager manager, HerdAuthoring source) : base(manager, source.Owner, 8)
            {
                _source = source;
                _activity = source.Activity;
                _gait = source.TravelGait;
                _starts = new Pose[source.transform.childCount];
                for (int i = 0; i < _starts.Length; i++)
                {
                    var member = source.transform.GetChild(i);
                    _starts[i] = new Pose(member.localPosition, member.localRotation);
                }
            }

            public override string Summary(int count, int hits, float total)
            {
                return $"{Name} × {count}    {_source.Activity}    {_source.TravelGait}";
            }

            public override void Resize(World world, AnimalGroup group, int count)
            {
                _source.Count = count;
            }

            public override void Reset(World world)
            {
                // AI: Leave the old ECS group and reuse its inactive scene members at their starting poses.
                _source.enabled = false;
                for (int i = 0; i < _starts.Length; i++)
                {
                    _source.transform.GetChild(i).SetLocalPositionAndRotation(_starts[i].position, _starts[i].rotation);
                }
                _source.Activity = _activity;
                _source.TravelGait = _gait;
                _source.Count = _initial.Population.Count;
                _source.enabled = true;
                Owner = _source.Owner;
            }

            public override void DrawCommands(EntityManager manager, AnimalGroup group)
            {
                int current = System.Array.IndexOf(_activities, _source.Activity);
                int next = GUI.SelectionGrid(new Rect(24, 166, 290, 90), current, _activityLabels, 2);
                if (next >= 0 && next != current)
                {
                    _source.Activity = _activities[next];
                }
                GUI.Label(new Rect(24, 260, 290, 20), "Travel gait");
                int gait = GUI.SelectionGrid(new Rect(24, 284, 290, 30), (int)_source.TravelGait, _gaits, 3);
                if (gait != (int)_source.TravelGait)
                {
                    _source.TravelGait = (GroundGait)gait;
                }
            }
        }
    }
}
