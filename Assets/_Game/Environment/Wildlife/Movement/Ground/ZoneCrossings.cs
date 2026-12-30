// AI: ZoneCrossings joins contiguous strips of walkable ground across a shared zone edge.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Strip = SaintAveline.Wildlife.ZoneCrossingBake.Strip;

namespace SaintAveline.Wildlife
{
    internal static class ZoneCrossings
    {
        private static readonly Unity.Profiling.ProfilerMarker _edgeMarker = new("Navigation.ConnectZoneEdge");
        private const float _tolerance = 0.02f;
        private const float _spacing = 1f;
        // AI: 60 internal boundaries across four profiles can use at most 15,360 links.
        private const int _maxLinksPerEdge = 64;

        internal static List<NavMeshLinkInstance> Connect(GroundNavigationSurface first, GroundNavigationSurface second, ZoneCrossingBake destination, Terrain[] terrains)
        {
            var a = first.WorldBounds;
            var b = second.WorldBounds;
            var min = Vector3.Max(a.min, b.min);
            var max = Vector3.Min(a.max, b.max);
            Vector3 difference = max - min;
            bool alongZ = Mathf.Abs(difference.x) < _tolerance && difference.z > _spacing;
            bool alongX = Mathf.Abs(difference.z) < _tolerance && difference.x > _spacing;
            if (!alongZ && !alongX)
            {
                return null;
            }

            using var startup = SaintAveline.Shared.StartupProfile.Measure("ZoneCrossings.ConnectEdge");
            var settings = first.Profile.Settings;
            var bake = first.Profile.Crossings;
            var strips = bake && !destination ? bake.Find(first, second, settings) : null;
            if (strips == null)
            {
                using var marker = _edgeMarker.Auto();
                using var sampling = SaintAveline.Shared.StartupProfile.Measure("ZoneCrossings.SampleEdge");
                strips = SampleEdge(min, difference, alongZ, settings, terrains ?? Terrain.activeTerrains);
#if UNITY_EDITOR
                if (destination)
                {
                    destination.Store(first, second, settings, strips);
                }
#endif
            }

            var links = new List<NavMeshLinkInstance>(strips.Count);
            foreach (var strip in strips)
            {
                var link = NavMesh.AddLink(strip.Link(settings.agentTypeID));
                if (!NavMesh.IsLinkValid(link))
                {
                    break;
                }
                NavMesh.SetLinkOwner(link, first);
                links.Add(link);
            }
            return links;
        }

        private static List<Strip> SampleEdge(Vector3 min, Vector3 difference, bool alongZ, NavMeshBuildSettings settings, Terrain[] terrains)
        {
            var filter = new NavMeshQueryFilter
            {
                agentTypeID = settings.agentTypeID,
                areaMask = NavMesh.AllAreas & ~6
            };
            var strips = new List<Strip>();
            var along = alongZ ? Vector3.forward : Vector3.right;
            var across = alongZ ? Vector3.right : Vector3.forward;
            int count = Mathf.FloorToInt((alongZ ? difference.z : difference.x) / _spacing);
            float offset = Mathf.Max(0.35f, settings.agentRadius);
            int stride = Mathf.Max(1, Mathf.CeilToInt((float)count / _maxLinksPerEdge));
            for (int firstSample = 0; firstSample < count; firstSample += stride)
            {
                // AI: Keep the widest level strip in this interval. Never span rejected samples.
                int run = 0;
                int best = 0;
                Vector3 start = default;
                Vector3 end = default;
                Strip crossing = default;
                int limit = Mathf.Min(firstSample + stride, count);
                for (int i = firstSample; i < limit; i++)
                {
                    Vector3 p = min + along * ((i + 0.5f) * _spacing);
                    if (!Height(terrains, ref p) ||
                        !Sample(p, -across, offset, filter, out var left) ||
                        !Sample(p, across, offset, filter, out var right) ||
                        Mathf.Abs(left.y - right.y) > settings.agentClimb + 0.05f)
                    {
                        run = 0;
                        continue;
                    }
                    if (run == 0 || Mathf.Abs(left.y - start.y) > 0.12f || Mathf.Abs(right.y - end.y) > 0.12f)
                    {
                        start = left;
                        end = right;
                        run = 0;
                    }
                    if (++run > best)
                    {
                        best = run;
                        var shift = along * ((run - 1) * _spacing / 2);
                        crossing = new Strip
                        {
                            Start = start + shift,
                            End = end + shift,
                            Width = (run - 1) * _spacing
                        };
                    }
                }
                if (best > 0)
                {
                    strips.Add(crossing);
                }
            }
            return strips;
        }

        private static bool Height(Terrain[] terrains, ref Vector3 point)
        {
            foreach (var terrain in terrains)
            {
                var origin = terrain.GetPosition();
                var size = terrain.terrainData.size;
                if (point.x < origin.x || point.z < origin.z || point.x > origin.x + size.x || point.z > origin.z + size.z)
                {
                    continue;
                }
                point.y = terrain.SampleHeight(point) + origin.y;
                return point.y >= -5;
            }
            return false;
        }

        private static bool Sample(Vector3 edge, Vector3 direction, float offset, NavMeshQueryFilter filter, out Vector3 point)
        {
            point = edge + direction * offset;
            if (!NavMesh.SamplePosition(point, out var hit, 2, filter))
            {
                return false;
            }
            var delta = hit.position - point;
            if (delta.x * delta.x + delta.z * delta.z > 0.0025f)
            {
                return false;
            }
            point.y = hit.position.y;
            // AI: Reject holes and barriers between this landing and its own side of the boundary.
            return !NavMesh.Raycast(point, edge + direction * _tolerance, out _, filter);
        }
    }
}
