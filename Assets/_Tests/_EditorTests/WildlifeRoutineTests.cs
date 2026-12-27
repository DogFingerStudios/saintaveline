// AI: WildlifeRoutineTests exercises saved routines, silent clock changes and checkpoint recovery in an isolated ECS world.
using System.IO;
using NUnit.Framework;
using SaintAveline;
using SaintAveline.Wildlife;
using Unity.Entities;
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
