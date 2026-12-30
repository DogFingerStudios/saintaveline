// AI: Verify load diagnostics and local history in an isolated directory.
using System;
using System.IO;
using NUnit.Framework;
using SaintAveline.Persistence;

public sealed class LoadingHistoryTests
{
    private string _directory;
    private string _path;

    [SetUp]
    public void SetUp()
    {
        _directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
        _path = Path.Combine(_directory, "loading-history.json");
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(_directory, true);
    }

    private static LoadingTimings Measure(double loading, bool restoring = false)
    {
        var timings = new LoadingTimings(10, restoring);
        timings.Frame(10 + loading);
        timings.BeginActivation(10 + loading);
        timings.SessionReady(2);
        timings.Frame(18 + loading);
        timings.Complete(18 + loading);
        return timings;
    }

    [Test]
    public void SessionTimeIsCountedOnce()
    {
        var timings = Measure(4);
        Assert.AreEqual(4, timings.LoadSeconds);
        Assert.AreEqual(6, timings.ActivationSeconds);
        Assert.AreEqual(2, timings.SessionSeconds);
        Assert.AreEqual(8, timings.MaxFrameGap);
        StringAssert.Contains("during activation", timings.ToString());
        StringAssert.Contains("during scene loading", Measure(12).ToString());
    }

    [Test]
    public void NavigationIsTimedSeparatelyFromActivation()
    {
        var timings = new LoadingTimings(0, false);
        timings.Frame(1);
        timings.BeginActivation(1);
        timings.SessionReady(1);
        timings.Frame(4);
        timings.BeginNavigation(4);
        timings.Frame(9);
        timings.Complete(9);
        Assert.AreEqual(2, timings.ActivationSeconds);
        Assert.AreEqual(3, timings.ActivationFrameGap);
        Assert.AreEqual(5, timings.NavigationFrameGap);
        Assert.AreEqual(8, timings.StartupSeconds);
        StringAssert.Contains("during navigation", timings.ToString());
        LoadingHistory.Read(_path).Record(_path, timings);
        CollectionAssert.AreEqual(new double[] { 5 }, LoadingHistory.Read(_path).Navigation);
    }

    [Test]
    public void HistoryKeepsTenNewestSamplesAndSeparatesCreationFromRestore()
    {
        for (int i = 1; i <= 12; i++)
        {
            LoadingHistory.Read(_path).Record(_path, Measure(i, i == 1));
        }
        var history = LoadingHistory.Read(_path);
        Assert.AreEqual(10, history.SceneLoading.Count);
        Assert.AreEqual(10, history.SessionCreation.Count);
        Assert.AreEqual(1, history.SessionRestore.Count);
        Assert.AreEqual(7.5, LoadingHistory.Median(history.SceneLoading, 1));
        Assert.AreEqual(3, history.SceneLoading[0]);
        Assert.AreEqual(12, history.SceneLoading[9]);
    }

    [Test]
    public void InvalidSamplesAreDiscardedAndMedianPreservesOrder()
    {
        File.WriteAllText(_path, "{\"Version\":2,\"SceneLoading\":[100,0,-5,1,3]}");
        var history = LoadingHistory.Read(_path);
        Assert.AreEqual(3, LoadingHistory.Median(history.SceneLoading, 10));
        CollectionAssert.AreEqual(new double[] { 100, 1, 3 }, history.SceneLoading);
        Assert.AreEqual(10, LoadingHistory.Median(history.SessionCreation, 10));
    }

    [Test]
    public void MissingDamagedAndIncompatibleHistoryRecover()
    {
        Assert.AreEqual(9, LoadingHistory.Median(LoadingHistory.Read(_path).SceneLoading, 9));
        Assert.IsFalse(File.Exists(_path));
        foreach (string contents in new[] { "{", "{\"Version\":1,\"SceneLoading\":[5]}", "{\"Version\":99,\"SceneLoading\":[3]}" })
        {
            File.WriteAllText(_path, contents);
            var history = LoadingHistory.Read(_path);
            Assert.IsEmpty(history.SceneLoading);
            history.Record(_path, Measure(5));
            CollectionAssert.AreEqual(new double[] { 5 }, LoadingHistory.Read(_path).SceneLoading);
        }
    }

    [Test]
    public void WriteFailureDoesNotInterruptGameplay()
    {
        File.WriteAllText(_path, "block directory creation");
        string blocked = Path.Combine(_path, "loading-history.json");
        Assert.DoesNotThrow(() => LoadingHistory.Read(blocked).Record(blocked, Measure(1)));
    }
}
