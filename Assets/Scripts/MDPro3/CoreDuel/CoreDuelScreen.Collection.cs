using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    public sealed partial class CoreDuelScreen
    {
        private const int CardsPerShelf = 6;
        private readonly Dictionary<Faction, int[]> drafts = new();
        private int collectionFilter;
        private Faction collectionFaction;

        private void ShowLibrary()
        {
            OpenPage(ScreenPage.Library);
            Header("CARD LIBRARY", "COLLECTIONS BY FACTION");
            Button initial = null;
            for (var i = 0; i < factions.Length; i++)
            {
                var faction = factions[i];
                var left = .04f + i * .237f;
                var tile = Box(content, "Collection " + faction, left, .158f, left + .209f, .858f);
                var button = MakeButton(tile, "", () =>
                {
                    collectionFilter = 0;
                    ShowCollection(false, faction);
                });
                Tint(button, Color.Lerp(Panel, Accent(faction), .19f));
                Surface(tile, .037f, .217f, .963f, .963f, Back, Accent(faction));
                Picture(tile, FeatureArt(faction), .055f, .238f, .945f, .934f);
                Line(tile, .045f, .214f, .955f, .22f, Accent(faction));
                Label(tile, faction.ToString(), 34, Ink, TextAnchor.MiddleCenter, .045f, .092f, .955f, .209f);
                Label(tile, $"{DuelDecks.Catalogue(faction).Count} card types", 18, Muted, TextAnchor.MiddleCenter,
                    .045f, .026f, .955f, .092f);
                if (initial == null)
                    initial = button;
            }
            Footer("Card Shop", ShowShop);
            Focus(initial);
        }

        private void ShowCollection(bool editing, Faction faction, int selectedIndex = -1, string restoreFocus = null)
        {
            collectionFaction = faction;
            OpenPage(editing ? ScreenPage.Builder : ScreenPage.Gallery);
            var catalogue = DuelDecks.Catalogue(faction);
            var visible = Enumerable.Range(0, catalogue.Count).Where(index =>
                collectionFilter == 0 || (int)catalogue[index].Type == collectionFilter - 1).ToArray();
            if (selectedIndex < 0 || selectedIndex >= catalogue.Count)
                selectedIndex = visible.FirstOrDefault();
            var shelf = Mathf.Max(0, System.Array.IndexOf(visible, selectedIndex)) / CardsPerShelf;
            var card = catalogue[selectedIndex];
            selectedCollectionIndex = selectedIndex;

            Header(editing ? "DECK BUILDER" : "CARD LIBRARY", editing ? "CORE DUEL DECKS" : "BROWSE AVAILABLE CARDS");
            var rail = Row(content, "Faction filter", .338f, .841f, .83f, .904f);
            Button focus = null;
            if (restoreFocus == null)
                restoreFocus = "card";
            foreach (var deck in factions)
            {
                var button = MakeButton(Box(rail, "Faction", 0, 0, 1, 1), deck.ToString(), () =>
                {
                    ShowCollection(editing, deck, restoreFocus: "faction");
                });
                Tint(button, deck == faction ? Color.Lerp(Panel, Accent(deck), .37f) : Panel);
                if (deck == faction && restoreFocus == "faction")
                    focus = button;
            }
            var filterButton = ButtonAt(content, collectionFilter == 0 ? "All types" : ((CardType)(collectionFilter - 1)).ToString(),
                .846f, .841f, .966f, .904f, () =>
                {
                    collectionFilter = (collectionFilter + 1) % 4;
                    ShowCollection(editing, faction, restoreFocus: "filter");
                });
            if (restoreFocus == "filter")
                focus = filterButton;

            ShowInspector(card);
            var draft = editing ? Draft(faction) : null;
            var shelfBottom = editing ? .484f : .193f;
            Surface(content, .336f, shelfBottom, .97f, .812f, new Color(.052f, .142f, .167f), Teal);
            Line(content, .336f, .81f, .97f, .814f, Teal);
            var upper = Box(content, "Collection cards", .344f, editing ? .511f : .242f,
                .962f, editing ? .752f : .741f);
            Label(content, $"COLLECTION  /  {visible.Length} CARD TYPES", 18, Teal, TextAnchor.MiddleLeft,
                .346f, .764f, .675f, .814f);
            if (visible.Length > CardsPerShelf)
            {
                var previous = ButtonAt(content, "<", .744f, .768f, .802f, .806f,
                    () => ShowCollection(editing, faction, visible[(shelf - 1) * CardsPerShelf]));
                previous.interactable = shelf > 0;
                Label(content, $"{shelf + 1} / {(visible.Length + CardsPerShelf - 1) / CardsPerShelf}",
                    17, Muted, TextAnchor.MiddleCenter, .802f, .768f, .903f, .806f);
                var next = ButtonAt(content, ">", .903f, .768f, .961f, .806f,
                    () => ShowCollection(editing, faction, visible[(shelf + 1) * CardsPerShelf]));
                next.interactable = (shelf + 1) * CardsPerShelf < visible.Length;
            }
            for (var offset = 0; offset < CardsPerShelf && shelf * CardsPerShelf + offset < visible.Length; offset++)
            {
                var index = visible[shelf * CardsPerShelf + offset];
                var definition = catalogue[index];
                var left = (float)offset / CardsPerShelf;
                var slot = Box(upper, definition.Name, left + .006f, 0, left + .158f, 1);
                var button = MakeButton(slot, "", () => ShowCollection(editing, faction, index));
                Tint(button, index == selectedIndex ? new Color(.16f, .24f, .27f) : Back);
                var info = editing ? $"Cost {definition.Cost}  ·  ×{draft[index]}" : $"Cost {definition.Cost}";
                CardContents(slot, definition, info, index == selectedIndex);
                if (index == selectedIndex && restoreFocus == "card")
                    focus = button;
            }

            if (editing)
                DrawDeckShelf(faction, catalogue, draft, selectedIndex, restoreFocus, ref focus);
            var back = editing ? Footer("Duel Terminal", ShowHub) : Footer("Collections", ShowLibrary);
            Focus(focus ?? back);
        }

        private void ShowInspector(DuelCard card)
        {
            var inspect = Box(content, "Card details", .031f, .11f, .31f, .892f);
            Surface(inspect, 0, 0, 1, 1, Panel, Accent(card.Faction));
            var preview = Preview(card);
            Picture(inspect, preview, .045f, .326f, .955f, .981f);
            if (preview == null)
            {
                CardBack(inspect, .15f, .411f, .85f, .936f, Accent(card.Faction));
                Label(inspect, card.Code ?? card.Faction.ToString(), 23, Teal, TextAnchor.MiddleCenter,
                    .16f, .57f, .84f, .752f);
            }
            Paint(inspect, "Rules panel", 0, 0, 1, .313f, Panel);
            Label(inspect, card.Name, 24, Ink, TextAnchor.MiddleLeft, .055f, .235f, .957f, .312f);
            var stats = card.Type == CardType.Unit
                ? $"Cost {card.Cost}  ·  Rank 1 {card.Power * 1000:N0} BP / Rank 2 {card.RankPower * 1000:N0} BP"
                : $"{card.Type}  ·  Cost {card.Cost}";
            Label(inspect, $"CORE DUEL  /  {stats}", 15, Teal, TextAnchor.MiddleLeft, .055f, .183f, .956f, .235f);
            Label(inspect, card.Rules, 18, Muted, TextAnchor.UpperLeft, .055f, .091f, .952f, .178f);
            ButtonAt(inspect, "Inspect", .054f, .016f, .946f, .084f, () => ShowCardZoom(card));
        }

        private void DrawDeckShelf(Faction faction, IReadOnlyList<DuelCard> catalogue, int[] draft,
            int selectedIndex, string restoreFocus, ref Button focus)
        {
            var total = draft.Sum();
            Surface(content, .336f, .175f, .97f, .468f, Panel, Gold);
            Line(content, .336f, .468f, .97f, .472f, Gold);
            Label(content, $"DECK  /  {total} OF {DuelDecks.Size}", 19, total == DuelDecks.Size ? Teal : Gold,
                TextAnchor.MiddleLeft, .346f, .42f, .736f, .471f);
            var lower = Row(content, "Deck cards", .344f, .193f, .961f, .417f);
            for (var i = 0; i < catalogue.Count; i++)
            {
                if (draft[i] == 0)
                    continue;
                var index = i;
                var slot = Box(lower, catalogue[i].Name, 0, 0, 1, 1);
                var deckCard = MakeButton(slot, "", () => ShowCollection(true, faction, index, "shelf"));
                Tint(deckCard, index == selectedIndex ? new Color(.16f, .24f, .27f) : Back);
                CardContents(slot, catalogue[i], $"×{draft[i]}", index == selectedIndex);
                if (index == selectedIndex && restoreFocus == "shelf")
                    focus = deckCard;
            }
            if (total == 0)
                Label(content, "Add cards from the collection to start building.", 19, Muted,
                    TextAnchor.MiddleCenter, .35f, .24f, .951f, .377f).raycastTarget = false;

            var remove = ButtonAt(content, "Remove", .34f, .084f, .46f, .151f,
                () => AdjustDraft(faction, selectedIndex, -1, "remove"));
            remove.interactable = draft[selectedIndex] > 0;
            var add = ButtonAt(content, "Add", .474f, .084f, .583f, .151f,
                () => AdjustDraft(faction, selectedIndex, 1, "add"));
            add.interactable = draft[selectedIndex] < DuelDecks.CopyLimit && total < DuelDecks.Size;
            var summary = ButtonAt(content, "Deck overview", .597f, .084f, .762f, .151f, ShowDeckOverview);
            var save = ButtonAt(content, "Save deck", .782f, .084f, .966f, .151f, () =>
            {
                PlayerPrefs.SetString(DeckKey(faction), string.Join(",", draft));
                PlayerPrefs.Save();
                ShowCollection(true, faction, selectedIndex, "save");
            });
            save.interactable = total == DuelDecks.Size && !draft.SequenceEqual(SavedCounts(faction));
            if (restoreFocus == "add")
                focus = add.interactable ? add : remove;
            if (restoreFocus == "remove")
                focus = remove.interactable ? remove : add;
            if (restoreFocus == "save")
                focus = summary;
            var label = total != DuelDecks.Size
                ? $"{DuelDecks.Size} cards required to save. Up to {DuelDecks.CopyLimit} copies per card."
                : (save.interactable ? "Unsaved changes" : "Saved deck");
            Label(content, label, 15, Muted, TextAnchor.MiddleRight, .368f, .013f, .966f, .054f);
        }

        private int selectedCollectionIndex;
        private void ShowDeckOverview()
        {
            OpenPage(ScreenPage.DeckSummary);
            Header("DECK OVERVIEW", collectionFaction.ToString().ToUpperInvariant());
            var catalogue = DuelDecks.Catalogue(collectionFaction);
            var draft = Draft(collectionFaction);
            var total = draft.Sum();
            Paint(content, "Cost curve panel", .045f, .16f, .652f, .855f, Panel);
            Label(content, "COST DISTRIBUTION", 23, Teal, TextAnchor.MiddleLeft, .072f, .758f, .593f, .845f);
            var highestCost = catalogue.Max(card => card.Cost);
            var rowHeight = .57f / (highestCost + 1);
            for (var value = 0; value <= highestCost; value++)
            {
                var count = Enumerable.Range(0, catalogue.Count).Where(i => catalogue[i].Cost == value).Sum(i => draft[i]);
                var bottom = .68f - value * rowHeight;
                Label(content, value.ToString(), 20, Ink, TextAnchor.MiddleLeft, .079f, bottom, .143f, bottom + .037f);
                Paint(content, "Track", .149f, bottom, .553f, bottom + .037f, Back);
                if (count > 0)
                    Paint(content, "Count bar", .149f, bottom, .149f + .404f * count / total, bottom + .037f, Teal);
                Label(content, count.ToString(), 20, Ink, TextAnchor.MiddleRight, .565f, bottom, .626f, bottom + .037f);
            }
            Paint(content, "Composition panel", .679f, .298f, .951f, .855f, Panel);
            Label(content, $"CARDS  /  {total} OF {DuelDecks.Size}", 24, Ink, TextAnchor.MiddleLeft,
                .704f, .745f, .92f, .831f);
            for (var i = 0; i < 3; i++)
            {
                var type = (CardType)i;
                var count = Enumerable.Range(0, catalogue.Count).Where(index => catalogue[index].Type == type).Sum(index => draft[index]);
                var bottom = .618f - i * .097f;
                Label(content, $"{type}  ·  {count}", 20, Muted, TextAnchor.MiddleLeft, .705f, bottom, .924f, bottom + .078f);
            }
            var back = Footer("Deck Builder", ReturnToBuilder);
            Focus(back);
        }

        private void ReturnToBuilder() => ShowCollection(true, collectionFaction, selectedCollectionIndex);

        private void AdjustDraft(Faction faction, int index, int delta, string focus)
        {
            var draft = Draft(faction);
            var next = draft[index] + delta;
            if (next >= 0 && next <= DuelDecks.CopyLimit && draft.Sum() + delta <= DuelDecks.Size)
                draft[index] = next;
            ShowCollection(true, faction, index, focus);
        }

        private int[] Draft(Faction faction)
        {
            if (!drafts.TryGetValue(faction, out var counts))
                drafts.Add(faction, counts = SavedCounts(faction));
            return counts;
        }

        private static int[] SavedCounts(Faction faction)
        {
            var catalogue = DuelDecks.Catalogue(faction);
            var starter = DuelDecks.Create(faction).ToLookup(card => card);
            var defaults = catalogue.Select(card => starter[card].Count()).ToArray();
            var stored = PlayerPrefs.GetString(DeckKey(faction), "");
            var values = stored.Split(',');
            if (values.Length < 9 || values.Length > catalogue.Count)
                return defaults;
            var counts = new int[catalogue.Count];
            // This list only appends new card types. Older saves omit their zero counts.
            for (var i = 0; i < values.Length; i++)
            {
                if (!int.TryParse(values[i], NumberStyles.None, CultureInfo.InvariantCulture, out counts[i])
                    || counts[i] < 0 || counts[i] > DuelDecks.CopyLimit)
                    return defaults;
            }
            return counts.Sum() == DuelDecks.Size ? counts : defaults;
        }

        private static string DeckKey(Faction faction) => PrefPrefix + "Deck.1." + faction;

        private static IReadOnlyList<DuelCard> SavedDeck(Faction faction)
        {
            var catalogue = DuelDecks.Catalogue(faction);
            var counts = SavedCounts(faction);
            return catalogue.SelectMany((card, index) => Enumerable.Repeat(card, counts[index])).ToArray();
        }
    }
}
