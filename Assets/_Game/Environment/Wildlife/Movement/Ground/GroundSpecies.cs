// AI: GroundSpecies configures travel speeds, grazing and turning for animals that use a NavMesh.
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    public enum GroundGait
    {
        Walk, Trot, Run
    }

    [CreateAssetMenu(menuName = "Wildlife/Ground Species")]
    public class GroundSpecies : AnimalSpecies
    {
        [SerializeField] private GroundProfile _profile;
        [SerializeField] private AreaPreference[] _preferences = System.Array.Empty<AreaPreference>();

        public NavMeshQueryFilter Filter(NavMeshAgent agent)
        {
            int mask = agent.areaMask;
            if (_profile)
            {
                mask = 1;
                for (int area = (int)GroundArea.Grassland; area <= (int)GroundArea.BuildingInterior; area++)
                {
                    mask |= 1 << area;
                }
            }
            foreach (var preference in _preferences)
            {
                if (preference.Prohibited)
                {
                    mask &= ~(1 << (int)preference.Area);
                }
            }
            return new NavMeshQueryFilter
            {
                agentTypeID = _profile ? _profile.AgentTypeID : agent.agentTypeID,
                areaMask = mask
            };
        }

        [SerializeField, Min(0.1f)] private float _walkSpeed = 1.4f;
        [SerializeField, Min(0.1f)] private float _trotSpeed = 2.6f;
        [SerializeField, Min(0.1f)] private float _runSpeed = 5.2f;
        [SerializeField, Min(0.1f)] private float _acceleration = 3;
        [SerializeField, Min(1)] private float _turnSpeed = 180;

        [SerializeField] private GrazingSettings _grazing;
        internal GrazingSettings Grazing => _grazing;

        [SerializeField] private GroupSettings _groupSettings = GroupSettings.Default;

        public GroupSettings GroupSettings => _groupSettings;

        internal float WalkSpeed => Mathf.Max(0.1f, _walkSpeed);
        internal float TrotSpeed => Mathf.Max(WalkSpeed + 0.1f, _trotSpeed);
        internal float RunSpeed => Mathf.Max(TrotSpeed + 0.1f, _runSpeed);

        public float Speed(GroundGait gait) => gait switch
        {
            GroundGait.Run => RunSpeed,
            GroundGait.Trot => TrotSpeed,
            _ => WalkSpeed
        };

        public virtual void Configure(NavMeshAgent agent)
        {
            if (_profile)
            {
                _profile.Apply(agent);
                for (int area = (int)GroundArea.Grassland; area <= (int)GroundArea.BuildingInterior; area++)
                {
                    agent.SetAreaCost(area, NavMesh.GetAreaCost(area));
                }
            }
            agent.areaMask = Filter(agent).areaMask;
            foreach (var preference in _preferences)
            {
                agent.SetAreaCost((int)preference.Area, Mathf.Max(1, preference.Cost));
            }
            agent.speed = WalkSpeed;
            agent.acceleration = _acceleration;
            agent.angularSpeed = _turnSpeed;
            agent.autoBraking = true;
            agent.autoTraverseOffMeshLink = false;
            agent.autoRepath = false;
            agent.updatePosition = true;
            agent.updateRotation = true;
        }
    }
}
