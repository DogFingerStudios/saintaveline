// AI: Verify zone precedence, saved discoveries, entry delays and return notifications with a controlled clock.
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
