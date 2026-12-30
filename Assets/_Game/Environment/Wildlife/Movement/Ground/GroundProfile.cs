// AI: GroundProfile shares one Unity agent type and its dimensions across species and navigation surfaces.
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    public enum GroundArea
    {
        Grassland = 3, Forest, RockyTerrain, Beach, PavedRoad, DirtRoad, ShallowWater, BuildingInterior
    }

    [System.Serializable]
    public struct AreaPreference
    {
        public GroundArea Area;
        [Min(1)] public float Cost;
        public bool Prohibited;
    }

    [CreateAssetMenu(menuName = "Wildlife/Ground Profile")]
    public sealed class GroundProfile : ScriptableObject
    {
        [SerializeField] private int _agentTypeID;
        [SerializeField] private ZoneCrossingBake _crossings;
        public ZoneCrossingBake Crossings => _crossings;

#if UNITY_EDITOR
        public void AssignCrossings(ZoneCrossingBake bake)
        {
            _crossings = bake;
        }
#endif

        public int AgentTypeID => _agentTypeID;
        public NavMeshBuildSettings Settings => NavMesh.GetSettingsByID(_agentTypeID);

        public void Apply(NavMeshAgent agent)
        {
            if (agent.agentTypeID != _agentTypeID)
            {
                agent.agentTypeID = _agentTypeID;
            }
            var settings = Settings;
            agent.radius = settings.agentRadius;
            agent.height = settings.agentHeight;
        }
    }
}
