// AI: Check the saved island boundaries and verify partial bake invalidation on a temporary copy.
using NUnit.Framework;
using SaintAveline.Wildlife;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public sealed class ZoneCrossingBakeTests
{
    private const string _root = "Assets/_Game/Scenes/Game/Navigation";

    [TestCase("Humanoid")]
    [TestCase("SmallQuadruped")]
    [TestCase("MediumQuadruped")]
    [TestCase("LargeQuadruped")]
    public void PartialBakeOnlyInvalidatesEdgesTouchingTheTile(string name)
    {
        var profile = AssetDatabase.LoadAssetAtPath<GroundProfile>(
            $"Assets/_Game/Environment/Wildlife/Movement/Ground/{name}.asset");
        Assert.IsNotNull(profile.Crossings);
        var copy = Object.Instantiate(profile.Crossings);
        try
        {
            Assert.AreEqual(60, copy.Count);
            var center = AssetDatabase.LoadAssetAtPath<NavMeshData>($"{_root}/Zone_2_2/Zone_2_2_{name}.asset");
            var corner = AssetDatabase.LoadAssetAtPath<NavMeshData>($"{_root}/Zone_0_0/Zone_0_0_{name}.asset");
            copy.Invalidate(center);
            Assert.AreEqual(56, copy.Count);
            copy.Invalidate(center);
            Assert.AreEqual(56, copy.Count);
            copy.Invalidate(corner);
            Assert.AreEqual(54, copy.Count);
            Assert.AreEqual(60, profile.Crossings.Count);
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
    }
}
