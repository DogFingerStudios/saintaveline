// AI: Exercise clock and weather persistence across new controller instances with isolated save files.
using System;
using System.IO;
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
        _time = _host.AddComponent<GameTimeController>();
        _weather = _host.AddComponent<WeatherController>();
        // AI: Edit Mode does not dispatch the gameplay initialization callbacks.
        _host.SendMessage("OnEnable");
    }

    private void RemoveWorld()
    {
        if (_host)
        {
            _host.SendMessage("OnDisable");
            UnityEngine.Object.DestroyImmediate(_host);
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
}
