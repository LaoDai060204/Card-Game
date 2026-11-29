using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    public sealed partial class CoreDuelScreen
    {
        private const string PrefPrefix = "CoreDuel.";
        private static readonly Color Teal = new(.34f, .88f, .78f);
        private static readonly Color Rose = new(.95f, .54f, .49f);
        private static readonly string[] sleeveNames = { "Mint Circuit", "Amber Grid", "Violet Pulse" };
        private static readonly string[] matNames = { "Carbon Grid", "Deep Harbour", "Cinder Glass" };
        private static readonly string[] emblemNames = { "Faction mark", "Varudigaiyā", "Muteki Gamer" };
        private static readonly Color[] sleeves = { Teal, Gold, new Color(.74f, .58f, .96f) };
        private static readonly Color[] mats =
        {
            new(.072f, .113f, .154f),
            new(.043f, .155f, .15f),
            new(.147f, .072f, .076f),
        };

        private enum ScreenPage { Hub, FreeBattle, Training, Ranked, Builder, Library, Gallery, Appearance, DeckSummary, Battle }
        private ScreenPage page;
        private Vector2 viewportSize;
        private Rect viewportSafeArea;
        private RectTransform cardZoom;
        private RectTransform zoomFrame;
        private GameObject zoomReturnFocus;

        private void FitContent()
        {
            var safe = Screen.safeArea;
            var size = new Vector2(Screen.width, Screen.height);
            if (size == viewportSize && safe == viewportSafeArea)
                return;
            viewportSize = size;
            viewportSafeArea = safe;
            if (size.x <= 0 || size.y <= 0 || safe.width <= 0 || safe.height <= 0)
                return;
            var fitWidth = Mathf.Min(safe.width, safe.height * 16f / 9f);
            var fitHeight = fitWidth * 9f / 16f;
            var center = safe.center;
            content.anchorMin = new Vector2((center.x - fitWidth / 2) / size.x, (center.y - fitHeight / 2) / size.y);
            content.anchorMax = new Vector2((center.x + fitWidth / 2) / size.x, (center.y + fitHeight / 2) / size.y);
            if (zoomFrame != null)
            {
                zoomFrame.anchorMin = content.anchorMin;
                zoomFrame.anchorMax = content.anchorMax;
            }
        }

        private void OpenPage(ScreenPage destination)
        {
            page = destination;
            Clear(content);
            Surface(content, 0, 0, 1, 1, Back, Teal);
            Line(content, .03f, .924f, .97f, .926f, Color.Lerp(Back, Teal, .52f));
            Line(content, .03f, .064f, .97f, .066f, Color.Lerp(Back, Teal, .36f));
        }

        private void Header(string heading, string caption)
        {
            Label(content, heading, 39, Ink, TextAnchor.MiddleLeft, .036f, .932f, .67f, .991f);
            Label(content, caption, 17, Muted, TextAnchor.MiddleRight, .45f, .934f, .962f, .99f);
        }

        private Button Footer(string title, UnityEngine.Events.UnityAction action) =>
            ButtonAt(content, title, .031f, .011f, .191f, .057f, action);

        private static void Surface(Transform parent, float left, float bottom, float right, float top,
            Color color, Color accent, bool field = false)
        {
            var surface = Box(parent, "Surface", left, bottom, right, top).gameObject.AddComponent<CoreDuelSurface>();
            surface.SetPalette(color, accent, field);
        }

        private static void Line(Transform parent, float left, float bottom, float right, float top, Color color)
        {
            Paint(parent, "Rule", left, bottom, right, top, color).raycastTarget = false;
        }

        private static int Setting(string key, int max) =>
            Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix + key, 0), 0, max - 1);

        private static void SaveSetting(string key, int index)
        {
            PlayerPrefs.SetInt(PrefPrefix + key, index);
            PlayerPrefs.Save();
        }

        private Texture Face(DuelCard card)
        {
            if (card == null)
                return null;
            if (card.Code != null)
            {
                var face = LoadTexture($"Face-{card.Code}");
                if (face != null)
                    return face;
            }
            return card.ArtKey == null ? null : LoadTexture($"Art-{card.ArtKey}");
        }

        private Texture LoadTexture(string resourceName)
        {
            if (!art.TryGetValue(resourceName, out var texture))
                art.Add(resourceName, texture = Resources.Load<Texture>($"CoreDuel/{resourceName}"));
            return texture;
        }

        private static void Picture(Transform parent, Texture texture, float left, float bottom, float right, float top)
        {
            if (texture == null)
                return;
            var frame = Box(parent, "Picture frame", left, bottom, right, top);
            var graphic = Box(frame, "Picture", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            graphic.texture = texture;
            graphic.raycastTarget = false;
            var fit = graphic.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)texture.width / texture.height;
        }

        private void CardContents(RectTransform box, DuelCard card, string caption, bool selectedCard)
        {
            var accent = selectedCard ? Gold : Accent(card.Faction);
            Line(box, .04f, .95f, .96f, .975f, accent);
            var texture = Face(card);
            Picture(box, texture, .06f, .26f, .94f, .94f);
            if (texture == null)
            {
                Surface(box, .065f, .29f, .935f, .936f, Back, accent);
                Label(box, card.Type.ToString().ToUpperInvariant(), 20, accent, TextAnchor.MiddleCenter,
                    .10f, .46f, .90f, .71f);
                Label(box, card.Code ?? card.Faction.ToString(), 14, Muted, TextAnchor.MiddleCenter,
                    .10f, .33f, .90f, .48f);
            }
            Label(box, card.Name, 18, Ink, TextAnchor.MiddleCenter, .05f, .112f, .95f, .27f);
            Label(box, caption, 15, accent, TextAnchor.MiddleCenter, .05f, .015f, .95f, .115f);
        }

        private void CardBack(Transform parent, float left, float bottom, float right, float top, Color accent)
        {
            Surface(parent, left, bottom, right, top, new Color(.043f, .068f, .106f), accent);
            var corner = (right - left) * .18f;
            var height = (top - bottom) * .07f;
            Line(parent, left, top - height, left + corner, top, accent);
            Line(parent, right - corner, bottom, right, bottom + height, accent);
        }

        private Texture ProfileArt()
        {
            return Setting("Emblem", emblemNames.Length) switch
            {
                1 => LoadTexture("Art-26RBS01-X03"),
                2 => LoadTexture("Art-26RCB01-X07"),
                _ => null,
            };
        }

        private void ShowCardZoom(DuelCard card)
        {
            if (card == null || cardZoom != null || cutIn.Playing)
                return;
            zoomReturnFocus = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            controls.blocksRaycasts = controls.interactable = false;
            cardZoom = Paint(transform, "Card inspection overlay", 0, 0, 1, 1,
                new Color(.018f, .029f, .047f, .91f)).rectTransform;
            zoomFrame = Box(cardZoom, "Card inspection viewport", content.anchorMin.x, content.anchorMin.y,
                content.anchorMax.x, content.anchorMax.y);
            var poster = Box(zoomFrame, "Card inspection", .17f, .084f, .83f, .91f);
            Surface(poster, 0, 0, 1, 1, Panel, Accent(card.Faction));
            Picture(poster, Face(card), .02f, .045f, .495f, .965f);
            if (Face(card) == null)
            {
                CardBack(poster, .06f, .108f, .456f, .887f, Accent(card.Faction));
                Label(poster, card.Code ?? card.Faction.ToString(), 25, Teal, TextAnchor.MiddleCenter,
                    .067f, .412f, .444f, .577f);
            }
            Label(poster, card.Name, 31, Ink, TextAnchor.MiddleLeft, .516f, .681f, .936f, .934f);
            Label(poster, $"{card.Faction}  ·  {card.Type}  ·  Cost {card.Cost}", 20, Teal, TextAnchor.MiddleLeft,
                .517f, .609f, .94f, .69f);
            var power = card.Type == CardType.Unit
                ? $"Rank 1 {card.Power * 1000:N0} BP  ·  Rank 2 {card.RankPower * 1000:N0} BP\nStrike {card.Strike} Life\n"
                : "";
            Label(poster, $"CORE DUEL\n{power}{card.Rules}", 24, Muted, TextAnchor.UpperLeft,
                .517f, .252f, .94f, .57f);
            Focus(ButtonAt(poster, "Close", .68f, .069f, .936f, .176f, CloseCardZoom));
        }

        private void CloseCardZoom()
        {
            cardZoom.gameObject.SetActive(false);
            Destroy(cardZoom.gameObject);
            cardZoom = null;
            zoomFrame = null;
            controls.blocksRaycasts = controls.interactable = true;
            if (EventSystem.current != null && zoomReturnFocus != null && zoomReturnFocus.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(zoomReturnFocus);
            zoomReturnFocus = null;
        }
    }
}
