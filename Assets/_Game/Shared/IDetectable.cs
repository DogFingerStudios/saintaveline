// AI: Let sources expose visibility, continuous noise and timed movement contacts without coupling observers to traversal or Unity.
namespace SaintAveline.Shared
{
    public interface IDetectable
    {
        DetectionSignature Signature { get; }
    }

    public interface IMovementContactSource
    {
        MovementContact Contact { get; }
    }

    public readonly struct MovementContact
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;
        public readonly float Noise;
        public readonly string Surface;
        private readonly double _expires;

        public MovementContact(float x, float y, float z, float noise, string surface, double expires)
        {
            X = x;
            Y = y;
            Z = z;
            Noise = noise;
            Surface = surface;
            _expires = expires;
        }

        public float NoiseAt(double time) => time < _expires ? Noise : 0;
    }

    public readonly struct DetectionSignature
    {
        public float Visibility { get; }
        public float Noise { get; }

        public DetectionSignature(float visibility, float noise)
        {
            Visibility = visibility;
            Noise = noise;
        }
    }
}
