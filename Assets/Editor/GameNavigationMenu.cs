// AI: GameNavigationMenu selects 1 km cells by name, Scene view or grid, bakes their assets and checks crossings.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaintAveline.Wildlife;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

internal sealed class GameNavigationMenu : EditorWindow
{
    private const string _navigationRoot = "Assets/_Game/Scenes/Game/Navigation";
    private const string _scene = "Assets/_Game/Scenes/Game.unity";
    [NonSerialized] private GroundProfile[] _profiles;
    [NonSerialized] private NavigationZone[] _zones;
    private readonly HashSet<NavigationZone> _selected = new();
    private readonly HashSet<GroundProfile> _agents = new();
    private readonly Dictionary<int, Hash128> _assets = new();
    private readonly Dictionary<string, string> _pending = new();
    [NonSerialized] private GroundProfile[] _queue;
    [NonSerialized] private NavigationZone[] _regions;
    private int _profile;
    private int _region;
    private double _started;
    private bool _changedOnly;
    private AsyncOperation _operation;
    private NavMeshData _candidate;
    private List<NavMeshBuildSource> _sources;
    private Vector2 _scroll;
    [NonSerialized] private NavigationZoneLookup _lookup;
    [NonSerialized] private int _namedZone;

    [MenuItem("Tools/Saint Aveline/Rebake Game Navigation")]
    private static void Open()
    {
        var window = GetWindow<GameNavigationMenu>("Island Navigation");
        window.minSize = new Vector2(410, 440);
        if (window._queue == null)
        {
            window.Refresh();
        }
    }

    [MenuItem("Tools/Saint Aveline/Update NavMesh Zone Names")]
    private static void UpdateZoneNames()
    {
        if (!CanBake())
        {
            Debug.LogWarning("[Navigation] Open Game alone in Edit Mode to update Zone names.");
            return;
        }
        var window = GetWindow<GameNavigationMenu>("Island Navigation");
        if (window._queue != null)
        {
            window.ShowNotification(new GUIContent("Wait for the bake to finish."));
            return;
        }
        if (window._zones == null || window._zones.Any(zone => !zone))
        {
            window.Refresh();
        }
        else
        {
            window.RefreshNames();
        }
        window.ShowNotification(new GUIContent($"Updated {window._lookup.Options.Length - 1} Zone names"));
        window.Repaint();
    }

    private void RefreshNames()
    {
        string previous = _namedZone > 0 ? _lookup.Options[_namedZone] : null;
        _lookup = new NavigationZoneLookup(SceneManager.GetActiveScene());
        if (previous != null)
        {
            _namedZone = Mathf.Max(0, Array.IndexOf(_lookup.Options, previous));
            ApplyNamedZone();
        }
    }

    private void ApplyNamedZone()
    {
        _selected.Clear();
        if (_namedZone > 0)
        {
            _selected.UnionWith(_lookup.Cells(_lookup.Options[_namedZone], _zones, _agents));
        }
    }

