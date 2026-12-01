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
        private BattleCard[] catalog;
        private BattleCardArt artwork;
        private BattleDeckDraft deck;
        private BattleCard selected;
        private BattleCardFace face;
        private BattleUi ui;
        private string[] colors;
        private int colorIndex;
        private int collectionPage;
        private int deckPage;
        private RectTransform stage;
        private CanvasGroup controls;
        private InputField search;
        private Text status;
        private Text deckTotal;
        private Text colorLabel;
        private Text focusedCopies;
        private Text libraryPageText;
        private Text deckPageText;
        private Text libraryCaption;
        private RectTransform preview;
        private RectTransform libraryRow;
        private RectTransform deckRow;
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
            selected = catalog.FirstOrDefault();
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ui = new BattleUi(regular != null ? regular : fallback, bold != null ? bold : fallback);
            face = new BattleCardFace(ui, artwork, frame);

            if (EventSystem.current == null)
            {
                var events = new GameObject("Deck Builder EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }

            BuildScreen();
            Fit();
            Refresh();
            status.text = catalog.Length == 0 ? "Place a card catalog in Data/Cards to get started." : "Select a card to edit your deck.";
        }

        private void Update()
        {
            Fit();
            if (!Input.GetButtonDown("Cancel") || search.isFocused)
                return;
            if (detail != null)
                CloseDetail();
            else
                ReturnHome();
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
                StringComparison.OrdinalIgnoreCase)) && (query.Length == 0 ||
                card.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                card.id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
        }

        private void ResetFilter()
        {
            collectionPage = 0;
            selected = FilteredCards().FirstOrDefault();
            Refresh();
        }

        private void ChangePage(bool library, int offset)
        {
            if (library)
                collectionPage += offset;
            else
                deckPage += offset;
            Refresh();
        }

        private void Edit(bool adding)
        {
            if (selected == null || !(adding ? deck.Add(selected.id) : deck.Remove(selected.id)))
                return;
            PlayerPrefs.SetString(DeckKey, deck.Encode());
            PlayerPrefs.Save();
            status.text = "Deck saved locally.";
            Refresh();
        }

        private void Select(BattleCard card, bool library)
        {
            selected = card;
            Refresh();
            foreach (Transform item in library ? libraryRow : deckRow)
                if (item.name == card.id && item.gameObject.activeInHierarchy)
                {
                    item.GetComponent<Button>().Select();
                    break;
                }
        }

        private static void ReturnHome() => SceneManager.LoadSceneAsync("Main");
    }
}
