// AI: Let sources expose visibility and noise without coupling observers to traversal or Unity.
namespace SaintAveline.Shared
{
    public interface IDetectable
    {
        DetectionSignature Signature { get; }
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
