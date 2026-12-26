// AI: GroundSpecies configures walking and turning for animals that use a NavMesh.
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    [CreateAssetMenu(menuName = "Wildlife/Ground Species")]
    public class GroundSpecies : AnimalSpecies
    {
        [SerializeField, Min(0.1f)] private float _walkSpeed = 1.4f;
        [SerializeField, Min(0.1f)] private float _acceleration = 3;
        [SerializeField, Min(1)] private float _turnSpeed = 180;

        [SerializeField] private GroupSettings _groupSettings = GroupSettings.Default;

        public GroupSettings GroupSettings => _groupSettings;

        public virtual void Configure(NavMeshAgent agent)
        {
            agent.speed = _walkSpeed;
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
