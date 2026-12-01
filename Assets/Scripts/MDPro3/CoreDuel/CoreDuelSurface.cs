using UnityEngine;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    internal sealed class CoreDuelSurface : MaskableGraphic
    {
        private bool field;
        private Color highlight;
        private Color baseTone;

        public void SetPalette(Color tone, Color accent, bool playmat)
        {
            baseTone = tone;
            highlight = accent;
            field = playmat;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = GetPixelAdjustedRect();
            var shade = Color.Lerp(baseTone, Color.black, .55f);
            Quad(mesh, bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax, shade, baseTone);
            var band = Color.Lerp(baseTone, highlight, field ? .07f : .13f);
            for (var index = 0; index < 6; index++)
            {
                var x = bounds.width * (.14f + .15f * index);
                var w = bounds.width * (index % 2 == 0 ? .082f : .053f);
                var tilt = bounds.width * (field ? .031f : .14f);
                Polygon(mesh, new Vector2(bounds.xMin + x, bounds.yMin),
                    new Vector2(bounds.xMin + x + w, bounds.yMin),
                    new Vector2(bounds.xMin + x + w - tilt, bounds.yMax),
                    new Vector2(bounds.xMin + x - tilt, bounds.yMax), band, shade);
            }

            var line = Color.Lerp(baseTone, highlight, .32f);
            if (field)
            {
                var center = bounds.center;
                Quad(mesh, bounds.xMin, center.y - 1, bounds.xMax, center.y + 1, shade, line);
                Ring(mesh, center, bounds.height * .26f, line);
                Ring(mesh, center, bounds.height * .22f, band);
                Ring(mesh, center, bounds.height * .168f, line);
            }
            else
            {
                var width = bounds.width * .21f;
                Quad(mesh, bounds.xMin, bounds.yMax - 2, bounds.xMin + width, bounds.yMax, highlight, line);
                Quad(mesh, bounds.xMax - width, bounds.yMin, bounds.xMax, bounds.yMin + 2, line, shade);
            }
        }

        private static void Ring(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            const int segments = 20;
            const float step = 2 * Mathf.PI / segments;
            for (var i = 0; i < segments; i++)
            {
                if ((i + 1) % 5 == 0)
                    continue;
                var angleA = i * step;
                var angleB = (i + 1) * step;
                var xA = Mathf.Cos(angleA);
                var yA = Mathf.Sin(angleA);
                var xB = Mathf.Cos(angleB);
                var yB = Mathf.Sin(angleB);
                var inner = Mathf.Max(0, radius - 1.6f);
                Polygon(mesh, new Vector2(center.x + inner * xA, center.y + inner * yA),
                    new Vector2(center.x + radius * xA, center.y + radius * yA),
                    new Vector2(center.x + radius * xB, center.y + radius * yB),
                    new Vector2(center.x + inner * xB, center.y + inner * yB), color, color);
            }
        }

        private static void Quad(VertexHelper mesh, float left, float bottom, float right, float top,
            Color start, Color end) =>
            Polygon(mesh, new Vector2(left, bottom), new Vector2(right, bottom),
                new Vector2(right, top), new Vector2(left, top), start, end);

        private static void Polygon(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color start, Color end)
        {
            var first = mesh.currentVertCount;
            mesh.AddVert(a, start, Vector2.zero);
            mesh.AddVert(b, start, Vector2.zero);
            mesh.AddVert(c, end, Vector2.zero);
            mesh.AddVert(d, end, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
