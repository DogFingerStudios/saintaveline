// AI: Verify independent clock construction, calendar progression and daylight calculations.
using SaintAveline.Shared;
using NUnit.Framework;
using SaintAveline;

public class DayNightTests
{
    [Test]
    public void IndependentClockDoesNotReplaceOrInvalidateCurrentTime()
    {
        var current = GameClock.Current;
        var revision = GameClock.CurrentRevision;
        var simulation = new GameClock(24, 7, 360, 1080, 0, 1079);
        simulation.SetRate(720, 360, 2);
        Assert.AreEqual(0.75f, simulation.SecondsUntil(2));
        simulation.Tick(0.75);
        Assert.AreEqual(1081, simulation.MinuteOfDay);
        simulation.SetRate(720, 360, 0);
        simulation.Tick(60);
        Assert.AreEqual(1081, simulation.MinuteOfDay);
        Assert.IsTrue(float.IsPositiveInfinity(simulation.SecondsUntil(1)));
        simulation.Restore(5, 120);
        Assert.AreSame(current, GameClock.Current);
        Assert.AreEqual(revision, GameClock.CurrentRevision);
    }

    [Test]
    public void NoonStartUsesClockTimeAndDoesNotReplayMorning()
    {
        var clock = new GameClock(24, 7, 360, 1080, 0, 720);
        Assert.AreEqual(.5, clock.DayProgress);
        int ticks = 0;
        clock.MinutePassed += () => ticks++;
        clock.SetMinute(1080);
        Assert.AreEqual(0, ticks);
        Assert.IsFalse(clock.IsDaytime);
        Assert.AreEqual(0, clock.NightProgress);
    }

    [Test]
    public void TimeRemainingAtSunsetUsesNightRate()
    {
        var clock = new GameClock(24, 7, 360, 1080, 0, 1079);
        clock.Tick(2.25, 720, 360);
        Assert.AreEqual(1082.5, clock.MinuteOfDay, 1e-8);
        clock.AdvanceMinutes(10);
        Assert.AreEqual(1092.5, clock.MinuteOfDay, 1e-8);
    }

    [Test]
    public void DayAndNightHaveIndependentDurations()
    {
        var clock = new GameClock(24, 7, 390, 1065, 0, 390);
        clock.Tick(1200, 1200, 600);
        Assert.AreEqual(1065, clock.MinuteOfDay, 1e-7);
        Assert.IsFalse(clock.IsDaytime);
        clock.Tick(600, 1200, 600);
        Assert.AreEqual(390, clock.MinuteOfDay, 1e-7);
        Assert.IsTrue(clock.IsDaytime);
        Assert.AreEqual(1, clock.TotalDaysElapsed);
    }

    [Test]
    public void MidnightRollsOverCalendarWithoutRestartingNight()
    {
        var clock = new GameClock(24, 7, 360, 1080, 6, 1439);
        clock.AdvanceMinutes(1);
        Assert.AreEqual(.5, clock.NightProgress);
        Assert.AreEqual(7, clock.TotalDaysElapsed);
        Assert.AreEqual(1, clock.CurrentDay);
        Assert.AreEqual(2, clock.CurrentWeek);
    }

    [Test]
    public void CustomCalendarDispatchesEveryMinuteAcrossMultipleDays()
    {
        var clock = new GameClock(30, 5, 90, 1000, 0, 90);
        int minutes = 0;
        clock.MinutePassed += () => minutes++;
        clock.Tick(5 * 90, 60, 30);
        Assert.AreEqual(5 * 30 * 60, minutes);
        Assert.AreEqual(90, clock.MinuteOfDay, 1e-7);
        Assert.AreEqual(2, clock.CurrentWeek);
        Assert.AreEqual(1, clock.CurrentDay);
    }

    [Test]
    public void SubMinuteFramesAccumulateWithoutDrift()
    {
        var clock = new GameClock(24, 7, 360, 1080, 0, 720);
        for (int i = 0; i < 1800 * 60; i++)
        {
            clock.Tick(1d / 60, 1200, 600);
        }
        Assert.AreEqual(1, clock.TotalDaysElapsed);
        Assert.AreEqual(720, clock.MinuteOfDay, 1e-6);
    }
}
