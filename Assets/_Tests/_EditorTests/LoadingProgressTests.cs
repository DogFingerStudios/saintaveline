// AI: Verify adaptive display timing with synthetic unscaled timestamps and isolated history.
using NUnit.Framework;
using SaintAveline.Persistence;
using SaintAveline.UI;

public sealed class LoadingProgressTests
{
    [Test]
    public void UsesMediansForTheRequestedSessionAndFreezesWeights()
    {
        var history = new LoadingHistory
        {
            SceneLoading = { 8, 400, 10 },
            SceneActivation = { 5 },
            Navigation = { 4 },
            SessionCreation = { 1 },
            SessionRestore = { 21 }
        };
        var fresh = new LoadingProgress(history, false, 0);
        var restore = new LoadingProgress(history, true, 0);
        history.SceneLoading.Clear();
        history.SceneLoading.Add(90);
        Assert.AreEqual(50, fresh.SceneMilestone);
        Assert.AreEqual(25, restore.SceneMilestone);
        Assert.AreEqual(90, new LoadingProgress(history, false, 0).SceneMilestone);
    }

    [Test]
    public void ColdStartStopsBeforeEachUnconfirmedMilestone()
    {
        var progress = new LoadingProgress(new LoadingHistory(), false, 15);
        Assert.AreEqual(0, progress.Advance(15));
        Assert.AreEqual(25, progress.SceneMilestone);
        for (int i = 1; i <= 100; i++)
        {
            Assert.AreEqual(System.Math.Min(i, 24), progress.Advance(15 + i));
        }
        progress.BeginActivation(115);
        for (int i = 0; i <= 100; i++)
        {
            Assert.AreEqual(System.Math.Min(25 + i, 39), progress.Advance(115 + i));
        }
    }

    [Test]
    public void NavigationTracksFinishedTilesAndReservesCompletion()
    {
        var progress = new LoadingProgress(new LoadingHistory(), false, 0);
        progress.BeginActivation(1);
        Assert.AreEqual(40, progress.ReportTiles(0, 144));
        Assert.AreEqual(69, progress.ReportTiles(72, 144));
        Assert.AreEqual(69, progress.ReportTiles(71, 144));
        Assert.AreEqual(99, progress.ReportTiles(144, 144));
    }

    [Test]
    public void EarlyActivationInterruptsEstimateAndCatchesUpOneStepAtATime()
    {
        var progress = new LoadingProgress(new LoadingHistory(), true, 100);
        progress.BeginActivation(100.01);
        Assert.AreEqual(1, progress.Advance(100.01));
        Assert.AreEqual(1, progress.Advance(100.02));
        for (int i = 1; i < 25; i++)
        {
            Assert.AreEqual(i + 1, progress.Advance(100.01 + i * 0.036));
        }
        Assert.AreEqual(25, progress.Advance(100.91));
        Assert.AreEqual(26, progress.Advance(101.2));
    }

    [Test]
    public void EstimatesSlowDownAndUseTheRecordedDuration()
    {
        var history = new LoadingHistory { SceneLoading = { 20 }, SceneActivation = { 35 } };
        var slower = new LoadingProgress(history, false, 0);
        var normal = new LoadingProgress(new LoadingHistory(), false, 0);
        Assert.AreEqual(0, slower.Advance(0.3));
        Assert.AreEqual(1, normal.Advance(0.3));
        for (int i = 31; i <= 500; i++)
        {
            normal.Advance(i / 100.0);
        }
        Assert.Greater(normal.Percent, 12);
        Assert.Less(normal.Percent, 20);
    }
}
