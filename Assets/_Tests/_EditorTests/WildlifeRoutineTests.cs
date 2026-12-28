// AI: WildlifeRoutineTests exercises contact timing, surface noise, individual awareness, population sense filters, vision, concealment, hearing, saved routines, silent clock changes and checkpoint recovery in an isolated ECS world.
using System.IO;
using NUnit.Framework;
using SaintAveline;
using SaintAveline.Wildlife;
using SaintAveline.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public sealed class WildlifeRoutineTests
{
    private const string _root = "Assets/_Game/Environment/Wildlife/";
    private World _previousWorld;
    private World _world;
    private IAnimalClock _previousClock;
    private GameClock _clock;
    private AnimalScheduleSystem _system;
    private EntityManager _manager;

    [SetUp]
    public void SetUp()
    {
        _previousWorld = World.DefaultGameObjectInjectionWorld;
        _previousClock = AnimalScheduleSystem.Clock;
        _world = new World("Wildlife routine tests");
        World.DefaultGameObjectInjectionWorld = _world;
        _manager = _world.EntityManager;
        _system = _world.CreateSystemManaged<AnimalScheduleSystem>();
        _clock = new GameClock(24, 7, 360, 1080, 0, 720);
        AnimalScheduleSystem.Clock = _clock;
    }

    [TearDown]
    public void TearDown()
    {
        AnimalScheduleSystem.Clock = _previousClock;
        World.DefaultGameObjectInjectionWorld = _previousWorld;
        _world.Dispose();
    }

    private sealed class CrawlState : TraversalState
    {
        public CrawlState() : base(0.1f, 0.25f, 0.1f)
        {
        }
    }

    [Test]
    public void NewTraversalUsesMeasuredSpeedAndSpeciesSenses()
    {
        var crawl = new CrawlState();
        var sparrow = new AnimalThreat { Settings = AssetDatabase.LoadAssetAtPath<AnimalSpecies>(
            _root + "Birds/Species/Sparrow.asset").Threats };
        var crow = new AnimalThreat { Settings = AssetDatabase.LoadAssetAtPath<AnimalSpecies>(
            _root + "Birds/Species/Crow.asset").Threats };
        var moving = crawl.Sample(1, 1);
        Assert.IsFalse(sparrow.Detects(2.5f * 2.5f, moving));
        Assert.IsTrue(crow.Detects(2.5f * 2.5f, moving));
        Assert.IsFalse(crow.Detects(2.5f * 2.5f, crawl.Sample(0.25f, 1)));
        Assert.AreEqual(0, crawl.Sample(0, 1).Noise);
    }

    [Test]
    public void SightAndHearingAreIndependentOfEachOtherAndProximityCanBeDisabled()
    {
        var observer = new AnimalThreat { Settings = ThreatSettings.Default };
        var idle = new TraversalState(0, 0, 1, 1).Sample(0, 1);
        observer.Settings.SightMultiplier = 0;
        Assert.IsTrue(observer.Detects(49, idle));
        Assert.IsFalse(observer.Detects(1, new DetectionSignature(1, 0)));
        observer.Settings.HearingMultiplier = 0;
        Assert.IsFalse(observer.Detects(1, idle));
        observer.Settings.SightMultiplier = 1;
        Assert.IsTrue(observer.Detects(49, new DetectionSignature(1, 0)));
        observer.Settings.HearingMultiplier = 1;
        observer.Settings.PlayerRadius = 0;
        Assert.IsFalse(observer.Detects(0, new DetectionSignature(1, 1)));
        Assert.IsTrue(observer.Hears(25, 50));
    }

    [TestCase(SurfaceType.Grass, 1.8f)]
    [TestCase(SurfaceType.Sand, 2.1f)]
    [TestCase(SurfaceType.Dirt, 3f)]
    [TestCase(SurfaceType.Concrete, 3.3f)]
    [TestCase(SurfaceType.Gravel, 3.9f)]
    [TestCase(SurfaceType.Wood, 4.5f)]
    [TestCase(SurfaceType.Metal, 5.4f)]
    [TestCase(SurfaceType.ShallowWater, 6f)]
    public void WalkingContactsRespectSurfaceHearingAndExpiry(SurfaceType surface, float expected)
    {
        var goat = new AnimalThreat
        {
            Settings = AssetDatabase.LoadAssetAtPath<AnimalSpecies>(_root + "Goats/Goat.asset").Threats
        };
        var noise = new FootstepAudio.SurfaceNoise();
        var contact = new MovementContact(1, 0, 2, 0.5f * noise[surface], surface.ToString(), 1.28);
        var filter = new WildlifeSenseFilter();
        Assert.AreEqual(expected, filter.ContactRange(goat, contact.NoiseAt(1)), 0.001f);
        Assert.AreEqual(0, filter.ContactRange(goat, contact.NoiseAt(1.28)));
        filter.MuteHearing = true;
        Assert.AreEqual(0, filter.ContactRange(goat, contact.NoiseAt(1)));
    }

    [Test]
    public void StrongestCueUsesItsOwnPositionAndRange()
    {
        Assert.IsTrue(WildlifeSenseFilter.PreferContact(100, 0, 9, 3));
        Assert.IsFalse(WildlifeSenseFilter.PreferContact(100, 0, 10, 3));
        Assert.IsFalse(WildlifeSenseFilter.PreferContact(1, 5, 4, 3));
        Assert.IsTrue(WildlifeSenseFilter.PreferContact(16, 5, 4, 3));
        Assert.IsFalse(WildlifeSenseFilter.PreferContact(0, 0, 0, 0));
    }

    [TestCase("Heather_TerrainLayer", SurfaceType.Grass)]
    [TestCase("Black_Sand_TerrainLayer", SurfaceType.Sand)]
    [TestCase("Pebbles_A_TerrainLayer", SurfaceType.Gravel)]
    [TestCase("Tidal_Pools_TerrainLayer", SurfaceType.ShallowWater)]
    [TestCase("NewLayer", SurfaceType.Dirt)]
    public void IslandTerrainLayersUseExistingMaterials(string layer, SurfaceType expected)
    {
        Assert.AreEqual(expected, SurfaceIdentifier.TerrainSurface(layer));
    }

    [Test]
    public void WeakCuesBuildAlertnessAndFadeWithoutStartingEscape()
    {
        var observer = new AnimalThreat
        {
            Settings = ThreatSettings.Default
        };
        var source = new float3(0, 0, 7);
        Assert.IsFalse(observer.Observe(source, 49, 7, 0.3f));
        Assert.AreEqual("Suspicious", observer.Status);
        Assert.IsFalse(observer.Observe(source, 49, 7, 0.45f));
        Assert.IsTrue(observer.Alert);
        Assert.AreEqual(source, observer.Focus);
        Assert.IsFalse(observer.Active);
        Assert.IsFalse(observer.Observe(default, 49, 0, 0.6f));
        Assert.AreEqual(0.3f, observer.Awareness, 0.001f);
        Assert.IsFalse(observer.Alert);
        Assert.IsFalse(observer.Observe(default, 64, 7, 1));
        Assert.AreEqual("Calm", observer.Status);
        Assert.AreEqual(0u, observer.Sequence);
    }

    [Test]
    public void SustainedAndCloseApproachesConfirmDangerAndResetOnEscape()
    {
        var observer = new AnimalThreat
        {
            Settings = ThreatSettings.Default
        };
        Assert.IsTrue(observer.Observe(math.forward(), 49, 7, observer.Settings.ConfirmSeconds));
        observer.Interrupt(default, math.forward(), 0);
        Assert.IsTrue(observer.Escaping);
        Assert.AreEqual(0, observer.Awareness);
        observer.Calm();
        Assert.IsTrue(observer.Observe(math.forward(), 1, 7, 0.01f));
        observer.Calm();
        Assert.AreEqual("Calm", observer.Status);
    }

    [Test]
    public void HorizontalSightIgnoresHeightAndExcludesTheBlindSpot()
    {
        var observer = new AnimalThreat { Settings = ThreatSettings.Default };
        observer.Settings.FieldOfView = 90;
        Assert.IsTrue(observer.Faces(math.forward(), new float3(1, 10, 1)));
        Assert.IsTrue(observer.Faces(math.forward(), math.up()));
        Assert.IsFalse(observer.Faces(math.forward(), math.right()));
        Assert.IsFalse(observer.Faces(math.forward(), -math.forward()));
        observer.Settings.FieldOfView = 360;
        Assert.IsTrue(observer.Faces(math.forward(), -math.forward()));
    }

    [TestCase(5f, 0f, false, true)]
    [TestCase(5f, 2f, false, false)]
    [TestCase(5f, 0.73f, false, false)]
    [TestCase(3f, 0.73f, false, true)]
    [TestCase(5f, 0f, true, false)]
    [TestCase(3f, 0f, true, true)]
    [TestCase(-3f, 0f, false, false)]
    public void SightRespectsFacingAndCoverWhileSoundRemainsIndependent(
        float distance, float wallHeight, bool foliage, bool expected)
    {
        var previous = WildlifeSignals.Player;
        var player = new GameObject("Silent player");
        var wall = new GameObject("Sight blocker");
        var cover = new GameObject("Soft cover");
        try
        {
            var origin = new Vector3(0, 500, 0);
            player.transform.position = origin + Vector3.forward * distance;
            WildlifeSignals.Player = player.transform;
            cover.transform.position = player.transform.position + Vector3.up * 0.9f;
            cover.AddComponent<WildlifeConcealment>().enabled = foliage;
            if (wallHeight > 0)
            {
                wall.transform.position = origin + new Vector3(0, wallHeight, distance) * 0.5f;
                wall.AddComponent<BoxCollider>().size = new Vector3(2, wallHeight, 0.1f);
            }
            Physics.SyncTransforms();
            var threats = _world.CreateSystemManaged<WildlifeThreatSystem>();
            var id = AddAnimal(_manager.CreateEntity(typeof(AnimalGroup)), 0);
            _manager.SetComponentData(id, LocalTransform.FromPosition(origin));
            for (int frame = 0; frame < 20; frame++)
            {
                _world.SetTime(new Unity.Core.TimeData(1 + frame * 0.1, 0.1f));
                threats.Update();
            }
            Assert.AreEqual(expected, _manager.GetComponentData<AnimalThreat>(id).Active);
            WildlifeSignals.Report(player.transform.position, 8);
            threats.Update();
            Assert.IsTrue(_manager.GetComponentData<AnimalThreat>(id).Active);
        }
        finally
        {
            WildlifeSignals.Player = previous;
            Object.DestroyImmediate(cover);
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(player);
        }
    }

    [Test]
    public void PopulationFiltersKeepSightHearingAndAlarmRangesIndependent()
    {
        var observer = new AnimalThreat
        {
            Settings = ThreatSettings.Default
        };
        var signature = new DetectionSignature(1, 0.5f);
        for (int mask = 0; mask < 8; mask++)
        {
            var filter = new WildlifeSenseFilter
            {
                MuteSight = (mask & 1) != 0,
                MuteHearing = (mask & 2) != 0,
                MuteAlarms = (mask & 4) != 0
            };
            var ranges = filter.Ranges(observer, signature);
            Assert.AreEqual(filter.MuteSight ? 0 : 7, ranges.x);
            Assert.AreEqual(filter.MuteHearing ? 0 : 3.5f, ranges.y);
            Assert.AreEqual(!filter.MuteHearing, filter.Hears(observer, 25, 5));
        }
        Assert.AreEqual(new float2(7, 3.5f), observer.DetectionRanges(signature));
    }

    [Test]
    public void PopulationFiltersSurviveFearChangesAndDoNotMuteOtherGroups()
    {
        var threats = _world.CreateSystemManaged<WildlifeThreatSystem>();
        var owner = _manager.CreateEntity(typeof(AnimalGroup));
        var other = _manager.CreateEntity(typeof(AnimalGroup));
        var caller = AddAnimal(owner, 1);
        var listener = AddAnimal(owner, 20);
        var outsider = AddAnimal(other, 1);
        _manager.AddComponentData(owner, new WildlifeSenseFilter
        {
            MuteHearing = true,
            MuteSight = true
        });
        _world.SetTime(new Unity.Core.TimeData(1, 0.1f));
        threats.ReactionsEnabled = false;
        threats.Update();
        threats.ReactionsEnabled = true;
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.IsFalse(_manager.GetComponentData<AnimalThreat>(caller).Active);
        Assert.IsTrue(_manager.GetComponentData<AnimalThreat>(outsider).Active);
        var observer = _manager.GetComponentData<AnimalThreat>(caller);
        Assert.AreEqual(0, threats.PlayerRanges(owner, observer).x);
        Assert.AreEqual(7, threats.PlayerRanges(other, observer).x);

        _manager.SetComponentData(owner, new WildlifeSenseFilter
        {
            MuteAlarms = true
        });
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.IsTrue(_manager.GetComponentData<AnimalThreat>(caller).Active);
        Assert.IsFalse(_manager.GetComponentData<AnimalThreat>(listener).Active);

        _manager.RemoveComponent<WildlifeSenseFilter>(owner);
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.IsTrue(_manager.GetComponentData<AnimalThreat>(listener).Active);
    }

    [Test]
    public void OnlyDirectWitnessesWarnNearbyMembersOfTheirGroup()
    {
        var threats = _world.CreateSystemManaged<WildlifeThreatSystem>();
        var owner = _manager.CreateEntity(typeof(AnimalGroup));
        var other = _manager.CreateEntity(typeof(AnimalGroup));
        var caller = AddAnimal(owner, 1);
        var listener = AddAnimal(owner, 20);
        var distant = AddAnimal(owner, 39);
        var outsider = AddAnimal(other, 20);

        _world.SetTime(new Unity.Core.TimeData(1, 0.1f));
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.IsTrue(_manager.GetComponentData<AnimalThreat>(caller).Active);
        Assert.IsTrue(_manager.GetComponentData<AnimalThreat>(listener).Active);
        Assert.IsFalse(_manager.GetComponentData<AnimalThreat>(distant).Active);
        Assert.IsFalse(_manager.GetComponentData<AnimalThreat>(outsider).Active);

        _world.SetTime(new Unity.Core.TimeData(1.1, 0.1f));
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.AreEqual(2u, _manager.GetComponentData<AnimalThreat>(caller).Sequence);
        Assert.AreEqual(1u, _manager.GetComponentData<AnimalThreat>(listener).Sequence);
    }

    [Test]
    public void DisabledFearClearsActiveReactionsAndDiscardsSounds()
    {
        var threats = _world.CreateSystemManaged<WildlifeThreatSystem>();
        var bird = AddAnimal(_manager.CreateEntity(typeof(AnimalGroup)), 1);
        _world.SetTime(new Unity.Core.TimeData(1, 0.1f));
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.IsTrue(_manager.GetComponentData<AnimalThreat>(bird).Active);

        threats.ReactionsEnabled = false;
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.IsFalse(_manager.GetComponentData<AnimalThreat>(bird).Active);
        threats.ReactionsEnabled = true;
        threats.Update();
        Assert.IsFalse(_manager.GetComponentData<AnimalThreat>(bird).Active);
        WildlifeSignals.Report(Vector3.zero, 2);
        threats.Update();
        Assert.AreEqual(2u, _manager.GetComponentData<AnimalThreat>(bird).Sequence);
    }

    private Entity AddAnimal(Entity owner, float x)
    {
        var id = _manager.CreateEntity(typeof(Animal), typeof(LocalTransform), typeof(AnimalThreat));
        _manager.SetComponentData(id, new Animal { Population = owner });
        _manager.SetComponentData(id, LocalTransform.FromPosition(new float3(x, 0, 0)));
        _manager.SetComponentData(id, new AnimalThreat { Settings = ThreatSettings.Default });
        return id;
    }

    [Test]
    public void RepeatedThreatsRenewEscapeWithoutAnotherStartle()
    {
        var goat = AssetDatabase.LoadAssetAtPath<AnimalSpecies>(_root + "Goats/Goat.asset");
        var threat = new AnimalThreat { Settings = goat.Threats };
        threat.Interrupt(default, math.right(), 1);
        Assert.IsTrue(threat.Startled);
        Assert.Less(threat.Refuge.x, 0);
        threat.Advance(goat.Threats.StartleSeconds + 0.1f);
        Assert.IsFalse(threat.Startled);
        threat.Interrupt(default, -math.right(), 1);
        Assert.IsFalse(threat.Startled);
        Assert.Greater(threat.Refuge.x, 0);
        threat.Advance(goat.Threats.EscapeSeconds);
        Assert.IsTrue(threat.Active);
        Assert.IsFalse(threat.Escaping);
        threat.Advance(goat.Threats.RecoverySeconds);
        Assert.IsFalse(threat.Active);
    }

    [Test]
    public void AlarmRangeAndTakeoffRespectSpeciesSettings()
    {
        var crow = AssetDatabase.LoadAssetAtPath<AnimalSpecies>(_root + "Birds/Species/Crow.asset");
        var threat = new AnimalThreat { Settings = crow.Threats };
        float distance = crow.Threats.HearingMultiplier * 50;
        Assert.IsTrue(threat.Hears(distance * distance, 50));
        Assert.IsFalse(threat.Hears(distance * distance + 1, 50));
        Assert.IsTrue(threat.RespondsToAlarm(default, math.right(), 2));
        Assert.IsFalse(threat.RespondsToAlarm(default, math.right(), 0.5f));
        threat.Interrupt(default, math.right(), 0);
        Assert.IsFalse(threat.RespondsToAlarm(default, math.right(), 2));
        threat.Advance(crow.Threats.EscapeSeconds - 0.1f);
        threat.HoldForTakeoff();
        threat.Advance(1);
        Assert.IsTrue(threat.Escaping);
    }

    private Entity CreateGroup(string species)
    {
        var asset = AssetDatabase.LoadAssetAtPath<AnimalSpecies>($"{_root}Birds/Species/{species}.asset");
        Assert.IsNotNull(asset);
        Assert.IsNotNull(asset.DefaultSchedule);
        var owner = _manager.CreateEntity(typeof(AnimalGroup));
        _manager.SetComponentData(owner, new AnimalGroup
        {
            Species = asset,
            Population = new AnimalPopulation { Count = 1, Seed = 75 },
            Decision = new ActivityDecision(ActivityDecision.BirdOptions, HabitatUse.None),
            Plan = new SchedulePlan { Enabled = true, Asset = asset.DefaultSchedule }
        });
        return owner;
    }

    private ScheduleWindow Current(Entity owner)
    {
        _system.Update();
        return _manager.GetComponentData<AnimalGroup>(owner).Plan.Window;
    }

    [TestCase("Sparrow", 340, 1035, 1090)]
    [TestCase("Crow", 330, 990, 1110)]
    public void ThreeDaysRepeatAcrossMidnight(string species, int wake, int gather, int sleep)
    {
        var owner = CreateGroup(species);
        Assert.AreEqual(HabitatUse.Rest, Current(owner).Current);
        var first = new ScheduleWindow[1440];
        for (int i = 0; i < 4320; i++)
        {
            int minute = (int)_clock.MinuteOfDay;
            var window = Current(owner);
            if (i < first.Length)
            {
                first[minute] = window;
            }
            else
            {
                Assert.AreEqual(first[minute], window);
            }
            Assert.AreEqual(minute < wake || minute >= sleep, window.Current == HabitatUse.Sleep);
            if (minute == gather)
            {
                Assert.AreEqual(HabitatKind.Staging, window.PreferredHabitat);
            }
            _clock.AdvanceMinutes(1);
        }
        Assert.AreEqual(3, _clock.TotalDaysElapsed);
    }

    [Test]
    public void ClockChangesResolveOnlyTheCurrentWindow()
    {
        var owner = CreateGroup("Sparrow");
        int events = 0;
        _clock.MinutePassed += () => events++;
        _clock.Restore(12, 510.75);
        Assert.AreEqual(HabitatUse.Drink, Current(owner).Current);
        _clock.Tick(0, 900, 600);
        Assert.AreEqual(510.75, _clock.MinuteOfDay);
        var group = _manager.GetComponentData<AnimalGroup>(owner);
        group.Decision = new ActivityDecision(ActivityDecision.Birds, HabitatUse.None);
        _manager.SetComponentData(owner, group);
        Assert.AreEqual(HabitatUse.Feed, Current(owner).Current);
        _clock.SetMinute(360);
        _clock.Configure(24, 7, 420, 1140);
        Assert.AreEqual(HabitatUse.Sleep, Current(owner).Current);
        Assert.AreEqual(0, events);
    }

    [Test]
    public void CheckpointResolvesNewEntitiesAndRejectsChangedSlots()
    {
        var owner = CreateGroup("Crow");
        var bird = _manager.CreateEntity(typeof(Animal), typeof(AnimalNeeds));
        _manager.SetComponentData(bird, new Animal { Population = owner });
        var saved = AnimalNeeds.Create(75, 0);
        saved.Thirst = 0.91f;
        _manager.SetComponentData(bird, saved);
        string json = JsonUtility.ToJson(RoutineCheckpoint.Capture());
        _manager.DestroyEntity(bird);
        _manager.DestroyEntity(owner);
        owner = CreateGroup("Crow");
        bird = _manager.CreateEntity(typeof(Animal), typeof(AnimalNeeds));
        _manager.SetComponentData(bird, new Animal { Population = owner, Slot = 3 });
        var checkpoint = JsonUtility.FromJson<RoutineCheckpoint>(json);
        Assert.Throws<InvalidDataException>(() => checkpoint.Restore());
        Assert.AreEqual(0f, _manager.GetComponentData<AnimalNeeds>(bird).Thirst);
        _manager.SetComponentData(bird, new Animal { Population = owner });
        checkpoint.Restore();
        Assert.AreEqual(saved.Thirst, _manager.GetComponentData<AnimalNeeds>(bird).Thirst);
        Assert.AreEqual(HabitatUse.Rest, Current(owner).Current);
    }
}
