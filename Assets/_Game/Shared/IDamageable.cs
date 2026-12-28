// AI: Define damage handling for game entities and simulation hitboxes without Unity dependencies.
namespace SaintAveline.Shared
{
    public interface IDamageable
    {
        // AI: Return remaining health, or NaN when the target does not track health.
        float TakeDamage(float amount);
    }
}
