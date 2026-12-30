// AI: Verify startup attribution, grouped timings and cleanup with a deterministic clock.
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
    public void TileBreakdownRanksZonesAndAgentsWithoutChargingCrossingsTwice()
    {
        double now = 0;
        using var profile = new StartupProfile(() => now);
        using (StartupProfile.Measure("Navigation.RegisterTile", "West", "Humanoid"))
        {
            now = 1;
            using (StartupProfile.Measure("Crossing"))
            {
                now = 9;
            }
        }
        using (StartupProfile.Measure("Navigation.RegisterTile", "East", "Humanoid"))
        {
            now = 11;
        }
        using (StartupProfile.Measure("Navigation.RegisterTile", "East", "Medium Quadruped"))
        {
            now = 15;
        }

        string report = profile.Report();
        StringAssert.Contains("Navigation.RegisterTile: 7000", report);
        StringAssert.Contains("Outside measured scopes 0", report);
        StringAssert.Contains("Humanoid: 3000", report);
        StringAssert.Contains("2 calls, 1500", report);
        StringAssert.Contains("Total | Medium Quadruped | Humanoid", report);
        StringAssert.Contains("East | 6000", report);
        StringAssert.Contains("West | 1000", report);
        StringAssert.Contains(" | - | 1000", report);
        Assert.Less(report.IndexOf("East |"), report.IndexOf("West |"));
        Assert.Less(report.IndexOf("East / Medium Quadruped: 4000"), report.IndexOf("East / Humanoid: 2000"));
    }

    [Test]
    public void FullGridReportsEveryZoneAndOnlyFiveSlowestTiles()
    {
        double now = 0;
        using (var profile = new StartupProfile(() => now))
        {
            for (int zone = 1; zone <= 36; zone++)
            {
                for (int agent = 1; agent <= 4; agent++)
                {
                    using var tile = StartupProfile.Measure("Navigation.RegisterTile", $"Zone {zone}", $"Agent {agent}");
                    now += zone * agent;
                }
            }
            string report = profile.Report();
            StringAssert.Contains("144 calls", report);
            StringAssert.Contains("Zone 36 / Agent 4: 144000", report);
            StringAssert.DoesNotContain("Zone 31 / Agent 4:", report);
            for (int zone = 1; zone <= 36; zone++)
            {
                StringAssert.Contains($"Zone {zone} | {zone * 10000}", report);
            }
        }
        using var next = new StartupProfile(() => now);
        StringAssert.DoesNotContain("breakdown", next.Report());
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
