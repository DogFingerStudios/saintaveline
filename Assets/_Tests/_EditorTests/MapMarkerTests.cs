// AI: Check HUD projection, marker settings and the prefab links used by the baked minimap.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class MapMarkerTests
{
    [Test]
    public void ProjectionUsesCircularBoundsAndReservesHalfTheIconAtTheEdge()
    {
        Assert.IsTrue(MinimapMarkerRenderer.Project(new Vector2(30, -40), 2.5f, 125, 40, false, out var point));
        Assert.AreEqual(new Vector2(75, -100), point);
        Assert.IsFalse(MinimapMarkerRenderer.Project(new Vector2(40, 40), 2.5f, 125, 40, false, out _));
        Assert.IsTrue(MinimapMarkerRenderer.Project(new Vector2(300, -400), 2.5f, 125, 40, true, out point));
        Assert.That(point.x, Is.EqualTo(63f).Within(.001f));
        Assert.That(point.y, Is.EqualTo(-84f).Within(.001f));
    }

    [Test]
    public void SettingsRespectRangeZoomAndEventPose()
    {
        var obj = new GameObject();
        try
        {
            var marker = obj.AddComponent<MapMarker>();
            Assert.IsTrue(marker.InRange(1000000));
            Assert.AreEqual(16f, marker.SizeAt(2));
            var settings = new SerializedObject(marker);
            settings.FindProperty("_minimumDistance").floatValue = 5;
            settings.FindProperty("_maximumDistance").floatValue = 10;
            settings.FindProperty("_scaleWithZoom").boolValue = true;
            settings.FindProperty("_tracking").enumValueIndex = (int)MapMarker.TrackingMode.EventDriven;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsFalse(marker.InRange(24));
            Assert.IsTrue(marker.InRange(25));
            Assert.IsTrue(marker.InRange(100));
            Assert.IsFalse(marker.InRange(101));
            Assert.AreEqual(32f, marker.SizeAt(2));
            marker.SetEventPose(new Pose(Vector3.forward, Quaternion.identity));
            Assert.AreEqual(Vector3.forward, marker.WorldPose.position);
        }
        finally
        {
            Object.DestroyImmediate(obj);
        }
    }

    [TestCase("_Game/Prefabs/Player.prefab", 100)]
    [TestCase("_Game/Missions/Data/000_RescueNotSure/GoalMarker_Star.prefab", 50)]
    [TestCase("_Game/Missions/Data/000_RescueNotSure/GoalMarker_QuestionMark.prefab", 50)]
    [TestCase("_Game/Vehicles/ZIL130_MilitaryTruck/Prefabs/ZIL130_Cover.prefab", 0)]
    [TestCase("_ThirdParty/HQ Boats/2.prefabs/boat_1.prefab", 0)]
    public void PrefabHasOneConfiguredMarker(string path, int priority)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/" + path);
        var markers = prefab.GetComponentsInChildren<MapMarker>(true);
        Assert.AreEqual(1, markers.Length);
        Assert.IsNotNull(markers[0].MinimapIcon);
        Assert.IsTrue(markers[0].ShowOnMinimap);
        Assert.AreEqual(priority, markers[0].Priority);
    }
}
