// AI: ActivityDecision resolves permitted commands including optional bird activities, individual requests and site permissions for wildlife.
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    public readonly struct ActivityDecision
    {
        private const HabitatUse _shared = HabitatUse.Feed | HabitatUse.Rest | HabitatUse.Sleep;
        public const HabitatUse Ground = _shared | HabitatUse.Drink;
        public const HabitatUse Birds = _shared | HabitatUse.Groom | HabitatUse.Perch | HabitatUse.Hop;
        public const HabitatUse BirdOptions = Birds | HabitatUse.Drink | HabitatUse.Bathe;
        public readonly HabitatUse Allowed;
        public readonly HabitatUse Choices;
        public readonly bool Automatic;
        public readonly HabitatUse Command;
        public readonly bool FlightOnly;

        public ActivityDecision(HabitatUse allowed, HabitatUse command, bool flightOnly = false,
            HabitatUse automatic = Birds | Ground)
        {
            Command = command;
            Allowed = allowed;
            FlightOnly = flightOnly;
            Automatic = !flightOnly && command == HabitatUse.None;
            Choices = flightOnly ? HabitatUse.None : allowed & (Automatic ? automatic : command);
        }

        public static ActivityDecision ForGround(HabitatUse allowed, GroundActivity command)
        {
            var use = command == GroundActivity.Scheduled ? HabitatUse.None : (HabitatUse)command;
            return new ActivityDecision(allowed & Ground, use);
        }

        public HabitatUse Resolve(HabitatUse? individual = null)
        {
            return individual.HasValue ? Allowed & individual.Value : Choices;
        }

        public static HabitatUse Choose(HabitatUse choices, uint index)
        {
            uint bits = (uint)(choices & (BirdOptions | Ground));
            if (bits == 0)
            {
                return HabitatUse.None;
            }
            uint skip = index % (uint)math.countbits(bits);
            while (skip > 0)
            {
                bits &= bits - 1;
                skip--;
            }
            return (HabitatUse)(bits & (~bits + 1));
        }
    }

    public enum GroundActivity
    {
        Automatic = 0,
        Feed = HabitatUse.Feed,
        Rest = HabitatUse.Rest,
        Sleep = HabitatUse.Sleep,
        Drink = HabitatUse.Drink,
        Scheduled = -1
    }
}
