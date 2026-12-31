// AI: Measure pooled map icon draws and UI dirty requests in an isolated Editor preview scene.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class MapMarkerBenchmark
{
    [MenuItem("Tools/Saint Aveline/Map Markers/Benchmark", true)]
    private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/Saint Aveline/Map Markers/Benchmark")]
    public static void Run()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        Sprite sprite = null;
        try
        {
            var root = new GameObject("Benchmark", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var layer = (RectTransform)root.transform;
            layer.sizeDelta = Vector2.one * 800;
            var prototype = new GameObject("Sample");
            prototype.transform.SetParent(layer, false);
            prototype.SetActive(false);
            sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
            var marker = prototype.AddComponent<MapMarker>();
            using var config = new SerializedObject(marker);
            config.FindProperty("_minimapIcon").objectReferenceValue = sprite;
            config.FindProperty("_category").enumValueIndex = (int)MapMarker.MarkerCategory.Landmark;
            config.ApplyModifiedPropertiesWithoutUndo();

            var markers = new List<MapMarker>(1000);
            var hud = new MinimapMarkerRenderer(layer, markers);
            var chart = new WorldMapMarkerRenderer(layer, markers);
            foreach (int count in new[] { 100, 500, 1000 })
            {
                while (markers.Count < count)
                {
                    int i = markers.Count;
                    var copy = Object.Instantiate(marker, layer);
                    copy.transform.position = new Vector3(i * 73 % 521 - 260, 0, i * 31 % 523 - 261);
                    copy.RefreshPose();
                    markers.Add(copy);
                }
                Measure(layer, count, "HUD", () => hud.Render(Vector3.zero, 0, 800, 800, 1));
                hud.Hide();
                Measure(layer, count, "Chart", () => chart.Render(Vector3.zero, Vector2.zero, 1, 4));
                Measure(layer, count, "Overview", () => chart.Render(Vector3.zero, Vector2.zero, 1, 1));
                chart.Hide();
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(sprite);
        }
    }

    private static void Measure(RectTransform layer, int count, string view, System.Action draw)
    {
        const int frames = 100;
        for (int i = 0; i < 10; i++)
        {
            draw();
        }
        Canvas.ForceUpdateCanvases();
        int dirty = 0;
        int visible = 0;
        void Record() => dirty++;
        var images = layer.GetComponentsInChildren<Image>();
        foreach (var image in images)
        {
            if (image.enabled)
            {
                visible++;
            }
            image.RegisterDirtyVerticesCallback(Record);
            image.RegisterDirtyMaterialCallback(Record);
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        long start = System.GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < frames; i++)
        {
            draw();
        }
        long bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
        watch.Stop();
        foreach (var image in images)
        {
            image.UnregisterDirtyVerticesCallback(Record);
            image.UnregisterDirtyMaterialCallback(Record);
        }
        Debug.Log($"Map {view} — {count} markers, {visible} icons, {watch.Elapsed.TotalMilliseconds / frames:F3} ms/draw, " +
            $"{bytes} managed bytes and {dirty} vertex/material dirty requests over {frames} stationary draws.");
    }
}
#endif
