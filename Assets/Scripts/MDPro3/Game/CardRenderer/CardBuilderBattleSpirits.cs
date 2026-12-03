using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MDPro3
{
    public sealed class CardBuilderBattleSpirits : CardBuilder
    {
        // Build on an isolated camera canvas so callers can use the same Texture2D API
        // for printed faces and newly composed cards. All temporary objects have one owner.
        public static Texture2D Build(BSCardData data, Texture2D illustration)
        {
            const int width = 720, height = 1000;
            string color = data.Color.ToString().ToLowerInvariant();
            string frameName = data.CardType == BSCardType.Nexus || data.CardType == BSCardType.Magic
                ? data.CardType.ToString().ToLowerInvariant() + "-" + color : color;
            string frameKey = "BattleFrames/" + frameName;
            var frame = Resources.Load<Texture2D>(frameKey);
            if (frame == null) throw new InvalidOperationException("Missing card frame: " + frameKey);
            var root = new GameObject("Battle Spirits card camera", typeof(Camera));
            var camera = root.GetComponent<Camera>();
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            try
            {
                root.transform.position = new Vector3(20000, 20000, -100);
                camera.enabled = false;
                camera.orthographic = true;
                camera.orthographicSize = height * .5f;
                camera.cullingMask = 1 << 31;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.targetTexture = target;
                var canvas = new GameObject("Printed face", typeof(RectTransform), typeof(Canvas), typeof(CardBuilderBattleSpirits));
                canvas.transform.SetParent(root.transform, false);
                canvas.layer = 31;
                var surface = canvas.GetComponent<Canvas>();
                surface.renderMode = RenderMode.WorldSpace;
                surface.worldCamera = camera;
                var rect = (RectTransform)canvas.transform;
                rect.sizeDelta = new Vector2(width, height);
                rect.localPosition = new Vector3(0, 0, 20);
                var builder = canvas.GetComponent<CardBuilderBattleSpirits>();
                builder.ImageLayer("Frame", frame, 0, 0, 1, 1);
                builder.ImageLayer("Illustration", illustration, .085f, .37f, .915f, .81f);
                builder.Caption(data.CardName, .11f, .82f, .94f, .92f, 39);
                builder.Caption(data.Cost.ToString(), 0, .9f, .15f, 1, 54);
                builder.Caption(string.Join("  ", data.ReductionGems.Select(r => r.color + " " + r.count)), .16f, .91f, .93f, .98f, 23);
                builder.Caption(data.CardType + "   " + string.Join(" / ", data.Families), .08f, .31f, .94f, .37f, 24);
                builder.Caption(string.Join("\n", data.Effects), .08f, .10f, .94f, .31f, 23);
                builder.Caption(string.Join("   ", data.Levels.Select(l => $"Lv{l.Level} [{l.RequiredCores}] {l.BP} BP")), .08f, .045f, .95f, .105f, 24);
                builder.Caption(data.CardId, .1f, 0f, .94f, .045f, 18);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                var result = new Texture2D(width, height, TextureFormat.RGBA32, false);
                result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                result.Apply(false, true);
                return result;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                root.SetActive(false);
                Destroy(root);
            }
        }

        private RectTransform Layer(string label, float x, float y, float right, float top)
        {
            var child = new GameObject(label, typeof(RectTransform));
            child.layer = gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        private void ImageLayer(string label, Texture image, float x, float y, float right, float top)
        {
            Layer(label, x, y, right, top).gameObject.AddComponent<RawImage>().texture = image;
        }
        private void Caption(string value, float x, float y, float right, float top, float size)
        {
            var label = Layer("Text", x, y, right, top).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value;
            label.richText = false;
            label.fontSizeMax = size;
            label.fontSizeMin = 12;
            label.enableAutoSizing = true;
            label.color = Color.white;
            label.raycastTarget = false;
        }
    }
}
