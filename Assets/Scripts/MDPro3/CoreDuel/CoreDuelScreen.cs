using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    public sealed class CoreDuelScreen : MonoBehaviour
    {
        private static readonly Color Back = new(0.035f, 0.052f, 0.081f);
        private static readonly Color Panel = new(0.083f, 0.112f, 0.164f);
        private static readonly Color Ink = new(0.91f, 0.95f, 0.97f);
        private static readonly Color Muted = new(0.65f, 0.73f, 0.81f);
        private static readonly Color Gold = new(0.94f, 0.71f, 0.40f);
        private static readonly Faction[] factions = { Faction.Ember, Faction.Echo, Faction.Tide, Faction.Circuit };
        private static CoreDuelScreen instance;

        public static bool IsOpen => instance != null;

        private readonly Dictionary<string, Texture> art = new();
        private readonly Dictionary<int, Button> cardButtons = new();
        private Font font;
        private RectTransform content;
        private CanvasGroup controls;
        private GameObject savedSelection;
        private Faction playerFaction = Faction.Ember;
        private Faction rivalFaction = Faction.Circuit;
        private Button[] playerChoices;
        private Button[] rivalChoices;
        private Text playerStats;
        private Text rivalStats;
        private Text turnText;
        private Text status;
        private Text selectionTitle;
        private Text selectionDetails;
        private RectTransform rivalField;
        private RectTransform playerField;
        private RectTransform hand;
        private Button advance;
        private Text advanceText;
        private Button addCore;
        private Button returnCore;
        private Button recycle;
        private Button strike;
        private Button play;
        private CoreDuelMatch match;
        private DuelPiece selected;
        private CoreDuelCutIn cutIn;
        private float nextBotAction;

        public static void Open()
        {
            if (IsOpen)
                return;
            var root = new GameObject("Core Duel", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            instance = root.AddComponent<CoreDuelScreen>();
            instance.Initialize();
        }

        private void Initialize()
        {
            if (EventSystem.current != null)
                savedSelection = EventSystem.current.currentSelectedGameObject;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 1;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            content = Box(transform, "Content", 0, 0, 1, 1);
            controls = content.gameObject.AddComponent<CanvasGroup>();
            content.gameObject.AddComponent<Image>().color = Back;
            cutIn = new CoreDuelCutIn(this, transform);
            ShowLobby();
        }

        private void Update()
        {
            if (UserInput.WasCancelPressed)
            {
                HandleBack();
                return;
            }
            if (match == null || match.Active != 1 || match.Phase == DuelPhase.Finished
                || cutIn.Playing || Time.unscaledTime < nextBotAction)
                return;

            nextBotAction = Time.unscaledTime + .44f;
            CoreDuelBot.Act(match, 1);
            Refresh();
        }

        internal void HandleBack()
        {
            if (cutIn.Playing)
                cutIn.Skip();
            else if (match != null)
                ShowLobby();
            else
                Close();
        }

        private void Close()
        {
            if (EventSystem.current != null && savedSelection != null && savedSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(savedSelection);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (match != null)
                match.UnitDeployed -= OnSummon;
            cutIn?.Dispose();
            if (instance == this)
                instance = null;
        }

        private void ShowLobby()
        {
            if (match != null)
                match.UnitDeployed -= OnSummon;
            match = null;
            selected = null;
            Clear(content);
            Paint(content, "Backdrop", .03f, .08f, .97f, .92f, Panel);
            Label(content, "CORE DUEL", 58, Gold, TextAnchor.MiddleLeft, .09f, .71f, .77f, .82f);
            Label(content, "Choose two factions for an offline duel.", 26, Ink, TextAnchor.MiddleLeft,
                .09f, .64f, .92f, .72f);
            Label(content, "YOUR DECK", 22, Muted, TextAnchor.MiddleLeft, .09f, .55f, .91f, .62f);
            playerChoices = DeckChoices(.47f, false);
            Label(content, "RIVAL DECK", 22, Muted, TextAnchor.MiddleLeft, .09f, .36f, .91f, .43f);
            rivalChoices = DeckChoices(.28f, true);
            ButtonAt(content, "Back to menu", .09f, .13f, .26f, .21f, Close);
            var start = ButtonAt(content, "Start duel", .68f, .13f, .91f, .21f, StartMatch);
            UpdateDeckChoices();
            Focus(start);
        }

        private Button[] DeckChoices(float bottom, bool rival)
        {
            var row = Row(content, "Deck choices", .09f, bottom, .91f, bottom + .077f);
            var choices = new Button[factions.Length];
            for (var i = 0; i < factions.Length; i++)
            {
                var faction = factions[i];
                var buttonBox = Box(row, "Faction", 0, 0, 1, 1);
                choices[i] = MakeButton(buttonBox, faction.ToString(), () =>
                {
                    if (rival)
                        rivalFaction = faction;
                    else
                        playerFaction = faction;
                    UpdateDeckChoices();
                });
            }
            return choices;
        }

        private void UpdateDeckChoices()
        {
            for (var i = 0; i < factions.Length; i++)
            {
                Tint(playerChoices[i], factions[i] == playerFaction ? Accent(factions[i]) : Panel);
                Tint(rivalChoices[i], factions[i] == rivalFaction ? Accent(factions[i]) : Panel);
            }
        }

        private void StartMatch()
        {
            match = new CoreDuelMatch(playerFaction, rivalFaction, System.Environment.TickCount);
            match.UnitDeployed += OnSummon;
            Clear(content);
            Paint(content, "Top panel", 0, .868f, 1, 1, Panel);
            Label(content, "CORE DUEL", 29, Gold, TextAnchor.MiddleLeft, .031f, .925f, .24f, .974f);
            turnText = Label(content, "", 27, Ink, TextAnchor.MiddleLeft, .242f, .925f, .83f, .974f);
            ButtonAt(content, "Leave duel", .848f, .91f, .968f, .975f, ShowLobby);
            rivalStats = Label(content, "", 21, Muted, TextAnchor.MiddleLeft, .033f, .877f, .824f, .927f);
            Paint(content, "Rival board", .028f, .655f, .786f, .852f, Panel);
            rivalField = Row(content, "Rival Units", .032f, .665f, .782f, .84f);
            Paint(content, "Your board", .028f, .425f, .786f, .643f, Panel);
            playerField = Row(content, "Your Units", .032f, .438f, .782f, .631f);
            playerStats = Label(content, "", 21, Muted, TextAnchor.MiddleLeft, .033f, .365f, .787f, .421f);
            Paint(content, "Command panel", .797f, .422f, .972f, .85f, Panel);
            selectionTitle = Label(content, "Select a card", 24, Ink, TextAnchor.UpperLeft,
                .807f, .741f, .96f, .833f);
            selectionDetails = Label(content, "", 17, Muted, TextAnchor.UpperLeft,
                .807f, .616f, .96f, .74f);
            play = ButtonAt(content, "Play card", .806f, .553f, .961f, .613f, PlaySelected);
            addCore = ButtonAt(content, "Add Core", .806f, .494f, .88f, .548f, () => SetRank(true));
            returnCore = ButtonAt(content, "Return Core", .885f, .494f, .961f, .548f, () => SetRank(false));
            strike = ButtonAt(content, "Strike Life", .806f, .434f, .961f, .488f, StrikeLife);
            recycle = ButtonAt(content, "Recycle", .806f, .434f, .961f, .488f, Recycle);

            Label(content, "HAND", 18, Gold, TextAnchor.MiddleLeft, .033f, .32f, .2f, .362f);
            hand = Row(content, "Hand", .032f, .12f, .968f, .317f);
            status = Label(content, "", 20, Ink, TextAnchor.MiddleLeft, .033f, .017f, .74f, .101f);
            advance = ButtonAt(content, "Battle", .759f, .023f, .967f, .099f, Advance);
            advanceText = advance.GetComponentInChildren<Text>();

            Refresh();
            Focus(advance);
        }

        private void Refresh()
        {
            if (match == null)
                return;
            var yourTurn = match.Active == 0 && match.Phase != DuelPhase.Finished;
            var own = match.Sides[0];
            var foe = match.Sides[1];
            if (selected != null && !own.Field.Contains(selected) && !own.Hand.Contains(selected))
                selected = null;
            turnText.text = match.Phase == DuelPhase.Finished
                ? (match.Winner == 0 ? "Victory" : "Defeat")
                : $"Turn {match.Turn}  ·  {(yourTurn ? "You" : "Rival")}  /  {match.Phase}";
            playerStats.text = Stats("YOU", own);
            rivalStats.text = Stats("RIVAL", foe) + $"    HAND {foe.Hand.Count}";
            status.text = match.CanAttack(0, selected) ? "Choose a rival Unit or strike Life." : match.LastAction;
            advanceText.text = match.Phase switch
            {
                DuelPhase.Deploy => "Battle",
                DuelPhase.Battle => "Reinforce",
                DuelPhase.Reinforce => "End turn",
                _ => "Choose decks",
            };
            advance.interactable = yourTurn || match.Phase == DuelPhase.Finished;

            var focusId = FocusedCardId();
            cardButtons.Clear();
            DrawCards(rivalField, foe.Field, 1, false);
            DrawCards(playerField, own.Field, 0, false);
            DrawCards(hand, own.Hand, 0, true);
            UpdateSelection();

            if (cutIn.Playing)
                return;
            if (focusId != 0 && cardButtons.TryGetValue(focusId, out var focus) && focus.interactable)
                Focus(focus);
            else if (EventSystem.current != null
                && (EventSystem.current.currentSelectedGameObject == null
                    || !EventSystem.current.currentSelectedGameObject.activeInHierarchy))
                Focus(advance.interactable ? advance : null);
        }

        private int FocusedCardId()
        {
            var current = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            foreach (var entry in cardButtons)
                if (current == entry.Value.gameObject)
                    return entry.Key;
            return 0;
        }

        private void DrawCards(RectTransform row, List<DuelPiece> cards, int owner, bool inHand)
        {
            Clear(row);
            foreach (var piece in cards)
            {
                var definition = piece.Card;
                var accent = Accent(definition.Faction);
                var box = Box(row, definition.Name, 0, 0, 1, 1);
                box.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                var slot = MakeButton(box, "", () => SelectCard(piece, owner));
                Tint(slot, Color.Lerp(Panel, accent, piece == selected ? .47f : .18f));
                var edge = Paint(box, "Faction", 0, .97f, 1, 1, accent);
                edge.raycastTarget = false;
                if (definition.ArtKey != null)
                {
                    if (!art.TryGetValue(definition.ArtKey, out var texture))
                        art.Add(definition.ArtKey, texture = Resources.Load<Texture>($"CoreDuel/Art-{definition.ArtKey}"));
                    if (texture != null)
                    {
                        var image = Box(box, "Artwork", .41f, .16f, .98f, .94f).gameObject.AddComponent<RawImage>();
                        image.texture = texture;
                        image.color = new Color(1, 1, 1, .39f);
                        image.raycastTarget = false;
                        var fit = image.gameObject.AddComponent<AspectRatioFitter>();
                        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                        fit.aspectRatio = (float)texture.width / texture.height;
                    }
                }

                Label(box, definition.Name, 20, Ink, TextAnchor.UpperLeft, .07f, .49f, .94f, .88f);
                var stats = inHand
                    ? $"{definition.Type}  ·  Cost {match.Price(owner, definition)}"
                    : (definition.Type == CardType.Unit
                        ? $"{piece.Power * 1000:N0} BP  ·  {(piece.Exhausted ? "Tired" : "Ready")}"
                        : "Cost reduction");
                Label(box, stats, 16, Ink, TextAnchor.MiddleLeft, .07f, .19f, .95f, .49f);
                if (!inHand && definition.Type == CardType.Unit)
                    Label(box, $"{piece.Cores} Core{(piece.Cores == 1 ? "" : "s")}{(definition.Guard ? "  ·  Guard" : "")}",
                        14, Muted, TextAnchor.MiddleLeft, .07f, .035f, .95f, .21f);
                slot.interactable = owner == 0 || match.CanAttack(0, selected) && match.CanTarget(0, piece);
                cardButtons.Add(piece.Id, slot);
            }
        }

        private void SelectCard(DuelPiece piece, int owner)
        {
            if (match == null || cutIn.Playing)
                return;
            if (owner == 1)
            {
                if (match.TryAttack(0, selected, piece))
                    selected = null;
            }
            else
                selected = piece;
            Refresh();
        }

        private void UpdateSelection()
        {
            var owner = match.Sides[0];
            var onField = selected != null && owner.Field.Contains(selected);
            var card = selected?.Card;
            selectionTitle.text = card?.Name ?? "Choose a card";
            var hint = "Select a card in your hand or on your field.";
            if (card != null)
            {
                if (card.Type != CardType.Unit)
                    hint = card.Rules;
                else if (onField)
                    hint = $"Rank {(selected.Ranked ? 2 : 1)}  ·  Strike {card.Strike} Life\n{card.Rules}";
                else
                    hint = $"{card.Power * 1000:N0} / {card.RankPower * 1000:N0} BP  ·  Strike {card.Strike}\n{card.Rules}";
            }
            selectionDetails.text = hint;
            play.interactable = match.CanPlay(0, selected);
            addCore.interactable = match.CanChangeRank(0, selected, true);
            returnCore.interactable = match.CanChangeRank(0, selected, false);
            strike.gameObject.SetActive(match.Phase == DuelPhase.Battle);
            strike.interactable = match.CanAttack(0, selected) && match.CanTarget(0, null);
            recycle.gameObject.SetActive(match.Phase is DuelPhase.Deploy or DuelPhase.Reinforce);
            recycle.interactable = match.CanRecycle(0, selected);
        }

        private void Recycle()
        {
            if (cutIn.Playing || !match.TryRecycle(0, selected))
                return;
            selected = null;
            Refresh();
        }

        private void PlaySelected()
        {
            if (cutIn.Playing || !match.TryPlay(0, selected))
                return;
            selected = null;
            Refresh();
        }

        private void SetRank(bool raise)
        {
            if (!cutIn.Playing && match.TryChangeRank(0, selected, raise))
                Refresh();
        }

        private void StrikeLife()
        {
            if (cutIn.Playing || !match.TryAttack(0, selected, null))
                return;
            selected = null;
            Refresh();
        }

        private void Advance()
        {
            if (cutIn.Playing)
                return;
            if (match.Phase == DuelPhase.Finished)
            {
                ShowLobby();
                return;
            }
            if (!match.TryAdvance(0))
                return;
            selected = null;
            nextBotAction = Time.unscaledTime + .55f;
            Refresh();
        }

        private void OnSummon(DuelCard card) => cutIn.Play(card);
        internal void ModalChanged(bool open)
        {
            controls.interactable = !open;
            controls.blocksRaycasts = !open;
            if (!open && match != null)
                Focus(advance.interactable ? advance : null);
        }

        private static string Stats(string label, DuelSide side) =>
            $"{label} / {side.Faction}    LIFE {side.Life}    CORE {side.Reserve}    SPENT {side.Spent}    DECK {side.Deck.Count}    DISCARD {side.Discard.Count}";

        private static Color Accent(Faction faction) => faction switch
        {
            Faction.Ember => new Color(.74f, .33f, .31f),
            Faction.Echo => new Color(.51f, .43f, .73f),
            Faction.Tide => new Color(.25f, .61f, .58f),
            _ => new Color(.32f, .52f, .75f),
        };

        internal static RectTransform Box(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var item = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            item.SetParent(parent, false);
            item.anchorMin = new Vector2(left, bottom);
            item.anchorMax = new Vector2(right, top);
            item.offsetMin = item.offsetMax = Vector2.zero;
            return item;
        }

        private static RectTransform Row(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var box = Box(parent, name, left, bottom, right, top);
            var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            return box;
        }

        internal static Image Paint(Transform parent, string name, float left, float bottom, float right, float top, Color color)
        {
            var graphic = Box(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
            graphic.color = color;
            return graphic;
        }

        internal Text Label(Transform parent, string value, int size, Color color, TextAnchor align,
            float left, float bottom, float right, float top)
        {
            var slot = Box(parent, "Label", left, bottom, right, top);
            var text = slot.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            return text;
        }

        internal Button ButtonAt(Transform parent, string title, float left, float bottom, float right, float top,
            UnityEngine.Events.UnityAction click) =>
            MakeButton(Box(parent, title, left, bottom, right, top), title, click);

        private Button MakeButton(RectTransform box, string title, UnityEngine.Events.UnityAction click)
        {
            var image = box.gameObject.AddComponent<Image>();
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Tint(button, Panel);
            if (title.Length > 0)
                Label(box, title, 24, Ink, TextAnchor.MiddleCenter, .06f, .08f, .94f, .92f);
            button.onClick.AddListener(click);
            return button;
        }

        private static void Tint(Button button, Color color)
        {
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Ink, .24f);
            colors.selectedColor = Color.Lerp(color, Gold, .25f);
            colors.pressedColor = Color.Lerp(color, Gold, .43f);
            colors.disabledColor = Color.Lerp(color, Back, .48f);
            button.colors = colors;
        }

        internal static void Focus(Button button)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(button == null ? null : button.gameObject);
        }

        private static void Clear(RectTransform root)
        {
            foreach (Transform child in root)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
    }
}
