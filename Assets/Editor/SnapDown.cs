using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class SnapDown
{
    private const string _menu = "Tools/Snap Down";
    private const float _clearance = 0.01f;

    [MenuItem(_menu, true)]
    private static bool Validate()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && Selection.transforms.Length > 0;
    }

    [MenuItem(_menu)]
    internal static void Execute()
    {
        Transform[] roots = Selection.transforms;
        Array.Sort(roots, (a, b) => a.position.y.CompareTo(b.position.y));
        Physics.SyncTransforms();
        RaycastHit[] hits = new RaycastHit[16];

        foreach (Transform root in roots)
        {
            PhysicsScene scene = root.gameObject.scene.GetPhysicsScene();
            float drop = float.PositiveInfinity;
            bool hasShape = false;

            foreach (Collider shape in root.GetComponentsInChildren<Collider>())
            {
                if (!shape.enabled || shape.isTrigger)
                {
                    continue;
                }

                hasShape = true;
                Probe(shape.bounds, shape);
            }

            if (!hasShape)
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.enabled && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer || renderer is SpriteRenderer))
                    {
                        hasShape = true;
                        Probe(renderer.bounds, null);
                    }
                }
            }

            if (!hasShape)
            {
                Probe(new Bounds(root.position, Vector3.zero), null);
            }

            if (float.IsPositiveInfinity(drop))
            {
                Debug.LogWarning($"Snap Down found no solid collider below {root.name}.", root);
                continue;
            }

            if (drop > 0.0001f)
            {
                Undo.RecordObject(root, "Snap Down");
                root.position += Vector3.down * drop;
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                Physics.SyncTransforms();
            }

            void Probe(Bounds bounds, Collider shape)
            {
                // AI: Lift the cast slightly so an object already resting on a surface stays there.
                Vector3 origin = bounds.center + Vector3.up * _clearance;
                Quaternion rotation = Quaternion.identity;
                Vector3 extents = bounds.extents;
                if (shape is BoxCollider box)
                {
                    rotation = box.transform.rotation;
                    Vector3 scale = box.transform.lossyScale;
                    extents = Vector3.Scale(box.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))) * 0.5f;
                }

                int count;
                while (true)
                {
                    if (shape is SphereCollider)
                    {
                        count = scene.SphereCast(origin, extents.x, Vector3.down, hits, Mathf.Infinity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                    }
                    else if (extents == Vector3.zero)
                    {
                        count = scene.Raycast(origin, Vector3.down, hits, Mathf.Infinity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                    }
                    else
                    {
                        extents = Vector3.Max(extents, Vector3.one * 0.0001f);
                        count = scene.BoxCast(origin, extents, Vector3.down, hits, rotation, Mathf.Infinity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                    }

                    // AI: A full buffer can omit the closest external hit on a complex prefab.
                    if (count < hits.Length)
                    {
                        break;
                    }

                    Array.Resize(ref hits, hits.Length * 2);
                }

                for (int i = 0; i < count; i++)
                {
                    if (!hits[i].collider.transform.IsChildOf(root))
                    {
                        drop = Mathf.Min(drop, hits[i].distance - _clearance);
                    }
                }
            }
        }
    }
}
