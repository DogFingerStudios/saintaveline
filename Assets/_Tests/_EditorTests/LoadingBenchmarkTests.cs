// AI: Verify activation gap validation and isolation of edits in disposable benchmark scenes.
using System.IO;
using System.Linq;
using NUnit.Framework;
using SaintAveline.Persistence;
using SaintAveline.UI;

public sealed class LoadingBenchmarkTests
{
    [Test]
    public void CompareCapturedFrameWithActivationOnly()
    {
        var timings = new LoadingTimings(0, false);
        timings.Frame(35);
        timings.BeginActivation(35);
        timings.Frame(59.106);
        Assert.AreEqual(35, timings.MaxFrameGap);
        double gap = timings.ActivationFrameGap * 1000;
        Assert.IsFalse(LoadingCpuCapture.MatchesGap(825.39, gap));
        Assert.IsFalse(LoadingCpuCapture.MatchesGap(35000, gap));
        Assert.IsTrue(LoadingCpuCapture.MatchesGap(24049.326, gap));
    }

    [Test]
    public void EachTrialStartsFromTheOriginalScene()
    {
        const string scene = "%YAML 1.1\n--- !u!218 &1\nTerrain:\n  m_Enabled: 1\n  m_DrawTreesAndFoliage: 1\n" +
            "--- !u!154 &2\nTerrainCollider:\n  m_Enabled: 1\n";
        var cases = LoadingBenchmarkCase.Create(scene, "crossings", "settlement").ToArray();
        Assert.AreEqual(scene, cases.First().Prepare(scene, out _));
        var foliage = cases.Single(c => c.Name == "Terrain foliage");
        Assert.AreEqual(scene.Replace("Foliage: 1", "Foliage: 0"), foliage.Prepare(scene, out int count));
        Assert.AreEqual(1, count);
        var physics = cases.Single(c => c.Name == "Terrain colliders");
        Assert.AreEqual(scene.Replace("TerrainCollider:\n  m_Enabled: 1", "TerrainCollider:\n  m_Enabled: 0"),
            physics.Prepare(scene, out _));
        Assert.AreEqual(scene, cases.Last().Prepare(scene, out _));
        Assert.Throws<InvalidDataException>(() => cases.Single(c => c.Name == "Zone crossings").Prepare(scene, out _));
    }
}
