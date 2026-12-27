// AI: GroupNeighborhood aligns temporary peers while keeping separation across the entire population.
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    // AI: Both jobs use the same pre-movement snapshot, so processing order cannot move a neighbor mid-query.
    public struct AnimalSample
    {
        public Entity Id;
        public Entity Population;
        public Entity TemporaryGroup;
        public Entity Group => TemporaryGroup == Entity.Null ? Population : TemporaryGroup;
        public UnityObjectRef<AnimalSpecies> Species;
        public float3 Position;
        public float3 Velocity;
        public bool Solitary;

        public static int3 Cell(float3 position)
        {
            return (int3)math.floor(position / 8f);
        }
    }

    public struct GroupSteering
    {
        public float3 Social;
        public float3 Separation;
    }

    public struct GroupNeighborhood
    {
        private float3 _separation;
        private float3 _alignment;
        private float3 _cohesion;
        private float3 _otherSpecies;
        private int _peers;
        private int _others;

        public static GroupSteering Evaluate(in AnimalSample self, in GroupSettings settings,
            in NativeParallelMultiHashMap<int3, AnimalSample> grid)
        {
            var neighbors = new GroupNeighborhood();
            float radius = math.max(settings.NeighborRadius, settings.PersonalSpace + math.length(self.Velocity) * 0.6f);
            int3 low = AnimalSample.Cell(self.Position - radius);
            int3 high = AnimalSample.Cell(self.Position + radius);
            for (int x = low.x; x <= high.x; x++)
            {
                for (int y = low.y; y <= high.y; y++)
                {
                    for (int z = low.z; z <= high.z; z++)
                    {
                        if (grid.TryGetFirstValue(new int3(x, y, z), out var other, out var iterator))
                        {
                            do
                            {
                                if (self.Id != other.Id && math.distancesq(self.Position, other.Position) <= radius * radius)
                                {
                                    neighbors.Observe(self, other, settings);
                                }
                            } while (grid.TryGetNextValue(out other, ref iterator));
                        }
                    }
                }
            }
            return neighbors.Resolve(settings);
        }

        private void Observe(in AnimalSample self, in AnimalSample other, in GroupSettings settings)
        {
            float3 delta = other.Position - self.Position;
            float distance = math.length(delta);
            // AI: Predict the closest approach, including head-on crossings between different species.
            float3 relative = other.Velocity - self.Velocity;
            float time = math.clamp(-math.dot(delta, relative) / math.max(0.001f, math.lengthsq(relative)), 0, 0.55f);
            float3 closest = delta + relative * time;
            float gap = math.length(closest);
            float buffer = settings.PersonalSpace * 1.35f;
            if (gap < buffer)
            {
                float3 side = self.Id.Index < other.Id.Index ? math.right() : -math.right();
                float3 escape = math.normalizesafe(closest, math.normalizesafe(math.cross(relative, math.up()), side));
                _separation -= escape * ((1 - gap / buffer) * (1 - time) * 1.5f);
            }

            if (distance > settings.NeighborRadius || (self.Solitary && settings.OtherSpeciesAffinity > 0))
            {
                return;
            }
            if (!self.Species.Equals(other.Species))
            {
                _otherSpecies += math.normalizesafe(delta) * (1 - distance / settings.NeighborRadius);
                _others++;
            }
            else if (self.Group == other.Group && !self.Solitary && !other.Solitary)
            {
                _alignment += math.normalizesafe(other.Velocity);
                _cohesion += delta;
                _peers++;
            }
        }

        private GroupSteering Resolve(in GroupSettings settings)
        {
            float3 social = _otherSpecies * (settings.OtherSpeciesAffinity / math.max(1, _others));
            if (_peers > 0)
            {
                float density = (float)(_peers + 1) / settings.PreferredFlockSize;
                float pull = 1f / math.max(1, density);
                social += _alignment * (settings.Alignment / _peers);
                social += _cohesion * (settings.Cohesion * pull / (_peers * settings.NeighborRadius));
            }
            return new GroupSteering
            {
                Social = social,
                Separation = _separation * settings.Separation
            };
        }
    }
}
