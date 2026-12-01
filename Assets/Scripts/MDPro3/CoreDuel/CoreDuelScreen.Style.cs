using System.IO;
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

        private enum ScreenPage { Hub, FreeBattle, Story, Ranked, Builder, Shop, Library, Gallery, Appearance, DeckSummary, Battle }
        private ScreenPage page;
        private string runtimeRoot;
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
            heroMotion = null;
            Clear(content);
            Surface(content, 0, 0, 1, 1, Back, Teal);
            Line(content, .034f, .906f, .966f, .908f, Color.Lerp(Back, Teal, .52f));
            Line(content, .034f, .073f, .966f, .074f, Color.Lerp(Back, Teal, .36f));
        }

        private void Header(string heading, string caption)
        {
            Paint(content, "Title band", .034f, .913f, .966f, .991f, new Color(.025f, .06f, .08f, .96f))
                .raycastTarget = false;
            Line(content, .034f, .913f, .107f, .918f, Gold);
            var title = Label(content, heading, 40, Ink, TextAnchor.MiddleLeft, .05f, .918f, .68f, .988f);
            title.fontStyle = FontStyle.Bold;
            Label(content, caption, 17, Teal, TextAnchor.MiddleRight, .45f, .918f, .948f, .984f);
        }

        private Button Footer(string title, UnityEngine.Events.UnityAction action) =>
            ButtonAt(content, title, .034f, .019f, .188f, .063f, action);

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

        private Texture Face(DuelCard card) =>
            CardPicture(Program.PATH_OVER_FRAME, card?.Code, ".png")
            ?? CardPicture(Program.PATH_OVER_FRAME, card?.Code, ".jpg");

        private Texture Illustration(string code) => CardPicture(Program.PATH_ART, code, ".jpg");

        private Texture Closeup(string code) => CardPicture(Program.PATH_CLOSEUP, code, ".png");

        private Texture Preview(DuelCard card) => Face(card) ?? Closeup(card?.Code) ?? Illustration(card?.Code);

        private static Texture2D DecodeArtwork(TextAsset artwork)
        {
            if (artwork == null)
                return null;
            var bytes = artwork.bytes;
            if (bytes.Length == 0)
                return null;

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(bytes, true))
                return texture;

            Destroy(texture);
            Debug.LogWarning($"Could not decode Core Duel artwork {artwork.name}.");
            return null;
        }

        private Texture CardPicture(string folder, string code, string extension)
        {
            if (string.IsNullOrEmpty(code))
                return null;
            var path = Path.Combine(runtimeRoot, folder, code + extension);
            if (!art.TryGetValue(path, out var texture))
            {
                try
                {
                    if (File.Exists(path))
                    {
                        var bytes = File.ReadAllBytes(path);
                        texture = new Texture2D(2, 2);
                        if (!texture.LoadImage(bytes, true))
                        {
                            Destroy(texture);
                            texture = null;
                        }
                    }
                }
                catch (IOException error)
                {
                    Debug.LogWarning($"Could not read card art at {path}: {error.Message}");
                }
                catch (System.UnauthorizedAccessException error)
                {
                    Debug.LogWarning($"Could not read card art at {path}: {error.Message}");
                }
                art.Add(path, texture);
            }
            return texture;
        }

        private static void Picture(Transform parent, Texture texture, float left, float bottom, float right,
            float top, bool sideways = false)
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
            if (sideways)
                graphic.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
        }

        private void CardContents(RectTransform box, DuelCard card, string caption, bool selectedCard,
            bool sideways = false)
        {
            var accent = selectedCard ? Gold : Accent(card.Faction);
            var texture = Face(card);
            if (texture != null)
            {
                Picture(box, texture, .035f, sideways ? .26f : .135f, .965f, sideways ? .835f : .96f, sideways);
            }
            else
            {
                var illustration = Illustration(card.Code) ?? Closeup(card.Code);
                var well = Box(box, "Card illustration", .066f, .30f, .934f, .939f);
                if (sideways)
                {
                    well.anchorMin = new Vector2(.19f, .33f);
                    well.anchorMax = new Vector2(.81f, .855f);
                    well.localEulerAngles = new Vector3(0, 0, 90);
                }
                Surface(well, 0, 0, 1, 1, Back, accent);
                Picture(well, illustration, .035f, .035f, .965f, .965f);
                if (illustration == null)
                    Label(well, card.Type.ToString().ToUpperInvariant(), 18, accent, TextAnchor.MiddleCenter,
                        .09f, .38f, .91f, .63f);
                Label(box, card.Name, 17, Ink, TextAnchor.MiddleCenter, .05f, .132f, .95f, .299f);
            }
            Line(box, .045f, .958f, .955f, .978f, accent);
            Line(box, .045f, .12f, .955f, .132f, selectedCard ? Gold : Color.Lerp(Back, accent, .68f));
            Paint(box, "Card readout", .046f, .011f, .954f, .12f, Back).raycastTarget = false;
            Label(box, caption, 16, Ink, TextAnchor.MiddleCenter, .05f, .014f, .95f, .12f);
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
                1 => Closeup("26RBS01-X03"),
                2 => Closeup("26RCB01-X07"),
                _ => null,
            };
        }

        private void ShowCardZoom(DuelCard card)
        {
            if (card == null || cardZoom != null || cutIn.Playing)
                return;
            var overlay = OpenDialog("Card inspection overlay");
            var poster = Box(overlay, "Card inspection", .17f, .084f, .83f, .91f);
            Surface(poster, 0, 0, 1, 1, Panel, Accent(card.Faction));
            var preview = Preview(card);
            Picture(poster, preview, .02f, .045f, .495f, .965f);
            if (preview == null)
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
            Focus(ButtonAt(poster, "Close", .68f, .069f, .936f, .176f, CloseDialog));
        }

        private RectTransform OpenDialog(string name)
        {
            zoomReturnFocus = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            controls.blocksRaycasts = controls.interactable = false;
            cardZoom = Paint(transform, name, 0, 0, 1, 1, new Color(.018f, .029f, .047f, .91f)).rectTransform;
            zoomFrame = Box(cardZoom, "Dialog viewport", content.anchorMin.x, content.anchorMin.y,
                content.anchorMax.x, content.anchorMax.y);
            return zoomFrame;
        }

        private void ShowQuitDialog()
        {
            if (cardZoom != null)
                return;
            var overlay = OpenDialog("Exit game");
            var panel = Box(overlay, "Confirm exit", .32f, .33f, .68f, .65f);
            Surface(panel, 0, 0, 1, 1, Panel, Teal);
            Label(panel, "Exit Core Duel?", 34, Ink, TextAnchor.MiddleCenter, .09f, .46f, .91f, .88f);
            var stay = ButtonAt(panel, "Stay", .10f, .15f, .46f, .38f, CloseDialog);
            ButtonAt(panel, "Exit", .54f, .15f, .90f, .38f, Quit);
            Focus(stay);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void CloseDialog()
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
