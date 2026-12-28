// AI: Pause head-down visits for alerts or interrupt ground visits for escape, stand up and run along a checked NavMesh segment before resuming the current plan.
using Unity.Mathematics;
using Unity.Transforms;

namespace SaintAveline.Wildlife
{
    internal sealed partial class GroundTraveler
    {
        private bool _watching;
        private readonly float _runSpeed;
        private uint _reaction;
        private float _retry;
        private WildlifeHabitat _escapeArea;

        internal bool React(HabitatRegistrySystem registry, in AnimalThreat threat,
            ref HabitatReservation claim, ref LocalTransform pose, float dt)
        {
            _watching = threat.Alert && Activity.CanWatch && _route.Ready && !NeedsToStand;
            if (_watching)
            {
                StopTravel();
                _route.Face(threat.Focus, dt);
                pose.Position = _route.Position;
                pose.Rotation = _route.Rotation;
                return true;
            }
            if (!threat.Active)
            {
                if (_reaction != 0)
                {
                    StopTravel();
                    _reaction = 0;
                    WaitingReason = null;
                }
                return false;
            }
            pose.Position = _route.Position;
            pose.Rotation = _route.Rotation;
            if (_reaction != threat.Sequence)
            {
                _reaction = threat.Sequence;
                Cancel(registry, ref claim, 0);
                _retry = 0;
                WaitingReason = null;
            }
            if (HasPosture)
            {
                _posture.Advance(Activity.PostureTarget, dt);
            }
            if (!_route.Ready || NeedsToStand || threat.Startled || !threat.Escaping)
            {
                StopTravel();
                return true;
            }
            if (Traveling)
            {
                if (_route.Arrived(_escapeArea))
                {
                    StopTravel();
                    _retry = float.PositiveInfinity;
                }
                else if (!_route.Advancing(dt))
                {
                    StopTravel();
                    _retry = 0.5f;
                }
                return true;
            }
            _retry -= dt;
            if (_retry <= 0)
            {
                SeekEscape(threat.Refuge);
                if (!Traveling)
                {
                    WaitingReason = "No safe escape route";
                    _route.ReportWait(registry, HabitatUse.None, claim, WaitingReason, escape: true);
                }
            }
            return true;
        }

        private void SeekEscape(float3 refuge)
        {
            float3 origin = _route.Position;
            float2 offset = refuge.xz - origin.xz;
            // AI: Try shorter runs and alternate sides without turning back toward danger.
            for (int length = 0; length < 3; length++, offset *= 0.5f)
            {
                for (int side = 0; side < 3; side++)
                {
                    float angle = side == 2 ? -0.75f : side * 0.75f;
                    float3 target = origin;
                    target.xz += math.mul(float2x2.Rotate(angle), offset);
                    if (_route.TryEscape(target, _runSpeed))
                    {
                        _escapeArea = new WildlifeHabitat { Center = origin, Radius = math.length(offset) * 1.5f };
                        _movement = _traveling;
                        WaitingReason = null;
                        return;
                    }
                }
            }
            _retry = 1;
        }
    }
}
