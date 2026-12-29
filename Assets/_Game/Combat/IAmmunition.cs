// AI: Define shot and reload behavior independently of shooter identity.
using System;

namespace SaintAveline.Combat
{
    public interface IAmmunition
    {
        bool CanFire { get; }
        bool CanReload { get; }
        bool TryConsumeRound();
        void FinishReload();
        string InventoryLabel(string weaponName);
    }

    // AI: Each weapon retains its own counts even while another strategy is active.
    public sealed class LimitedAmmunition : IAmmunition
    {
        private readonly int _capacity;
        public int Loaded { get; private set; }
        public int Reserve { get; private set; }
        public bool CanFire => Loaded > 0;
        public bool CanReload => Loaded < _capacity && Reserve > 0;

        public LimitedAmmunition(int capacity, int loaded, int reserve)
        {
            if (capacity < 1 || loaded < 0 || loaded > capacity || reserve < 0)
            {
                throw new ArgumentException("Invalid magazine capacity or ammunition count.");
            }
            _capacity = capacity;
            Loaded = loaded;
            Reserve = reserve;
        }

        public bool TryConsumeRound()
        {
            if (!CanFire)
            {
                return false;
            }
            Loaded--;
            return true;
        }

        public void FinishReload()
        {
            int transfer = Math.Min(_capacity - Loaded, Reserve);
            Loaded += transfer;
            Reserve -= transfer;
        }

        public string InventoryLabel(string weaponName) => $"{weaponName}   {Loaded}/{Reserve}";
    }

    // AI: Unlimited shooters can fire and animate reloads without changing the weapon's counts.
    public sealed class UnlimitedAmmunition : IAmmunition
    {
        public static UnlimitedAmmunition Instance { get; } = new();

        private UnlimitedAmmunition()
        {
        }

        public bool CanFire => true;
        public bool CanReload => true;
        public bool TryConsumeRound() => true;
        public void FinishReload()
        {
        }

        public string InventoryLabel(string weaponName) => weaponName;
    }
}
