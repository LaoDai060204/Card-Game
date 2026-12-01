using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    public sealed partial class CoreDuelScreen : MonoBehaviour
    {
        private static readonly Color Back = new(0.035f, 0.052f, 0.081f);
        private static readonly Color Panel = new(0.083f, 0.112f, 0.164f);
        private static readonly Color Ink = new(0.91f, 0.95f, 0.97f);
        private static readonly Color Muted = new(0.65f, 0.73f, 0.81f);
        private static readonly Color Gold = new(0.94f, 0.71f, 0.40f);
        private static readonly Faction[] factions = { Faction.Ember, Faction.Echo, Faction.Tide, Faction.Circuit };
        private static CoreDuelScreen instance;

        public static bool IsOpen => instance != null;

        private readonly Dictionary<string, Texture2D> art = new();
        private readonly Dictionary<int, Button> cardButtons = new();
        private System.Action onClose;
        private Font font;
        private RectTransform content;
        private CanvasGroup controls;
        private GameObject savedSelection;
        private Faction playerFaction = Faction.Ember;
        private Faction rivalFaction = Faction.Circuit;
        private Button[] playerChoices;
        private Text playerStats;
        private Text rivalStats;
        private Text turnText;
        private readonly Text[] phaseSteps = new Text[3];
        private readonly RectTransform[] piles = new RectTransform[2];
        private readonly int[] shownDeck = new int[2];
        private readonly int[] shownTrash = new int[2];
        private Text status;
        private Text selectionTitle;
        private Text selectionDetails;
        private RawImage selectedArt;
        private AspectRatioFitter selectedArtAspect;
        private RectTransform rivalField;
        private RectTransform rivalHand;
        private int shownRivalHand;
        private RectTransform playerField;
        private RectTransform hand;
        private Button advance;
        private Button leave;
        private Text advanceText;
        private Button addCore;
        private Button returnCore;
        private Button recycle;
        private Button strike;
        private Button play;
        private Button zoom;
        private CoreDuelMatch match;
        private DuelPiece selected;
        private DuelPiece inspected;
        private CoreDuelCutIn cutIn;
        private float nextBotAction;

        public static void Open(System.Action closed = null)
        {
            if (IsOpen)
                return;
            var root = new GameObject("Core Duel", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            instance = root.AddComponent<CoreDuelScreen>();
            instance.onClose = closed;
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
            scaler.matchWidthOrHeight = .5f;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Paint(transform, "Viewport", 0, 0, 1, 1, Back);
            content = Box(transform, "Content", 0, 0, 1, 1);
            controls = content.gameObject.AddComponent<CanvasGroup>();
            content.gameObject.AddComponent<Image>().color = Back;
            FitContent();
            cutIn = new CoreDuelCutIn(this, transform);
            ShowHub();
        }

        private void Update()
        {
            FitContent();
            if (UserInput.WasCancelPressed)
            {
                HandleBack();
                return;
            }
            if (match == null || match.Active != 1 || match.Phase == DuelPhase.Finished
                || cutIn.Playing || cardZoom != null || Time.unscaledTime < nextBotAction)
                return;

            nextBotAction = Time.unscaledTime + .44f;
            CoreDuelBot.Act(match, 1);
            Refresh();
        }

        internal void HandleBack()
        {
            if (cutIn.Playing)
                cutIn.Skip();
            else if (cardZoom != null)
                CloseCardZoom();
            else if (match != null)
                LeaveBattle();
            else if (page == ScreenPage.Hub)
                Close();
            else if (page == ScreenPage.DeckSummary)
                ReturnToBuilder();
            else if (page == ScreenPage.Gallery)
                ShowLibrary();
            else
                ShowHub();
        }

        private void Close()
        {
            if (EventSystem.current != null && savedSelection != null && savedSelection.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(savedSelection);
            gameObject.SetActive(false);
            Destroy(gameObject);
            onClose?.Invoke();
        }

        private void OnDestroy()
        {
            if (match != null)
                match.UnitDeployed -= OnSummon;
            cutIn?.Dispose();
            foreach (var texture in art.Values)
                if (texture != null)
                    Destroy(texture);
            if (instance == this)
                instance = null;
        }

        private Button[] DeckChoices(float bottom)
        {
            var row = Row(content, "Deck choices", .438f, bottom, .969f, bottom + .067f);
            var choices = new Button[factions.Length];
            for (var i = 0; i < factions.Length; i++)
            {
                var faction = factions[i];
                var buttonBox = Box(row, "Faction", 0, 0, 1, 1);
                choices[i] = MakeButton(buttonBox, faction.ToString(), () =>
                {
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
            }
        }

        private void StartMatch()
        {
            returnFromMatch = page;
            var opponent = page == ScreenPage.Training ? (Faction)lesson : rivalFaction;
            match = new CoreDuelMatch(playerFaction, opponent, System.Environment.TickCount, SavedDeck(playerFaction));
            match.UnitDeployed += OnSummon;
            inspected = null;
            OpenPage(ScreenPage.Battle);
            Label(content, "BATTLEFIELD", 31, Teal, TextAnchor.MiddleLeft, .032f, .934f, .282f, .99f);
            turnText = Label(content, "", 26, Ink, TextAnchor.MiddleCenter, .314f, .933f, .735f, .991f);
            Label(content, returnFromMatch == ScreenPage.Training ? "TRAINING" : "FREE BATTLE", 17, Muted,
                TextAnchor.MiddleRight, .778f, .933f, .968f, .991f);

            Surface(content, .178f, .258f, .771f, .854f, mats[Setting("Mat", matNames.Length)], Teal, true);
            rivalField = Row(content, "Rival Units", .190f, .574f, .758f, .811f);
            playerField = Row(content, "Your Units", .190f, .275f, .758f, .511f);
            rivalHand = Box(content, "Hidden rival hand", .314f, .865f, .757f, .921f);
            shownRivalHand = -1;
            Label(content, "RIVAL HAND", 15, Rose, TextAnchor.MiddleLeft, .182f, .864f, .31f, .92f);
            Line(content, .178f, .546f, .771f, .553f, Color.Lerp(Panel, Teal, .52f));
            var timeline = Box(content, "Turn steps", .352f, .52f, .594f, .573f);
            Paint(timeline, "Steps background", 0, 0, 1, 1, Back).raycastTarget = false;
            for (var i = 0; i < phaseSteps.Length; i++)
            {
                var left = i / 3f;
                phaseSteps[i] = Label(timeline, ((DuelPhase)i).ToString().ToUpperInvariant(),
                    16, Muted, TextAnchor.MiddleCenter, left, .03f, left + 1 / 3f, .97f);
            }
            Label(content, "RIVAL FIELD", 15, Rose, TextAnchor.MiddleLeft, .19f, .817f, .395f, .848f);
            Label(content, "YOUR FIELD", 15, Teal, TextAnchor.MiddleLeft, .19f, .512f, .349f, .545f);

            rivalStats = ResourceReadout("Rival", .613f, .85f, Rose);
            playerStats = ResourceReadout("You", .263f, .50f, Teal);
            Picture(content, ProfileArt(), .043f, .086f, .145f, .232f);
            piles[1] = Box(content, "Rival piles", .786f, .75f, .969f, .891f);
            piles[0] = Box(content, "Player piles", .786f, .084f, .969f, .225f);
            shownDeck[0] = shownDeck[1] = -1;
            shownTrash[0] = shownTrash[1] = -1;

            Paint(content, "Command panel", .786f, .243f, .969f, .733f, Panel);
            var artFrame = Box(content, "Selected card preview", .794f, .477f, .96f, .725f);
            selectedArt = Box(artFrame, "Selected image", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            selectedArt.raycastTarget = false;
            selectedArtAspect = selectedArt.gameObject.AddComponent<AspectRatioFitter>();
            selectedArtAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            selectionTitle = Label(content, "Select a card", 23, Ink, TextAnchor.UpperLeft,
                .794f, .41f, .958f, .475f);
            selectionDetails = Label(content, "", 17, Muted, TextAnchor.UpperLeft,
                .794f, .343f, .958f, .407f);
            zoom = ButtonAt(content, "Inspect", .795f, .679f, .871f, .723f, () => ShowCardZoom(inspected?.Card));
            play = ButtonAt(content, "Play card", .794f, .295f, .87f, .338f, PlaySelected);
            addCore = ButtonAt(content, "Add Core", .794f, .249f, .87f, .29f, () => SetRank(true));
            returnCore = ButtonAt(content, "Return Core", .878f, .249f, .961f, .29f, () => SetRank(false));
            strike = ButtonAt(content, "Strike Life", .878f, .295f, .961f, .338f, StrikeLife);
            recycle = ButtonAt(content, "Recycle", .878f, .295f, .961f, .338f, Recycle);

            Label(content, "YOUR HAND", 15, Teal, TextAnchor.MiddleLeft, .182f, .219f, .389f, .255f);
            hand = Row(content, "Hand", .182f, .08f, .765f, .218f);
            status = Label(content, "", 17, Ink, TextAnchor.MiddleLeft, .21f, .013f, .789f, .059f);
            leave = Footer("Leave duel", LeaveBattle);
            advance = ButtonAt(content, "Battle", .796f, .014f, .967f, .061f, Advance);
            Tint(advance, new Color(.15f, .35f, .33f));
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
            if (inspected != null && !own.Field.Contains(inspected) && !own.Hand.Contains(inspected)
                && !foe.Field.Contains(inspected))
                inspected = null;
            turnText.text = match.Phase == DuelPhase.Finished
                ? (match.Winner == 0 ? "Victory" : "Defeat")
                : $"Turn {match.Turn}  ·  {(yourTurn ? "You" : "Rival")}";
            for (var i = 0; i < phaseSteps.Length; i++)
                phaseSteps[i].color = (DuelPhase)i == match.Phase ? Gold : Muted;
            playerStats.text = Stats(own);
            rivalStats.text = Stats(foe);
            DrawPiles(0, own);
            DrawPiles(1, foe);
            status.text = match.CanAttack(0, selected)
                ? (match.CanTarget(0, null) ? "Choose a rival Unit or strike Life." : "Choose a ready rival Guard.")
                : match.LastAction;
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
            if (shownRivalHand != foe.Hand.Count)
                DrawRivalHand(foe.Hand.Count);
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
                Focus(advance.interactable ? advance : leave);
        }

        private void DrawRivalHand(int count)
        {
            Clear(rivalHand);
            shownRivalHand = count;
            for (var index = 0; index < count; index++)
            {
                var center = .5f + (index - (count - 1) * .5f) * .046f;
                CardBack(rivalHand, center - .039f, .07f, center + .039f, .945f, Rose);
            }
            Label(rivalHand, count.ToString(), 18, Ink, TextAnchor.MiddleRight, .84f, .08f, .97f, .95f);
        }

        private Text ResourceReadout(string name, float bottom, float top, Color accent)
        {
            var panel = Box(content, name + " resources", .032f, bottom, .164f, top);
            Surface(panel, 0, 0, 1, 1, Panel, accent);
            Label(panel, name.ToUpperInvariant(), 19, accent, TextAnchor.MiddleLeft, .085f, .76f, .92f, .95f);
            Line(panel, .085f, .745f, .907f, .758f, accent);
            return Label(panel, "", 24, Ink, TextAnchor.MiddleLeft, .085f, .04f, .95f, .733f);
        }

        private void DrawPiles(int owner, DuelSide side)
        {
            if (shownDeck[owner] == side.Deck.Count && shownTrash[owner] == side.Discard.Count)
                return;
            shownDeck[owner] = side.Deck.Count;
            shownTrash[owner] = side.Discard.Count;
            var rail = piles[owner];
            Clear(rail);
            var accent = owner == 0 ? sleeves[Setting("Sleeve", sleeveNames.Length)] : Rose;
            Paint(rail, "Pile surface", 0, 0, 1, 1, Panel).raycastTarget = false;
            if (side.Deck.Count > 0)
                CardBack(rail, .055f, .225f, .45f, .95f, accent);
            var top = side.Discard.Count == 0 ? null : side.Discard[side.Discard.Count - 1].Card;
            if (top != null)
            {
                var trash = ButtonAt(rail, "", .545f, .228f, .945f, .95f, () => ShowCardZoom(top));
                Tint(trash, Color.Lerp(Panel, Accent(top.Faction), .18f));
                var texture = Preview(top);
                Picture(trash.transform, texture, .05f, .04f, .95f, .96f);
                if (texture == null)
                    Label(trash.transform, top.Name, 14, Ink, TextAnchor.MiddleCenter, .05f, .08f, .95f, .92f);
            }
            Label(rail, $"DECK {side.Deck.Count}", 16, Ink, TextAnchor.MiddleCenter, .03f, .012f, .477f, .222f);
            Label(rail, $"TRASH {side.Discard.Count}", 16, Ink, TextAnchor.MiddleCenter, .525f, .012f, .985f, .222f);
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
                var box = Box(row, definition.Name, 0, 0, 1, 1);
                box.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                var slot = MakeButton(box, "", () => SelectCard(piece, owner));
                var choosingTarget = owner == 1 && match.CanAttack(0, selected);
                var validTarget = choosingTarget && match.CanTarget(0, piece);
                Tint(slot, Color.Lerp(Panel, Accent(definition.Faction), piece == inspected || validTarget ? .38f : .12f));
                var stats = inHand
                    ? $"Cost {match.Price(owner, definition)}"
                    : (definition.Type == CardType.Unit
                        ? $"Lv{(piece.Ranked ? 2 : 1)} · {piece.Cores}C · {piece.Power * 1000:N0} BP"
                        : "Cost reduction");
                CardContents(box, definition, stats, piece == inspected || validTarget, !inHand && piece.Exhausted);
                slot.interactable = !choosingTarget || validTarget;
                cardButtons.Add(piece.Id, slot);
            }
        }

        private void SelectCard(DuelPiece piece, int owner)
        {
            if (match == null || cutIn.Playing)
                return;
            if (owner == 1 && match.CanAttack(0, selected))
            {
                if (match.TryAttack(0, selected, piece))
                {
                    selected = null;
                    inspected = null;
                }
            }
            else
            {
                selected = owner == 0 ? piece : null;
                inspected = piece;
            }
            Refresh();
        }

        private void UpdateSelection()
        {
            var owner = match.Sides[0];
            var onField = inspected != null && (owner.Field.Contains(inspected) || match.Sides[1].Field.Contains(inspected));
            var card = inspected?.Card;
            var texture = Preview(card);
            selectedArt.texture = texture;
            selectedArt.gameObject.SetActive(texture != null);
            zoom.interactable = card != null;
            if (texture != null)
                selectedArtAspect.aspectRatio = (float)texture.width / texture.height;
            selectionTitle.text = card?.Name ?? "Choose a card";
            var hint = "Select a card in your hand or on your field.";
            if (card != null)
            {
                if (card.Type != CardType.Unit)
                    hint = card.Rules;
                else if (onField)
                    hint = $"Lv{(inspected.Ranked ? 2 : 1)}  ·  {(inspected.Exhausted ? "Exhausted" : "Ready")}\n{card.Rules}";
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
            inspected = null;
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
                LeaveBattle();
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
                Focus(advance.interactable ? advance : leave);
        }

        private static string Stats(DuelSide side) =>
            $"{side.Faction}\nLIFE   {side.Life}\nRESERVE   {side.Reserve}\nSPENT   {side.Spent}";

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
