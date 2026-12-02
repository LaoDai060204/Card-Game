using System;
using System.Collections.Generic;
using System.Linq;
using Battle.Cards;
using Battle.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Battle.Decks
{
    public sealed partial class BattleDeckBuilder
    {
        private enum DetailView { Card, Print, Closeup }

        private readonly List<ShelfTile> libraryTiles = new();
        private readonly List<ShelfTile> deckTiles = new();

        private sealed class ShelfTile
        {
            internal BattleCard Card;
            internal Button Button;
            internal Image Edge;
            internal Text Copies;
        }

        private void BuildScreen()
        {
            var root = new GameObject("Deck Builder", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            BattleUi.Fill(root.transform, "Viewport", BattleUi.Deep, 0, 0, 1, 1);

            stage = BattleUi.Box(root.transform, "Safe stage 16-9", 0, 0, 1, 1);
            BattleUi.Picture(stage, "Workbench backdrop", backdrop, 0, 0, 1, 1);
            var content = BattleUi.Box(stage, "Builder controls", 0, 0, 1, 1);
            controls = content.gameObject.AddComponent<CanvasGroup>();

            ui.Label(content, "DECK BUILDER", 56, TextAnchor.MiddleLeft,
                BattleUi.Ink, .037f, .911f, .46f, .98f, true);
            search = ui.Search(content, .672f, .92f, .957f, .97f);
            search.onValueChanged.AddListener(_ => ResetFilter());

            BattleUi.Picture(content, "Inspector panel", inspectionPanel, .024f, .109f, .331f, .897f);
            ui.Label(content, "INSPECT CARD", 25, TextAnchor.MiddleLeft, BattleUi.Cyan,
                .044f, .832f, .298f, .876f, true);
            preview = BattleUi.Box(content, "Selected card", .047f, .212f, .308f, .833f);
            previewFade = preview.gameObject.AddComponent<CanvasGroup>();
            focusedCopies = ui.Label(content, "", 22, TextAnchor.MiddleCenter, BattleUi.Ink,
                .043f, .166f, .312f, .207f);
            zoom = ui.Button(content, "Details", () => ShowDetail(DetailView.Card), .045f, .119f, .132f, .165f);
            original = ui.Button(content, "Print", () => ShowDetail(DetailView.Print), .136f, .119f, .218f, .165f);
            cutout = ui.Button(content, "Close-up", () => ShowDetail(DetailView.Closeup), .222f, .119f, .308f, .165f);

            BattleUi.Picture(content, "Collection shelf", collectionPanel, .342f, .499f, .976f, .896f);
            BattleUi.Picture(content, "Draft shelf", draftPanel, .342f, .109f, .976f, .49f);
            libraryCaption = ui.Label(content, "", 34, TextAnchor.MiddleLeft, BattleUi.Ink,
                .361f, .841f, .775f, .885f, true);
            deckCaption = ui.Label(content, "", 32, TextAnchor.MiddleLeft, BattleUi.Ink,
                .361f, .432f, .60f, .482f, true);
            deckTotal = ui.Label(content, "", 31, TextAnchor.MiddleLeft, BattleUi.Gold,
                .602f, .434f, .791f, .481f, true);

            var filterBar = BattleUi.Box(content, "Collection filters", .361f, .784f, .955f, .83f);
            colorLabels = new Text[colors.Length];
            for (var i = 0; i < colors.Length; i++)
            {
                var index = i;
                var left = .80f * i / colors.Length;
                var right = .80f * (i + 1) / colors.Length - .008f;
                var choice = ui.Button(filterBar, colors[i], () =>
                {
                    colorIndex = index;
                    ResetFilter();
                }, left, 0, right, 1);
                colorLabels[i] = choice.GetComponentInChildren<Text>();
            }
            var type = ui.Button(filterBar, types[0], () =>
            {
                typeIndex = (typeIndex + 1) % types.Length;
                ResetFilter();
            }, .82f, 0, 1, 1);
            typeLabel = type.GetComponentInChildren<Text>();
            type.interactable = types.Length > 1;

            libraryRow = BattleUi.Box(content, "Collection cards", .354f, .516f, .964f, .771f);
            deckRow = BattleUi.Box(content, "Deck cards", .354f, .161f, .964f, .422f);
            libraryPrevious = ui.Button(content, "‹", () => ChangePage(true, -1), .817f, .845f, .853f, .883f);
            libraryPageText = ui.Label(content, "", 22, TextAnchor.MiddleCenter, BattleUi.Ink,
                .854f, .845f, .918f, .88f);
            libraryNext = ui.Button(content, "›", () => ChangePage(true, 1), .919f, .845f, .955f, .883f);
            deckPrevious = ui.Button(content, "‹", () => ChangePage(false, -1), .817f, .439f, .853f, .478f);
            deckPageText = ui.Label(content, "", 22, TextAnchor.MiddleCenter, BattleUi.Ink,
                .854f, .439f, .918f, .477f);
            deckNext = ui.Button(content, "›", () => ChangePage(false, 1), .919f, .439f, .955f, .478f);
            deckMeter = BattleUi.Fill(content, "Deck composition", BattleUi.Deep,
                .362f, .13f, .954f, .144f).rectTransform;

            ui.Button(content, "‹ Main menu", ReturnHome, .033f, .021f, .147f, .081f);
            status = ui.Label(content, "", 22, TextAnchor.MiddleLeft, BattleUi.Muted,
                .168f, .025f, .644f, .078f);
            remove = ui.Button(content, "− Remove", () => Edit(false), .659f, .019f, .797f, .081f);
            add = ui.Button(content, "+ Add to deck", () => Edit(true), .813f, .019f, .965f, .081f, true);
        }

        private void RefreshLibrary(BattleCard[] library, int page)
        {
            libraryCaption.text = $"CARD LIBRARY   /   {library.Length}";
            for (var i = 0; i < colors.Length; i++)
                colorLabels[i].color = i == colorIndex ? BattleUi.Gold :
                    i == 0 ? BattleUi.Muted : Color.Lerp(BattleCardFace.Tint(colors[i]), BattleUi.Ink, .55f);
            typeLabel.text = types[typeIndex];
            typeLabel.color = typeIndex == 0 ? BattleUi.Ink : BattleUi.Gold;
            collectionPage = DrawShelf(libraryRow, libraryTiles, library, page, true,
                libraryPrevious, libraryNext, libraryPageText);
        }

        private void RefreshDeck(int page)
        {
            var owned = catalog.Where(card => deck.Count(card.id) > 0).ToArray();
            var focus = EventSystem.current?.currentSelectedGameObject;
            var focusedTile = deckTiles.Find(tile => tile.Button.gameObject == focus);
            deckPage = DrawShelf(deckRow, deckTiles, owned, page, false, deckPrevious, deckNext, deckPageText);
            deckCaption.text = $"YOUR DECK   /   {owned.Length} UNIQUE";
            deckTotal.text = $"{deck.Total} / {BattleDeckDraft.CardLimit} CARDS";

            BattleUi.Clear(deckMeter);
            var position = 0f;
            var counts = new int[colors.Length];
            foreach (var card in owned)
            {
                var index = Array.FindIndex(colors, 1, color =>
                    string.Equals(color, card.color, StringComparison.OrdinalIgnoreCase));
                counts[Math.Max(0, index)] += deck.Count(card.id);
            }
            for (var i = 0; i < counts.Length; i++)
            {
                if (counts[i] == 0)
                    continue;
                var end = position + counts[i] / (float)BattleDeckDraft.CardLimit;
                BattleUi.Fill(deckMeter, colors[i], i == 0 ? BattleUi.Muted : BattleCardFace.Tint(colors[i]),
                    position, 0, end, 1);
                position = end;
            }

            if (focusedTile != null)
            {
                var replacement = deckTiles.Find(tile => tile.Card == focusedTile.Card)
                    ?? deckTiles.FirstOrDefault();
                (replacement?.Button ?? libraryTiles.FirstOrDefault()?.Button ?? zoom).Select();
            }
        }

        private void RefreshSelection(bool redrawPreview)
        {
            ApplyTileState(libraryTiles);
            ApplyTileState(deckTiles);
            add.interactable = selected != null && deck.CanAdd(selected.id);
            remove.interactable = selected != null && deck.Count(selected.id) > 0;
            zoom.interactable = selected != null;
            original.interactable = selected != null && artwork.Print(selected).Available;
            cutout.interactable = selected != null && artwork.Closeup(selected).Available;
            focusedCopies.text = selected == null
                ? ""
                : $"{deck.Count(selected.id)} / {BattleDeckDraft.CopiesPerCard} COPIES IN DECK";

            if (!redrawPreview)
                return;
            BattleUi.Clear(preview);
            if (selected == null)
                ui.Label(preview, "No card selected", 26, TextAnchor.MiddleCenter,
                    BattleUi.Muted, 0, 0, 1, 1);
            else
                face.Draw(CardSlot(preview, "Large composed card", 0, 0, 1, 1), selected, false);
        }

        private void ApplyTileState(List<ShelfTile> tiles)
        {
            foreach (var tile in tiles)
            {
                var count = deck.Count(tile.Card.id);
                tile.Edge.color = tile.Card == selected ? BattleUi.Gold : new Color(.20f, .38f, .46f, .9f);
                tile.Copies.text = $"×{count}";
                tile.Copies.color = tile.Card == selected ? BattleUi.Gold :
                    count == 0 ? BattleUi.Muted : BattleUi.Ink;
            }
        }

        private void FocusPageControl(bool library, int offset)
        {
            var previous = library ? libraryPrevious : deckPrevious;
            var next = library ? libraryNext : deckNext;
            var button = offset < 0 ? previous : next;
            if (!button.interactable)
                (offset < 0 ? next : previous).Select();
        }

        private int DrawShelf(RectTransform row, List<ShelfTile> tiles, BattleCard[] cards, int page,
            bool library, Button previous, Button next, Text pageLabel)
        {
            BattleUi.Clear(row);
            tiles.Clear();
            var pages = Math.Max(1, (cards.Length + ItemsPerPage - 1) / ItemsPerPage);
            var current = Mathf.Clamp(page, 0, pages - 1);
            previous.interactable = current > 0;
            next.interactable = current < pages - 1;
            pageLabel.text = $"{current + 1} / {pages}";

            if (cards.Length == 0)
            {
                ui.Label(row, library ? "No cards match these filters." : "Add a card from the library to start your deck.",
                    26, TextAnchor.MiddleCenter, BattleUi.Muted, 0, 0, 1, 1);
                return current;
            }

            var index = 0;
            foreach (var card in cards.Skip(current * ItemsPerPage).Take(ItemsPerPage))
            {
                var left = index++ / (float)ItemsPerPage;
                var viewport = BattleUi.Box(row, card.id, left + .007f, .01f, left + .16f, .99f);
                var tile = CardSlot(viewport, "Card tile", 0, 0, 1, 1);
                var button = BattleUi.ButtonSurface(tile, () => Select(card));
                tile.gameObject.AddComponent<BattleCardFocus>().Changed = () => Select(card);
                var edge = BattleUi.Fill(tile, "Selection edge", BattleUi.Cyan, 0, 0, 1, 1);
                var surface = BattleUi.Box(tile, "Composited card", .03f, .023f, .97f, .977f);
                face.Draw(surface, card, true);
                BattleUi.Fill(tile, "Copy badge", BattleUi.Deep, .695f, .037f, .951f, .163f);
                var copies = ui.Label(tile, "", 27, TextAnchor.MiddleCenter, BattleUi.Ink,
                    .70f, .037f, .948f, .163f, true);
                tiles.Add(new ShelfTile { Card = card, Button = button, Edge = edge, Copies = copies });
            }
            ApplyTileState(tiles);
            return current;
        }

        private static RectTransform CardSlot(Transform parent, string name, float left, float bottom,
            float right, float top)
        {
            var viewport = BattleUi.Box(parent, "Card viewport", left, bottom, right, top);
            var card = BattleUi.Box(viewport, name, 0, 0, 1, 1);
            var fit = card.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = BattleCardFace.WidthPerHeight;
            return card;
        }

        private void ShowDetail(DetailView view)
        {
            if (selected == null || detail != null)
                return;
            previousFocus = EventSystem.current?.currentSelectedGameObject;
            controls.interactable = controls.blocksRaycasts = false;
            detail = BattleUi.Fill(stage, "Detail overlay", new Color(.009f, .021f, .043f, .97f),
                0, 0, 1, 1).rectTransform;
            BattleUi.Picture(detail, "Detail panel", inspectionPanel, .049f, .086f, .542f, .936f);
            detailMedia = BattleUi.Box(detail, "Card detail", .075f, .107f, .516f, .913f);
            ui.Label(detail, selected.name, 48, TextAnchor.MiddleLeft, BattleUi.Ink,
                .568f, .826f, .942f, .938f, true);
            ui.Label(detail, $"{selected.family}   /   {selected.id}", 24, TextAnchor.MiddleLeft, BattleUi.Cyan,
                .572f, .766f, .94f, .82f);
            var rules = string.IsNullOrWhiteSpace(selected.rules) ? "This card has no printed effects." : selected.rules;
            ui.Label(detail, rules, 30, TextAnchor.UpperLeft,
                BattleUi.Ink, .572f, .277f, .93f, .719f);
            var card = ui.Button(detail, "Card", () => DrawDetailMedia(DetailView.Card), .573f, .191f, .682f, .253f);
            var print = ui.Button(detail, "Print", () => DrawDetailMedia(DetailView.Print), .695f, .191f, .805f, .253f);
            print.interactable = artwork.Print(selected).Available;
            var art = ui.Button(detail, "Close-up", () => DrawDetailMedia(DetailView.Closeup), .818f, .191f, .931f, .253f);
            art.interactable = artwork.Closeup(selected).Available;
            detailTabs = new[]
            {
                card.GetComponentInChildren<Text>(),
                print.GetComponentInChildren<Text>(),
                art.GetComponentInChildren<Text>()
            };
            DrawDetailMedia(view);
            var close = ui.Button(detail, "Close", CloseDetail, .779f, .096f, .932f, .163f, true);
            close.Select();
        }

        private void DrawDetailMedia(DetailView view)
        {
            for (var i = 0; i < detailTabs.Length; i++)
            {
                var label = detailTabs[i];
                label.color = !label.transform.parent.GetComponent<Button>().interactable ? BattleUi.Muted :
                    i == (int)view ? BattleUi.Gold : BattleUi.Ink;
            }
            BattleUi.Clear(detailMedia);
            if (view == DetailView.Card)
                face.Draw(CardSlot(detailMedia, "Large composed card", 0, 0, 1, 1), selected, false);
            else
                BattleCardFace.DrawCard(detailMedia, view == DetailView.Print
                    ? artwork.Print(selected) : artwork.Closeup(selected));
        }

        private void CloseDetail()
        {
            detail.gameObject.SetActive(false);
            Destroy(detail.gameObject);
            detail = null;
            detailMedia = null;
            detailTabs = null;
            controls.interactable = controls.blocksRaycasts = true;
            if (previousFocus != null && previousFocus.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousFocus);
        }
    }
}
