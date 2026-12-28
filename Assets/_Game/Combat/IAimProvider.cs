// AI: Shooters supply the desired aim and the starting point for checking barrel clearance.
using UnityEngine;

namespace SaintAveline.Combat
{
    public interface IAimProvider
    {
        Transform Shooter { get; }
        ShotAim Aim(Vector3 muzzle, float range);
    }

    public readonly struct ShotAim
    {
        public readonly Vector3 Origin;
        public readonly Vector3 Target;
        public readonly Vector3 Forward;

        public ShotAim(Vector3 origin, Vector3 target, Vector3 forward)
        {
            Origin = origin;
            Target = target;
            Forward = forward;
        }
    }
}
