using UnityEngine;

namespace SaintAveline
{
    // AI: Sample the shader's cloud field once at the sun for direct lighting and shadows.
    internal static class CloudField
    {
        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 1664525u ^ (uint)y * 1013904223u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                return (h & 65535u) / 65535f;
            }
        }

        private static float Noise(Vector2 position)
        {
            int x = Mathf.FloorToInt(position.x);
            int y = Mathf.FloorToInt(position.y);
            float u = Mathf.SmoothStep(0, 1, position.x - x);
            float v = Mathf.SmoothStep(0, 1, position.y - y);
            return Mathf.Lerp(Mathf.Lerp(Hash(x, y), Hash(x + 1, y), u),
                Mathf.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), u), v);
        }

        public static float Sample(Vector3 direction, float cover, Vector2 offset)
        {
            Vector2 plane = new Vector2(direction.x, direction.z) / (Mathf.Max(0, direction.y) + .22f);
            Vector2 p = plane * 2 - offset;
            float low = Noise(p) * .57f + Noise(p * 2.04f + Vector2.one * 9) * .29f +
                Noise(p * 4.21f + Vector2.one * 22) * .14f;
            float high = Noise(plane * 3.7f - offset * .55f + Vector2.one * 28);
            float threshold = Mathf.Lerp(.79f, .29f, cover);
            return Mathf.Max(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(threshold - .09f, threshold + .10f, low)),
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(threshold + .08f, threshold + .27f, high)) * .48f);
        }
    }
}
