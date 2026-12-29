// AI: ZoneCrossingBake stores the walkable strips between neighboring navigation tiles for one agent profile.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    public sealed class ZoneCrossingBake : ScriptableObject
    {
        [Serializable]
        internal struct Strip
        {
            public Vector3 Start;
            public Vector3 End;
            public float Width;

            public NavMeshLinkData Link(int agentType)
            {
                return new NavMeshLinkData
                {
                    agentTypeID = agentType,
                    startPosition = Start,
                    endPosition = End,
                    width = Width,
                    bidirectional = true,
                    costModifier = -1,
                    area = 0
                };
            }
        }

        [Serializable]
        private sealed class Edge
        {
            public NavMeshData First;
            public NavMeshData Second;
            public Bounds FirstBounds;
            public Bounds SecondBounds;
            public int Agent;
            public float Radius;
            public float Climb;
            public List<Strip> Strips;

            public bool Matches(GroundNavigationSurface first, GroundNavigationSurface second)
            {
                return First == first.Surface.navMeshData && Second == second.Surface.navMeshData &&
                    FirstBounds.Equals(first.WorldBounds) && SecondBounds.Equals(second.WorldBounds);
            }
        }

        [SerializeField] private List<Edge> _edges = new();
        public int Count => _edges.Count;

        internal List<Strip> Find(GroundNavigationSurface first, GroundNavigationSurface second, NavMeshBuildSettings settings)
        {
            foreach (var edge in _edges)
            {
                if (edge.Agent == settings.agentTypeID && edge.Radius == settings.agentRadius &&
                    edge.Climb == settings.agentClimb && (edge.Matches(first, second) || edge.Matches(second, first)))
                {
                    // AI: An empty list is a baked boundary with no walkable strips.
                    return edge.Strips;
                }
            }
            return null;
        }

#if UNITY_EDITOR
        public void Invalidate(NavMeshData tile)
        {
            _edges.RemoveAll(edge => !edge.First || !edge.Second || edge.First == tile || edge.Second == tile);
        }

        internal void Store(GroundNavigationSurface first, GroundNavigationSurface second,
            NavMeshBuildSettings settings, List<Strip> strips)
        {
            _edges.Add(new Edge
            {
                First = first.Surface.navMeshData,
                Second = second.Surface.navMeshData,
                FirstBounds = first.WorldBounds,
                SecondBounds = second.WorldBounds,
                Agent = settings.agentTypeID,
                Radius = settings.agentRadius,
                Climb = settings.agentClimb,
                Strips = strips
            });
        }
#endif
    }
}
