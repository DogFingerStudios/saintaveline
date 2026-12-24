#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SaintAveline.Tools
{
    [System.Serializable]
    internal sealed class MapDefinition
    {
        internal const string DirectoryPath = "Assets/NPCSimulation/Data/";
        public Layer world = null;
        public Layer harbour = null;

        [System.Serializable]
        internal sealed class Layer
        {
            public string image = "";
            public float minX = 0, minZ = 0, size = 0;
            public int resolution = 0;
        }

        internal static MapDefinition Read()
        {
            var map = JsonUtility.FromJson<MapDefinition>(File.ReadAllText(DirectoryPath+"MapDefinition.json"));
            foreach (var layer in new[] { map.world, map.harbour })
            {
                if (layer == null || layer.size <= 0 || layer.resolution < 1 || layer.resolution > 8192 ||
                    Path.GetFileName(layer.image) != layer.image || !layer.image.EndsWith(".png"))
                {
                    throw new InvalidDataException("Invalid simulation map definition");
                }
            }
            return map;
        }
    }

    internal static class SimulationMapBaker
    {
        [MenuItem("Tools/Saint Aveline/Bake Simulation Map")]
        private static void Bake()
        {
            const string game = "Assets/_Game/Scenes/Game.unity";
            var loaded = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(game);
            if (EditorApplication.isPlayingOrWillChangePlaymode || (loaded.IsValid() && loaded.isDirty))
            {
                EditorUtility.DisplayDialog("Simulation map","Exit Play Mode and save Game.unity before baking.", "OK");
                return;
            }
            var atlas = MapDefinition.Read();
            var scene = EditorSceneManager.OpenPreviewScene(game);
            try
            {
                var roots = scene.GetRootGameObjects();
                EditorUtility.DisplayProgressBar("Simulation map","Rendering the island",.1f);
                var world = Render(atlas.world,roots);
                EditorUtility.DisplayProgressBar("Simulation map","Rendering the harbour",.6f);
                var harbour = Render(atlas.harbour,roots);
                Save(atlas.world,world);
                Save(atlas.harbour,harbour);
                Debug.Log("Simulation maps saved. Refresh the browser to load them.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void Save(MapDefinition.Layer layer, byte[] bytes)
        {
            string path = MapDefinition.DirectoryPath+layer.image;
            File.WriteAllBytes(path,bytes);
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize=layer.resolution;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static byte[] Render(MapDefinition.Layer layer,GameObject[] roots)
        {
            int resolution = layer.resolution;
            float step = layer.size/resolution;
            var map = new float[resolution*resolution];
            System.Array.Fill(map,-80f);
            foreach (var tile in roots.SelectMany(o=>o.GetComponentsInChildren<Terrain>()))
            {
                var p=tile.transform.position;
                var data=tile.terrainData;

                int n=data.heightmapResolution;
                var heights=data.GetHeights(0,0,n,n);
                for (int z=Mathf.Max(0,Mathf.FloorToInt((p.z-layer.minZ)/step));z<Mathf.Min(resolution,(p.z-layer.minZ+data.size.z)/step);z++)
                {
                    float v=Mathf.Clamp(((z+.5f)*step+layer.minZ-p.z)*(n-1)/data.size.z,0,n-1);
                    int j=Mathf.Min((int)v,n-2);
                    for (int x=Mathf.Max(0,Mathf.FloorToInt((p.x-layer.minX)/step));x<Mathf.Min(resolution,(p.x-layer.minX+data.size.x)/step);x++)
                    {
                        float u=Mathf.Clamp(((x+.5f)*step+layer.minX-p.x)*(n-1)/data.size.x,0,n-1);
                        int i=Mathf.Min((int)u,n-2);
                        float h=Mathf.Lerp(Mathf.Lerp(heights[j,i],heights[j,i+1],u-i),Mathf.Lerp(heights[j+1,i],heights[j+1,i+1],u-i),v-j)*data.size.y+p.y;
                        map[z*resolution+x]=Mathf.Max(map[z*resolution+x],h);
                    }
                }
            }
            var pixels=new Color32[map.Length];
            for (int i=0;i<map.Length;i++)
            {
                float h=map[i];
                if (h < -5 || i < resolution || i >= map.Length-resolution)
                {
                    pixels[i]=Color.Lerp(new Color32(17,41,55,255),new Color32(29,72,84,255),Mathf.InverseLerp(-40,-5,h));
                    continue;
                }
                var normal=new Vector3(map[i-1]-map[i+1],2*step,map[i-resolution]-map[i+resolution]).normalized;
                float shade=.66f+.48f*normal.x+.38f*normal.z+.04f*Mathf.Cos(h*.45f);
                pixels[i]=h < -3.55f ? new Color32(124,122,98,255) : Color.Lerp(new Color32(32,52,54,255),Color.Lerp(new Color32(81,108,94,255),new Color32(186,172,148,255),h/410),shade);
            }
            foreach (var r in roots.SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>()))
            {
                var b=r.bounds;
                if (b.max.y < -8 || b.size.x+b.size.z<4)
                {
                    continue;
                }
                var m=r.GetComponent<MeshCollider>();
                bool road=m && (r.name.Contains("Road") || r.name.Contains("Track") || r.name.Contains("Pier") || r.name.Contains("Street") || r.name.Contains("Bridge") || r.name.Contains("Loop") || r.name.Contains("Approach") || r.name.Contains("Fork"));
                if (!road && (b.size.x>55 || b.size.z>55 || b.size.y>75))
                {
                    continue;
                }
                for (int z=Mathf.Max(0,(int)((b.min.z-layer.minZ)/step));z<Mathf.Min(resolution,(b.max.z-layer.minZ)/step);z++)
                {
                    for (int x=Mathf.Max(0,(int)((b.min.x-layer.minX)/step));x<Mathf.Min(resolution,(b.max.x-layer.minX)/step);x++)
                    {
                        if (!road || m.Raycast(new Ray(new Vector3((x+.5f)*step+layer.minX,550,(z+.5f)*step+layer.minZ),Vector3.down),out _,700))
                        {
                            pixels[z*resolution+x]=road ? new Color32(139,154,145,255) : new Color32(43,60,64,255);
                        }
                    }
                }
            }
            var tex=new Texture2D(resolution,resolution,TextureFormat.RGB24,false);
            tex.SetPixels32(pixels);
            tex.Apply();
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return bytes;
        }
    }
}
#endif
