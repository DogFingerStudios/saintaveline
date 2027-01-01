// AI: Check HUD and world map projection, marker settings and the prefab links used by the baked minimap.
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class MapMarkerTests
{
    [Test]
    public void OverviewSplitsOnZoomAndPreservesAlertsAndFilterState()
    {
        var root = new GameObject("Chart", typeof(RectTransform));
        var layer = (RectTransform)root.transform;
        layer.sizeDelta = Vector2.one * 500;
        var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
        try
        {
            var markers = new MapMarker[2];
            for (int i = 0; i < markers.Length; i++)
            {
                var obj = new GameObject("Place");
                obj.transform.SetParent(layer, false);
                obj.transform.position = Vector3.right * i;
                markers[i] = obj.AddComponent<MapMarker>();
                using var data = new SerializedObject(markers[i]);
                data.FindProperty("_category").enumValueIndex = (int)MapMarker.MarkerCategory.Business;
                data.FindProperty("_minimapIcon").objectReferenceValue = sprite;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var chart = new WorldMapMarkerRenderer(layer, markers);
            chart.Render(Vector3.zero, Vector2.zero, 1, 3);
            Assert.AreEqual(1, chart.Targets.Count);
            Assert.AreEqual(2, chart.HitTest(Vector2.zero).Count);
            chart.Render(Vector3.zero, Vector2.zero, 1, 4);
            Assert.AreEqual(2, chart.Targets.Count);
            markers[1].SetAlert(true);
            chart.Render(Vector3.zero, Vector2.zero, 1, 1);
            Assert.AreEqual(2, chart.Targets.Count);
            chart.Toggle(MapMarker.MarkerCategory.Business);
            chart.Render(Vector3.zero, Vector2.zero, 1, 1);
            Assert.IsEmpty(chart.Targets);
            Assert.IsTrue(chart.Legend.ContainsKey(MapMarker.MarkerCategory.Business));
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(sprite);
        }
    }

    [Test]
    public void ClustersRespectCategoryPriorityCellAndFrame()
    {
        var cells = new WorldMapMarkerRenderer.Clusters();
        const MapMarker.MarkerCategory place = MapMarker.MarkerCategory.Landmark;
        Assert.AreEqual(0, cells.Index(place, 0, Vector3.zero, 1, 0));
        Assert.AreEqual(0, cells.Index(place, 0, Vector3.one, 1, 1));
        Assert.AreEqual(1, cells.Index(place, 1, Vector3.zero, 1, 1));
        Assert.AreEqual(2, cells.Index(MapMarker.MarkerCategory.Service, 0, Vector3.zero, 1, 2));
        Assert.AreEqual(3, cells.Index(place, 0, Vector3.left, 1, 3));
        cells.Clear();
        Assert.AreEqual(4, cells.Index(place, 0, Vector3.zero, 1, 4));
    }

    [Test]
    public void DistantPoseIntervalsKeepNearMarkersLive()
    {
        Assert.AreEqual(0d, MapMarker.SampleInterval(10000));
        Assert.AreEqual(.1d, MapMarker.SampleInterval(10001));
        Assert.AreEqual(.1d, MapMarker.SampleInterval(90000));
        Assert.AreEqual(.25d, MapMarker.SampleInterval(90001));
    }

    [Test]
    public void DiscoveryUsesHorizontalRadiusAndSupportsEventOnlyMarkers()
    {
        var target = new Vector3(6, 100, -3);
        Assert.IsTrue(MapDiscovery.WithinRadius(new Vector3(3, 0, 1), target, 5));
        Assert.IsFalse(MapDiscovery.WithinRadius(new Vector3(3, 0, 1), target, 4.99f));
        Assert.IsFalse(MapDiscovery.WithinRadius(target, target, 0));
    }

    [Test]
    public void LandmarkHoursHandleMidnightAndClosingBoundary()
    {
        Assert.IsTrue(LandmarkMapMarker.IsOpen(9, 9, 17));
        Assert.IsFalse(LandmarkMapMarker.IsOpen(17, 9, 17));
        Assert.IsTrue(LandmarkMapMarker.IsOpen(23, 20, 6));
        Assert.IsTrue(LandmarkMapMarker.IsOpen(0, 20, 6));
        Assert.IsFalse(LandmarkMapMarker.IsOpen(6, 20, 6));
        Assert.IsTrue(LandmarkMapMarker.IsOpen(12, 0, 0));
    }

    private sealed class FailingObjective : Task
    {
        public FailingObjective(TaskSO data) : base(data)
        {
        }

        public override void ManualUpdate()
        {
            Complete(false);
        }
    }

    [Test]
    public void ConcurrentFailureRetiresOtherObjectives()
    {
        var data = ScriptableObject.CreateInstance<TaskSO>();
        data.StartMessage = data.FailureMessage = string.Empty;
        data.MinimapIcon = new GameObject("Objective");
        data.MinimapIcon.AddComponent<MissionMapMarker>();
        var pending = new Task(data);
        var failure = new FailingObjective(data);
        try
        {
            var handler = new TaskHandlerAsync();
            handler.Tasks.Add(pending);
            handler.Tasks.Add(failure);
            bool? result = null;
            handler.OnAllTasksCompleted += success => result = success;
            handler.StartMission();
            Assert.IsTrue(pending.MinimapIconObject.GetComponent<MissionMapMarker>().IsVisible);
            handler.ManualUpdate();
            Assert.AreEqual(false, result);
            Assert.IsFalse(pending.MinimapIconObject.activeSelf);
            Assert.IsFalse(failure.MinimapIconObject.activeSelf);
        }
        finally
        {
            Object.DestroyImmediate(pending.MinimapIconObject);
            Object.DestroyImmediate(failure.MinimapIconObject);
            Object.DestroyImmediate(data.MinimapIcon);
            Object.DestroyImmediate(data);
        }
    }

    [Test]
    public void HazardCanBeClearedAndRenewedWithoutDisablingSource()
    {
        var obj = new GameObject("Warning");
        try
        {
            var marker = obj.AddComponent<HazardMapMarker>();
            marker.SetHazardActive(false);
            var normal = marker.ColorAt(0);
            Assert.IsFalse(marker.IsVisible);
            marker.SetHazardActive(true);
            Assert.IsTrue(marker.IsVisible);
            Assert.AreNotEqual(normal, marker.ColorAt(0));
            marker.ShowForSeconds(0);
            Assert.IsFalse(marker.IsVisible);
            marker.SetHazardActive(true);
            marker.SetHazardActive(false);
            Assert.AreEqual(normal, marker.ColorAt(0));
            Assert.IsFalse(marker.IsVisible);
            Assert.IsTrue(obj.activeSelf);
        }
        finally
        {
            Object.DestroyImmediate(obj);
        }
    }

    [Test]
    public void ChartWaypointPlacementInvertsProjectionAfterPanAndZoom()
    {
        var centre = new Vector2(-320, 460);
        var point = new Vector2(110, -63);
        foreach (float pixels in new[] { .14f, 1f, 4.32f })
        {
            var xz = WorldMapMarkerRenderer.Unproject(point, centre, pixels);
            Assert.IsTrue(WorldMapMarkerRenderer.Project(new Vector3(xz.x, 73, xz.y), centre, pixels,
                new Rect(-400, -200, 800, 400), 22, out var projected));
            Assert.That(Vector2.Distance(point, projected), Is.LessThan(.001f));
        }
    }

    [Test]
    public void WorldProjectionUsesXZAndCullsOnlyFullyOutsideIcons()
    {
        var view = new Rect(-200, -100, 400, 200);
        Vector2 centre = new(100, -50);
        Assert.IsTrue(WorldMapMarkerRenderer.Project(new Vector3(180, 500, -90), centre, 2, view, 20, out var point));
        Assert.AreEqual(new Vector2(160, -80), point);
        Assert.IsTrue(WorldMapMarkerRenderer.Project(new Vector3(204, 0, -50), centre, 2, view, 20, out _));
        Assert.IsFalse(WorldMapMarkerRenderer.Project(new Vector3(206, 0, -50), centre, 2, view, 20, out _));
        Assert.IsFalse(WorldMapMarkerRenderer.Project(new Vector3(100, 0, 6), centre, 2, view, 20, out _));
    }

    [Test]
    public void WorldFiltersToggleIndependently()
    {
        var renderer = new WorldMapMarkerRenderer(null);
        renderer.Toggle(MapMarker.MarkerCategory.Vehicle);
        Assert.IsFalse(renderer.IsShown(MapMarker.MarkerCategory.Vehicle));
        Assert.IsTrue(renderer.IsShown(MapMarker.MarkerCategory.Mission));
        renderer.Toggle(MapMarker.MarkerCategory.Vehicle);
        Assert.IsTrue(renderer.IsShown(MapMarker.MarkerCategory.Vehicle));
    }

    [Test]
    public void WorldIconFallsBackAndVisibilityIsIndependent()
    {
        var obj = new GameObject();
        try
        {
            var marker = obj.AddComponent<MapMarker>();
            var settings = new SerializedObject(marker);
            Sprite arrow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Minimap/player-minimap-arrow1.png");
            Sprite boat = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Minimap/BoatMapIcon.png");
            Assert.IsNotNull(arrow);
            Assert.IsNotNull(boat);
            settings.FindProperty("_minimapIcon").objectReferenceValue = arrow;
            settings.FindProperty("_showOnMinimap").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(arrow, marker.WorldMapIcon);
            Assert.IsTrue(marker.ShowOnWorldMap);
            Assert.IsFalse(marker.ShowOnMinimap);
            settings.FindProperty("_worldMapIcon").objectReferenceValue = boat;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(boat, marker.WorldMapIcon);
            Assert.AreEqual(arrow, marker.MinimapIcon);
        }
        finally
        {
            Object.DestroyImmediate(obj);
        }
    }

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
        Assert.IsTrue(markers[0].ShowOnWorldMap);
        Assert.AreNotEqual(MapMarker.MarkerCategory.Generic, markers[0].Category);
        Assert.AreEqual(priority, markers[0].Priority);
    }
}
