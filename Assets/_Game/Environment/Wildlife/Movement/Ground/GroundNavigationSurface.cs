// AI: GroundNavigationSurface owns one zone and agent pair. It profiles registration, connects loaded neighbors and removes stale links.
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    [ExecuteAlways, DefaultExecutionOrder(-90), DisallowMultipleComponent, RequireComponent(typeof(NavMeshSurface))]
    public sealed class GroundNavigationSurface : MonoBehaviour
    {
        [SerializeField] private GroundProfile _profile;
        private static readonly HashSet<GroundNavigationSurface> _loaded = new();
        private readonly Dictionary<GroundNavigationSurface, List<NavMeshLinkInstance>> _links = new();
        private NavMeshSurface _surface;

        public GroundProfile Profile => _profile;
        public NavMeshSurface Surface => _surface ? _surface : _surface = GetComponent<NavMeshSurface>();
        public Bounds WorldBounds => new Bounds(transform.TransformPoint(Surface.center), Surface.size);

        // AI: Leave the authored bake intact. Unity owns data registration and removal through Surface.enabled.
        public bool DeferRegistration()
        {
            if (!Surface.enabled)
            {
                return false;
            }
            Surface.enabled = false;
            return true;
        }

        public void RegisterTile()
        {
            if (!gameObject.activeInHierarchy || !Surface.navMeshData || !_profile ||
                Surface.agentTypeID != _profile.AgentTypeID)
            {
                throw new System.InvalidOperationException($"Invalid navigation tile {name}. Check its bake and ground profile.");
            }
            var zone = GetComponentInParent<NavigationZone>();
            using var startup = SaintAveline.Shared.StartupProfile.Measure(
                "Navigation.RegisterTile", zone ? zone.name : name, _profile.name);
            Surface.enabled = true;
            if (!NavMeshSurface.activeSurfaces.Contains(Surface))
            {
                throw new System.InvalidOperationException($"Could not register navigation tile {name}.");
            }
            if (isActiveAndEnabled)
            {
                RefreshLinks();
            }
        }

        private void OnEnable()
        {
            using var startup = SaintAveline.Shared.StartupProfile.Measure("GroundNavigationSurface.OnEnable");
            RefreshLinks();
        }

        private void OnDisable()
        {
            using var startup = SaintAveline.Shared.StartupProfile.Measure("GroundNavigationSurface.OnDisable");
            Disconnect();
        }

        public void Disconnect()
        {
            _loaded.Remove(this);
            foreach (var pair in _links)
            {
                foreach (var link in pair.Value)
                {
                    if (NavMesh.IsLinkValid(link))
                    {
                        NavMesh.RemoveLink(link);
                    }
                }
                pair.Key._links.Remove(this);
            }
            _links.Clear();
        }

        public void EnsureConnected()
        {
            if (!_loaded.Contains(this))
            {
                RefreshLinks();
            }
        }

        public void RefreshLinks(ZoneCrossingBake destination = null, Terrain[] terrains = null)
        {
            Disconnect();
            if (!isActiveAndEnabled || !_profile || !Surface.isActiveAndEnabled || !Surface.navMeshData)
            {
                return;
            }
            foreach (var neighbor in _loaded)
            {
                if (!neighbor || neighbor.Profile != _profile || neighbor.gameObject.scene != gameObject.scene ||
                    !neighbor.Surface.isActiveAndEnabled || !neighbor.Surface.navMeshData)
                {
                    continue;
                }
                var links = ZoneCrossings.Connect(this, neighbor, destination, terrains);
                if (links != null)
                {
                    _links.Add(neighbor, links);
                    neighbor._links.Add(this, links);
                }
            }
            _loaded.Add(this);
        }

        public static bool IsCrossing(NavMeshAgent agent)
        {
            return agent.isOnOffMeshLink && agent.currentOffMeshLinkData.owner as GroundNavigationSurface;
        }
    }
}
