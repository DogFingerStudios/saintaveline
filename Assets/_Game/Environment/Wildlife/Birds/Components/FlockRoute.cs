// AI: FlockRoute gives a temporary flock its own guide and survivor capacity without creating a second population.
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    internal struct FlockRoute : IComponentData
    {
        public Entity Owner;
        public int Index;
        public int Count;
        // AI: The owner retains totals for removed birds across route changes.
        public int Deaths;
        public AnimalDamage LostDamage;
        public DispersalPhase Phase;
        public bool Dispersed => Phase == DispersalPhase.Dispersed;
        public bool Draining;

        public BirdSpawner Area(BirdSpawner source)
        {
            var population = source.Population;
            population.Count = Count;
            if (Index > 0)
            {
                population.Seed = math.max(1u, math.hash(new uint2(population.Seed, (uint)Index)));
            }
            source.Population = population;
            return source;
        }
    }

    internal struct FlockPart : IBufferElementData
    {
        public Entity Route;
    }

    internal struct FlockDispersal : IComponentData
    {
        public DailyDispersal Settings;
        public DispersalPhase Phase;
    }
}
