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

        private readonly Dictionary<string, Texture> art = new();
        private readonly Dictionary<int, Button> cardButtons = new();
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
        }

        private void OnDestroy()
        {
            if (match != null)
                match.UnitDeployed -= OnSummon;
            cutIn?.Dispose();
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

            Surface(content, .199f, .284f, .769f, .852f, mats[Setting("Mat", matNames.Length)], Teal, true);
            Line(content, .207f, .563f, .761f, .569f, Color.Lerp(Panel, Teal, .26f));
            Label(content, "RIVAL FIELD", 15, Rose, TextAnchor.MiddleLeft, .214f, .808f, .394f, .846f);
            Label(content, "YOUR FIELD", 15, Teal, TextAnchor.MiddleLeft, .214f, .522f, .394f, .56f);
            rivalField = Row(content, "Rival Units", .212f, .581f, .758f, .799f);
            playerField = Row(content, "Your Units", .212f, .295f, .758f, .515f);
            rivalHand = Box(content, "Hidden rival hand", .309f, .866f, .731f, .921f);
            shownRivalHand = -1;
            Label(content, "RIVAL HAND", 14, Rose, TextAnchor.MiddleLeft, .207f, .864f, .308f, .92f);

            Paint(content, "Rival resources", .03f, .6f, .18f, .853f, Panel);
            Paint(content, "Player resources", .03f, .277f, .18f, .542f, Panel);
            Line(content, .03f, .852f, .18f, .857f, Rose);
            Line(content, .03f, .541f, .18f, .546f, Teal);
            rivalStats = Label(content, "", 21, Ink, TextAnchor.MiddleLeft, .04f, .613f, .174f, .842f);
            playerStats = Label(content, "", 21, Ink, TextAnchor.MiddleLeft, .04f, .29f, .174f, .53f);
            CardBack(content, .058f, .138f, .151f, .271f, sleeves[Setting("Sleeve", sleeveNames.Length)]);
            Picture(content, ProfileArt(), .053f, .084f, .158f, .148f);

            Paint(content, "Command panel", .791f, .238f, .968f, .853f, Panel);
            var artFrame = Box(content, "Selected card preview", .799f, .532f, .96f, .842f);
            selectedArt = Box(artFrame, "Selected image", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            selectedArt.raycastTarget = false;
            selectedArtAspect = selectedArt.gameObject.AddComponent<AspectRatioFitter>();
            selectedArtAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            selectionTitle = Label(content, "Select a card", 23, Ink, TextAnchor.UpperLeft,
                .803f, .474f, .957f, .529f);
            selectionDetails = Label(content, "", 17, Muted, TextAnchor.UpperLeft,
                .803f, .371f, .957f, .469f);
            zoom = ButtonAt(content, "Inspect", .859f, .795f, .958f, .843f, () => ShowCardZoom(inspected?.Card));
            play = ButtonAt(content, "Play card", .802f, .322f, .958f, .369f, PlaySelected);
            addCore = ButtonAt(content, "Add Core", .802f, .271f, .877f, .316f, () => SetRank(true));
            returnCore = ButtonAt(content, "Return Core", .881f, .271f, .958f, .316f, () => SetRank(false));
            strike = ButtonAt(content, "Strike Life", .802f, .183f, .958f, .228f, StrikeLife);
            recycle = ButtonAt(content, "Recycle", .802f, .183f, .958f, .228f, Recycle);

            Label(content, "YOUR HAND", 15, Teal, TextAnchor.MiddleLeft, .207f, .239f, .389f, .283f);
            hand = Row(content, "Hand", .207f, .077f, .769f, .236f);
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
                : $"Turn {match.Turn}  ·  {(yourTurn ? "You" : "Rival")}  /  {match.Phase}";
            playerStats.text = Stats("YOU", own);
            rivalStats.text = Stats("RIVAL", foe);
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
                Tint(slot, Color.Lerp(Panel, Accent(definition.Faction), piece == inspected ? .38f : .12f));
                var stats = inHand
                    ? $"Cost {match.Price(owner, definition)}"
                    : (definition.Type == CardType.Unit
                        ? $"{piece.Power * 1000:N0} BP  ·  {piece.Cores}C  ·  {(piece.Exhausted ? "Tired" : "Ready")}"
                        : "Cost reduction");
                CardContents(box, definition, stats, piece == inspected);
                slot.interactable = owner == 0 || !match.CanAttack(0, selected) || match.CanTarget(0, piece);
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
            var texture = Face(card);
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
                    hint = $"Rank {(inspected.Ranked ? 2 : 1)}  ·  Strike {card.Strike} Life\n{card.Rules}";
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

        private static string Stats(string label, DuelSide side) =>
            $"{label} / {side.Faction}\n\nLIFE  {side.Life}\nCORE  {side.Reserve}   SPENT  {side.Spent}\nDECK  {side.Deck.Count}   DISCARD  {side.Discard.Count}";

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