    private static bool CanBake()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
            SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == _scene;
    }

    private void Refresh()
    {
        _profiles = FindObjectsByType<GroundNavigationSurface>(FindObjectsSortMode.None)
            .Where(p => p.gameObject.scene == SceneManager.GetActiveScene()).Select(p => p.Profile).Where(p => p)
            .Distinct().OrderBy(p => p.name).ToArray();
        _zones = FindObjectsByType<NavigationZone>(FindObjectsSortMode.None)
            .Where(z => z.gameObject.scene == SceneManager.GetActiveScene())
            .OrderByDescending(z => z.transform.position.z).ThenBy(z => z.transform.position.x).ToArray();
        _namedZone = 0;
        RefreshNames();
        _agents.Clear();
        _agents.UnionWith(_profiles);
        SelectZones(Selection.gameObjects.Select(g => g.GetComponentInParent<NavigationZone>()).Where(z => z && _zones.Contains(z)));
        if (_selected.Count == 0)
        {
            SelectZones(_zones.Where(IsDowntown));
        }
    }

    private static bool IsDowntown(NavigationZone zone)
    {
        return zone.WorldBounds.Contains(new Vector3(450, 0, -800));
    }

    private void SelectZones(IEnumerable<NavigationZone> zones)
    {
        _namedZone = 0;
        _selected.Clear();
        _selected.UnionWith(zones);
    }

    private void SelectVisibleTiles()
    {
        var view = SceneView.lastActiveSceneView;
        if (!view || !view.camera)
        {
            ShowNotification(new GUIContent("Open a Scene view first."));
            return;
        }

        var planes = GeometryUtility.CalculateFrustumPlanes(view.camera);
        SelectZones(_zones.Where(zone => GeometryUtility.TestPlanesAABB(planes, zone.WorldBounds)));
        if (_selected.Count == 0)
        {
            ShowNotification(new GUIContent("No navigation tiles in view."));
        }
    }

    private void OnGUI()
    {
        if (_queue != null && _queue.Length > 0)
        {
            int done = _profile * _regions.Length + _region;
            int total = _queue.Length * _regions.Length;
            double elapsed = EditorApplication.timeSinceStartup - _started;
            string eta = done == 0 ? "estimating" : $"{elapsed * (total - done) / done:F0}s left";
            EditorGUILayout.LabelField($"{done}/{total} completed, {elapsed:F0}s elapsed, {eta}");
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), (done + (_operation?.progress ?? 0)) / total,
                $"{_queue[_profile]?.name} / {_regions[_region]?.name}");
            if (GUILayout.Button("Cancel Bake"))
            {
                Stop();
            }
            return;
        }
        if (!CanBake())
        {
            EditorGUILayout.HelpBox("Open Game alone in Edit Mode. Close open SubScenes.", UnityEditor.MessageType.Info);
            return;
        }
        if (_lookup == null || _profiles == null || _zones == null || _profiles.Any(p => !p) || _zones.Any(z => !z))
        {
            Refresh();
        }
        if (_zones.Length != 36 || _profiles.Length != 4 ||
            _profiles.Select(p => p.AgentTypeID).Distinct().Count() != 4 ||
            _zones.Any(z => z.transform.childCount != 4))
        {
            EditorGUILayout.HelpBox("Reload Game and check AI Navigation for four profiles and 36 zones.", UnityEditor.MessageType.Error);
            if (GUILayout.Button("Refresh"))
            {
                Refresh();
            }
            return;
        }
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUI.BeginChangeCheck();
        foreach (var p in _profiles)
        {
            if (EditorGUILayout.ToggleLeft(p.name, _agents.Contains(p)))
            {
                _agents.Add(p);
            }
            else
            {
                _agents.Remove(p);
            }
        }
        _namedZone = EditorGUILayout.Popup("Gameplay Zone", _namedZone, _lookup.Options);
        if (EditorGUI.EndChangeCheck() && _namedZone > 0)
        {
            ApplyNamedZone();
        }
        if (_namedZone > 0 && _agents.Count > 0 && _selected.Count == 0)
        {
            EditorGUILayout.HelpBox("No matching cells. Check the Zone trigger and selected profiles.", UnityEditor.MessageType.Warning);
        }
        EditorGUILayout.LabelField($"North ↑    {_selected.Count} cells selected. Hover for names.");
        for (int row = 0; row < 6; row++)
        {
            EditorGUILayout.BeginHorizontal();
            for (int col = 0; col < 6; col++)
            {
                var zone = _zones[row * 6 + col];
                var content = new GUIContent($"{col},{5 - row}", $"{zone.name} at {zone.transform.position}");
                bool selected = _selected.Contains(zone);
                bool next = GUILayout.Toggle(selected, content, "Button");
                if (selected == next)
                {
                    continue;
                }
                _namedZone = 0;
                if (next)
                {
                    _selected.Add(zone);
                }
                else
                {
                    _selected.Remove(zone);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Waterfront (4)"))
        {
            SelectZones(_zones.Where(IsDowntown));
        }
        if (GUILayout.Button("All Zones"))
        {
            SelectZones(_zones);
        }
        if (GUILayout.Button("Clear"))
        {
            SelectZones(Array.Empty<NavigationZone>());
        }
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("Select Visible Tiles"))
        {
            SelectVisibleTiles();
        }
        using (new EditorGUI.DisabledScope(_agents.Count == 0 || _selected.Count == 0))
        {
            if (GUILayout.Button("Bake Selected"))
            {
                Run(false);
            }
            if (GUILayout.Button("Bake Changed in Selection"))
            {
                Run(true);
            }
        }
        if (GUILayout.Button("Bake All Crossings Only"))
        {
            BakeAllCrossings();
        }
        using (new EditorGUI.DisabledScope(_agents.Count == 0))
        {
            if (GUILayout.Button("Check Downtown Crossings"))
            {
                foreach (var profile in _agents)
                {
                    Validate(profile);
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }

    private static ZoneCrossingBake GetCrossings(GroundProfile profile)
    {
        if (profile.Crossings)
        {
            return profile.Crossings;
        }
        string path = $"{_navigationRoot}/{profile.name.Replace(" ", "")}Crossings.asset";
        var bake = AssetDatabase.LoadAssetAtPath<ZoneCrossingBake>(path);
        if (!bake)
        {
            bake = CreateInstance<ZoneCrossingBake>();
            AssetDatabase.CreateAsset(bake, path);
        }
        profile.AssignCrossings(bake);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssetIfDirty(profile);
        return bake;
    }

    private static void SaveCrossings(ZoneCrossingBake bake)
    {
        EditorUtility.SetDirty(bake);
        AssetDatabase.SaveAssetIfDirty(bake);
    }

    private static Terrain[] IslandTerrains(Scene scene)
    {
        // AI: Use the same terrain order as runtime sampling, including prefab instances.
        var terrains = Terrain.activeTerrains
            .Where(terrain => terrain.gameObject.scene == scene && terrain.isActiveAndEnabled && terrain.terrainData)
            .ToArray();
        if (terrains.Length == 0)
        {
            throw new InvalidOperationException("Enable the island terrain before baking crossings.");
        }
        return terrains;
    }

    private void BakeAllCrossings()
    {
        var terrains = IslandTerrains(_zones[0].gameObject.scene);
        var tiles = _zones.SelectMany(zone => zone.GetComponentsInChildren<GroundNavigationSurface>()).ToArray();
        foreach (var profile in _profiles)
        {
            var group = tiles.Where(tile => tile.Profile == profile).ToArray();
            if (group.Length != _zones.Length || group.Any(tile => !tile.isActiveAndEnabled ||
                !tile.Surface.isActiveAndEnabled || !tile.Surface.navMeshData || tile.Surface.agentTypeID != profile.AgentTypeID))
            {
                throw new InvalidOperationException($"Check all active tiles and saved bakes for {profile.name}.");
            }

            // AI: Reconnect in grid order so each pair is sampled once, including edges without links.
            var candidate = CreateInstance<ZoneCrossingBake>();
            try
            {
                foreach (var tile in group)
                {
                    tile.Disconnect();
                }
                foreach (var tile in group)
                {
                    tile.RefreshLinks(candidate, terrains);
                }
                if (candidate.Count != 60)
                {
                    throw new InvalidOperationException($"Expected 60 boundaries for {profile.name}, found {candidate.Count}. Check the zone grid.");
                }
                var bake = GetCrossings(profile);
                candidate.name = bake.name;
                EditorUtility.CopySerialized(candidate, bake);
                SaveCrossings(bake);
                Debug.Log($"[Navigation] Baked {bake.Count} boundaries for {profile.name}.", bake);
            }
            finally
            {
                DestroyImmediate(candidate);
                foreach (var tile in group)
                {
                    tile.EnsureConnected();
                }
            }
        }
    }

    private void Run(bool changedOnly)
    {
        Physics.SyncTransforms();
        _queue = _profiles.Where(_agents.Contains).ToArray();
        _regions = _zones.Where(_selected.Contains).ToArray();
        _profile = 0;
        _region = 0;
        _started = EditorApplication.timeSinceStartup;
        _changedOnly = changedOnly;
        EditorApplication.update += Tick;
    }

    private void OnDisable()
    {
        Stop();
    }

    private void Stop()
    {
        EditorApplication.update -= Tick;
        if (_candidate && !EditorUtility.IsPersistent(_candidate))
        {
            NavMeshBuilder.Cancel(_candidate);
            DestroyImmediate(_candidate);
        }
        _candidate = null;
        _operation = null;
        _sources = null;
        _queue = null;
        _regions = null;
        _assets.Clear();
        _pending.Clear();
        Repaint();
    }

    private void Tick()
    {
        try
        {
            var profile = _queue[_profile];
            if (!CanBake() || !profile || !_regions[_region])
            {
                Stop();
                return;
            }
            Repaint();
            var zone = _regions[_region];
            var owner = zone.GetComponentsInChildren<GroundNavigationSurface>().Single(p => p.Profile == profile);
            if (!owner.isActiveAndEnabled || !owner.Surface.isActiveAndEnabled || owner.Surface.agentTypeID != profile.AgentTypeID)
            {
                throw new InvalidOperationException($"Check {profile.name} in {zone.name}.");
            }
            if (_operation == null && StartZone(owner, zone))
            {
                return;
            }
            if (_operation != null && !_operation.isDone)
            {
                return;
            }
            _operation = null;
            _sources = null;
            if (_candidate)
            {
                Save(owner, zone);
                NavigationZoneBake.Record(_pending);
                _pending.Clear();
            }
            if (++_region < _regions.Length)
            {
                return;
            }
            _region = 0;
            if (++_profile == _queue.Length)
            {
                Debug.Log($"[Navigation] Finished {_regions.Length} zones for {_queue.Length} profiles in {EditorApplication.timeSinceStartup - _started:F1}s.");
                Stop();
            }
        }
        catch (Exception error)
        {
            Stop();
            Debug.LogException(error);
        }
    }

    private bool StartZone(GroundNavigationSurface owner, NavigationZone zone)
    {
        var surface = owner.Surface;
        var t = surface.transform;
        if (t.rotation != Quaternion.identity || t.lossyScale != Vector3.one)
        {
            throw new InvalidOperationException($"Check rotation and scale on {surface.name}.");
        }
        var settings = surface.GetBuildSettings();
        settings.maxJobWorkers = 2;
        settings.preserveTilesOutsideBounds = true;
        var bounds = new Bounds(surface.center, surface.size);
        // AI: Include entire boundary tiles despite float rounding. Partial outside tiles are excluded.
        bounds.Expand(0.02f);
        var world = new Bounds(bounds.center + t.position, bounds.size);
        world.Expand(new Vector3(12, 0, 12));
        _sources = IslandNavigationSources.Collect(surface, world);
        string key = NavigationZoneBake.Key(surface, zone);
        string hash = NavigationZoneBake.Fingerprint(_sources, settings, bounds, _assets);
        if (_changedOnly && surface.navMeshData && File.Exists(key) && File.ReadAllText(key) == hash)
        {
            return false;
        }

        int index = Array.IndexOf(_zones, zone);
        string cell = $"Zone_{index % 6}_{5 - index / 6}";
        _candidate = new NavMeshData(surface.agentTypeID)
        {
            position = t.position,
            rotation = t.rotation,
            name = surface.navMeshData ? surface.navMeshData.name : cell + "_" + owner.Profile.name.Replace(" ", "")
        };
        _pending[key] = hash;
        _operation = NavMeshBuilder.UpdateNavMeshDataAsync(_candidate, settings, _sources, bounds);
        if (_operation == null)
        {
            throw new InvalidOperationException($"Could not start {surface.name} in {zone.name}.");
        }
        return true;
    }

    private void Save(GroundNavigationSurface owner, NavigationZone zone)
    {
        var surface = owner.Surface;
        var saved = surface.navMeshData;
        var terrains = IslandTerrains(owner.gameObject.scene);
        var crossings = GetCrossings(owner.Profile);
        bool committed = false;
        owner.Disconnect();
        surface.RemoveData();
        try
        {
            if (IsDowntown(zone))
            {
                // AI: Replace just this zone in the live graph while checking crossings before committing its data.
                surface.navMeshData = _candidate;
                surface.AddData();
                owner.RefreshLinks();
                Validate(owner.Profile);
                owner.Disconnect();
                surface.RemoveData();
            }
            if (saved)
            {
                EditorUtility.CopySerialized(_candidate, saved);
                EditorUtility.SetDirty(saved);
                AssetDatabase.SaveAssetIfDirty(saved);
                DestroyImmediate(_candidate);
            }
            else
            {
                string cell = _candidate.name.Substring(0, _candidate.name.LastIndexOf('_'));
                if (!AssetDatabase.IsValidFolder($"{_navigationRoot}/{cell}"))
                {
                    AssetDatabase.CreateFolder(_navigationRoot, cell);
                }
                string path = AssetDatabase.GenerateUniqueAssetPath($"{_navigationRoot}/{cell}/{_candidate.name}.asset");
                AssetDatabase.CreateAsset(_candidate, path);
                saved = _candidate;
                EditorUtility.SetDirty(surface);
                EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
            }
            _candidate = null;
            committed = true;
            crossings.Invalidate(saved);
        }
        finally
        {
            owner.Disconnect();
            surface.RemoveData();
            surface.navMeshData = saved;
            surface.AddData();
            owner.RefreshLinks(committed ? crossings : null, terrains);
        }
        SaveCrossings(crossings);
        Debug.Log($"[Navigation] Saved {zone.name} / {owner.Profile.name} and refreshed its crossings.", owner);
    }

    private static void Validate(GroundProfile profile)
    {
        var filter = new NavMeshQueryFilter
        {
            agentTypeID = profile.AgentTypeID,
            areaMask = 1
        };
        for (int area = (int)GroundArea.Grassland; area <= (int)GroundArea.DirtRoad; area++)
        {
            filter.areaMask |= 1 << area;
        }
        var points = new Vector3[]
        {
            new Vector3(554, -2.9f, -971), new Vector3(353.4f, -2.93f, -965.5f),
            new Vector3(300, -2.93f, -700), new Vector3(600, -2.93f, -700)
        };
        var path = new NavMeshPath();
        for (int i = 0; i < points.Length; i++)
        {
            var from = points[i];
            var to = points[(i + 1) % points.Length];
            if (!NavMesh.SamplePosition(from, out var start, 8, filter) ||
                !NavMesh.SamplePosition(to, out var end, 8, filter) ||
                !NavMesh.CalculatePath(start.position, end.position, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete ||
                !NavMesh.CalculatePath(end.position, start.position, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                throw new InvalidOperationException($"{profile.name} cannot cross between {from} and {to}.");
            }
        }
        Debug.Log($"[Navigation] {profile.name} passed eight downtown crossings.", profile);
    }
}
