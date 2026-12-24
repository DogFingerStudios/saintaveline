using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Birds
{
    public struct BirdSpawner : IComponentData
    {
        public Entity Prefab;
        public UnityObjectRef<GameObject> Visual;
        public int Count;
        public float3 Center;
        public float Radius;
        public float2 Altitude;
        public float2 Speed;
    }
}
