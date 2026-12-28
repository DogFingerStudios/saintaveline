// AI: Start ground navigation when habitats load, manage test controls and display the range crosshair and camera-facing labels above the live ECS habitat boundaries.
using System.Collections.Generic;
using SaintAveline.Wildlife;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace SaintAveline.Testing
{
    public sealed partial class WildlifeRange : MonoBehaviour
    {
        [SerializeField] private Renderer _floor;
        [SerializeField] private float _labelHeight = 3.5f;
        private readonly List<LineRenderer> _rings = new List<LineRenderer>();
        private World _world;
        private EntityQuery _sites;
        private float _refresh;
        private GUIStyle _label;

        private void Start()
        {
            Tint(_floor, new Color(0.40f, 0.47f, 0.37f));
            _world = World.DefaultGameObjectInjectionWorld;
            InitializeControls();
            _sites = _world.EntityManager.CreateEntityQuery(typeof(WildlifeHabitat), typeof(HabitatLabel));
        }

        private void OnDestroy()
        {
            RemoveGround();
            if (_world != null && _world.IsCreated)
            {
                _sites.Dispose();
                _owners.Dispose();
                _members.Dispose();
            }
        }

        private MaterialPropertyBlock _properties;

        private void Tint(Renderer target, Color color)
        {
            _properties ??= new MaterialPropertyBlock();
            _properties.SetColor("_BaseColor", color);
            target.SetPropertyBlock(_properties);
        }

        private LineRenderer CreateRing(List<LineRenderer> pool)
        {
            var ring = new GameObject().AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.sharedMaterial = _floor.sharedMaterial;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = 0.09f;
            ring.positionCount = 80;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = 2 * Mathf.PI * i / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
            }
            pool.Add(ring);
            return ring;
        }

        private void Update()
        {
            UpdateControls();
            // AI: The SubScene loads asynchronously and can be edited during Play Mode.
            if (Time.unscaledTime < _refresh || !_world.IsCreated)
            {
                return;
            }
            _refresh = Time.unscaledTime + 0.5f;
            using var sites = _sites.ToEntityArray(Allocator.Temp);
            var manager = _world.EntityManager;
            for (int i = 0; i < sites.Length; i++)
            {
                var site = manager.GetComponentData<WildlifeHabitat>(sites[i]);
                if (_herd && !_groundStarted && site.Territory == _herd.Territory)
                {
                    StartGround();
                }
                var ring = i < _rings.Count ? _rings[i] : CreateRing(_rings);
                ring.name = manager.GetComponentData<HabitatLabel>(sites[i]).Name.ToString();
                ring.transform.position = (Vector3)site.Center + Vector3.up * 0.04f;
                ring.transform.localScale = Vector3.one * site.Radius;
                Tint(ring, Color.HSVToRGB((int)site.Kind * 0.15f, 0.65f, 1f));
                ring.enabled = true;
            }
            for (int i = sites.Length; i < _rings.Count; i++)
            {
                _rings[i].enabled = false;
            }
        }

        private void OnGUI()
        {
            DrawLabels();
            DrawControls();
        }

        private void DrawLabels()
        {
            Camera camera = Camera.main;
            if (!camera || Event.current.type != EventType.Repaint)
            {
                return;
            }
            _label ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 15
            };
            foreach (var ring in _rings)
            {
                Vector3 point = camera.WorldToScreenPoint(ring.transform.position + Vector3.up * _labelHeight);
                if (ring.enabled && point.z > 0)
                {
                    GUI.Box(new Rect(point.x - 78, Screen.height - point.y - 14, 156, 28), ring.name, _label);
                }
            }
            Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(center.x - 3, center.y - 3, 6, 6), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(center.x - 1, center.y - 1, 2, 2), Texture2D.whiteTexture);
        }
    }
}
