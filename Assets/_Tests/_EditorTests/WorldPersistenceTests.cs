// AI: Exercise clock, weather, world objects, loose pickups, vehicle cargo, player waypoints and zone discoveries, inventory transfers, traversal and NPC behavior and persistence with isolated saves, plus Editor overlay controls.
using System;
using System.IO;
using System.Reflection;
using KeepDriving;
using NUnit.Framework;
using SaintAveline;
using SaintAveline.Persistence;
using SaintAveline.Shared;
using UnityEngine;

public sealed class WorldPersistenceTests
{
    [Serializable]
    private sealed class WeatherValues
    {
        public float RainIntensity = -1;
        public float SnowIntensity = -1;
        public float PrecipitationBlend = -1;
        public float Wetness = -1;
        public float PuddleLevel = -1;
        public float SnowCoverage = -1;
        public float WindHeading = -1;
    }

    private string _directory;
    private SaveFileStorage _storage;
    private GameObject _host;
    private GameTimeController _time;
    private WeatherController _weather;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        _storage = new SaveFileStorage(_directory);
        CreateWorld();
    }

    private void CreateWorld()
    {
        _host = new GameObject("Persistence test") { hideFlags = HideFlags.HideAndDontSave };
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_host, scene);
        _time = _host.AddComponent<GameTimeController>();
        _weather = _host.AddComponent<WeatherController>();
        InvokeLifecycle("OnEnable");
    }

    private void InvokeLifecycle(string callback)
    {
        // AI: SendMessage asserts when a gameplay component is not running in Edit Mode.
        foreach (var controller in new MonoBehaviour[] { _time, _weather })
        {
            controller.GetType().GetMethod(callback, BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(controller, null);
        }
    }

    private void RemoveWorld()
    {
        if (_host)
        {
            InvokeLifecycle("OnDisable");
            var scene = _host.scene;
            UnityEngine.Object.DestroyImmediate(_host);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    [TearDown]
    public void TearDown()
    {
        RemoveWorld();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Test]
    public void ContinueRestoresTheDestinationClockAndWeatherWithoutReplayingEvents()
    {
        var session = new GameSession(_storage, "Game", () => 0).WithWorld();
        GameClock.Current.Restore(9, 1439.75);
        _time.PauseTime();
        _weather.SetPreset(WeatherController.WeatherPreset.Clear);
        float cover = _weather.CloudCover;
        var id = session.Save("Night");
        var slot = _storage.Discover().Latest;
        StringAssert.Contains("Day 10   23:59", slot.WorldSummary);
        Assert.AreEqual(3, _storage.Read(id).Sections.Length);
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        int events = 0;
        _time.OnMinutePassed += () => events++;
        var loaded = pending.Complete("Game");
        Assert.AreEqual(2, _time.CurrentWeek);
        Assert.AreEqual(3, _time.CurrentDay);
        Assert.AreEqual(1439.75, GameClock.Current.MinuteOfDay);
        Assert.IsFalse(_time.IsRunning);
        Assert.AreEqual(0, events);
        Assert.AreEqual(cover, _weather.CloudCover);
        _time.ResumeTime();
        _time.AdvanceMinutes(1);
        Assert.AreEqual(1, events);
        Assert.AreEqual(10, _time.TotalDaysElapsed);
        loaded.Overwrite(slot);
        StringAssert.Contains("Clear", _storage.Discover().Latest.WorldSummary);
    }

    [Test]
    public void SurfaceAccumulationAndTransitionRoundTrip()
    {
        var session = new GameSession(_storage, "Game", () => 0).WithWorld();
        Guid id = session.Save("Storm");
        var data = _storage.Read(id);
        var weather = Array.Find(data.Sections, section => section.Id == "world.weather");
        weather.Json = @"{""Version"":1,""Preset"":2,""RainIntensity"":0.7,""SnowIntensity"":0.4,
            ""MaximumSnowCoverage"":0.8,""CloudCover"":0.6,""PrecipitationBlend"":0.5,
            ""WindSpeed"":4,""WindHeading"":180,""GustStrength"":2,""CloudOffset"":{""x"":1,""y"":2},
            ""Wetness"":0.35,""PuddleLevel"":0.3,""SnowCoverage"":0.25}";
        _storage.Write(id, data);
        var loaded = new SessionLoad(_storage, _storage.Discover().Latest, "Game", () => 0).Complete("Game");
        Assert.AreEqual(0.6f, _weather.CloudCover);
        Assert.AreEqual(new Vector2(1, 2), _weather.CloudOffset);
        var roundTrip = _storage.Read(loaded.Save("Restored"));
        string json = Array.Find(roundTrip.Sections, section => section.Id == "world.weather").Json;
        var values = JsonUtility.FromJson<WeatherValues>(json);
        Assert.AreEqual(0.7f, values.RainIntensity);
        Assert.AreEqual(0.4f, values.SnowIntensity);
        Assert.AreEqual(0.5f, values.PrecipitationBlend);
        Assert.AreEqual(0.35f, values.Wetness);
        Assert.AreEqual(0.3f, values.PuddleLevel);
        Assert.AreEqual(0.25f, values.SnowCoverage);
        Assert.AreEqual(180f, values.WindHeading);
    }

    [Test]
    public void MissingWorldSectionsCannotBeMistakenForLegacySaves()
    {
        var id = new GameSession(_storage, "Game", () => 0).WithWorld().Save("Incomplete");
        var data = _storage.Read(id);
        data.Sections = Array.FindAll(data.Sections, section => section.Id == GameSession.SectionId);
        _storage.Write(id, data);
        Assert.IsNull(_storage.Discover().Latest);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [TestCase("world.clock")]
    [TestCase("world.weather")]
    public void BadWorldDataIsRejectedBeforeAnyChanges(string sectionId)
    {
        var session = new GameSession(_storage, "Game", () => 0).WithWorld();
        var id = session.Save("Broken");
        var slot = _storage.Discover().Latest;
        var data = _storage.Read(id);
        Array.Find(data.Sections, section => section.Id == sectionId).Json = "{}";
        _storage.Write(id, data);
        _time.SetTime(1, 15);
        Assert.Throws<InvalidDataException>(() => new SessionLoad(_storage, slot, "Game", () => 0));
        Assert.AreEqual(75, GameClock.Current.MinuteOfDay);
        Assert.IsNull(_storage.Discover().Latest);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [Test]
    public void LegacySlotKeepsSceneDefaultsUntilOverwritten()
    {
        var id = new GameSession(_storage, "Game", () => 0).Save("Old");
        var slot = _storage.Discover().Latest;
        Assert.IsNull(slot.WorldSummary);
        _time.SetTime(8, 15);
        var restored = new SessionLoad(_storage, slot, "Game", () => 0).Complete("Game").WithWorld();
        Assert.AreEqual(495, GameClock.Current.MinuteOfDay);
        Assert.AreEqual(1, _storage.Read(id).Sections.Length);
        restored.Overwrite(slot);
        Assert.AreEqual(3, _storage.Read(id).Sections.Length);
        Assert.AreEqual(1, _storage.Read(id, true).Sections.Length);
    }

    private PlayerEntity CreatePlayer()
    {
        var body = new GameObject("Test player") { hideFlags = HideFlags.HideAndDontSave };
        body.transform.SetParent(_host.transform);
        body.AddComponent<FPSMovement>();
        var player = body.AddComponent<PlayerEntity>();
        player.EquippedItemPos = body.transform;
        return player;
    }

    private static MapLabeler AddMapLabeler(PlayerEntity player)
    {
        var labeler = player.gameObject.AddComponent<MapLabeler>();
        var setup = new UnityEditor.SerializedObject(labeler);
        setup.FindProperty("_circlePrefab").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Game/VFX/AreaSelectionMarker/AreaSelectionMarker.prefab");
        setup.ApplyModifiedPropertiesWithoutUndo();
        return labeler;
    }

    [Test]
    public void ZoneHistoryFollowsTheSelectedSlotAndResetsForNewGames()
    {
        var player = CreatePlayer();
        var manager = player.gameObject.AddComponent<ZoneManager>();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        var first = new[] { Guid.NewGuid().ToString("N") };
        var second = new[] { Guid.NewGuid().ToString("N") };
        manager.RestoreDiscoveries(first);
        var slotA = session.Save("First pier");
        manager.RestoreDiscoveries(second);
        var slotB = session.Save("Second pier");

        void CheckSlot(Guid id, string[] expected)
        {
            var slot = System.Linq.Enumerable.First(_storage.Discover().Slots, item => item.Id == id);
            new SessionLoad(_storage, slot, "Game", () => 0).Complete("Game", player);
            Assert.That(manager.CaptureDiscoveries(), Is.EqualTo(expected));
        }

        CheckSlot(slotA, first);
        CheckSlot(slotB, second);
        new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        Assert.That(manager.CaptureDiscoveries(), Is.Empty);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void LegacyPlayerSectionsClearZoneHistory(int version)
    {
        var player = CreatePlayer();
        var manager = player.gameObject.AddComponent<ZoneManager>();
        var body = new PlayerPersistence();
        body.Bind(player);
        manager.RestoreDiscoveries(new[] { Guid.NewGuid().ToString("N") });
        string json = @"{""Version"":" + version + @",""Rotation"":{""w"":1},""Health"":100,""MaxHealth"":100,""Waypoints"":[]}";
        body.PrepareRestore(json)();
        Assert.That(manager.CaptureDiscoveries(), Is.Empty);
    }

    [TestCase("invalid")]
    [TestCase("duplicate")]
    public void InvalidZoneIdsFailBeforeRestoringPlayer(string issue)
    {
        var player = CreatePlayer();
        var manager = player.gameObject.AddComponent<ZoneManager>();
        var body = new PlayerPersistence();
        body.Bind(player);
        string id = Guid.NewGuid().ToString("N");
        manager.RestoreDiscoveries(new[] { id });
        var state = body.ReadState(body.CaptureState());
        state.DiscoveredZones = issue == "duplicate" ? new[] { id, id } : new[] { "invalid" };
        Assert.Throws<InvalidDataException>(() => body.PrepareRestore(JsonUtility.ToJson(state)));
        Assert.That(manager.CaptureDiscoveries(), Is.EqualTo(new[] { id }));
    }

    [Test]
    public void ZoneAssetIdentitiesMatchTheirMetadata()
    {
        var guids = UnityEditor.AssetDatabase.FindAssets("t:ZoneData", new[] { "Assets/_Game/Zones" });
        Assert.That(guids, Is.Not.Empty);
        foreach (string guid in guids)
        {
            var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            var data = UnityEditor.AssetDatabase.LoadAssetAtPath<ZoneData>(path);
            Assert.That(data.LocationId, Is.EqualTo(guid), path);
        }
    }

    [Test]
    public void WaypointEditsPersistAndOnlyTemporaryPointsClearOnArrival()
    {
        var player = CreatePlayer();
        var labeler = AddMapLabeler(player);
        var position = new Vector3(35, 0, -50);
        labeler.SavePoint("Pier", position, default);
        labeler.SavePoint("Dock", position, new WaypointOptions(2, true), "Pier");
        labeler.SavePoint("Home", position, new WaypointOptions(1, false));
        Assert.IsFalse(player.LabeledPoints.ContainsKey("Pier"));
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Destinations");
        RemoveWorld();
        CreateWorld();
        player = CreatePlayer();
        labeler = AddMapLabeler(player);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.AreEqual(2, player.OptionsFor("Dock").Icon);
        Assert.IsTrue(player.OptionsFor("Dock").RemoveOnArrival);
        labeler.CheckArrivals(position + Vector3.right * 6);
        Assert.AreEqual(2, player.LabeledPoints.Count);
        labeler.CheckArrivals(position + Vector3.right * 5);
        Assert.IsFalse(player.LabeledPoints.ContainsKey("Dock"));
        Assert.IsFalse(player.WaypointSettings.ContainsKey("Dock"));
        Assert.AreEqual(position, player.LabeledPoints["Home"]);
        labeler.RemovePoint("Home");
        Assert.IsEmpty(player.LabeledPoints);
        Assert.IsEmpty(player.WaypointSettings);
        Assert.IsFalse(Array.Exists(player.gameObject.scene.GetRootGameObjects(), root => root.GetComponent<WaypointMapMarker>()));
    }

    [Test]
    public void LegacyWaypointDefaultsToFirstIconAndStaysOnArrival()
    {
        var state = JsonUtility.FromJson<PlayerPersistence.Waypoint>(@"{""Name"":""Pier"",""Position"":{""x"":2,""y"":3,""z"":4}}");
        Assert.AreEqual(0, state.Icon);
        Assert.IsFalse(state.RemoveOnArrival);
    }

    [Test]
    public void WaypointsRestoreNamesAndWorldMarkersBeforeStart()
    {
        var player = CreatePlayer();
        var pier = new Vector3(-8.5f, -2f, 42.75f);
        player.LabeledPoints["Pier 2"] = Vector3.zero;
        player.LabeledPoints["Pier 2"] = pier;
        player.LabeledPoints["Café"] = Vector3.forward;
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Map");
        RemoveWorld();
        CreateWorld();
        player = CreatePlayer();
        var labeler = AddMapLabeler(player);
        var points = player.LabeledPoints;
        points.Add("Other slot", Vector3.left);
        for (int attempt = 0; attempt < 2; attempt++)
        {
            SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
            Assert.AreEqual(2, points.Count);
            Assert.AreEqual(pier, points["Pier 2"]);
            Assert.AreEqual(Vector3.forward, points["Café"]);
            var roots = labeler.gameObject.scene.GetRootGameObjects();
            var markers = Array.FindAll(roots, root => root.name == "AreaSelectionMarker(Clone)");
            Assert.AreEqual(2, markers.Length);
            player.transform.position += Vector3.up;
            CollectionAssert.AreEquivalent(points.Values, Array.ConvertAll(markers, marker => marker.transform.position));
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void EmptyAndLegacySavesClearWaypointsAndMarkers(bool legacy)
    {
        var player = CreatePlayer();
        AddMapLabeler(player);
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        var empty = session.Save("Empty");
        if (legacy)
        {
            var data = _storage.Read(empty);
            var section = Array.Find(data.Sections, entry => entry.Id == "player.body");
            // AI: Use the original body schema independently of current field order.
            section.Json = @"{""Version"":1,""Position"":{""x"":0,""y"":0,""z"":0},
                ""Rotation"":{""x"":0,""y"":0,""z"":0,""w"":1},""LookPitch"":0,""Health"":100,""MaxHealth"":100}";
            _storage.Write(empty, data);
        }
        player.LabeledPoints.Add("Home", Vector3.right);
        var populated = session.Save("Home");
        void Load(Guid id)
        {
            var slot = System.Linq.Enumerable.First(_storage.Discover().Slots, item => item.Id == id);
            new SessionLoad(_storage, slot, "Game", () => 0).Complete("Game", player);
        }
        Load(populated);
        Assert.AreEqual(1, player.LabeledPoints.Count);
        Load(empty);
        Assert.IsEmpty(player.LabeledPoints);
        Assert.IsFalse(Array.Exists(player.gameObject.scene.GetRootGameObjects(), root => root.name == "AreaSelectionMarker(Clone)"));
    }

    [TestCase("duplicate")]
    [TestCase("blank")]
    [TestCase("position")]
    public void InvalidWaypointsFailBeforeChangingScenes(string issue)
    {
        var player = CreatePlayer();
        player.LabeledPoints.Add("Pier", Vector3.zero);
        player.LabeledPoints.Add("Market", new Vector3(12345, 0, 0));
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Map");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "player.body");
        var original = section.Json;
        section.Json = issue switch
        {
            "duplicate" => original.Replace("Market", "Pier"),
            "blank" => original.Replace("Market", "  "),
            _ => original.Replace("12345", "9999999999999999999999999")
        };
        Assert.AreNotEqual(original, section.Json);
        _storage.Write(slot, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
        Assert.AreEqual(2, player.LabeledPoints.Count);
    }

    [Test]
    public void ContinueRestoresPoseAndHealthToTheNewPlayer()
    {
        var source = CreatePlayer();
        var position = new Vector3(-52.75f, 4.25f, 871f);
        var rotation = Quaternion.Euler(0, 137, 0);
        source.transform.SetPositionAndRotation(position, rotation);
        source.MaxHealth = 125;
        source.Health = 38;
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(source);
        // AI: Simulate mouse look without locking the cursor or reading input in Edit Mode.
        typeof(FPSMovement).GetField("_xRotation", BindingFlags.NonPublic |
            BindingFlags.Instance).SetValue(source.GetComponent<FPSMovement>(), -24f);
        session.Save("Pier");
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        var player = CreatePlayer();
        float notified = 0;
        player.OnHealthChanged += health => notified = health;
        var loaded = pending.Complete("Game", player);
        Assert.AreEqual(position, player.transform.position);
        Assert.Less(Quaternion.Angle(rotation, player.transform.rotation), .05f);
        Assert.AreEqual(-24f, player.GetComponent<FPSMovement>().LookPitch);
        Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
        Assert.AreEqual(125, player.MaxHealth);
        Assert.AreEqual(38, player.Health);
        Assert.AreEqual(38, notified);
        player.Heal(10);
        loaded.Overwrite(_storage.Discover().Latest);
        player.Health = 100;
        new SessionLoad(_storage, _storage.Discover().Latest, "Game", () => 0).Complete("Game", player);
        Assert.AreEqual(48, player.Health);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void OlderSavesKeepSpawnAndHealthUntilOverwritten(bool hasWorld)
    {
        var session = new GameSession(_storage, "Game", () => 0);
        if (hasWorld)
        {
            session.WithWorld();
        }
        var id = session.Save("Legacy");
        var slot = _storage.Discover().Latest;
        var player = CreatePlayer();
        player.transform.position = Vector3.right * 10;
        player.Health = 85;
        var loaded = new SessionLoad(_storage, slot, "Game", () => 0).Complete("Game", player);
        Assert.AreEqual(Vector3.right * 10, player.transform.position);
        Assert.AreEqual(85, player.Health);
        Assert.IsFalse(_storage.Discover().Latest.HasPlayer);
        loaded.Overwrite(slot);
        Assert.IsTrue(_storage.Discover().Latest.HasPlayer);
        Assert.AreEqual(hasWorld ? 3 : 1, _storage.Read(id, true).Sections.Length);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void BrokenPlayerSectionFailsPreflightAndContinueUsesOlderSlot(bool missing)
    {
        var player = CreatePlayer();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        var valid = session.Save("Good");
        var id = session.Save("Broken");
        var slot = System.Linq.Enumerable.First(_storage.Discover().Slots, item => item.Id == id);
        var data = _storage.Read(id);
        if (missing)
        {
            data.Sections = Array.FindAll(data.Sections, item => item.Id != "player.body");
        }
        else
        {
            Array.Find(data.Sections, item => item.Id == "player.body").Json = "{}";
        }
        _storage.Write(id, data);
        player.Health = 62;
        Assert.Throws<InvalidDataException>(() => new SessionLoad(_storage, slot, "Game", () => 0));
        Assert.AreEqual(62, player.Health);
        Assert.AreEqual(valid, SessionLoad.PrepareLatest(_storage, "Game", () => 0).SlotId);
        Assert.AreEqual(1, _storage.Discover().Slots.Count);
    }

    [Test]
    public void InvalidHealthCannotReplaceGoodSave()
    {
        var player = CreatePlayer();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        var id = session.Save("Valid");
        player.Health = player.MaxHealth + 1;
        Assert.Throws<InvalidDataException>(() => session.Overwrite(_storage.Discover().Latest));
        Assert.AreEqual(id, _storage.Discover().Latest.Id);
    }

    private static ItemEntity Give(CharacterEntity owner, string path)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Items/" + path + ".prefab");
        var item = UnityEngine.Object.Instantiate(prefab, owner.EquippedItemPos).GetComponent<ItemEntity>();
        Assert.GreaterOrEqual(owner.AddItemToInventory(item), 0);
        return item;
    }

    [Test]
    public void RestoreSparseInventoryWithDuplicateWeaponsAndEquippedLight()
    {
        var source = CreatePlayer();
        var first = (Pistol1Entity)Give(source, "Pistol1/PF_Pistol1");
        Assert.AreEqual(12, first.LoadedRounds);
        Assert.AreEqual(36, first.SpareRounds);
        Assert.IsTrue(first.Ammunition.TryConsumeRound());
        first.BeginReload();
        first.UpdateReload(2f);
        Assert.IsTrue(first.Ammunition.TryConsumeRound());
        first.BeginReload();
        first.UpdateReload(.5f);
        Assert.IsTrue(first.Reloading);
        Give(source, "Pistol1/PF_Pistol1");
        var light = (FlashlightEntity)Give(source, "Flashlight/PF_Flashlight");
        light.FlashlightLight.enabled = true;
        source.SetEquippedItem(light);
        source.SwapInventorySlots(2, 29);
        Give(source, "RustyKnife/PF_RustyKnife");
        Give(source, "Phone1/PF_Phone1");
        Give(source, "Book001/PF_Book");
        source.SwapInventorySlots(0, 18);
        var saved = new GameSession(_storage, "Game", () => 0).WithPlayer(source);
        saved.Save("Loadout");
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        var destination = CreatePlayer();
        Give(destination, "Pistol1/PF_Pistol1");
        var session = pending.Complete("Game", destination);
        var items = destination.Inventory;
        Assert.IsNull(items[0]);
        Assert.AreEqual(6, System.Linq.Enumerable.Count(items, item => item != null));
        Assert.AreSame(items[29], destination.EquippedItem);
        Assert.IsTrue(((FlashlightEntity)items[29]).FlashlightLight.enabled);
        Assert.IsTrue(items[29].gameObject.activeSelf);
        Assert.AreSame(destination, items[29].OwnerEntity);
        Assert.IsInstanceOf<KnifeEntity>(items[2]);
        var restored = (Pistol1Entity)items[18];
        Assert.IsFalse(restored.gameObject.activeSelf);
        Assert.AreEqual(11, restored.LoadedRounds);
        Assert.AreEqual(35, restored.SpareRounds);
        Assert.IsFalse(restored.Reloading);
        Assert.AreEqual(12, ((Pistol1Entity)items[1]).LoadedRounds);
        Assert.AreEqual(36, ((Pistol1Entity)items[1]).SpareRounds);
        destination.StowEquippedItem();
        session.Overwrite(_storage.Discover().Latest);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", destination);
        Assert.IsNull(destination.EquippedItem);
        Assert.IsFalse(destination.Inventory[29].gameObject.activeSelf);
    }

    [Test]
    public void EmptySaveClearsStarterItems()
    {
        var player = CreatePlayer();
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Empty");
        player.SetEquippedItem(Give(player, "Flashlight/PF_Flashlight"));
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.IsNull(player.EquippedItem);
        Assert.IsTrue(System.Linq.Enumerable.All(player.Inventory, item => item == null));
    }

    [Test]
    public void BodyOnlyPlayerSaveKeepsStarterItemsUntilOverwrite()
    {
        var player = CreatePlayer();
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Phase 5.1");
        var data = _storage.Read(id);
        data.Sections = Array.FindAll(data.Sections, section => section.Id != "player.inventory" && section.Id != "player.traversal" && section.Id != "npc.bodies" && section.Id != "world.objects" && section.Id != "world.items" && section.Id != "game.vehicles");
        Array.Find(data.Sections, section => section.Id == GameSession.SectionId).Json =
            JsonUtility.ToJson(new GameSession.State { Version = 3, PlaytimeSeconds = 70 });
        _storage.Write(id, data);
        var starter = Give(player, "Flashlight/PF_Flashlight");
        var slot = _storage.Discover().Latest;
        var session = new SessionLoad(_storage, slot, "Game", () => 0).Complete("Game", player);
        Assert.AreSame(starter, player.Inventory[0]);
        Assert.AreEqual(4, _storage.Read(id).Sections.Length);
        session.Overwrite(slot);
        Assert.AreEqual(10, _storage.Read(id).Sections.Length);
        Assert.AreEqual(4, _storage.Read(id, true).Sections.Length);
    }

    [Test]
    public void OnlyThePlayerSpendsRoundsAndCancelledReloadKeepsTheMagazine()
    {
        var player = CreatePlayer();
        var gun = (Pistol1Entity)Give(player, "Pistol1/PF_Pistol1");
        for (int i = 0; i < 12; i++)
        {
            Assert.IsTrue(gun.Ammunition.TryConsumeRound());
        }
        Assert.IsFalse(gun.Ammunition.TryConsumeRound());
        gun.BeginReload();
        gun.UpdateReload(.5f);
        gun.CancelReload();
        Assert.AreEqual(0, gun.LoadedRounds);
        Assert.AreEqual(36, gun.SpareRounds);
        gun.BeginReload();
        gun.UpdateReload(2f);
        Assert.AreEqual(12, gun.LoadedRounds);
        Assert.AreEqual(24, gun.SpareRounds);
    }

    [Test]
    public void UnlimitedShooterBorrowsEmptyWeaponWithoutChangingSavedRounds()
    {
        var player = CreatePlayer();
        var gun = (Pistol1Entity)Give(player, "Pistol1/PF_Pistol1");
        for (int i = 0; i < 12; i++)
        {
            Assert.IsTrue(gun.Ammunition.TryConsumeRound());
        }
        Assert.IsFalse(gun.Ammunition.CanFire);
        var borrower = _host.AddComponent<CharacterEntity>();
        borrower.EquippedItemPos = _host.transform;
        Assert.AreEqual(0, borrower.AddItemToInventory(gun));
        player.RemoveItemFromInventory(gun);
        Assert.IsTrue(gun.Ammunition.CanFire);
        Assert.IsTrue(gun.Ammunition.TryConsumeRound());
        gun.BeginReload();
        gun.UpdateReload(2f);
        Assert.AreEqual(0, gun.LoadedRounds);
        Assert.AreEqual(36, gun.SpareRounds);

        Assert.AreEqual(0, player.AddItemToInventory(gun));
        borrower.RemoveItemFromInventory(gun);
        Assert.IsFalse(gun.Ammunition.TryConsumeRound());
        Assert.IsTrue(gun.Ammunition.CanReload);
        gun.BeginReload();
        gun.UpdateReload(2f);
        Assert.AreEqual(12, gun.LoadedRounds);
        Assert.AreEqual(24, gun.SpareRounds);
    }

    [Test]
    public void LastPartialMagazineAndEmptyReserveSurviveReload()
    {
        var player = CreatePlayer();
        var gun = (Pistol1Entity)Give(player, "Pistol1/PF_Pistol1");
        var settings = new UnityEditor.SerializedObject(gun);
        settings.FindProperty("_startingReserve").intValue = 2;
        settings.ApplyModifiedPropertiesWithoutUndo();
        for (int i = 0; i < 12; i++)
        {
            Assert.IsTrue(gun.Ammunition.TryConsumeRound());
        }
        gun.BeginReload();
        gun.UpdateReload(2f);
        Assert.AreEqual(2, gun.LoadedRounds);
        Assert.AreEqual(0, gun.SpareRounds);
        Assert.IsTrue(gun.Ammunition.TryConsumeRound());
        Assert.IsTrue(gun.Ammunition.TryConsumeRound());
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Empty pistol");
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        var restored = (Pistol1Entity)player.Inventory[0];
        Assert.IsFalse(restored.Ammunition.TryConsumeRound());
        restored.BeginReload();
        Assert.IsFalse(restored.Reloading);
        Assert.AreEqual(0, restored.SpareRounds);
    }

    [TestCase("unknown")]
    [TestCase("duplicate")]
    [TestCase("equipped")]
    [TestCase("invalidAmmo")]
    [TestCase("missing")]
    public void InvalidInventoryFailsBeforeLoading(string error)
    {
        var player = CreatePlayer();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        var good = session.Save("Good");
        Give(player, "Pistol1/PF_Pistol1");
        Give(player, "Pistol1/PF_Pistol1");
        var id = session.Save("Invalid");
        var slot = System.Linq.Enumerable.First(_storage.Discover().Slots, item => item.Id == id);
        var data = _storage.Read(id);
        var inventory = Array.Find(data.Sections, section => section.Id == "player.inventory");
        switch (error)
        {
            case "unknown":
                inventory.Json = inventory.Json.Replace("3d475f10d076c444d8584c1be775ba38", "missing-id");
                break;
            case "duplicate":
                inventory.Json = inventory.Json.Replace("\"Slot\":2", "\"Slot\":1");
                break;
            case "equipped":
                inventory.Json = inventory.Json.Replace("\"Equipped\":false", "\"Equipped\":true");
                break;
            case "invalidAmmo":
                inventory.Json = inventory.Json.Replace("Loaded\\\":12", "Loaded\\\":-1");
                break;
            case "missing":
                data.Sections = Array.FindAll(data.Sections, section => section != inventory);
                break;
        }
        _storage.Write(id, data);
        Assert.Throws<InvalidDataException>(() => new SessionLoad(_storage, slot, "Game", () => 0));
        Assert.AreEqual(good, SessionLoad.PrepareLatest(_storage, "Game", () => 0).SlotId);
        Assert.AreEqual(1, _storage.Discover().Slots.Count);
    }

    private FPSMovement CreateTraveler()
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player.prefab");
        var body = UnityEngine.Object.Instantiate(prefab, _host.transform);
        var movement = body.GetComponent<FPSMovement>();
        typeof(FPSMovement).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(movement, null);
        return movement;
    }

    [Test]
    public void RestoreCrouchAndCameraAfterSceneChange()
    {
        var source = CreateTraveler();
        var camera = source.GetComponent<CameraToggle>();
        bool third = !camera.ThirdPerson;
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(source.GetComponent<PlayerEntity>());
        var id = session.Save("Crouched");
        var data = _storage.Read(id);
        var section = Array.Find(data.Sections, item => item.Id == "player.traversal");
        var snapshot = JsonUtility.FromJson<TraversalSnapshot>(section.Json);
        snapshot.ThirdPerson = third;
        snapshot.Crouching = true;
        snapshot.VerticalSpeed = -3.25f;
        section.Json = JsonUtility.ToJson(snapshot);
        _storage.Write(id, data);
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        var target = CreateTraveler();
        var controller = target.GetComponent<CharacterController>();
        float height = controller.height;
        float feet = controller.center.y - height * .5f;
        var loaded = pending.Complete("Game", target.GetComponent<PlayerEntity>());
        Assert.IsTrue(target.isCrouching);
        Assert.Less(controller.height, height);
        Assert.AreEqual(feet, controller.center.y - controller.height * .5f, .001f);
        Assert.AreEqual(third, target.GetComponent<CameraToggle>().ThirdPerson);
        Assert.AreEqual(-3.25f, target.VerticalSpeed);
        var saved = _storage.Read(loaded.Save("Again"));
        var next = JsonUtility.FromJson<TraversalSnapshot>(
            Array.Find(saved.Sections, item => item.Id == "player.traversal").Json);
        Assert.IsTrue(next.Crouching);
        Assert.AreEqual(third, next.ThirdPerson);
    }

    [Test]
    public void LadderRestoresHeldHeightFacingAndReservation()
    {
        var traveler = CreateTraveler();
        var ladder = _host.AddComponent<Ladder>();
        var setup = new UnityEditor.SerializedObject(ladder);
        foreach (string field in new[] { "_bottom", "_top", "_deck" })
        {
            var point = new GameObject(field).transform;
            point.SetParent(_host.transform);
            point.position = new Vector3(2, field == "_bottom" ? 0 : 12, 3);
            point.rotation = Quaternion.Euler(0, 90, 0);
            setup.FindProperty(field).objectReferenceValue = point;
        }
        setup.FindProperty("_traversalId").stringValue = Guid.NewGuid().ToString("N");
        setup.ApplyModifiedPropertiesWithoutUndo();
        TraversalTargets.Register(ladder);
        try
        {
            var state = new TraversalSnapshot { Height = 5f, StartedAbove = true, LookYaw = 42 };
            Assert.IsTrue(ladder.TryResume(traveler, state));
            new GameSession(_storage, "Game", () => 0).WithPlayer(traveler.GetComponent<PlayerEntity>()).Save("Ladder");
            traveler.Climber.Release();
            var next = CreateTraveler();
            SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", next.GetComponent<PlayerEntity>());
            Assert.IsTrue(next.Climber.Holding);
            Assert.AreSame(ladder, next.Climber.Rail);
            Assert.AreEqual(5f, next.Climber.Height);
            Assert.AreEqual(42f, next.LookYaw);
            var captured = new TraversalSnapshot();
            Assert.IsTrue(ladder.TryCapture(next, captured));
            Assert.IsTrue(captured.StartedAbove);
            Assert.Less(Vector3.Distance(ladder.Bottom + Vector3.up * 5, next.Climber.Feet), .001f);
            Assert.IsFalse(ladder.TryResume(traveler, state));
            next.Climber.Release();
        }
        finally
        {
            TraversalTargets.Unregister(ladder);
        }
    }

    [Test]
    public void MissingTraversalTargetFallsBackToDestinationSpawn()
    {
        var player = CreatePlayer();
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Missing");
        var data = _storage.Read(id);
        var section = Array.Find(data.Sections, item => item.Id == "player.traversal");
        var state = JsonUtility.FromJson<TraversalSnapshot>(section.Json);
        state.TargetId = Guid.NewGuid().ToString("N");
        section.Json = JsonUtility.ToJson(state);
        _storage.Write(id, data);
        var spawn = new Vector3(10, 3, 8);
        player.transform.position = spawn;
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.AreEqual(spawn, player.transform.position);
    }

    private TruckEntity CreateTruck(string id)
    {
        var body = new GameObject("Truck");
        body.transform.SetParent(_host.transform);
        body.AddComponent<BoxCollider>();
        var truck = body.AddComponent<TruckEntity>();
        var settings = new UnityEditor.SerializedObject(truck);
        settings.FindProperty("_traversalId").stringValue = id;
        settings.ApplyModifiedPropertiesWithoutUndo();
        return truck;
    }

    [Test]
    public void TransferMovesTheSelectionInOrderAndStowsEquipment()
    {
        var player = CreatePlayer();
        var npc = _host.AddComponent<CharacterEntity>();
        npc.EquippedItemPos = _host.transform;
        npc.transform.position = Vector3.zero;
        player.transform.position = Vector3.right * 7.5f;
        var kept = Give(npc, "Flashlight/PF_Flashlight");
        npc.SwapInventorySlots(0, 1);
        var light = Give(player, "Flashlight/PF_Flashlight");
        var gun = (Pistol1Entity)Give(player, "Pistol1/PF_Pistol1");
        gun.Ammunition.TryConsumeRound();
        player.SetEquippedItem(light);
        Assert.IsTrue(InventoryTransferService.TryTransfer(player, npc, new[] { gun, light }, out var error), error);
        Assert.IsNull(player.EquippedItem);
        Assert.IsNull(player.Inventory[0]);
        Assert.IsNull(player.Inventory[1]);
        Assert.AreSame(gun, npc.Inventory[0]);
        Assert.AreSame(kept, npc.Inventory[1]);
        Assert.AreSame(light, npc.Inventory[2]);
        Assert.AreSame(npc, light.OwnerEntity);
        Assert.IsFalse(light.gameObject.activeSelf);
        Assert.AreEqual(11, gun.LoadedRounds);
        Assert.IsTrue(InventoryTransferService.TryTransfer(npc, player, new[] { gun }, out error), error);
        Assert.AreSame(player, gun.OwnerEntity);
        Assert.AreEqual(11, gun.LoadedRounds);
    }

    [TestCase("full")]
    [TestCase("duplicate")]
    [TestCase("foreign")]
    [TestCase("distant")]
    [TestCase("disabled")]
    [TestCase("self")]
    public void RejectedTransferLeavesAllItemsAndEquipmentIntact(string reason)
    {
        var player = CreatePlayer();
        var truck = CreateTruck(Guid.NewGuid().ToString("N"));
        var light = Give(player, "Flashlight/PF_Flashlight");
        var other = Give(player, "Flashlight/PF_Flashlight");
        player.SetEquippedItem(light);
        var selection = new[] { light, other };
        IStorageContainer target = truck;
        switch (reason)
        {
            case "full":
                var settings = new UnityEditor.SerializedObject(truck);
                settings.FindProperty("_cargoCapacity").intValue = 1;
                settings.ApplyModifiedPropertiesWithoutUndo();
                break;
            case "duplicate":
                selection[1] = light;
                break;
            case "foreign":
                selection[1] = Give(CreatePlayer(), "Flashlight/PF_Flashlight");
                break;
            case "distant":
                truck.transform.position = Vector3.forward * 7.51f;
                break;
            case "disabled":
                truck.enabled = false;
                break;
            case "self":
                target = player;
                break;
        }
        Assert.IsFalse(InventoryTransferService.TryTransfer(player, target, selection, out var error));
        Assert.IsNotEmpty(error);
        Assert.AreSame(light, player.EquippedItem);
        Assert.AreSame(light, player.Inventory[0]);
        Assert.AreSame(other, player.Inventory[1]);
        Assert.AreSame(player, light.OwnerEntity);
        Assert.AreEqual(0, truck.Slots.Occupied);
    }

    [Test]
    public void CargoSharesSlotsAndTransfersWithoutEquipmentControls()
    {
        var player = CreatePlayer();
        var truck = CreateTruck(Guid.NewGuid().ToString("N"));
        IStorageContainer container = truck;
        Assert.IsNull(container as IEquipmentUser);
        Assert.AreEqual(12, container.Slots.Count);
        var light = Give(player, "Flashlight/PF_Flashlight");
        var gun = Give(player, "Pistol1/PF_Pistol1");
        Assert.IsTrue(light.CanUseFromInventory);
        Assert.IsFalse(gun.CanUseFromInventory);
        Assert.IsTrue(InventoryTransferService.TryTransfer(player, truck, new[] { light, gun }, out var error), error);
        container.SwapInventorySlots(1, 11);
        Assert.AreSame(gun, container.Slots[11]);
        Assert.IsNull(container.Slots[1]);
        Assert.IsTrue(container.Owns(gun));
        truck.Take(player);
        Assert.AreSame(gun, player.Inventory[0]);
        Assert.IsTrue(InventoryTransferService.TryTransfer(truck, player, new[] { light }, out error), error);
        Assert.AreSame(light, player.Inventory[1]);
        Assert.AreEqual(0, truck.Slots.Occupied);
    }

    [Test]
    public void TruckPrefabSeparatesRearInventoryFromCabAndMeasuresReachAtTailgate()
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Game/Vehicles/ZIL130_MilitaryTruck/Prefabs/ZIL130_Cover.prefab");
        var truck = UnityEngine.Object.Instantiate(prefab, _host.transform).GetComponent<TruckEntity>();
        truck.transform.localScale = Vector3.one;
        truck.transform.rotation = Quaternion.Euler(0, 75, 0);
        var access = truck.GetComponentInChildren<InventoryAccessPoint>();
        var trigger = access.GetComponent<BoxCollider>();
        var chassis = truck.GetComponent<BoxCollider>();
        Assert.IsTrue(trigger.enabled && trigger.isTrigger);
        Assert.IsTrue(chassis.enabled && !chassis.isTrigger);
        Assert.AreSame(truck, chassis.GetComponent<IInteractable>());
        Assert.AreSame(access, trigger.GetComponent<IInteractable>());
        Assert.IsNull(truck.GetComponent<IVehicleAccess>());
        Assert.AreEqual(access.Position, truck.AccessPosition);
        Assert.Less(truck.transform.InverseTransformPoint(access.Position).z, chassis.center.z - chassis.size.z / 2);
        StringAssert.Contains("enter truck", truck.HoverText);

        var player = CreatePlayer();
        var npc = CreateNPC(Guid.NewGuid().ToString("N"));
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(InventoryAccessPoint).GetMethod("OnEnable", flags).Invoke(access, null);
        try
        {
            player.transform.position = access.Position - truck.transform.forward * 7f;
            npc.transform.position = access.Position + Vector3.right;
            Assert.Greater(Vector3.Distance(player.transform.position, truck.transform.position), 7.5f);
            Assert.Contains(truck, new System.Collections.Generic.List<IStorageContainer>(InventoryTransferService.Nearby(player)));
            Assert.Contains(truck, new System.Collections.Generic.List<IStorageContainer>(InventoryTransferService.Nearby(npc)));
            truck.TakeDamage(truck.Health);
            StringAssert.Contains("disabled", truck.HoverText);
            StringAssert.Contains("view inventory", access.HoverText);
            var item = Give(player, "Flashlight/PF_Flashlight");
            Assert.IsTrue(InventoryTransferService.TryTransfer(player, truck, new[] { item }, out _));
            Assert.IsTrue(InventoryTransferService.TryTransfer(truck, npc, new[] { item }, out _));
            Assert.IsTrue(InventoryTransferService.TryTransfer(npc, truck, new[] { item }, out _));
            player.transform.position = access.Position + Vector3.right * 8f;
            Assert.IsFalse(InventoryTransferService.TryTransfer(truck, player, new[] { item }, out _));
            Assert.IsTrue(truck.Owns(item));
            player.transform.position = access.Position;
            Assert.IsTrue(InventoryTransferService.TryTransfer(truck, player, new[] { item }, out _));
            trigger.enabled = false;
            Assert.IsFalse(InventoryTransferService.CanReach(player, truck));
        }
        finally
        {
            typeof(InventoryAccessPoint).GetMethod("OnDisable", flags).Invoke(access, null);
        }
        trigger.enabled = true;
        CollectionAssert.DoesNotContain(InventoryTransferService.Nearby(player), truck);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void OrderedAndSparseCargoKeepOwnershipAndItemStateAcrossTwoLoads(int version)
    {
        string key = Guid.NewGuid().ToString("N");
        var player = CreatePlayer();
        var truck = CreateTruck(key);
        var pistol = (Pistol1Entity)Give(player, "Pistol1/PF_Pistol1");
        Assert.IsTrue(pistol.Ammunition.TryConsumeRound());
        var light = (FlashlightEntity)Give(player, "Flashlight/PF_Flashlight");
        light.FlashlightLight.enabled = true;
        Assert.IsTrue(InventoryTransferService.TryTransfer(player, truck, new ItemEntity[] { pistol, light }, out _));
        int gunSlot = version == 1 ? 0 : 5;
        int lightSlot = version == 1 ? 1 : 11;
        truck.SwapInventorySlots(0, gunSlot);
        truck.SwapInventorySlots(1, lightSlot);
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Cargo");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "game.vehicles");
        var state = JsonUtility.FromJson<VehiclePersistence.State>(section.Json);
        Assert.AreEqual(2, state.Version);
        state.Version = version;
        section.Json = JsonUtility.ToJson(state);
        _storage.Write(slot, data);
        for (int pass = 0; pass < 2; pass++)
        {
            RemoveWorld();
            var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
            CreateWorld();
            player = CreatePlayer();
            truck = CreateTruck(key);
            var settings = new UnityEditor.SerializedObject(truck);
            settings.FindProperty("_cargoCapacity").intValue = 2;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var session = pending.Complete("Game", player);
            Assert.AreEqual(2, truck.Slots.Occupied);
            Assert.AreEqual(0, player.Slots.Occupied);
            pistol = (Pistol1Entity)truck.Slots[gunSlot];
            light = (FlashlightEntity)truck.Slots[lightSlot];
            Assert.IsTrue(truck.Owns(light));
            Assert.IsTrue(truck.Owns(pistol));
            Assert.AreEqual(11, pistol.LoadedRounds);
            Assert.AreEqual(36, pistol.SpareRounds);
            Assert.IsTrue(light.FlashlightLight.enabled);
            StringAssert.Contains(pistol.ItemData.ItemName, truck.CargoHint);
            session.Overwrite(_storage.Discover().Latest);
        }
        Assert.IsTrue(InventoryTransferService.TryTransfer(truck, player, new ItemEntity[] { light, pistol }, out _));
        Assert.AreEqual(0, truck.Slots.Occupied);
        Assert.AreSame(player, pistol.OwnerEntity);
        Assert.AreEqual(11, pistol.LoadedRounds);
    }

    [TestCase("duplicate")]
    [TestCase("equipped")]
    [TestCase("legacy gap")]
    [TestCase("invalid slot")]
    public void InvalidCargoSlotsFailBeforeSceneChange(string problem)
    {
        var truck = CreateTruck(Guid.NewGuid().ToString("N"));
        var player = CreatePlayer();
        var item = Give(player, "Flashlight/PF_Flashlight");
        Assert.IsTrue(InventoryTransferService.TryTransfer(player, truck, new[] { item }, out _));
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Cargo");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "game.vehicles");
        var state = JsonUtility.FromJson<VehiclePersistence.State>(section.Json);
        var cargo = state.Vehicles[0].Cargo;
        var entry = cargo.Items[0];
        switch (problem)
        {
            case "duplicate":
                cargo.Items = new[] { entry, entry };
                break;
            case "equipped":
                entry.Equipped = true;
                break;
            case "legacy gap":
                state.Version = 1;
                entry.Slot = 3;
                break;
            case "invalid slot":
                entry.Slot = CharacterEntity.MaxInventorySize + 1;
                break;
        }
        section.Json = JsonUtility.ToJson(state);
        _storage.Write(slot, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [Test]
    public void ParkedVehiclesRestoreByIdWithFuelDamageAndCargo()
    {
        string first = Guid.NewGuid().ToString("N");
        string second = Guid.NewGuid().ToString("N");
        var player = CreatePlayer();
        var truck = CreateTruck(first);
        CreateTruck(second).TakeDamage(100);
        var body = truck.GetComponent<Rigidbody>();
        body.position = new Vector3(74, 1, 13);
        body.rotation = Quaternion.Euler(0, 68, 0);
        truck.ConsumeFuel(-.5f, 1800);
        truck.TakeDamage(31);
        var light = (FlashlightEntity)Give(player, "Flashlight/PF_Flashlight");
        light.FlashlightLight.enabled = true;
        player.SetEquippedItem(light);
        player.transform.position = truck.AccessPosition;
        truck.Store(player);
        Assert.IsNull(player.EquippedItem);
        Assert.IsNull(player.Inventory[0]);
        Assert.IsNull(light.OwnerEntity);
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Parked");
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        var other = CreateTruck(second);
        var restored = CreateTruck(first);
        var destination = CreatePlayer();
        pending.Complete("Game", destination);
        Assert.IsFalse(other.IsAlive);
        Assert.AreEqual(100, other.FuelPercent);
        Assert.AreEqual(69, restored.Health);
        Assert.AreEqual(75, restored.FuelPercent, .001f);
        Assert.AreEqual(new Vector3(74, 1, 13), restored.transform.position);
        Assert.AreEqual(68, restored.transform.eulerAngles.y, .01f);
        Assert.AreEqual(1, restored.Slots.Occupied);
        destination.transform.position = restored.AccessPosition;
        restored.Take(destination);
        Assert.AreEqual(0, restored.Slots.Occupied);
        var taken = (FlashlightEntity)destination.Inventory[0];
        Assert.AreSame(destination, taken.OwnerEntity);
        Assert.IsTrue(taken.FlashlightLight.enabled);
    }

    [Test]
    public void FullInventoryKeepsSelectedCargoAndEmptyTankDoesNotDamageVehicle()
    {
        var player = CreatePlayer();
        var truck = CreateTruck(Guid.NewGuid().ToString("N"));
        truck.ConsumeFuel(1, 4000);
        Assert.AreEqual(0, truck.FuelPercent);
        Assert.IsTrue(truck.IsAlive);
        var first = Give(player, "Flashlight/PF_Flashlight");
        player.SetEquippedItem(first);
        truck.Store(player);
        player.SetEquippedItem(Give(player, "Flashlight/PF_Flashlight"));
        truck.Store(player);
        truck.SelectNext();
        for (int i = 0; i < CharacterEntity.MaxInventorySize; i++)
        {
            Give(player, "Flashlight/PF_Flashlight");
        }
        truck.Take(player);
        Assert.AreEqual(2, truck.Slots.Occupied);
        player.ClearInventory();
        truck.Take(player);
        Assert.AreSame(first, player.Inventory[0]);
        Assert.AreEqual(1, truck.Slots.Occupied);
    }

    private ItemEntity PlaceBook(string id)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Items/Book001/PF_Book.prefab");
        var book = UnityEngine.Object.Instantiate(prefab, _host.transform).GetComponent<ItemEntity>();
        var setup = new UnityEditor.SerializedObject(book);
        setup.FindProperty("_worldId").stringValue = id;
        setup.ApplyModifiedPropertiesWithoutUndo();
        book.gameObject.SetActive(true);
        return book;
    }

    [Test]
    public void CollectedAndDestroyedPickupsStayGoneAcrossSaves()
    {
        string collected = Guid.NewGuid().ToString("N");
        string destroyed = Guid.NewGuid().ToString("N");
        var player = CreatePlayer();
        var first = PlaceBook(collected);
        var second = PlaceBook(destroyed);
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        Assert.AreEqual(0, player.AddItemToInventory(first));
        UnityEngine.Object.DestroyImmediate(second.gameObject);
        session.Save("Taken");
        for (int i = 0; i < 2; i++)
        {
            RemoveWorld();
            CreateWorld();
            player = CreatePlayer();
            first = PlaceBook(collected);
            second = PlaceBook(destroyed);
            var added = PlaceBook(Guid.NewGuid().ToString("N"));
            session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.IsFalse(second.gameObject.activeSelf);
            Assert.IsTrue(added.gameObject.activeSelf);
            Assert.AreSame(first.ItemData, player.Inventory[0].ItemData);
            session.Overwrite(_storage.Discover().Latest);
        }
    }

    [Test]
    public void DroppedWeaponRestoresOnceWithRoundsAndPickupPhysics()
    {
        var player = CreatePlayer();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        var gun = (Pistol1Entity)Give(player, "Pistol1/PF_Pistol1");
        Assert.IsTrue(gun.Ammunition.TryConsumeRound());
        player.DropItem(gun);
        var position = new Vector3(10, 3, 6);
        gun.transform.position = position;
        string spawnId = gun.SpawnId;
        var slot = session.Save("Dropped");
        RemoveWorld();
        CreateWorld();
        player = CreatePlayer();
        session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.IsNull(player.Inventory[0]);
        var root = Array.Find(_host.scene.GetRootGameObjects(), obj => obj.GetComponent<Pistol1Entity>());
        Assert.IsNotNull(root);
        gun = root.GetComponent<Pistol1Entity>();
        Assert.AreEqual(spawnId, gun.SpawnId);
        Assert.AreEqual(position, gun.transform.position);
        Assert.AreEqual(11, gun.LoadedRounds);
        Assert.IsFalse(gun.GetComponent<Rigidbody>().isKinematic);
        Assert.AreEqual(0, player.AddItemToInventory(gun));
        session.Overwrite(_storage.Discover().Latest);
        var section = Array.Find(_storage.Read(slot).Sections, item => item.Id == "world.items");
        Assert.IsEmpty(JsonUtility.FromJson<WorldItems.State>(section.Json).Items);
    }

    [Test]
    public void DuplicatePickupIdsFailBeforeLoad()
    {
        var book = PlaceBook(Guid.NewGuid().ToString("N"));
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Book");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, item => item.Id == "world.items");
        var state = JsonUtility.FromJson<WorldItems.State>(section.Json);
        state.Removed = new[] { book.WorldId };
        section.Json = JsonUtility.ToJson(state);
        _storage.Write(slot, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
        Assert.IsTrue(book.gameObject.activeSelf);
    }

    [TestCase(8)]
    [TestCase(9)]
    public void WorldItemsRequiredFromSessionNine(int version)
    {
        var player = CreatePlayer();
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(slot);
        data.Sections = Array.FindAll(data.Sections, item => item.Id != "world.items");
        Array.Find(data.Sections, item => item.Id == GameSession.SectionId).Json =
            JsonUtility.ToJson(new GameSession.State { Version = version });
        _storage.Write(slot, data);
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        if (version == 9)
        {
            Assert.IsNull(pending);
            return;
        }
        var session = pending.Complete("Game", player);
        session.Overwrite(_storage.Discover().Latest);
        Assert.AreEqual(10, _storage.Read(slot).Sections.Length);
        Assert.AreEqual(9, _storage.Read(slot, true).Sections.Length);
    }

    [TestCase(7)]
    [TestCase(8)]
    public void VehiclesRequiredFromSessionEight(int version)
    {
        var player = CreatePlayer();
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(slot);
        data.Sections = Array.FindAll(data.Sections, item => item.Id != "world.items" && item.Id != "game.vehicles");
        Array.Find(data.Sections, item => item.Id == GameSession.SectionId).Json =
            JsonUtility.ToJson(new GameSession.State { Version = version });
        _storage.Write(slot, data);
        var load = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        if (version == 8)
        {
            Assert.IsNull(load);
            return;
        }
        var session = load.Complete("Game", player);
        session.Overwrite(_storage.Discover().Latest);
        Assert.AreEqual(10, _storage.Read(slot).Sections.Length);
        Assert.AreEqual(8, _storage.Read(slot, true).Sections.Length);
    }

    [TestCase("fuel")]
    [TestCase("duplicate")]
    [TestCase("health")]
    [TestCase("cargo")]
    public void BadVehicleDataFailsPreflight(string problem)
    {
        var player = CreatePlayer();
        CreateTruck(Guid.NewGuid().ToString("N"));
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Vehicle");
        var data = _storage.Read(id);
        var section = Array.Find(data.Sections, item => item.Id == "game.vehicles");
        var state = JsonUtility.FromJson<VehiclePersistence.State>(section.Json);
        var entry = state.Vehicles[0];
        switch (problem)
        {
            case "fuel":
                entry.Fuel = 101;
                break;
            case "duplicate":
                state.Vehicles = new[] { entry, entry };
                break;
            case "health":
                entry.Health = -1;
                break;
            case "cargo":
                entry.Cargo.Items = new[] { new InventoryPersistence.Entry { Slot = 1, Id = "unknown" } };
                break;
        }
        section.Json = JsonUtility.ToJson(state);
        _storage.Write(id, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [Test]
    public void VehicleResumesAtSavedPoseWithoutMomentum()
    {
        var body = _host.AddComponent<Rigidbody>();
        var position = new Vector3(105, 5, -14);
        var rotation = Quaternion.Euler(0, 128, 0);
        body.position = position;
        body.rotation = rotation;
        var state = new TraversalSnapshot();
        state.CaptureVehicle(body, 25f, 10f);
        body.position = Vector3.zero;
        body.rotation = Quaternion.identity;
        body.linearVelocity = Vector3.forward;
        body.angularVelocity = Vector3.up;
        state.PlaceVehicle(body);
        Assert.AreEqual(position, body.position);
        Assert.Less(Quaternion.Angle(rotation, body.rotation), .05f);
        Assert.AreEqual(Vector3.zero, body.linearVelocity);
        Assert.AreEqual(Vector3.zero, body.angularVelocity);
    }

    [TestCase(4)]
    [TestCase(5)]
    public void OnlyLegacySlotsCanOmitTraversal(int version)
    {
        var player = CreatePlayer();
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(id);
        data.Sections = Array.FindAll(data.Sections, item => item.Id != "player.traversal" && item.Id != "npc.bodies" && item.Id != "world.objects" && item.Id != "world.items" && item.Id != "game.vehicles");
        Array.Find(data.Sections, item => item.Id == GameSession.SectionId).Json =
            JsonUtility.ToJson(new GameSession.State { Version = version, PlaytimeSeconds = 45 });
        _storage.Write(id, data);
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        if (version == 5)
        {
            Assert.IsNull(pending);
            return;
        }
        var restored = pending.Complete("Game", player);
        Assert.AreEqual(5, _storage.Read(id).Sections.Length);
        restored.Overwrite(_storage.Discover().Latest);
        Assert.AreEqual(10, _storage.Read(id).Sections.Length);
    }

    private T Placed<T>(string id) where T : MonoBehaviour, IWorldObject
    {
        var obj = new GameObject("Fixture");
        obj.transform.SetParent(_host.transform);
        var component = obj.AddComponent<T>();
        var setup = new UnityEditor.SerializedObject(component);
        setup.FindProperty("_worldId").stringValue = id;
        setup.ApplyModifiedPropertiesWithoutUndo();
        return component;
    }

    [Test]
    public void FamilyHomeDoorsRestoreTheirIndividualStatesAndRotations()
    {
        const string path = "Assets/_ThirdParty/Buildings/AI_Built_Models/FamilyHome/FamilyHome.prefab";
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab);
        var source = prefab.GetComponentsInChildren<WorldSwitch>(true);
        Assert.AreEqual(24, source.Length);
        var ids = Array.ConvertAll(source, _ => Guid.NewGuid().ToString("N"));

        WorldSwitch[] PlaceHome()
        {
            var home = UnityEngine.Object.Instantiate(prefab, _host.transform);
            var doors = home.GetComponentsInChildren<WorldSwitch>(true);
            for (int i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                Assert.AreEqual("DoorMech", door.GetType().Name);
                Assert.IsNotNull(door.GetComponent<BoxCollider>(), door.name);
                var setup = new UnityEditor.SerializedObject(door);
                setup.FindProperty("_worldId").stringValue = ids[i];
                setup.ApplyModifiedPropertiesWithoutUndo();
            }
            return doors;
        }

        var original = PlaceHome();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        foreach (var door in original)
        {
            door.ApplyValue(WorldValue.Toggle(true));
        }
        var rotations = Array.ConvertAll(original, door => door.transform.localRotation);
        session.Save("Family home");
        RemoveWorld();
        CreateWorld();
        var restored = PlaceHome();
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        for (int i = 0; i < restored.Length; i++)
        {
            var door = restored[i];
            Assert.IsTrue(door.ReadValue().IsOn, door.name);
            Assert.Less(Quaternion.Angle(rotations[i], door.transform.localRotation), 0.1f, door.name);
            door.ApplyValue(WorldValue.Toggle(false));
            Assert.Greater(Quaternion.Angle(rotations[i], door.transform.localRotation), 89f, door.name);
            Assert.Less(Quaternion.Angle(source[i].transform.localRotation, door.transform.localRotation), 0.1f, door.name);
        }
    }

    private OfficeLightSwitch Switch(string id)
    {
        var control = Placed<OfficeLightSwitch>(id);
        var bulb = new GameObject("Bulb");
        bulb.transform.SetParent(control.transform);
        control.Configure(control.transform, new[]
        {
            new OfficeLightSwitch.Fixture
            {
                Light = bulb.AddComponent<Light>(),
                Housing = control.gameObject.AddComponent<MeshRenderer>()
            }
        });
        control.ApplyValue(WorldValue.Toggle(false));
        return control;
    }

    [Test]
    public void DiscoveryPersistsByIdWithoutReplayingEventsAndResetsForNewGame()
    {
        string id = Guid.NewGuid().ToString("N");
        var discovery = Placed<MapDiscovery>(id);
        var marker = discovery.GetComponent<MapMarker>();
        var player = CreatePlayer();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        Assert.IsFalse(marker.IsVisible);
        int notifications = 0;
        discovery.OnDiscovered.AddListener(() => notifications++);
        discovery.Discover();
        discovery.Discover();
        Assert.AreEqual(1, notifications);
        Assert.IsTrue(marker.IsVisible);
        session.Save("Survey");

        RemoveWorld();
        CreateWorld();
        player = CreatePlayer();
        discovery = Placed<MapDiscovery>(id);
        discovery.name = "Renamed pier";
        discovery.OnDiscovered.AddListener(() => notifications++);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.IsTrue(discovery.IsDiscovered);
        Assert.AreEqual(1, notifications);
        new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        Assert.IsFalse(discovery.IsDiscovered);
    }

    [Test]
    public void DialogueCanRevealAnInactiveMarkerWithoutRevealingNearbyMarkers()
    {
        var node = ScriptableObject.CreateInstance<DialogNodeSO>();
        try
        {
            var discovery = Placed<MapDiscovery>(Guid.NewGuid().ToString("N"));
            var other = Placed<MapDiscovery>(Guid.NewGuid().ToString("N"));
            var setup = new UnityEditor.SerializedObject(discovery);
            var nodes = setup.FindProperty("_revealOnDialogue");
            nodes.arraySize = 1;
            nodes.GetArrayElementAtIndex(0).objectReferenceValue = node;
            setup.ApplyModifiedPropertiesWithoutUndo();
            discovery.gameObject.SetActive(false);
            var player = CreatePlayer();
            new GameSession(_storage, "Game", () => 0).WithPlayer(player);
            player.Discoveries.EnterDialogue(node);
            Assert.IsTrue(discovery.IsDiscovered);
            Assert.IsFalse(other.IsDiscovered);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(node);
        }
    }

    [Test]
    public void WorldSwitchesSaveDifferencesByIdAndRestoreInactiveFixtures()
    {
        string a = Guid.NewGuid().ToString("N");
        string b = Guid.NewGuid().ToString("N");
        var changed = Switch(a);
        Switch(b);
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        changed.Interact();
        var slot = session.Save("Lights");
        var data = Array.Find(_storage.Read(slot).Sections, section => section.Id == "world.objects");
        StringAssert.Contains(a, data.Json);
        StringAssert.DoesNotContain(b, data.Json);
        RemoveWorld();
        CreateWorld();
        var other = Switch(b);
        changed = Switch(a);
        changed.name = "Renamed";
        changed.gameObject.SetActive(false);
        var restored = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.IsTrue(changed.ReadValue().IsOn);
        Assert.IsTrue(changed.transform.GetChild(0).gameObject.activeSelf);
        Assert.IsFalse(other.ReadValue().IsOn);
        changed.Interact();
        restored.Overwrite(_storage.Discover().Latest);
        StringAssert.Contains("\"Changes\":[]", Array.Find(_storage.Read(slot).Sections, section => section.Id == "world.objects").Json);
    }

    [TestCase(25f)]
    [TestCase(100f)]
    public void WorldDamageSurvivesAbsentSceneRevision(float damage)
    {
        string id = Guid.NewGuid().ToString("N");
        var prop = Placed<WorldDestructible>(id);
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        prop.TakeDamage(damage);
        session.Save("Damage");
        RemoveWorld();
        CreateWorld();
        var restored = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        restored.Overwrite(_storage.Discover().Latest);
        RemoveWorld();
        CreateWorld();
        prop = Placed<WorldDestructible>(id);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.AreEqual(100f - damage, prop.Health);
        Assert.AreEqual(damage < 100f, prop.gameObject.activeSelf);
    }

    [Test]
    public void TakenContainerItemsStayRemovedAcrossRepeatedSaves()
    {
        string id = Guid.NewGuid().ToString("N");
        WorldContainer CreateContainer()
        {
            var container = Placed<WorldContainer>(id);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Items/Book001/PF_Book.prefab");
            var setup = new UnityEditor.SerializedObject(container);
            var slots = setup.FindProperty("_items");
            slots.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                // AI: The inventory prefab starts hidden. Place visible pickups inside the test container.
                var pickup = UnityEngine.Object.Instantiate(prefab, container.transform);
                pickup.SetActive(true);
                slots.GetArrayElementAtIndex(i).objectReferenceValue = pickup.GetComponent<ItemEntity>();
            }
            setup.ApplyModifiedPropertiesWithoutUndo();
            return container;
        }
        var player = CreatePlayer();
        var source = CreateContainer();
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(player);
        Assert.AreEqual(0, player.AddItemToInventory(source.transform.GetChild(1).GetComponent<ItemEntity>()));
        session.Save("Books");
        for (int i = 0; i < 2; i++)
        {
            RemoveWorld();
            CreateWorld();
            player = CreatePlayer();
            var restored = CreateContainer();
            session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
            Assert.IsTrue(restored.transform.GetChild(0).gameObject.activeSelf);
            Assert.IsFalse(restored.transform.GetChild(1).gameObject.activeSelf);
            Assert.IsTrue(player.Inventory[0]);
            session.Overwrite(_storage.Discover().Latest);
        }
    }

    [TestCase(6)]
    [TestCase(7)]
    public void WorldSectionIsRequiredOnlyForNewSessions(int version)
    {
        var player = CreatePlayer();
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(id);
        data.Sections = Array.FindAll(data.Sections, item => item.Id != "world.objects" && item.Id != "world.items" && item.Id != "game.vehicles");
        Array.Find(data.Sections, item => item.Id == GameSession.SectionId).Json =
            JsonUtility.ToJson(new GameSession.State { Version = version, PlaytimeSeconds = 45 });
        _storage.Write(id, data);
        var load = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        if (version == 7)
        {
            Assert.IsNull(load);
            return;
        }
        var restored = load.Complete("Game", player);
        restored.Overwrite(_storage.Discover().Latest);
        Assert.AreEqual(10, _storage.Read(id).Sections.Length);
        Assert.AreEqual(7, _storage.Read(id, true).Sections.Length);
    }

    [TestCase("duplicate")]
    [TestCase("invalid")]
    [TestCase("slots")]
    public void BadWorldObjectChangesFailBeforeSceneChange(string problem)
    {
        string key = Guid.NewGuid().ToString("N");
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Changes");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "world.objects");
        string record = "{\"Id\":\"" + key + "\",\"Data\":{\"Kind\":1,\"Value\":1}}";
        string changes = problem switch
        {
            "duplicate" => record + "," + record,
            "slots" => record.Replace("\"Kind\":1,\"Value\":1", "\"Kind\":3,\"Taken\":[1,1]"),
            _ => record.Replace("\"Value\":1", "\"Value\":2")
        };
        section.Json = "{\"Version\":1,\"Changes\":[" + changes + "]}";
        _storage.Write(slot, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    private BaseNPC CreateNPC(string id) => CreateNPC<BaseNPC>(id);

    private T CreateNPC<T>(string id) where T : BaseNPC
    {
        var obj = new GameObject("Guard");
        obj.transform.SetParent(_host.transform);
        var npc = obj.AddComponent<T>();
        npc.EquippedItemPos = obj.transform;
        var setup = new UnityEditor.SerializedObject(npc);
        setup.FindProperty("_persistentId").stringValue = id;
        setup.ApplyModifiedPropertiesWithoutUndo();
        return npc;
    }

    [Test]
    public void NPCsRestoreByIdentityAcrossReorderingAndRenaming()
    {
        string first = Guid.NewGuid().ToString("N");
        string second = Guid.NewGuid().ToString("N");
        var guard = CreateNPC(first);
        guard.transform.SetPositionAndRotation(Vector3.right * 27, Quaternion.Euler(0, 73, 0));
        guard.Health = 36;
        guard.MaxHealth = 125;
        CreateNPC(second).gameObject.SetActive(false);
        new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Guards");
        RemoveWorld();
        var load = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        var inactive = CreateNPC(second);
        guard = CreateNPC(first);
        guard.name = "Renamed";
        guard.gameObject.SetActive(false);
        var extra = CreateNPC(Guid.NewGuid().ToString("N"));
        extra.Health = 57;
        load.Complete("Game", CreatePlayer());
        Assert.IsTrue(guard.gameObject.activeSelf);
        Assert.IsFalse(inactive.gameObject.activeSelf);
        Assert.AreEqual(36, guard.Health);
        Assert.AreEqual(125, guard.MaxHealth);
        Assert.AreEqual(Vector3.right * 27, guard.transform.position);
        Assert.AreEqual(73, guard.transform.eulerAngles.y, .01);
        Assert.AreEqual(57, extra.Health);
    }

    [Test]
    public void NPCDeathSurvivesDestructionAndRepeatedSaves()
    {
        string id = Guid.NewGuid().ToString("N");
        var npc = CreateNPC(id);
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        npc.TakeDamage(100);
        UnityEngine.Object.DestroyImmediate(npc.gameObject);
        session.Save("After fade");
        for (int i = 0; i < 2; i++)
        {
            RemoveWorld();
            var load = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
            CreateWorld();
            npc = CreateNPC(id);
            session = load.Complete("Game", CreatePlayer());
            Assert.IsFalse(npc.IsAlive);
            Assert.IsFalse(npc.gameObject.activeSelf);
            Assert.IsNull(npc.StateMachine.CurrentState);
            UnityEngine.Object.DestroyImmediate(npc.gameObject);
            session.Overwrite(_storage.Discover().Latest);
        }
    }

    [Test]
    public void DuplicateSceneNPCIdsAreRejected()
    {
        string id = Guid.NewGuid().ToString("N");
        CreateNPC(id);
        CreateNPC(id.ToUpperInvariant());
        var session = new GameSession(_storage, "Game", () => 0);
        Assert.Throws<InvalidDataException>(() => session.WithPlayer(CreatePlayer()));
    }

    [TestCase(5)]
    [TestCase(6)]
    public void OnlyLegacySessionsCanOmitNPCs(int version)
    {
        var guard = CreateNPC(Guid.NewGuid().ToString("N"));
        var player = CreatePlayer();
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(id);
        data.Sections = Array.FindAll(data.Sections, item => item.Id != "npc.bodies" && item.Id != "world.objects" && item.Id != "world.items" && item.Id != "game.vehicles");
        Array.Find(data.Sections, item => item.Id == GameSession.SectionId).Json =
            JsonUtility.ToJson(new GameSession.State { Version = version, PlaytimeSeconds = 45 });
        _storage.Write(id, data);
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        if (version == 6)
        {
            Assert.IsNull(pending);
            return;
        }
        guard.Health = 72;
        var session = pending.Complete("Game", player);
        Assert.AreEqual(72, guard.Health);
        session.Overwrite(_storage.Discover().Latest);
        Assert.AreEqual(10, _storage.Read(id).Sections.Length);
        Assert.AreEqual(6, _storage.Read(id, true).Sections.Length);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CorruptNPCsAreRejectedBeforeLoading(bool duplicate)
    {
        string first = Guid.NewGuid().ToString("N");
        string second = Guid.NewGuid().ToString("N");
        CreateNPC(first).Health = 42;
        CreateNPC(second);
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Guard");
        var data = _storage.Read(id);
        var section = Array.Find(data.Sections, item => item.Id == "npc.bodies");
        string original = section.Json;
        section.Json = duplicate ? original.Replace(first, second) : original.Replace("\"Health\":42", "\"Health\":-1");
        Assert.AreNotEqual(original, section.Json);
        _storage.Write(id, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [Test]
    public void TransferredPistolKeepsItsMagazineAndNPCEquipmentSlot()
    {
        string id = Guid.NewGuid().ToString("N");
        var player = CreatePlayer();
        var npc = CreateNPC(id);
        var pistol = (Pistol1Entity)Give(player, "Pistol1/PF_Pistol1");
        Assert.IsTrue(pistol.Ammunition.TryConsumeRound());
        npc.AddItemToInventory(pistol);
        player.RemoveItemFromInventory(pistol);
        npc.SetEquippedItem(pistol);
        npc.SwapInventorySlots(0, 29);
        Give(npc, "Pistol1/PF_Pistol1");
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Transfer");
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        npc = CreateNPC(id);
        player = CreatePlayer();
        pending.Complete("Game", player);
        Assert.IsNull(player.Inventory[0]);
        Assert.AreEqual(2, System.Linq.Enumerable.Count(npc.Inventory, item => item != null));
        var weapon = (Pistol1Entity)npc.Inventory[29];
        Assert.AreSame(weapon, npc.EquippedItem);
        Assert.AreSame(npc, weapon.OwnerEntity);
        Assert.AreSame(npc.EquippedItemPos, weapon.transform.parent);
        Assert.AreEqual(12, ((Pistol1Entity)npc.Inventory[0]).LoadedRounds);
        Assert.IsTrue(weapon.Ammunition.TryConsumeRound());
        Assert.AreEqual(11, weapon.LoadedRounds);
        npc.StowEquippedItem();
        player.AddItemToInventory(weapon);
        npc.RemoveItemFromInventory(weapon);
        Assert.IsTrue(weapon.Ammunition.TryConsumeRound());
        Assert.AreEqual(10, weapon.LoadedRounds);
    }

    [Test]
    public void InactiveNPCsKeepUntouchedAndEmptiedInventoriesDistinct()
    {
        string empty = Guid.NewGuid().ToString("N");
        string untouched = Guid.NewGuid().ToString("N");
        var npc = CreateNPC(empty);
        var item = Give(npc, "Book001/PF_Book");
        npc.RemoveItemFromInventory(item);
        UnityEngine.Object.DestroyImmediate(item.gameObject);
        npc.gameObject.SetActive(false);
        CreateNPC(untouched).gameObject.SetActive(false);
        new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Dormant");
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        var guard = CreateNPC(untouched);
        var starter = Give(guard, "Pistol1/PF_Pistol1");
        guard.SetEquippedItem(starter);
        npc = CreateNPC(empty);
        npc.SetEquippedItem(Give(npc, "Pistol1/PF_Pistol1"));
        pending.Complete("Game", CreatePlayer());
        Assert.IsFalse(npc.gameObject.activeSelf);
        Assert.IsFalse(guard.gameObject.activeSelf);
        Assert.AreSame(starter, guard.EquippedItem);
        Assert.IsNull(npc.EquippedItem);
        Assert.IsNull(npc.Inventory[0]);
    }

    [Test]
    public void AbsentNPCInventorySurvivesAnotherSave()
    {
        string id = Guid.NewGuid().ToString("N");
        var npc = CreateNPC(id);
        var light = (FlashlightEntity)Give(npc, "Flashlight/PF_Flashlight");
        light.FlashlightLight.enabled = true;
        npc.SetEquippedItem(light);
        npc.gameObject.SetActive(false);
        new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Light");
        RemoveWorld();
        CreateWorld();
        var session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        session.Overwrite(_storage.Discover().Latest);
        RemoveWorld();
        CreateWorld();
        npc = CreateNPC(id);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.IsFalse(npc.gameObject.activeSelf);
        Assert.IsTrue(((FlashlightEntity)npc.EquippedItem).FlashlightLight.enabled);
    }

    [Test]
    public void Phase61KeepsStarterItemsUntilTheNextSave()
    {
        string id = Guid.NewGuid().ToString("N");
        var npc = CreateNPC(id);
        var player = CreatePlayer();
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "npc.bodies");
        section.Json = @"{""Version"":1,""Members"":[{""Id"":""" + id +
            @""",""Rotation"":{""w"":1},""Health"":52,""MaxHealth"":100,""Active"":true}]}";
        _storage.Write(slot, data);
        var starter = Give(npc, "Book001/PF_Book");
        var session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.AreEqual(52, npc.Health);
        Assert.AreSame(starter, npc.Inventory[0]);
        session.Overwrite(_storage.Discover().Latest);
        var upgraded = Array.Find(_storage.Read(slot).Sections, entry => entry.Id == "npc.bodies");
        StringAssert.Contains("\"Inventory\"", upgraded.Json);
    }

    [TestCase("unknown")]
    [TestCase("slot")]
    public void CorruptNPCInventoryFailsBeforeChangingScenes(string issue)
    {
        var npc = CreateNPC(Guid.NewGuid().ToString("N"));
        Give(npc, "Pistol1/PF_Pistol1");
        var id = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Guard");
        var data = _storage.Read(id);
        var section = Array.Find(data.Sections, item => item.Id == "npc.bodies");
        string original = section.Json;
        section.Json = issue == "unknown"
            ? original.Replace("3d475f10d076c444d8584c1be775ba38", "unknown")
            : original.Replace("\"Slot\":1", "\"Slot\":0");
        Assert.AreNotEqual(original, section.Json);
        _storage.Write(id, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [Test]
    public void MentalStateRestoresByIdAndKeepsUnchangedSceneSettings()
    {
        string id = Guid.NewGuid().ToString("N");
        string other = Guid.NewGuid().ToString("N");
        var npc = CreateNPC(id);
        CreateNPC(other).Profile.MentalState.Comfort = -.3f;
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        var mind = npc.Profile.MentalState;
        mind.Comfort = -.75f;
        mind.Calmness = -.45f;
        mind.Composure = -.25f;
        mind.BaseCalmRate = 0;
        mind.BaseComfortRate = .65f;
        npc.Profile.Personality.Trusting = -.6f;
        npc.Profile.Personality.Empathy = .2f;
        npc.Profile.Personality.Dutifulness = 1;
        npc.gameObject.SetActive(false);
        var slot = session.Save("Panic");
        var json = Array.Find(_storage.Read(slot).Sections, entry => entry.Id == "npc.bodies").Json;
        StringAssert.DoesNotContain("Courage", json);
        StringAssert.DoesNotContain("ReturnToBaseComposureRate", json);
        StringAssert.DoesNotContain("Baseline", json);
        RemoveWorld();
        var pending = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        var second = CreateNPC(other);
        npc = CreateNPC(id);
        npc.Profile.Personality.Courage = .93f;
        npc.Profile.MentalState.ReturnToBaseComposureRate = .44f;
        var restored = pending.Complete("Game", CreatePlayer());
        mind = npc.Profile.MentalState;
        Assert.IsFalse(npc.gameObject.activeSelf);
        Assert.AreEqual(-.3f, second.Profile.MentalState.Comfort);
        Assert.AreEqual(-.75f, mind.Comfort);
        Assert.AreEqual(-.45f, mind.Calmness);
        Assert.AreEqual(-.25f, mind.Composure);
        Assert.IsTrue(npc.IsAggro);
        Assert.AreEqual(0, mind.BaseCalmRate);
        Assert.AreEqual(.65f, mind.BaseComfortRate);
        Assert.AreEqual(.44f, mind.ReturnToBaseComposureRate);
        Assert.AreEqual(-.6f, npc.Profile.Personality.Trusting);
        Assert.AreEqual(.2f, npc.Profile.Personality.Empathy);
        Assert.AreEqual(1, npc.Profile.Personality.Dutifulness);
        Assert.AreEqual(.93f, npc.Profile.Personality.Courage);
        npc.Profile.Personality.Trusting = 0;
        restored.Overwrite(_storage.Discover().Latest);
        json = Array.Find(_storage.Read(slot).Sections, entry => entry.Id == "npc.bodies").Json;
        StringAssert.DoesNotContain("Trusting", json);
        StringAssert.Contains("BaseCalmRate", json);
    }

    [Test]
    public void RecoveryUsesOnlyDestinationCallbacksAndRestartsItsTimer()
    {
        string id = Guid.NewGuid().ToString("N");
        var source = CreateNPC(id).Profile.MentalState;
        source.ShouldCalmDown = () => true;
        source.Calmness = -.6f;
        source.Composure = -.4f;
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        source.ReturnToBaseComposureRate = .3f;
        var slot = session.Save("Recovery");
        var json = Array.Find(_storage.Read(slot).Sections, entry => entry.Id == "npc.bodies").Json;
        StringAssert.DoesNotContain("ShouldCalmDown", json);
        StringAssert.DoesNotContain("_timer", json);
        RemoveWorld();
        CreateWorld();
        var mind = CreateNPC(id).Profile.MentalState;
        var timer = typeof(MentalState).GetField("_timer", BindingFlags.Instance | BindingFlags.NonPublic);
        timer.SetValue(mind, .9f);
        mind.ShouldReturnToBaseComposure = () => true;
        mind.ShouldRegainComfort = () => false;
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.AreEqual(0f, timer.GetValue(mind));
        Assert.IsNull(mind.ShouldCalmDown);
        Assert.AreEqual(.3f, mind.ReturnToBaseComposureRate);
        timer.SetValue(mind, 1f);
        mind.Tick();
        Assert.AreEqual(-.6f, mind.Calmness);
        Assert.AreEqual(.5f, mind.Comfort);
        Assert.Greater(mind.Composure, -.4f);
    }

    [Test]
    public void LegacyNPCsKeepSceneEmotionsAndUpgradeOnSave()
    {
        string id = Guid.NewGuid().ToString("N");
        var npc = CreateNPC(id);
        var player = CreatePlayer();
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "npc.bodies");
        section.Json = @"{""Version"":2,""Members"":[{""Id"":""" + id +
            @""",""Rotation"":{""w"":1},""Health"":64,""MaxHealth"":100,""Active"":true,""UseInitialInventory"":true}]}";
        _storage.Write(slot, data);
        npc.Profile.MentalState.Calmness = .77f;
        var session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.AreEqual(.77f, npc.Profile.MentalState.Calmness);
        Assert.AreEqual(64, npc.Health);
        session.Overwrite(_storage.Discover().Latest);
        StringAssert.Contains("\"Mind\"", Array.Find(_storage.Read(slot).Sections, entry => entry.Id == "npc.bodies").Json);
    }

    [TestCase("Comfort")]
    [TestCase("Unknown")]
    [TestCase("Rate")]
    public void InvalidNPCMindIsRejectedBeforeSceneChange(string field)
    {
        var npc = CreateNPC(Guid.NewGuid().ToString("N"));
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        npc.Profile.MentalState.BaseCalmRate = .75f;
        var slot = session.Save("Invalid");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "npc.bodies");
        var original = section.Json;
        section.Json = field switch
        {
            "Comfort" => original.Replace("\"Comfort\":0.5", "\"Comfort\":2.5"),
            "Unknown" => original.Replace("BaseCalmRate", "UnknownRate"),
            _ => original.Replace("\"Value\":0.75", "\"Value\":-0.75")
        };
        Assert.AreNotEqual(original, section.Json);
        _storage.Write(slot, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [Test]
    public void EditorMentalMenuTracksOneNPCWithoutChangingGameplayActions()
    {
        var type = typeof(BaseNPC).Assembly.GetType("NPCMentalOverlay", true);
        var overlay = Activator.CreateInstance(type);
        var first = CreateNPC(Guid.NewGuid().ToString("N"));
        var second = CreateNPC(Guid.NewGuid().ToString("N"));
        first.Interactions.Add(new InteractionData("follow", "Follow"));
        string Label(BaseNPC npc)
        {
            var menu = (System.Collections.Generic.List<InteractionData>)type.GetMethod("MenuFor")
                .Invoke(overlay, new object[] { npc });
            return menu[menu.Count - 1].description;
        }
        var toggle = type.GetMethod("Toggle");
        Assert.AreEqual("View Mental State", Label(first));
        toggle.Invoke(overlay, new object[] { first });
        Assert.AreEqual("Hide Mental State", Label(first));
        toggle.Invoke(overlay, new object[] { second });
        Assert.AreEqual("View Mental State", Label(first));
        Assert.AreEqual("Hide Mental State", Label(second));
        toggle.Invoke(overlay, new object[] { second });
        Assert.AreEqual("View Mental State", Label(second));
        Assert.AreEqual(1, first.Interactions.Count);
    }

    [Test]
    public void SonUsesRestoredRelationshipForFirstDecision()
    {
        string id = Guid.NewGuid().ToString("N");
        var player = CreatePlayer();
        var son = CreateNPC<SonNPC>(id);
        var traits = son.RelationshipWith(player);
        Assert.AreEqual(.99f, traits.TrustToward);
        traits.TrustToward = -.85f;
        traits.Affection = -.33f;
        traits.FearOf = .92f;
        traits.SuspicionOf = .66f;
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Trust");
        RemoveWorld();
        var load = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        CreateWorld();
        player = CreatePlayer();
        son = CreateNPC<SonNPC>(id);
        var initial = son.RelationshipWith(player);
        Assert.AreEqual(DecisionResult.Obey, DecisionProfile.Evaluate(1, 1, son.Profile.Personality, initial));
        load.Complete("Game", player);
        var restored = son.RelationshipWith(player);
        Assert.AreSame(restored, son.RelationshipWith(player));
        Assert.AreEqual(1, son.Profile.Relationships.Count);
        Assert.AreEqual(-.85f, restored.TrustToward);
        Assert.AreEqual(-.33f, restored.Affection);
        Assert.AreEqual(.92f, restored.FearOf);
        Assert.AreEqual(.66f, restored.SuspicionOf);
        Assert.AreEqual(DecisionResult.Hesitate, DecisionProfile.Evaluate(1, 1, son.Profile.Personality, restored));
    }

    [Test]
    public void DirectedRelationshipsResolveRenamedAndInactiveNPCs()
    {
        string first = Guid.NewGuid().ToString("N");
        string second = Guid.NewGuid().ToString("N");
        var a = CreateNPC(first);
        var b = CreateNPC(second);
        a.Profile.Relationships.Add(b.gameObject, new RelationshipTraits { TrustToward = .75f });
        b.Profile.Relationships.Add(a.gameObject, new RelationshipTraits { TrustToward = -.5f });
        b.gameObject.SetActive(false);
        new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Rivals");
        RemoveWorld();
        CreateWorld();
        b = CreateNPC(second);
        a = CreateNPC(first);
        a.name = "Renamed";
        var player = CreatePlayer();
        a.Profile.Relationships.Add(player.gameObject, new RelationshipTraits());
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.IsFalse(b.gameObject.activeSelf);
        Assert.AreEqual(1, a.Profile.Relationships.Count);
        Assert.AreEqual(.75f, a.Profile.Relationships[b.gameObject].TrustToward);
        Assert.AreEqual(-.5f, b.Profile.Relationships[a.gameObject].TrustToward);
    }

    [Test]
    public void MissingParticipantsKeepBothDirectionsAcrossAnOverwrite()
    {
        string first = Guid.NewGuid().ToString("N");
        string second = Guid.NewGuid().ToString("N");
        var a = CreateNPC(first);
        var b = CreateNPC(second);
        a.Profile.Relationships.Add(b.gameObject, new RelationshipTraits { Affection = .1f });
        b.Profile.Relationships.Add(a.gameObject, new RelationshipTraits { Affection = .2f });
        new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Friends");
        RemoveWorld();
        CreateWorld();
        a = CreateNPC(first);
        var session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.IsEmpty(a.Profile.Relationships);
        session.Overwrite(_storage.Discover().Latest);
        RemoveWorld();
        CreateWorld();
        a = CreateNPC(first);
        b = CreateNPC(second);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.AreEqual(.1f, a.Profile.Relationships[b.gameObject].Affection);
        Assert.AreEqual(.2f, b.Profile.Relationships[a.gameObject].Affection);
    }

    [Test]
    public void DeadTargetsAreNotReconnected()
    {
        string first = Guid.NewGuid().ToString("N");
        string second = Guid.NewGuid().ToString("N");
        var a = CreateNPC(first);
        var b = CreateNPC(second);
        a.Profile.Relationships.Add(b.gameObject, new RelationshipTraits());
        var session = new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer());
        b.TakeDamage(100);
        session.Save("Death");
        RemoveWorld();
        CreateWorld();
        a = CreateNPC(first);
        b = CreateNPC(second);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.IsFalse(b.IsAlive);
        Assert.IsEmpty(a.Profile.Relationships);
    }

    [Test]
    public void Phase63RetainsDefaultRelationshipsUntilNextSave()
    {
        var player = CreatePlayer();
        var son = CreateNPC<SonNPC>(Guid.NewGuid().ToString("N"));
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Legacy");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, item => item.Id == "npc.bodies");
        int start = section.Json.IndexOf(",\"Relationships\":", StringComparison.Ordinal);
        section.Json = section.Json.Substring(0, start).Replace("\"Version\":5", "\"Version\":3") + "}";
        _storage.Write(slot, data);
        var initial = son.RelationshipWith(player);
        var session = SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.AreSame(initial, son.RelationshipWith(player));
        session.Overwrite(_storage.Discover().Latest);
        var upgraded = Array.Find(_storage.Read(slot).Sections, item => item.Id == "npc.bodies");
        StringAssert.Contains("\"To\":\"player\"", upgraded.Json);
    }

    [TestCase("unknown")]
    [TestCase("duplicate")]
    [TestCase("invalid")]
    [TestCase("self")]
    public void InvalidRelationshipsFailBeforeSceneChange(string issue)
    {
        var player = CreatePlayer();
        string id = Guid.NewGuid().ToString("N");
        var a = CreateNPC(id);
        var b = CreateNPC(Guid.NewGuid().ToString("N"));
        a.Profile.Relationships.Add(player.gameObject, new RelationshipTraits { FearOf = .75f });
        a.Profile.Relationships.Add(b.gameObject, new RelationshipTraits());
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Validate");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "npc.bodies");
        string original = section.Json;
        section.Json = issue switch
        {
            "unknown" => original.Replace("\"player\"", "\"" + Guid.NewGuid().ToString("N") + "\""),
            "duplicate" => original.Replace("\"player\"", "\"" + b.PersistentId.ToUpperInvariant() + "\""),
            "invalid" => original.Replace("\"FearOf\":0.75", "\"FearOf\":1.75"),
            _ => original.Replace("\"player\"", "\"" + id + "\"")
        };
        Assert.AreNotEqual(original, section.Json);
        _storage.Write(slot, data);
        Assert.IsNull(SessionLoad.PrepareLatest(_storage, "Game", () => 0));
    }

    [Test]
    public void OverlayKeepsPlayerFirstAndOnlyOneRelationshipExpanded()
    {
        var npc = CreateNPC(Guid.NewGuid().ToString("N"));
        var friend = CreateNPC(Guid.NewGuid().ToString("N"));
        var player = CreatePlayer();
        npc.Profile.Relationships.Add(friend.gameObject, new RelationshipTraits());
        npc.Profile.Relationships.Add(player.gameObject, new RelationshipTraits());
        var overlay = OpenOverlay(npc);
        MoveOverlay(overlay, 1, 1);
        Assert.AreSame(player.gameObject, PrivateField<GameObject>(overlay, "_expanded"));
        MoveOverlay(overlay, 1, 1);
        Assert.AreSame(friend.gameObject, PrivateField<GameObject>(overlay, "_expanded"));
        MoveOverlay(overlay, 0, -1);
        Assert.IsNull(PrivateField<GameObject>(overlay, "_expanded"));
        MoveOverlay(overlay, 0, 1);
        npc.Profile.Relationships.Remove(player.gameObject);
        MoveOverlay(overlay, 0, 1);
        Assert.AreEqual(3, PrivateField<int>(overlay, "_selected"));
        Assert.AreSame(friend.gameObject, PrivateField<GameObject>(overlay, "_expanded"));
        UnityEngine.Object.DestroyImmediate(friend.gameObject);
        MoveOverlay(overlay, 1, 0);
        Assert.AreEqual(2, PrivateField<int>(overlay, "_selected"));
        Assert.IsNull(PrivateField<GameObject>(overlay, "_expanded"));
    }

    [Test]
    public void OverlaySectionsCollapseIndependentlyAndScrollWithSelection()
    {
        var npc = CreateNPC(Guid.NewGuid().ToString("N"));
        for (int i = 0; i < 25; i++)
        {
            var friend = CreateNPC(Guid.NewGuid().ToString("N"));
            npc.Profile.Relationships.Add(friend.gameObject, new RelationshipTraits());
        }
        var overlay = OpenOverlay(npc);
        MoveOverlay(overlay, 0, -1);
        MoveOverlay(overlay, 1, 0);
        Assert.AreEqual(2, PrivateField<int>(overlay, "_selected"));
        MoveOverlay(overlay, -1, -1);
        MoveOverlay(overlay, -1, -1);
        MoveOverlay(overlay, 1, 1);
        CollectionAssert.AreEqual(new[] { false, true, false }, PrivateField<bool[]>(overlay, "_open"));
        MoveOverlay(overlay, 1, 1);
        MoveOverlay(overlay, 25, 1);
        var layout = overlay.GetType().GetMethod("Layout", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.AreEqual(180f, layout.Invoke(overlay, new object[] { 180f }));
        Assert.Greater(PrivateField<float>(overlay, "_scroll"), 0);
        MoveOverlay(overlay, -30, 1);
        layout.Invoke(overlay, new object[] { 180f });
        Assert.AreEqual(0f, PrivateField<float>(overlay, "_scroll"));
    }

    private EnemyNPC CreateGuard(string id)
    {
        var guard = CreateNPC<EnemyNPC>(id);
        guard.gameObject.AddComponent<LineRenderer>();
        guard.gameObject.AddComponent<AudioSource>();
        guard.Group = new Group();
        guard.PatrolPoints = new[] { _host.transform, guard.transform };
        return guard;
    }

    private static void SetStateField(NPCState state, string name, object value)
    {
        state.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(state, value);
    }

    [Test]
    public void GuardResumesAttackWithPatrolAndPursuitInOrder()
    {
        string id = Guid.NewGuid().ToString("N");
        var player = CreatePlayer();
        var guard = CreateGuard(id);
        var patrol = new EnemyPatrolState(guard);
        SetStateField(patrol, "_currentIndex", 1);
        SetStateField(patrol, "_timer", .32f);
        guard.PushState(patrol);
        var pursuit = new EnemyPursueState(guard, player);
        SetStateField(pursuit, "_nextFireTime", Time.time + .75f);
        guard.PushState(pursuit);
        var attack = new EnemyAttackState(guard, player);
        guard.setState(attack);
        SetStateField(attack, "_nextFireTime", Time.time + 1.25f);
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Combat");
        RemoveWorld();
        CreateWorld();
        guard = CreateGuard(id);
        player = CreatePlayer();
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        var active = guard.StateMachine.CurrentState;
        Assert.IsInstanceOf<EnemyAttackState>(active);
        Assert.AreSame(player.transform, guard.Target);
        Assert.AreSame(player, PrivateField<GameEntity>(active, "_targetEntity"));
        float deadline = PrivateField<float>(active, "_nextFireTime");
        Assert.AreEqual(1.25f, deadline - Time.time, .02f);
        guard.StateMachine.Update();
        Assert.AreEqual(deadline, PrivateField<float>(active, "_nextFireTime"));
        player.transform.position = guard.transform.position + Vector3.right * (guard.stopDistance + 1f);
        guard.StateMachine.Update();
        var chase = guard.StateMachine.CurrentState;
        Assert.IsInstanceOf<EnemyPursueState>(chase);
        Assert.AreSame(player, PrivateField<GameEntity>(chase, "_targetEntity"));
        Assert.AreEqual(.75f, PrivateField<float>(chase, "_nextFireTime") - Time.time, .02f);
        var route = guard.PopState();
        Assert.IsInstanceOf<EnemyPatrolState>(route);
        Assert.AreEqual(1, PrivateField<int>(route, "_currentIndex"));
        Assert.AreEqual(.32f, PrivateField<float>(route, "_timer"));
        Assert.IsNull(guard.PopState());
    }

    [Test]
    public void FollowResolvesRenamedNPCWithoutReplayingGroupWarning()
    {
        var player = CreatePlayer();
        string id = Guid.NewGuid().ToString("N");
        string other = Guid.NewGuid().ToString("N");
        var guard = CreateGuard(id);
        var target = CreateNPC(other);
        guard.Target = target.transform;
        var follow = new EnemyFollowState(guard, target);
        SetStateField(follow, "_followStopTime", Time.time + 17f);
        // AI: Install a running follow without requiring a live audio source or movement agent in Edit Mode.
        typeof(NPCStateMachine).GetField("_currentState", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(guard.StateMachine, follow);
        var warning = new GroupAction { ID = "getbackinside", Action = () => { }, Cooldown = 5, Initiator = guard };
        guard.Group.TakeAction(warning);
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Warning");
        RemoveWorld();
        CreateWorld();
        target = CreateNPC(other);
        target.name = "New name";
        guard = CreateGuard(id);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.AreSame(target.transform, guard.Target);
        Assert.AreEqual(17f, PrivateField<float>(guard.StateMachine.CurrentState, "_followStopTime") - Time.time, .02f);
        warning.Action = () => Assert.Fail("Warning repeated.");
        Assert.IsNull(guard.Group.TakeAction(warning));
    }

    [Test]
    public void MissingTargetResumesGuardPostWithoutReplayingCombat()
    {
        string id = Guid.NewGuid().ToString("N");
        var guard = CreateGuard(id);
        guard.transform.position = Vector3.right * 5;
        guard.setState(new EnemyIdleState(guard));
        guard.PushState(guard.StateMachine.CurrentState);
        guard.transform.position = Vector3.right * 15;
        guard.setState(new EnemyAttackState(guard, CreateNPC(Guid.NewGuid().ToString("N"))));
        new GameSession(_storage, "Game", () => 0).WithPlayer(CreatePlayer()).Save("Missing");
        RemoveWorld();
        CreateWorld();
        guard = CreateGuard(id);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", CreatePlayer());
        Assert.IsInstanceOf<EnemyIdleState>(guard.StateMachine.CurrentState);
        Assert.AreEqual(Vector3.right * 5, PrivateField<Vector3?>(guard.StateMachine.CurrentState, "_defaultPosition"));
        Assert.IsEmpty(guard.StateMachine.StateStack);
    }

    [Test]
    public void FriendlyFollowRestoresPlayerWithoutRunningAnotherDecision()
    {
        string id = Guid.NewGuid().ToString("N");
        var son = CreateNPC<SonNPC>(id);
        var player = CreatePlayer();
        son.Target = player.transform;
        son.setState(new NPCFollowState(son));
        new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Follow");
        RemoveWorld();
        CreateWorld();
        player = CreatePlayer();
        son = CreateNPC<SonNPC>(id);
        SessionLoad.PrepareLatest(_storage, "Game", () => 0).Complete("Game", player);
        Assert.IsInstanceOf<NPCFollowState>(son.StateMachine.CurrentState);
        Assert.AreSame(player.transform, son.StateMachine.CurrentState.FollowTarget);
    }

    [TestCase("kind")]
    [TestCase("target")]
    [TestCase("timer")]
    [TestCase("legacy")]
    public void BehaviorValidationAndLegacyDefaults(string issue)
    {
        var player = CreatePlayer();
        var guard = CreateGuard(Guid.NewGuid().ToString("N"));
        guard.setState(new EnemyAttackState(guard, player));
        var slot = new GameSession(_storage, "Game", () => 0).WithPlayer(player).Save("Check");
        var data = _storage.Read(slot);
        var section = Array.Find(data.Sections, entry => entry.Id == "npc.bodies");
        string original = section.Json;
        section.Json = issue switch
        {
            "kind" => original.Replace("EnemyAttack", "UnknownBehavior"),
            "target" => original.Replace("\"Target\":\"player\"", "\"Target\":\"missing\""),
            "timer" => original.Replace("\"FireIn\":0", "\"FireIn\":-9"),
            _ => original.Replace("\"Version\":5", "\"Version\":4")
        };
        Assert.AreNotEqual(original, section.Json);
        _storage.Write(slot, data);
        var load = SessionLoad.PrepareLatest(_storage, "Game", () => 0);
        if (issue == "legacy")
        {
            guard.setState(new EnemyIdleState(guard));
            load.Complete("Game", player);
            Assert.IsInstanceOf<EnemyIdleState>(guard.StateMachine.CurrentState);
            return;
        }
        Assert.IsNull(load);
    }

    private static object OpenOverlay(BaseNPC npc)
    {
        var type = typeof(BaseNPC).Assembly.GetType("NPCMentalOverlay", true);
        var overlay = Activator.CreateInstance(type);
        type.GetMethod("Toggle").Invoke(overlay, new object[] { npc });
        return overlay;
    }

    private static void MoveOverlay(object overlay, int step, int expand)
    {
        overlay.GetType().GetMethod("Navigate", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(overlay, new object[] { step, expand });
    }

    private static T PrivateField<T>(object instance, string name) =>
        (T)instance.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(instance);
}
