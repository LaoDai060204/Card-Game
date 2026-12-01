using UnityEngine;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    internal sealed class CoreDuelMenuStage : MaskableGraphic
    {
        private static readonly Color Deep = new(.016f, .039f, .079f);
        private static readonly Color Water = new(.012f, .178f, .229f);
        private static readonly Color Light = new(.17f, .96f, .98f);
        private static readonly Color Brass = new(1f, .72f, .31f);
        private bool foreground;

        internal void SetForeground()
        {
            foreground = true;
            SetVerticesDirty();
        }

        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = GetPixelAdjustedRect();
            var time = Time.unscaledTime;
            if (foreground)
            {
                DrawSpecks(mesh, bounds, time);
                return;
            }

            MeshShape.Quad(mesh, bounds, Deep, Water);
            Plane(mesh, bounds, new(.00f, .21f), new(.47f, .14f), new(.65f, .87f), new(.19f, .98f),
                new Color(.03f, .234f, .30f, .82f), new Color(.045f, .36f, .40f, .47f));
            Plane(mesh, bounds, new(.17f, .03f), new(.48f, .02f), new(.71f, .96f), new(.57f, .96f),
                new Color(.063f, .35f, .401f, .57f), new Color(.012f, .094f, .172f, .76f));
            Plane(mesh, bounds, new(.54f, .074f), new(.98f, .074f), new(.98f, .91f), new(.73f, .91f),
                new Color(.014f, .03f, .063f, .87f), new Color(.008f, .063f, .12f, .72f));
            MeshShape.Stroke(mesh, At(bounds, .48f, .074f), At(bounds, .694f, .92f), 1.65f,
                MeshShape.Alpha(Light, .38f));
            MeshShape.Stroke(mesh, At(bounds, .535f, .074f), At(bounds, .749f, .92f), 1f,
                MeshShape.Alpha(Light, .2f));
            for (var i = 0; i < 16; i++)
            {
                var y = .082f + i * .044f;
                MeshShape.Stroke(mesh, At(bounds, .005f, y), At(bounds, .16f + y * .32f, y), 1,
                    MeshShape.Alpha(Light, i % 4 == 0 ? .19f : .08f));
            }

            var center = At(bounds, .276f, .502f);
            var radius = bounds.height * .347f;
            DrawArc(mesh, center, radius, time * .15f, .31f, MeshShape.Alpha(Light, .62f));
            DrawArc(mesh, center, radius - 13, -time * .096f + .7f, .42f, MeshShape.Alpha(Light, .24f));
            DrawArc(mesh, center, radius - 25, time * .065f + 2.3f, .21f, MeshShape.Alpha(Brass, .66f));
            DrawArc(mesh, center, radius + 18, -time * .073f, .35f, MeshShape.Alpha(Light, .18f));
        }

        private static void DrawArc(VertexHelper mesh, Vector2 center, float radius, float phase,
            float fraction, Color color)
        {
            const int pieces = 18;
            for (var i = 0; i < pieces; i++)
            {
                if (i % 6 == 5)
                    continue;
                var a = phase + i * fraction * 2 * Mathf.PI / pieces;
                var b = phase + (i + 1) * fraction * 2 * Mathf.PI / pieces;
                MeshShape.Stroke(mesh, new Vector2(center.x + radius * Mathf.Cos(a), center.y + radius * Mathf.Sin(a)),
                    new Vector2(center.x + radius * Mathf.Cos(b), center.y + radius * Mathf.Sin(b)), 2, color);
            }
        }

        private static void DrawSpecks(VertexHelper mesh, Rect bounds, float time)
        {
            for (var i = 0; i < 38; i++)
            {
                var life = Mathf.Repeat(i * .371f + time * (.064f + .015f * (i % 5)), 1);
                var brightness = Mathf.Sin(life * Mathf.PI);
                var x = .039f + Mathf.Repeat(i * .329f, 1) * .511f
                    + .011f * Mathf.Sin(life * 5 + i);
                var pos = At(bounds, x, .11f + life * .74f);
                var radius = 1.15f + i % 4 * .79f;
                var light = i % 5 == 0 ? Brass : Light;
                var glow = MeshShape.Alpha(light, brightness * .16f);
                MeshShape.Quad(mesh, new Rect(pos.x - radius * 2.6f, pos.y - radius * 2.6f,
                    radius * 5.2f, radius * 5.2f), glow, glow);
                var color = MeshShape.Alpha(light, brightness * .94f);
                MeshShape.Polygon(mesh, new(pos.x - radius, pos.y),
                    new(pos.x, pos.y - radius * 1.4f), new(pos.x + radius, pos.y),
                    new(pos.x, pos.y + radius * 1.4f), color, color);
            }
        }

        private static void Plane(VertexHelper mesh, Rect rect, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color bottom, Color top) =>
            MeshShape.Polygon(mesh, At(rect, a.x, a.y), At(rect, b.x, b.y),
                At(rect, c.x, c.y), At(rect, d.x, d.y), bottom, top);

        private static Vector2 At(Rect bounds, float x, float y) =>
            new(bounds.xMin + x * bounds.width, bounds.yMin + y * bounds.height);
    }

    internal static class MeshShape
    {
        internal static Color Alpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

        internal static void Quad(VertexHelper mesh, Rect rect, Color bottom, Color top) =>
            Polygon(mesh, new(rect.xMin, rect.yMin), new(rect.xMax, rect.yMin),
                new(rect.xMax, rect.yMax), new(rect.xMin, rect.yMax), bottom, top);

        internal static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color color)
        {
            var dx = b.x - a.x;
            var dy = b.y - a.y;
            var scale = width / (2 * Mathf.Max(1, Mathf.Sqrt(dx * dx + dy * dy)));
            var x = -dy * scale;
            var y = dx * scale;
            Polygon(mesh, new(a.x - x, a.y - y), new(b.x - x, b.y - y),
                new(b.x + x, b.y + y), new(a.x + x, a.y + y), color, color);
        }

        internal static void Polygon(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color bottom, Color top)
        {
            var start = mesh.currentVertCount;
            mesh.AddVert(a, bottom, Vector2.zero);
            mesh.AddVert(b, bottom, Vector2.zero);
            mesh.AddVert(c, top, Vector2.zero);
            mesh.AddVert(d, top, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
