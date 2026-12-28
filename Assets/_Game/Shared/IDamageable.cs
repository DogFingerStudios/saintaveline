// AI: Define directional and direct damage handling for game entities and simulation hitboxes without Unity dependencies.
namespace SaintAveline.Shared
{
    public interface IDamageable
    {
        // AI: Return remaining health, or NaN when the target does not track health.
        float TakeDamage(float amount);
        float TakeDamage(float amount, ShotDirection direction);
    }

    public readonly struct ShotDirection
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public ShotDirection(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }
}
