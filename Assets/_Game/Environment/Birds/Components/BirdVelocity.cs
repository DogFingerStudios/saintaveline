using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    public struct BirdVelocity : IComponentData
    {
        public float3 Center;
        public float Radius;
        public float AngularSpeed;
        public float Phase;
        public float ClimbAmplitude;
    }
}
