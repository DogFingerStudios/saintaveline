// AI: BirdFormation assigns flight offsets to group members. BirdProbe enables obstacle sensing.
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    internal struct BirdProbe : IComponentData
    {
    }

    internal static class BirdFormation
    {
        public static GroupMember Create(in BirdSpawner area, in AnimalGroup group, Entity owner,
            Entity entity, float3 position, ref Random random)
        {
            var member = group.Member(owner, entity, position, random.NextFloat());
            // AI: Give each bird a loose region of the flock, leaving room for nearby birds.
            float spread = math.min(area.Radius * 0.4f, area.Flocking.PersonalSpace * math.pow(math.max(1, area.Count), 1f / 3f) * 1.25f);
            float height = math.min(spread * 0.52f, (area.Altitude.y - area.Altitude.x) * 0.32f);
            float2 lateral = random.NextFloat2Direction() * (math.sqrt(random.NextFloat()) * spread);
            member.RouteOffset = new float3(lateral.x, random.NextFloat(-height, height), lateral.y);
            return member;
        }
    }
}
