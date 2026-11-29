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
            var band = Color.Lerp(baseTone, highlight, field ? .07f : .16f);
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
            var faint = Color.Lerp(baseTone, highlight, .10f);
            for (var y = 1; y < 12; y++)
            {
                var height = bounds.yMin + bounds.height * y / 12f;
                Quad(mesh, bounds.xMin, height, bounds.xMax, height + 1, faint, faint);
            }

            var middle = bounds.center.y;
            Quad(mesh, bounds.xMin, middle, bounds.xMax, middle + (field ? 2 : 1), shade, line);
            if (field)
            {
                var x = bounds.center.x;
                var radius = bounds.height * .074f;
                Polygon(mesh, new Vector2(x - radius, middle), new Vector2(x, middle - radius),
                    new Vector2(x + radius, middle), new Vector2(x, middle + radius), shade, line);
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
