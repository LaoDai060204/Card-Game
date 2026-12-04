using System;
using System.Linq;
using Battle.Cards;
using Battle.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Battle.Decks
{
    public sealed partial class BattleDeckBuilder : MonoBehaviour
    {
        private const string DeckKey = "Battle.DeckBuilder.Draft.v1";
        private const int ItemsPerPage = 6;
        [SerializeField] private Font regular;
        [SerializeField] private Font bold;
        [SerializeField] private Texture2D backdrop;
        [SerializeField] private Texture2D frame;
        [SerializeField] private Sprite inspectionPanel;
        [SerializeField] private Sprite collectionPanel;
        [SerializeField] private Sprite draftPanel;
        [SerializeField] private Sprite metalRail;
        [SerializeField] private Texture2D control;
        [SerializeField] private Texture2D primary;
        [SerializeField] private SpiritCardFrame[] spiritFrames;
        [SerializeField] private Texture2D pendingArtwork;
        private BattleCard[] catalog;
        private BattleCardArt artwork;
        private BattleDeckDraft deck;
        private BattleCard selected;
        private BattleCardFace face;
        private BattleUi ui;
        private string[] colors;
        private string[] types;
        private int colorIndex;
        private int typeIndex;
        private int deckPage;
        private RectTransform stage;
        private CanvasGroup controls;
        private InputField search;
        private Text status;
        private Text deckTotal;
        private Text[] colorLabels;
        private Text typeLabel;
        private Text focusedCopies;
        private Text libraryPageText;
        private Text deckPageText;
        private Text libraryCaption;
        private Text deckCaption;
        private RectTransform deckMeter;
        private RectTransform preview;
        private CanvasGroup previewFade;
        private ScrollRect libraryShelf;
        private ScrollRect deckShelf;
        private Button add;
        private Button remove;
        private Button zoom;
        private Button original;
        private Button cutout;
        private Button libraryPrevious;
        private Button libraryNext;
        private Button deckPrevious;
        private Button deckNext;
        private RectTransform detail;
        private RectTransform detailMedia;
        private Text[] detailTabs;
        private GameObject previousFocus;
        private int width, height;
        private Rect safeArea;

        private void Start()
        {
            var root = BattleCardCatalog.RuntimeRoot;
            catalog = BattleCardCatalog.Load(root);
            artwork = new BattleCardArt(root);
            deck = new BattleDeckDraft(catalog.Select(card => card.id));
            deck.Restore(PlayerPrefs.GetString(DeckKey, ""));
            colors = new[] { "All colors" }.Concat(catalog.Select(card => card.color)
                .Where(color => !string.IsNullOrEmpty(color)).Distinct(StringComparer.OrdinalIgnoreCase)).ToArray();
            types = new[] { "All types" }.Concat(catalog.Select(card => card.type)
                .Where(type => !string.IsNullOrEmpty(type)).Distinct(StringComparer.OrdinalIgnoreCase)).ToArray();
            selected = catalog.FirstOrDefault();
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ui = new BattleUi(regular != null ? regular : fallback, bold != null ? bold : fallback, control, primary);
            face = new BattleCardFace(ui, artwork, frame, pendingArtwork, spiritFrames);

            if (EventSystem.current == null)
            {
                var events = new GameObject("Deck Builder EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }

            BuildScreen();
            Fit();
            RefreshLibrary(catalog, 0);
            RefreshDeck(0);
            RefreshSelection(redrawPreview: true);
            libraryTiles.FirstOrDefault()?.Button.Select();
            status.text = catalog.Length == 0
                ? "Place a card catalog in Data/Cards to get started."
                : "Select cards to inspect and add them to your deck.";
        }

        private void Update()
        {
            Fit();
            if (previewFade.alpha < 1)
                previewFade.alpha = Mathf.MoveTowards(previewFade.alpha, 1, Time.unscaledDeltaTime * 4);
            if (search.isFocused)
                return;
            if (Input.GetButtonDown("Cancel"))
            {
                if (detail != null)
                    CloseDetail();
                else
                    ReturnHome();
                return;
            }

            if (detail != null)
                return;
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
                Edit(true);
            if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
                Edit(false);
        }

        private void OnDestroy() => artwork?.Dispose();

        private void Fit()
        {
            var safe = Screen.safeArea;
            if (width == Screen.width && height == Screen.height && safeArea == safe)
                return;
            width = Screen.width;
            height = Screen.height;
            safeArea = safe;
            if (width <= 0 || height <= 0 || safe.width <= 0 || safe.height <= 0)
                return;

            var fitWidth = Mathf.Min(safe.width, safe.height * 16f / 9);
            var fitHeight = fitWidth * 9f / 16;
            stage.anchorMin = new Vector2((safe.center.x - fitWidth / 2) / width, (safe.center.y - fitHeight / 2) / height);
            stage.anchorMax = new Vector2((safe.center.x + fitWidth / 2) / width, (safe.center.y + fitHeight / 2) / height);
        }

        private BattleCard[] FilteredCards()
        {
            var query = search.text?.Trim() ?? "";
            return catalog.Where(card => (colorIndex == 0 || string.Equals(card.color, colors[colorIndex],
                StringComparison.OrdinalIgnoreCase)) && (typeIndex == 0 || string.Equals(card.type, types[typeIndex],
                StringComparison.OrdinalIgnoreCase)) && (query.Length == 0 ||
                card.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                card.id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
        }

        private void ResetFilter()
        {
            var cards = FilteredCards();
            selected = cards.FirstOrDefault();
            RefreshLibrary(cards, 0);
            RefreshSelection(redrawPreview: true);
        }

        private void ChangePage(bool library, int offset)
        {
            var shelf = library ? libraryShelf : deckShelf;
            var count = library ? libraryTiles.Count : deckTiles.Count;
            var pages = PageCount(count);
            var position = shelf.horizontalNormalizedPosition * (pages - 1);
            var target = offset < 0 ? Mathf.CeilToInt(position) - 1 : Mathf.FloorToInt(position) + 1;
            MoveShelf(shelf, target, pages);
            SetPage(library, shelf.horizontalNormalizedPosition);
            FocusPageControl(library, offset);
        }

        private void Edit(bool adding)
        {
            if (selected == null || !(adding ? deck.Add(selected.id) : deck.Remove(selected.id)))
                return;
            PlayerPrefs.SetString(DeckKey, deck.Encode());
            PlayerPrefs.Save();
            status.text = adding ? $"Added {selected.name}." : $"Removed {selected.name}.";
            RefreshDeck(deckPage);
            RefreshSelection(redrawPreview: false);
        }

        private void Select(BattleCard card)
        {
            if (selected == card)
                return;
            selected = card;
            RefreshSelection(redrawPreview: true);
            previewFade.alpha = .52f;
        }

        private static void ReturnHome() => SceneManager.LoadSceneAsync("Main");
    }
}
