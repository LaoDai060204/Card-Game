using System;
using UnityEngine;
using UnityEngine.UI;

namespace Battle.UI
{
    public sealed class BattleKitView
    {
        private static readonly Vector2 Reference = new(1920, 1080);
        private readonly Func<string, Sprite> sprites;
        private readonly Action<RectTransform> addText;

        private BattleKitView(Func<string, Sprite> sprites, Action<RectTransform> addText)
        {
            this.sprites = sprites;
            this.addText = addText;
        }

        [Serializable]
        private sealed class Layout
        {
            public string title;
            public string background;
            public Element[] elements;
        }

        [Serializable]
        private sealed class Element
        {
            public string name;
            public string role;
            public int[] rect;
            public string sprite;
            public bool label;
            public bool disabled;
            public int columns;
            public int count;
            public int[] cell;
            public int[] gap;
            public string[] variants;
            public bool scroll;
            public bool labels;
            public bool @checked;
        }

        public static GameObject Build(string json, Func<string, Sprite> sprites,
            Func<string, Texture2D> textures, Action<RectTransform> addText)
        {
            var layout = JsonUtility.FromJson<Layout>(json);
            var view = new BattleKitView(sprites, addText);
            var root = new GameObject(layout.title, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = Reference;

            var stage = Stretch(root.transform, "Canvas 1920 x 1080");
            var fitter = stage.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = Reference.x / Reference.y;

            var background = Stretch(stage, "Backdrop").gameObject.AddComponent<RawImage>();
            background.texture = textures(layout.background);
            background.raycastTarget = false;
            foreach (var element in layout.elements)
                view.AddElement(stage, element);
            return root;
        }

        private void AddElement(RectTransform stage, Element element)
        {
            var rect = element.rect;
            var box = Place(stage, element.name, rect[0], rect[1], rect[2], rect[3]);
            switch (element.role)
            {
                case "text":
                    addText(box);
                    return;
                case "grid":
                    AddGrid(box, element);
                    return;
                case "slot":
                    AddImage(box, element.sprite);
                    AddMedia(box);
                    return;
                case "button":
                    AddButton(box, element.sprite, !element.disabled);
                    break;
                case "image":
                    AddImage(box, element.sprite);
                    break;
                default:
                    throw new InvalidOperationException($"Unknown element role {element.role} on {element.name}.");
            }
            if (element.label)
                addText(Stretch(box, "Label", .11f, .12f, .86f, .88f));
        }

        private void AddGrid(RectTransform box, Element element)
        {
            var width = element.rect[2];
            var height = element.rect[3];
            var content = box;
            if (element.scroll)
            {
                var viewport = Place(box, "Viewport", 0, 0, width, height - 16);
                viewport.gameObject.AddComponent<RectMask2D>();
                var area = viewport.gameObject.AddComponent<Image>();
                area.color = Color.clear;
                var stripWidth = element.columns * (element.cell[0] + element.gap[0]) - element.gap[0];
                content = Place(viewport, "Cards", 0, 0, stripWidth, height - 16);
                var scroll = box.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport;
                scroll.content = content;
                scroll.horizontal = true;
                scroll.vertical = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 32;
                scroll.horizontalScrollbar = AddScrollbar(box, width, height);
            }

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = element.columns;
            grid.cellSize = new Vector2(element.cell[0], element.cell[1]);
            grid.spacing = new Vector2(element.gap[0], element.gap[1]);

            for (var i = 0; i < element.count; i++)
            {
                var tile = Stretch(content, $"Slot {i + 1:00}");
                var skin = element.variants[Math.Min(i, element.variants.Length - 1)];
                AddButton(tile, skin, true);
                AddMedia(tile, element.labels ? .20f : .08f);
                if (element.labels)
                    addText(Stretch(tile, "Name", .15f, .04f, .89f, .20f));
                if (i == 0 && element.@checked)
                    AddImage(Place(tile, "Equipped", element.cell[0] - 51, 10, 42, 42), "Check");
            }
        }

        private Scrollbar AddScrollbar(RectTransform host, int width, int height)
        {
            var rail = Place(host, "Horizontal scroll bar", 9, height - 14, width - 18, 13);
            var track = AddImage(rail, "ProgressTrack");
            track.raycastTarget = true;
            var slider = Stretch(rail, "Sliding area", .005f, .12f, .995f, .88f);
            var handle = Stretch(slider, "Handle");
            var grip = handle.gameObject.AddComponent<Image>();
            grip.color = new Color(.36f, .73f, .81f);
            var scrollbar = rail.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = grip;
            scrollbar.direction = Scrollbar.Direction.LeftToRight;
            return scrollbar;
        }

        private Image AddImage(RectTransform node, string sprite)
        {
            if (string.IsNullOrWhiteSpace(sprite))
                return null;
            var image = node.gameObject.AddComponent<Image>();
            image.sprite = sprites(sprite);
            image.type = image.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        private void AddButton(RectTransform node, string sprite, bool interactable)
        {
            var image = AddImage(node, sprite);
            image.raycastTarget = true;
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = interactable;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.74f, 1f, .98f);
            colors.selectedColor = new Color(1f, .91f, .64f);
            colors.pressedColor = new Color(.72f, .79f, .82f);
            colors.disabledColor = Color.white;
            button.colors = colors;
        }

        private static void AddMedia(RectTransform node, float bottom = .07f)
        {
            var image = Stretch(node, "Artwork", .07f, bottom, .93f, .93f)
                .gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.enabled = false;
        }

        internal static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = NewRect(parent, name);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        internal static RectTransform Stretch(Transform parent, string name, float left = 0,
            float bottom = 0, float right = 1, float top = 1)
        {
            var rect = NewRect(parent, name);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
