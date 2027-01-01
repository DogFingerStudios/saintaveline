// AI: Verify zone precedence, saved discoveries, map markers, reactions, entry delays and return notifications with a controlled clock.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class ZoneManagerTests
{
    private readonly List<ZoneData> _assets = new();
    private readonly List<ZoneData> _discoveries = new();
    private readonly List<(ZoneData, bool, float)> _messages = new();
    private ZoneManager _manager;

    [SetUp]
    public void SetUp()
    {
        _manager = new GameObject("Player").AddComponent<ZoneManager>();
        _manager.LocationDiscovered += _discoveries.Add;
        _manager.NotificationRequested += (data, heading, duration) => _messages.Add((data, heading, duration));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_manager.gameObject);
        foreach (var data in _assets)
        {
            Object.DestroyImmediate(data);
        }
        _assets.Clear();
        _discoveries.Clear();
        _messages.Clear();
    }

    private BoxCollider Volume(int priority, ZoneData data = null)
    {
        if (!data)
        {
            data = ScriptableObject.CreateInstance<ZoneData>();
            _assets.Add(data);
        }
        var obj = new GameObject("Volume");
        obj.transform.SetParent(_manager.transform);
        var trigger = obj.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        var zone = new SerializedObject(obj.AddComponent<Zone>());
        zone.FindProperty("_data").objectReferenceValue = data;
        zone.FindProperty("_priority").intValue = priority;
        zone.ApplyModifiedPropertiesWithoutUndo();
        return trigger;
    }

    private void Visit(double time)
    {
        _manager.Evaluate(time);
        _manager.Evaluate(time + .5);
    }

    [Test]
    public void NestedVisitsRestoreParentsWithoutRediscovery()
    {
        var town = Volume(0);
        var pier = Volume(10);
        var pub = Volume(20);
        _manager.OnTriggerEnter(town);
        Visit(0);
        _manager.OnTriggerEnter(pier);
        Visit(1);
        _manager.OnTriggerEnter(pub);
        Visit(2);
        _manager.OnTriggerExit(pub);
        Visit(62);
        _manager.OnTriggerExit(pier);
        Visit(63);
        Assert.That(_discoveries, Is.EqualTo(_assets));
        Assert.That(_messages, Is.EqualTo(new[]
        {
            (_assets[0], true, 4f), (_assets[1], true, 4f), (_assets[2], true, 4f),
            (_assets[1], false, 2f), (_assets[0], false, 2f)
        }));
    }

    [Test]
    public void SuppressedParentWaitsForDisabledWinner()
    {
        var pub = Volume(20);
        var pier = Volume(10);
        _manager.OnTriggerEnter(pub);
        _manager.OnTriggerEnter(pier);
        Visit(0);
        Assert.That(_discoveries, Is.EqualTo(new[] { _assets[0] }));
        pub.GetComponent<Zone>().enabled = false;
        Visit(1);
        Assert.That(_discoveries, Is.EqualTo(_assets));
        pub.GetComponent<Zone>().enabled = true;
        Visit(2);
        Assert.That(_manager.CurrentZone, Is.EqualTo(pub.GetComponent<Zone>()));
        Assert.That(_messages.Count, Is.EqualTo(2));
        Object.DestroyImmediate(pub.gameObject);
        pier.enabled = false;
        Visit(3);
        Assert.That(_manager.CurrentZone, Is.Null);
    }

    [Test]
    public void TiesUseHierarchyThenKeepIncumbent()
    {
        var first = Volume(10);
        var second = Volume(10);
        _manager.OnTriggerEnter(second);
        _manager.OnTriggerEnter(first);
        Visit(0);
        Assert.That(_manager.CurrentZone, Is.EqualTo(first.GetComponent<Zone>()));
        _manager.OnTriggerExit(first);
        Visit(1);
        _manager.OnTriggerEnter(first);
        Visit(2);
        Assert.That(_manager.CurrentZone, Is.EqualTo(second.GetComponent<Zone>()));
    }

    [Test]
    public void ShortCrossingCancelsAndSharedVolumesKeepOneDeadline()
    {
        var first = Volume(0);
        var second = Volume(10, _assets[0]);
        _manager.OnTriggerEnter(first);
        _manager.Evaluate(0);
        _manager.OnTriggerExit(first);
        Visit(.1);
        Assert.That(_discoveries, Is.Empty);
        _manager.OnTriggerEnter(first);
        _manager.Evaluate(1);
        _manager.OnTriggerEnter(second);
        _manager.Evaluate(1.2);
        _manager.Evaluate(1.5);
        Assert.That(_messages.Count, Is.EqualTo(1));
        _manager.OnTriggerExit(second);
        Visit(70);
        Assert.That(_messages.Count, Is.EqualTo(1));
    }

    [Test]
    public void RestoredNestedLocationUsesReturnStyleBeforeParentDiscovery()
    {
        var town = Volume(10);
        var park = Volume(20);
        _manager.OnTriggerEnter(park);
        Visit(0);
        var saved = _manager.CaptureDiscoveries();
        Assert.That(saved, Is.EqualTo(new[] { _assets[1].LocationId }));
        _assets[1].Name = "Renamed park";
        _manager.RestoreDiscoveries(saved);
        _manager.OnTriggerEnter(town);
        _manager.OnTriggerEnter(park);
        Visit(1);
        Assert.That(_messages[1], Is.EqualTo((_assets[1], false, 2f)));
        Assert.That(_discoveries.Count, Is.EqualTo(1));
        _manager.OnTriggerExit(park);
        Visit(2);
        Assert.That(_messages[2], Is.EqualTo((_assets[0], true, 4f)));
    }

    [Test]
    public void SwitchingHistoryCancelsPendingEntryAndReplacesVisits()
    {
        var old = Volume(10);
        var next = Volume(20);
        _manager.OnTriggerEnter(old);
        Visit(0);
        _manager.OnTriggerEnter(next);
        _manager.Evaluate(1);
        _manager.RestoreDiscoveries(System.Array.Empty<string>());
        Visit(2);
        Assert.That(_manager.CurrentZone, Is.Null);
        Assert.That(_manager.CaptureDiscoveries(), Is.Empty);
        Assert.That(_discoveries.Count, Is.EqualTo(1));
        _manager.OnTriggerEnter(old);
        Visit(3);
        Assert.That(_messages[1], Is.EqualTo((_assets[0], true, 4f)));
    }

    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void SharedMarkerFollowsDiscoveryAndSlotChanges(bool minimap, bool worldMap)
    {
        var first = Volume(10);
        first.transform.position = new Vector3(5, 0, 8);
        var second = Volume(20, _assets[0]);
        var disabled = Volume(0);
        var data = _assets[0];
        data.Name = "Test pier";
        data.Description = "Landing";
        var icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Minimap/BoatMapIcon.png");
        Assert.That(icon, Is.Not.Null);
        var settings = new SerializedObject(data);
        settings.FindProperty("_mode").intValue = (int)ZoneNotificationMode.Disabled;
        settings.FindProperty("_showOnMinimap").boolValue = minimap;
        settings.FindProperty("_showOnWorldMap").boolValue = worldMap;
        settings.FindProperty("_markerIcon").objectReferenceValue = icon;
        settings.FindProperty("_markerOffset").vector3Value = new Vector3(2, 0, -3);
        settings.ApplyModifiedPropertiesWithoutUndo();
        var layer = _manager.gameObject.AddComponent<ZoneMapLayer>();
        var binding = new SerializedObject(layer);
        binding.FindProperty("_manager").objectReferenceValue = _manager;
        binding.ApplyModifiedPropertiesWithoutUndo();
        layer.Build(new[] { first.GetComponent<Zone>(), second.GetComponent<Zone>(), disabled.GetComponent<Zone>() });
        layer.OnEnable();
        try
        {
            var markers = layer.GetComponentsInChildren<ZoneMapMarker>(true);
            Assert.That(markers.Length, Is.EqualTo(1));
            var marker = markers[0];
            Assert.That(marker.gameObject.activeSelf, Is.False);
            _manager.OnTriggerEnter(second);
            _manager.Evaluate(0);
            Assert.That(marker.gameObject.activeSelf, Is.False);
            _manager.Evaluate(.5);
            Assert.That(marker.gameObject.activeSelf, Is.True);
            Assert.That(_messages, Is.Empty);
            Assert.That(marker.ShowOnMinimap, Is.EqualTo(minimap));
            Assert.That(marker.ShowOnWorldMap, Is.EqualTo(worldMap));
            Assert.That(marker.WorldMapIcon, Is.EqualTo(icon));
            Assert.That(marker.MinimapIcon, Is.EqualTo(icon));
            Assert.That(marker.DisplayName, Is.EqualTo(data.Name));
            Assert.That(marker.Description, Is.EqualTo(data.Description));
            Assert.That(marker.Category, Is.EqualTo(MapMarker.MarkerCategory.Landmark));
            Assert.That(marker.WorldPose.position, Is.EqualTo(new Vector3(7, 0, 5)));
            Assert.That(marker.ClampToEdge, Is.False);

            var saved = _manager.CaptureDiscoveries();
            _manager.RestoreDiscoveries(System.Array.Empty<string>());
            Assert.That(marker.gameObject.activeSelf, Is.False);
            _manager.RestoreDiscoveries(saved);
            _manager.RestoreDiscoveries(saved);
            _manager.OnTriggerEnter(first);
            Visit(2);
            Assert.That(marker.gameObject.activeSelf, Is.True);
            Assert.That(_discoveries.Count, Is.EqualTo(1));
            Assert.That(layer.GetComponentsInChildren<ZoneMapMarker>(true).Length, Is.EqualTo(1));
        }
        finally
        {
            layer.OnDisable();
        }
    }

    [Test]
    public void ConfirmedReactionsIgnoreCooldownAndDoNotReplayDiscovery()
    {
        var town = Volume(10);
        var park = Volume(20);
        var reaction = _manager.gameObject.AddComponent<ZoneReaction>();
        var binding = new SerializedObject(reaction);
        binding.FindProperty("_manager").objectReferenceValue = _manager;
        binding.FindProperty("_location").objectReferenceValue = _assets[0];
        binding.ApplyModifiedPropertiesWithoutUndo();
        var calls = new List<string>();
        reaction.OnEnter.AddListener(() => calls.Add("enter"));
        reaction.OnExit.AddListener(() => calls.Add("exit"));
        reaction.OnFirstDiscovery.AddListener(() => calls.Add("discover"));
        reaction.OnEnable();
        try
        {
            _manager.OnTriggerEnter(town);
            _manager.Evaluate(0);
            _manager.OnTriggerEnter(park);
            Visit(.1);
            Assert.That(calls, Is.Empty);
            _manager.OnTriggerExit(park);
            Visit(1);
            _manager.OnTriggerEnter(park);
            Visit(2);
            _manager.OnTriggerExit(park);
            Visit(3);
            Assert.That(calls, Is.EqualTo(new[] { "enter", "discover", "exit", "enter" }));
            Assert.That(_messages.Count, Is.EqualTo(2));
            calls.Clear();
            _manager.RestoreDiscoveries(_manager.CaptureDiscoveries());
            Assert.That(calls, Is.Empty);
            _manager.OnTriggerEnter(town);
            Visit(5);
            Assert.That(calls, Is.EqualTo(new[] { "enter" }));
        }
        finally
        {
            reaction.OnDisable();
        }
    }

    [Test]
    public void NestedAmbienceReversesFadesAndRestoresTheParentLoop()
    {
        var town = Volume(10);
        var park = Volume(20);
        var ambient = _manager.gameObject.AddComponent<ZoneAmbience>();
        var binding = new SerializedObject(ambient);
        binding.FindProperty("_manager").objectReferenceValue = _manager;
        binding.ApplyModifiedPropertiesWithoutUndo();
        var outer = AudioClip.Create("Town", 44100, 1, 44100, false);
        var inner = AudioClip.Create("Park", 44100, 1, 44100, false);
        void AssignClip(ZoneData data, AudioClip clip)
        {
            var settings = new SerializedObject(data);
            settings.FindProperty("_ambience").objectReferenceValue = clip;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        float VolumeFor(AudioClip clip)
        {
            float volume = 0;
            foreach (var source in ambient.GetComponents<AudioSource>())
            {
                if (source.clip == clip)
                {
                    volume += source.volume;
                }
            }
            return volume;
        }
        try
        {
            AssignClip(_assets[0], outer);
            AssignClip(_assets[1], inner);
            ambient.OnEnable();
            _manager.OnTriggerEnter(town);
            Visit(0);
            ambient.Advance(2);
            Assert.That(VolumeFor(outer), Is.EqualTo(.25f).Within(.001f));
            _manager.OnTriggerEnter(park);
            Visit(1);
            ambient.Advance(.5f);
            Assert.That(VolumeFor(inner), Is.GreaterThan(0f));
            Assert.That(VolumeFor(outer), Is.GreaterThan(0f));
            _manager.OnTriggerExit(park);
            Visit(2);
            ambient.Advance(2);
            Assert.That(VolumeFor(inner), Is.Zero);
            Assert.That(VolumeFor(outer), Is.EqualTo(.25f).Within(.001f));
            _manager.OnTriggerEnter(park);
            Visit(3);
            ambient.Advance(2);
            Assert.That(VolumeFor(outer), Is.Zero);
            _manager.OnTriggerExit(park);
            Visit(4);
            ambient.Advance(2);
            Assert.That(VolumeFor(outer), Is.EqualTo(.25f).Within(.001f));
            _manager.OnTriggerExit(town);
            Visit(5);
            ambient.Advance(2);
            Assert.That(VolumeFor(outer), Is.Zero);
            Assert.That(ambient.GetComponents<AudioSource>().Length, Is.EqualTo(2));
        }
        finally
        {
            ambient.OnDisable();
            Object.DestroyImmediate(outer);
            Object.DestroyImmediate(inner);
        }
    }

    [TestCase(ZoneNotificationMode.Disabled, 0, false)]
    [TestCase(ZoneNotificationMode.DiscoveryOnly, 1, true)]
    [TestCase(ZoneNotificationMode.EveryEntry, 2, false)]
    [TestCase(ZoneNotificationMode.DiscoveryAndRevisits, 2, true)]
    public void ModesPreserveDiscovery(ZoneNotificationMode mode, int count, bool heading)
    {
        var zone = Volume(1);
        var settings = new SerializedObject(_assets[0]);
        settings.FindProperty("_mode").intValue = (int)mode;
        settings.FindProperty("_revisitCooldown").floatValue = 0;
        settings.ApplyModifiedPropertiesWithoutUndo();
        _manager.OnTriggerEnter(zone);
        Visit(0);
        _manager.OnTriggerExit(zone);
        Visit(1);
        _manager.OnTriggerEnter(zone);
        Visit(2);
        Assert.That(_discoveries.Count, Is.EqualTo(1));
        Assert.That(_messages.Count, Is.EqualTo(count));
        if (count > 0)
        {
            Assert.That(_messages[0].Item2, Is.EqualTo(heading));
        }
    }
}
