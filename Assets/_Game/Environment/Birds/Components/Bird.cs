using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    internal struct BirdProbe : IComponentData
    {
    }

    internal struct FlockMember : IComponentData
    {
        public BirdSample Sample;
        public float3 RouteOffset;

        public static FlockMember Create(in BirdSpawner area, Entity owner, Entity entity, ref Random random)
        {
            var sample = new BirdSample
            {
                Id = entity,
                Species = area.Species,
                Flock = owner,
                Solitary = random.NextFloat() < area.Flocking.SolitaryChance
            };
            // AI: Give each bird a loose region of the flock, leaving room for nearby birds.
            float spread = math.min(area.Radius * 0.4f, area.Flocking.PersonalSpace * math.pow(math.max(1, area.Count), 1f / 3f) * 1.25f);
            float height = math.min(spread * 0.52f, (area.Altitude.y - area.Altitude.x) * 0.32f);
            float2 lateral = random.NextFloat2Direction() * (math.sqrt(random.NextFloat()) * spread);
            return new FlockMember
            {
                Sample = sample,
                RouteOffset = new float3(lateral.x, random.NextFloat(-height, height), lateral.y)
            };
        }
    }

    public struct Bird : IComponentData
    {
        public Entity Flock;
        public int Slot;
    }
}
