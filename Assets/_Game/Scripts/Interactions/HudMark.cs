// AI: Share canvas drawing primitives between chart symbols and HUD announcements.
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
internal abstract class HudMark : MaskableGraphic
{
    protected static Vector2 Unit(float radians) => new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

    protected static void Ring(VertexHelper mesh, float radius, float width, Color32 tint)
    {
        const float step = 2 * Mathf.PI / 56;
        for (int i = 0; i < 56; i++)
        {
            Line(mesh, Unit(i * step) * radius, Unit((i + 1) * step) * radius, width, tint);
        }
    }

    protected static void Diamond(VertexHelper mesh, float radius, float width, Color32 tint)
    {
        const float step = Mathf.PI / 2;
        for (int i = 0; i < 4; i++)
        {
            Line(mesh, Unit(i * step) * radius, Unit((i + 1) * step) * radius, width, tint);
        }
    }

    protected static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 tint)
    {
        Vector2 direction = (b - a).normalized * (width / 2);
        Vector2 offset = Vector2.Perpendicular(direction);
        a -= direction * 0.4f;
        b += direction * 0.4f;
        int first = mesh.currentVertCount;
        mesh.AddVert(a - offset, tint, Vector2.zero);
        mesh.AddVert(a + offset, tint, Vector2.zero);
        mesh.AddVert(b + offset, tint, Vector2.zero);
        mesh.AddVert(b - offset, tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
