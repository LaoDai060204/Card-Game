using System;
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

            ui.Label(content, "DECK BUILDER", 54, TextAnchor.MiddleLeft,
                BattleUi.Ink, .032f, .9f, .405f, .978f, true);
            search = ui.Search(content, .416f, .921f, .686f, .972f);
            search.onValueChanged.AddListener(_ => ResetFilter());
            var color = ui.Button(content, colors[0], () =>
            {
                colorIndex = (colorIndex + 1) % colors.Length;
                colorLabel.text = colors[colorIndex];
                ResetFilter();
            }, .697f, .921f, .826f, .972f);
            colorLabel = color.GetComponentInChildren<Text>();
            deckTotal = ui.Label(content, "", 35, TextAnchor.MiddleRight, BattleUi.Gold,
                .844f, .921f, .968f, .977f, true);

            BattleUi.Fill(content, "Inspector panel", BattleUi.Panel, .028f, .111f, .321f, .887f);
            BattleUi.Fill(content, "Inspector edge", BattleUi.Cyan, .028f, .885f, .321f, .887f);
            preview = BattleUi.Box(content, "Selected card", .051f, .198f, .298f, .862f);
            focusedCopies = ui.Label(content, "", 20, TextAnchor.MiddleCenter, BattleUi.Muted,
                .039f, .156f, .309f, .192f);
            zoom = ui.Button(content, "Details", () => ShowDetail(DetailView.Card), .042f, .116f, .132f, .155f);
            original = ui.Button(content, "Print", () => ShowDetail(DetailView.Print), .137f, .116f, .217f, .155f);
            cutout = ui.Button(content, "Close-up", () => ShowDetail(DetailView.Closeup), .222f, .116f, .307f, .155f);

            BattleUi.Fill(content, "Collection shelf", new Color(.045f, .235f, .268f, .98f),
                .339f, .527f, .974f, .886f);
            BattleUi.Fill(content, "Draft shelf", new Color(.038f, .092f, .14f, .98f),
                .339f, .111f, .974f, .509f);
            BattleUi.Fill(content, "Collection edge", BattleUi.Cyan, .339f, .884f, .974f, .886f);
            BattleUi.Fill(content, "Draft edge", BattleUi.Gold, .339f, .506f, .974f, .509f);
            libraryCaption = ui.Label(content, "CARD LIBRARY", 30, TextAnchor.MiddleLeft, BattleUi.Ink,
                .354f, .826f, .673f, .879f, true);
            ui.Label(content, "YOUR DECK", 30, TextAnchor.MiddleLeft, BattleUi.Ink,
                .354f, .447f, .678f, .5f, true);

            libraryRow = BattleUi.Box(content, "Collection cards", .355f, .563f, .959f, .823f);
            deckRow = BattleUi.Box(content, "Deck cards", .355f, .169f, .959f, .429f);
            libraryPrevious = ui.Button(content, "‹", () => ChangePage(true, -1), .814f, .832f, .852f, .877f);
            libraryPageText = ui.Label(content, "", 23, TextAnchor.MiddleCenter, BattleUi.Ink,
                .856f, .833f, .913f, .874f);
            libraryNext = ui.Button(content, "›", () => ChangePage(true, 1), .919f, .832f, .957f, .877f);
            deckPrevious = ui.Button(content, "‹", () => ChangePage(false, -1), .814f, .45f, .852f, .495f);
            deckPageText = ui.Label(content, "", 23, TextAnchor.MiddleCenter, BattleUi.Ink,
                .856f, .452f, .913f, .493f);
            deckNext = ui.Button(content, "›", () => ChangePage(false, 1), .919f, .45f, .957f, .495f);

            ui.Button(content, "Back", ReturnHome, .031f, .021f, .128f, .079f);
            status = ui.Label(content, "", 22, TextAnchor.MiddleLeft, BattleUi.Muted,
                .149f, .021f, .628f, .079f);
            remove = ui.Button(content, "Remove", () => Edit(false), .667f, .019f, .805f, .08f);
            add = ui.Button(content, "Add to deck", () => Edit(true), .82f, .019f, .968f, .08f);
            search.Select();
        }

        private void Refresh()
        {
            var library = FilteredCards();
            var owned = catalog.Where(card => deck.Count(card.id) > 0).ToArray();
            libraryCaption.text = $"CARD LIBRARY   {library.Length}";
            collectionPage = DrawShelf(libraryRow, library, collectionPage, true, libraryPrevious, libraryNext, libraryPageText);
            deckPage = DrawShelf(deckRow, owned, deckPage, false, deckPrevious, deckNext, deckPageText);
            deckTotal.text = $"DECK   {deck.Total} / {BattleDeckDraft.CardLimit}";

            BattleUi.Clear(preview);
            add.interactable = selected != null && deck.CanAdd(selected.id);
            remove.interactable = selected != null && deck.Count(selected.id) > 0;
            zoom.interactable = selected != null;
            original.interactable = selected != null && artwork.Print(selected).Available;
            cutout.interactable = selected != null && artwork.Closeup(selected).Available;
            if (selected == null)
            {
                focusedCopies.text = "";
                ui.Label(preview, "No card selected", 28, TextAnchor.MiddleCenter,
                    BattleUi.Muted, 0, 0, 1, 1);
                return;
            }

            focusedCopies.text = $"{deck.Count(selected.id)} / {BattleDeckDraft.CopiesPerCard} copies in deck";
            var surface = CardSlot(preview, "Large composed card", 0, 0, 1, 1);
            face.Draw(surface, selected, false);
        }

        private int DrawShelf(RectTransform row, BattleCard[] cards, int page, bool library,
            Button previous, Button next, Text pageLabel)
        {
            BattleUi.Clear(row);
            var pages = Math.Max(1, (cards.Length + ItemsPerPage - 1) / ItemsPerPage);
            var current = Mathf.Clamp(page, 0, pages - 1);
            previous.interactable = current > 0;
            next.interactable = current < pages - 1;
            pageLabel.text = $"{current + 1} / {pages}";

            if (cards.Length == 0)
            {
                ui.Label(row, library ? "No cards match these filters." : "Select a card above and add it to your deck.",
                    26, TextAnchor.MiddleCenter, BattleUi.Muted, 0, 0, 1, 1);
                return current;
            }

            var index = 0;
            foreach (var card in cards.Skip(current * ItemsPerPage).Take(ItemsPerPage))
            {
                var left = index++ / (float)ItemsPerPage;
                var tile = BattleUi.Box(row, card.id, left + .004f, .004f, left + .161f, .996f);
                BattleUi.ButtonSurface(tile, () => Select(card, library));
                var color = card == selected ? BattleUi.Gold : new Color(.19f, .36f, .42f, .8f);
                BattleUi.Fill(tile, "Selection edge", color, .013f, .003f, .987f, .997f);
                var surface = CardSlot(tile, "Composited card", .032f, .014f, .968f, .986f);
                face.Draw(surface, card, true);
                BattleUi.Fill(tile, "Copy badge", BattleUi.Deep, .668f, .029f, .966f, .139f);
                ui.Label(tile, "×" + deck.Count(card.id), 22, TextAnchor.MiddleCenter,
                    card == selected ? BattleUi.Gold : BattleUi.Ink, .675f, .031f, .96f, .137f, true);
            }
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
            detail = BattleUi.Fill(stage, "Detail overlay", new Color(.009f, .021f, .043f, .96f),
                0, 0, 1, 1).rectTransform;
            var media = BattleUi.Box(detail, "Card detail", .058f, .054f, .55f, .946f);
            if (view == DetailView.Card)
                face.Draw(CardSlot(media, "Large composed card", 0, 0, 1, 1), selected, false);
            else if (view == DetailView.Print)
                BattleCardFace.DrawCard(media, artwork.Print(selected));
            else
                BattleCardFace.DrawCard(media, artwork.Closeup(selected));

            ui.Label(detail, selected.name, 45, TextAnchor.MiddleLeft, BattleUi.Ink,
                .575f, .822f, .937f, .934f, true);
            ui.Label(detail, selected.family ?? "", 25, TextAnchor.MiddleLeft, BattleUi.Cyan,
                .578f, .755f, .938f, .82f);
            var rules = string.IsNullOrWhiteSpace(selected.rules) ? "This card has no printed effects." : selected.rules;
            ui.Label(detail, rules, 28, TextAnchor.UpperLeft,
                BattleUi.Ink, .578f, .26f, .929f, .712f);
            var close = ui.Button(detail, "Close", CloseDetail, .778f, .102f, .93f, .175f);
            close.Select();
        }

        private void CloseDetail()
        {
            detail.gameObject.SetActive(false);
            Destroy(detail.gameObject);
            detail = null;
            controls.interactable = controls.blocksRaycasts = true;
            if (previousFocus != null && previousFocus.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousFocus);
        }
    }
}
