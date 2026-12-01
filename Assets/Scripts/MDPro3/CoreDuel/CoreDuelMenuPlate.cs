using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    internal sealed class CoreDuelMenuPlate : MaskableGraphic, IPointerEnterHandler
    {
        private static readonly Color Highlight = new(1f, .82f, .28f);
        private static readonly Color Steel = new(.60f, .77f, .80f);
        private Color accent;
        private Button button;
        private bool selected;

        internal void Style(Color tint, Button action = null)
        {
            accent = tint;
            button = action;
            raycastTarget = action != null;
            SetVerticesDirty();
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (button != null && button.IsInteractable())
                CoreDuelScreen.Focus(button);
        }

        private bool IsSelected => button != null && EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject == gameObject;

        private void Update()
        {
            var focused = IsSelected;
            if (focused || selected != focused)
            {
                selected = focused;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = GetPixelAdjustedRect();
            var focus = IsSelected;
            var edge = focus ? Highlight : accent;
            var flicker = .56f + .17f * Mathf.Sin(Time.unscaledTime * 2.25f);
            var margin = Mathf.Min(bounds.width, bounds.height);
            var angle = Mathf.Max(2, margin * .32f);
            var trim = Mathf.Max(1, margin * .048f);
            Cut(mesh, Inset(bounds, trim * .6f), angle, new Color(0, .012f, .04f, .76f),
                MeshShape.Alpha(edge, focus ? flicker * .62f : .16f));
            Cut(mesh, Inset(bounds, trim * 1.48f), angle, Color.Lerp(Steel, edge, focus ? .84f : .48f),
                Color.Lerp(Steel, edge, focus ? .7f : .24f));
            Cut(mesh, Inset(bounds, trim * 2.16f), angle, new Color(.014f, .037f, .074f), edge);
            var ink = focus ? new Color(.215f, .145f, .052f) : new Color(.028f, .092f, .141f);
            Cut(mesh, Inset(bounds, trim * 2.67f), angle, new Color(.011f, .032f, .065f), ink);
            if (!focus)
                return;

            var x = bounds.xMin + trim * 4.2f;
            var y = bounds.yMin + trim * 3.3f;
            MeshShape.Stroke(mesh, new(x, y), new(x + bounds.width * .43f, y), trim * .63f,
                MeshShape.Alpha(Highlight, flicker));
        }

        private static Rect Inset(Rect bounds, float inset) =>
            new(bounds.xMin + inset, bounds.yMin + inset, bounds.width - inset * 2, bounds.height - inset * 2);

        private static void Cut(VertexHelper mesh, Rect box, float bevel, Color bottom, Color top)
        {
            var start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(box.xMin, box.yMin), bottom, Vector2.zero);
            mesh.AddVert(new Vector2(box.xMax - bevel, box.yMin), bottom, Vector2.zero);
            mesh.AddVert(new Vector2(box.xMax, box.yMin + bevel), Color.Lerp(bottom, top, .28f), Vector2.zero);
            mesh.AddVert(new Vector2(box.xMax, box.yMax), top, Vector2.zero);
            mesh.AddVert(new Vector2(box.xMin + bevel, box.yMax), top, Vector2.zero);
            mesh.AddVert(new Vector2(box.xMin, box.yMax - bevel), Color.Lerp(bottom, top, .72f), Vector2.zero);
            for (var i = 1; i < 5; i++)
                mesh.AddTriangle(start, start + i, start + i + 1);
        }
    }
}
