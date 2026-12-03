using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Battle.UI
{
    internal sealed class BattleUi
    {
        internal static readonly Color Ink = new(.93f, .97f, 1);
        internal static readonly Color Muted = new(.63f, .75f, .82f);
        internal static readonly Color Cyan = new(.33f, .89f, .89f);
        internal static readonly Color Gold = new(1, .81f, .39f);
        internal static readonly Color Panel = new(.053f, .116f, .17f);
        internal static readonly Color Deep = new(.02f, .046f, .077f);
        private readonly Font regular;
        private readonly Font bold;
        private readonly Texture chrome;
        private readonly Texture primaryChrome;

        internal BattleUi(Font regular, Font bold, Texture chrome = null, Texture primaryChrome = null)
        {
            this.regular = regular;
            this.bold = bold;
            this.chrome = chrome;
            this.primaryChrome = primaryChrome;
        }

        internal static RectTransform Box(Transform parent, string name,
            float left, float bottom, float right, float top)
        {
            var view = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            view.SetParent(parent, false);
            view.anchorMin = new Vector2(left, bottom);
            view.anchorMax = new Vector2(right, top);
            view.offsetMin = view.offsetMax = Vector2.zero;
            return view;
        }

        internal static Image Fill(Transform parent, string name, Color color,
            float left, float bottom, float right, float top)
        {
            var image = Box(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static RawImage Picture(Transform parent, string name, Texture texture,
            float left, float bottom, float right, float top)
        {
            if (texture == null)
                return null;
            var image = Box(parent, name, left, bottom, right, top).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        internal static Image Sliced(Transform parent, string name, Sprite sprite,
            float left, float bottom, float right, float top)
        {
            var image = Box(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        internal Text Label(Transform parent, string value, int size, TextAnchor align, Color color,
            float left, float bottom, float right, float top, bool heavy = false)
        {
            var text = Box(parent, "Label", left, bottom, right, top).gameObject.AddComponent<Text>();
            text.font = heavy ? bold : regular;
            text.fontSize = size;
            text.text = value;
            text.alignment = align;
            text.color = color;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = size;
            return text;
        }

        internal Button Button(Transform parent, string name, UnityAction action,
            float left, float bottom, float right, float top, bool priority = false)
        {
            var box = Box(parent, name, left, bottom, right, top);
            var button = ButtonSurface(box, action, priority ? primaryChrome : chrome);
            Label(box, name, 25, TextAnchor.MiddleCenter, Ink, .035f, .09f, .965f, .91f, true);
            return button;
        }

        internal static Button ButtonSurface(RectTransform box, UnityAction action, Texture texture = null)
        {
            Graphic surface;
            if (texture != null)
            {
                var plate = box.gameObject.AddComponent<RawImage>();
                plate.texture = texture;
                surface = plate;
            }
            else
                surface = box.gameObject.AddComponent<Image>();

            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            var palette = button.colors;
            if (texture != null)
            {
                palette.normalColor = Color.white;
                palette.highlightedColor = new Color(.78f, .99f, 1);
                palette.selectedColor = new Color(.94f, 1, 1);
                palette.pressedColor = new Color(.85f, .72f, .52f);
                palette.disabledColor = new Color(.39f, .54f, .63f, .65f);
            }
            else
            {
                palette.normalColor = Panel;
                palette.highlightedColor = new Color(.16f, .31f, .36f);
                palette.selectedColor = new Color(.24f, .39f, .44f);
                palette.pressedColor = new Color(.3f, .27f, .16f);
                palette.disabledColor = new Color(.052f, .065f, .09f);
            }
            button.colors = palette;
            button.onClick.AddListener(action);
            return button;
        }

        internal InputField Search(Transform parent, float left, float bottom, float right, float top)
        {
            var box = Box(parent, "Search cards", left, bottom, right, top);
            var target = box.gameObject.AddComponent<Image>();
            target.color = Deep;
            var input = box.gameObject.AddComponent<InputField>();
            input.targetGraphic = target;
            input.textComponent = Label(box, "", 23, TextAnchor.MiddleLeft, Ink, .06f, .09f, .95f, .92f);
            input.textComponent.resizeTextForBestFit = false;
            input.placeholder = Label(box, "Name or card code", 23, TextAnchor.MiddleLeft, Muted,
                .06f, .09f, .95f, .92f);
            input.characterLimit = 60;
            return input;
        }

        internal static void Clear(Transform container)
        {
            foreach (Transform child in container)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
        }
    }
}
