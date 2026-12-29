// AI: Verify startup attribution, aggregation and cleanup with a deterministic clock.
using NUnit.Framework;
using SaintAveline.Shared;

public sealed class StartupProfileTests
{
    [Test]
    public void NestedWorkCountsOnceAndRanksByTotalSelfTime()
    {
        double now = 0;
        using var profile = new StartupProfile(() => now);
        using (StartupProfile.Measure("Surface"))
        {
            now = 1;
            using (StartupProfile.Measure("Edge"))
            {
                now = 5;
            }
            now = 6;
        }
        profile.SceneLoaded();
        now = 7;
        using (StartupProfile.Measure("Edge"))
        {
            now = 8;
        }
        string report = profile.Report();
        StringAssert.Contains("Release to sceneLoaded 6000", report);
        StringAssert.Contains("sceneLoaded to ready 2000", report);
        StringAssert.Contains("Outside measured scopes 1000", report);
        StringAssert.Contains("Surface: 2000", report);
        StringAssert.Contains("Edge: 5000", report);
        StringAssert.Contains("2 calls, 4000", report);
        Assert.Less(report.IndexOf("Edge:"), report.IndexOf("Surface:"));
    }

    [Test]
    public void DisposedProfileStopsCollectingAndDoesNotLeakIntoNextLoad()
    {
        var first = new StartupProfile(() => 1);
        first.Dispose();
        using (StartupProfile.Measure("Inactive"))
        {
            StringAssert.DoesNotContain("Inactive", first.Report());
        }
        StringAssert.DoesNotContain("Inactive", first.Report());
        using var next = new StartupProfile(() => 2);
        first.Dispose();
        using (StartupProfile.Measure("Next"))
        {
        }
        StringAssert.Contains("Next:", next.Report());
        StringAssert.DoesNotContain("Next:", first.Report());
    }
}
