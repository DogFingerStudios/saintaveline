using System;
using UnityEngine;

namespace KeepDriving
{
    internal sealed class SnowTracks : IDisposable
    {
        private const int _Resolution = 512;
        private const float _MapWidth = 32f;
        private const float _PixelsPerMeter = _Resolution / _MapWidth;
        private const float _RefreshSeconds = .12f;
        private static readonly int _TrackTexture = Shader.PropertyToID("_StAvSnowTracks");
        private static readonly int _TrackArea = Shader.PropertyToID("_StAvSnowTrackArea");
        private readonly Texture2D _texture = new(_Resolution, _Resolution, TextureFormat.R8, false, true)
        {
            name = "Snow impressions",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        private readonly byte[] _pixels = new byte[_Resolution * _Resolution];
        private readonly Mark[] _marks = new Mark[2048];
        private int _nextMark, _count;
        private bool _dirty = true;
        private Vector2 _mapMin;
        private float _nextRefresh, _lastBurial;

        private struct Mark
        {
            public Vector2 Center;
            public Vector2 Forward;
            public float HalfLength, HalfWidth, Burial;
        }

        public void Add(Vector2 center, Vector2 forward, float length, float width, float burial)
        {
            _marks[_nextMark] = new Mark
            {
                Center = center,
                Forward = forward,
                HalfLength = length * .5f,
                HalfWidth = width * .5f,
                Burial = burial
            };
            _nextMark = (_nextMark + 1) % _marks.Length;
            _count = Mathf.Min(_count + 1, _marks.Length);
            _dirty = true;
        }

        public void Update(Vector2 mapPosition, float burial)
        {
            var wantedMin = new Vector2(Mathf.Floor(mapPosition.x / 2f) * 2f, Mathf.Floor(mapPosition.y / 2f) * 2f)
                - Vector2.one * (_MapWidth * .5f);
            if (Time.time >= _nextRefresh && (_dirty || wantedMin != _mapMin || burial - _lastBurial >= .012f))
            {
                _mapMin = wantedMin;
                _lastBurial = burial;
                _nextRefresh = Time.time + _RefreshSeconds;
                _dirty = false;
                Array.Clear(_pixels, 0, _pixels.Length);
                for (int index = 0; index < _count; index++)
                {
                    Rasterize(_marks[index], burial);
                }

                _texture.SetPixelData(_pixels, 0);
                _texture.Apply(false, false);
                Shader.SetGlobalTexture(_TrackTexture, _texture);
            }

            Shader.SetGlobalVector(_TrackArea, new Vector4(_mapMin.x, _mapMin.y, 1f / _MapWidth, 0f));
        }

        private void Rasterize(Mark mark, float burial)
        {
            float opacity = 1f - (burial - mark.Burial);
            if (opacity <= 0f)
            {
                return;
            }

            Vector2 side = new(mark.Forward.y, -mark.Forward.x);
            Vector2 center = (mark.Center - _mapMin) * _PixelsPerMeter;
            float radius = (mark.HalfLength + mark.HalfWidth) * _PixelsPerMeter;
            int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius));
            int maxX = Mathf.Min(_Resolution - 1, Mathf.CeilToInt(center.x + radius));
            int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius));
            int maxY = Mathf.Min(_Resolution - 1, Mathf.CeilToInt(center.y + radius));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var offset = (new Vector2(x + .5f, y + .5f) - center) / _PixelsPerMeter;
                    float along = Vector2.Dot(offset, mark.Forward) / mark.HalfLength;
                    float across = Vector2.Dot(offset, side) / mark.HalfWidth;
                    float shape = Mathf.Max(Mathf.Abs(along), Mathf.Abs(across));
                    byte strength = (byte)(255f * opacity * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1f, shape))));
                    int pixel = y * _Resolution + x;
                    if (strength > _pixels[pixel])
                    {
                        _pixels[pixel] = strength;
                    }
                }
            }
        }

        public void Dispose()
        {
            Shader.SetGlobalVector(_TrackArea, Vector4.zero);
            Shader.SetGlobalTexture(_TrackTexture, Texture2D.blackTexture);
            UnityEngine.Object.Destroy(_texture);
        }
    }
}
