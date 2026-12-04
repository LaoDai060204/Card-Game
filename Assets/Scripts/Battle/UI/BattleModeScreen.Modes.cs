using UnityEngine;
using UnityEngine.UI;

namespace Battle.UI
{
    public sealed partial class BattleModeScreen
    {
        private static readonly string[] prologue =
        {
            "Ren sets the last card on the table. Beyond the windows, the city lights come on one block at a time.",
            "The club captain points to the card. “Every deck starts with a choice. What do you want yours to do?”",
            "The doors open for the evening tournament. Ren picks up the card and heads for the registration desk."
        };

        private static readonly string[] categories = { "Sleeves", "Playmats", "Avatars" };
        private static readonly string[] sleeveNames =
        {
            "Midnight Crest", "Tidal Orbit", "Ember Arc", "Silver Prism", "Jade Circuit", "Amber Halo",
            "Violet Relay", "Glacier Hex", "Rose Signal", "Cyan Orbit", "Storm Meridian", "Crimson Spire"
        };
        private static readonly string[] playmatNames = { "Observatory", "Sunset Club", "Tidal Grid", "Tournament Rail" };
        private Button[] opponentTiles;
        private (RawImage art, RawImage halo, AspectRatioFitter fit) opponentStage;
        private (RawImage art, RawImage halo, AspectRatioFitter fit) avatarStage;
        private int category;
        private int item;
        private Button[] itemTiles;
        private Image[] equippedMarks;
        private Button equip;
        private Text equipLabel;

        private void SetupStory()
        {
            SetText("Screen title", "STORY MODE", 44);
            SetText("Chapter heading", "CHAPTER SELECT", 28, BattleUi.Cyan);
            Action("Chapter 1", "01  /  First Light", ShowStoryIntro, 35);
            SetText("Chapter 2", "02  /  The Circuit", 30, BattleUi.Muted, TextAnchor.MiddleLeft);
            SetText("Chapter 3", "03  /  After the Bell", 30, BattleUi.Muted, TextAnchor.MiddleLeft);
            Media(Node("Story illustration"), assets.StoryIllustration, 1.84f);
            Action("Start chapter", "Read prologue", AdvanceStory).Select();
            ShowStoryIntro();
        }

        private void ShowStoryIntro()
        {
            storyPage = -1;
            SetText("Dialogue", "Ren arrives at the rooftop card club on the eve of his first tournament.", 28, null,
                TextAnchor.MiddleLeft);
            SetText("Start chapter", "Read prologue");
            SetText("Controls", ModeControls, 21, BattleUi.Muted, TextAnchor.MiddleLeft);
        }

        private void AdvanceStory()
        {
            if (++storyPage >= prologue.Length)
            {
                ShowStoryIntro();
                return;
            }

            SetText("Dialogue", prologue[storyPage], 28, null, TextAnchor.MiddleLeft);
            SetText("Start chapter", storyPage == prologue.Length - 1 ? "Finish" : "Continue");
            SetText("Controls", $"Prologue  {storyPage + 1} / {prologue.Length}       {ModeControls}",
                21, BattleUi.Muted, TextAnchor.MiddleLeft);
        }

        private void SetupFreeBattle()
        {
            SetText("Screen title", "FREE BATTLE", 44);
            SetText("Difficulty label", "DIFFICULTY", 22, BattleUi.Muted, TextAnchor.MiddleLeft);
            SetText("Deck label", "CPU DECK", 22, BattleUi.Muted, TextAnchor.MiddleLeft);
            opponentStage = CharacterStage("Opponent standee");
            opponentTiles = Grid("Opponent grid");
            for (var i = 0; i < opponentTiles.Length; i++)
            {
                var index = i;
                var tile = opponentTiles[index];
                var available = index < assets.Roster.Length;
                tile.gameObject.SetActive(available);
                if (!available)
                    continue;

                var entry = assets.Roster[index];
                Media(tile.transform, entry.portrait, 1.25f);
                var name = tile.transform.Find("Name") as RectTransform;
                name.anchorMax = new Vector2(.72f, .20f);
                Write(name.GetComponentInChildren<Text>(), entry.name, 29, null, TextAnchor.MiddleLeft);
                ui.Label(tile.transform, $"{entry.difficulty}/5", 21, TextAnchor.MiddleRight, entry.accent,
                    .73f, .05f, .90f, .20f, true);
                tile.gameObject.AddComponent<BattleSelectionFocus>().Changed = () => SelectOpponent(index);
                tile.onClick.AddListener(() => SelectOpponent(index));
            }
            SetText("Start duel", "Battle coming soon", 34, BattleUi.Muted);
            FindButton("Start duel").interactable = false;
            if (assets.Roster.Length != 0)
            {
                SelectOpponent(0);
                opponentTiles[0].Select();
            }
            else
                FindButton("Back").Select();
        }

        private void SelectOpponent(int index)
        {
            var entry = assets.Roster[index];
            ShowCharacter(opponentStage, entry.CharacterArt, entry.accent);
            SetText("Opponent name", entry.name, 40);
            SetText("Difficulty value", $"{entry.difficulty}/5", 28, entry.accent);
            SetText("Deck name", entry.deck, 29, null, TextAnchor.MiddleLeft);
            for (var i = 0; i < 5; i++)
                Node($"Difficulty star {i + 1}").GetComponent<Image>().color =
                    i < entry.difficulty ? entry.accent : new Color(.52f, .55f, .59f);
            for (var i = 0; i < Mathf.Min(opponentTiles.Length, assets.Roster.Length); i++)
                opponentTiles[i].GetComponent<Image>().sprite = assets.Frame(i == index
                    ? "PortraitSelected" : assets.Roster[i].frame) ?? assets.Frame("Portrait");
        }

        private void SetupRanked()
        {
            SetText("Screen title", "RANKED MATCH", 44);
            SetText("Profile name", "REN", 37);
            SetText("Rank emblem", "—", 62, BattleUi.Gold);
            SetText("Rating", "UNRANKED", 27);
            SetText("Season progress value", "Season inactive", 21, BattleUi.Muted);
            SetText("Season record", "No ranked matches recorded", 27, BattleUi.Muted);
            SetText("Matchup title", "ONLINE MATCHUP", 34, BattleUi.Cyan);
            SetText("Your nameplate", "REN", 26);
            SetText("Rival nameplate", "Opponent", 24, BattleUi.Muted);
            SetText("Versus emblem", "VS", 41, BattleUi.Gold);
            Media(Node("Profile avatar"), assets.EquippedAvatar, 1);
            Media(Node("Your portrait"), assets.EquippedAvatar, .91f);
            Media(Node("Duelist"), assets.RenStandee, .66f);
            var unknown = Node("Rival portrait");
            ui.Label(unknown, "?", 112, TextAnchor.MiddleCenter, BattleUi.Muted, .14f, .17f, .86f, .83f, true);
            SetText("Search opponent", "Matchmaking offline", 36, BattleUi.Muted);
            FindButton("Search opponent").interactable = false;
            Action("Match settings", "Match settings", () =>
                SetText("Controls", "Matchmaking settings become available when online play is connected.", 22,
                    BattleUi.Muted, TextAnchor.MiddleLeft)).Select();
            Action("Season rewards", "Season rewards", () =>
                SetText("Controls", "Season rewards will appear when a ranked season opens.", 22,
                    BattleUi.Muted, TextAnchor.MiddleLeft));
        }

        private void SetupCustomization()
        {
            SetText("Screen title", "CUSTOMIZATION", 42);
            avatarStage = CharacterStage("Standee");
            itemTiles = Grid("Item grid");
            equippedMarks = new Image[itemTiles.Length];
            for (var i = 0; i < itemTiles.Length; i++)
            {
                var index = i;
                var tile = itemTiles[i];
                var mark = tile.transform.Find("Equipped") as RectTransform ??
                    BattleKitView.Stretch(tile.transform, "Equipped", .70f, .75f, .95f, .94f);
                var image = mark.GetComponent<Image>() ?? mark.gameObject.AddComponent<Image>();
                image.sprite = assets.Frame("Check");
                image.raycastTarget = false;
                equippedMarks[i] = image;
                tile.gameObject.AddComponent<BattleSelectionFocus>().Changed = () => PreviewItem(index);
                tile.onClick.AddListener(() => PreviewItem(index));
            }

            for (var i = 0; i < categories.Length; i++)
            {
                var index = i;
                Action(categories[index], categories[index], () => SelectCategory(index), 33);
            }

            equip = ui.Button(stage, "Equip", () =>
            {
                BattleModeAssets.Equip(categories[category], item);
                PreviewItem(item);
            }, .33f, .114f, .43f, .151f);
            equipLabel = equip.GetComponentInChildren<Text>();
            Node("Selected item name").anchoredPosition = new Vector2(478, -880);
            SelectCategory(0);
            FindButton("Sleeves").Select();
        }

        private int ItemCount() => Mathf.Min(itemTiles.Length, category switch
        {
            0 => assets.Sleeves.Length,
            1 => assets.Playmats.Length,
            _ => assets.Roster.Length + 1
        });

        private Texture2D ItemArt(int index) => category switch
        {
            0 => assets.Sleeves[index],
            1 => assets.Playmats[index],
            _ => assets.Avatar(index)
        };

        private void SelectCategory(int index)
        {
            category = index;
            for (var i = 0; i < categories.Length; i++)
                FindButton(categories[i]).GetComponent<Image>().sprite =
                    assets.Frame(i == category ? "SlantedGold" : "SlantedSilver");

            var count = ItemCount();
            for (var i = 0; i < itemTiles.Length; i++)
            {
                var visible = i < count;
                itemTiles[i].gameObject.SetActive(visible);
                if (visible)
                    Media(itemTiles[i].transform, ItemArt(i), .78f);
            }

            PreviewItem(Mathf.Clamp(BattleModeAssets.Equipped(categories[category]), 0, count - 1));
        }

        private void PreviewItem(int index)
        {
            item = index;
            var title = category switch
            {
                0 => sleeveNames[item],
                1 => playmatNames[item],
                _ => item == 0 ? "Ren" : assets.Roster[item - 1].name
            };
            var selected = Mathf.Clamp(BattleModeAssets.Equipped(categories[category]), 0, ItemCount() - 1);
            var ratio = category == 0 ? .71f : category == 1 ? 1.78f : 1;
            var preview = Media(Node("Selected sleeve"), ItemArt(item), ratio);
            var media = preview.rectTransform;
            var bottom = category == 1 ? .31f : category == 2 ? .19f : .07f;
            media.anchorMin = new Vector2(.07f, bottom);
            media.anchorMax = new Vector2(.93f, 1 - bottom);

            var avatar = category == 2 ? item : Mathf.Clamp(BattleModeAssets.Equipped("Avatars"), 0, assets.Roster.Length);
            var character = avatar == 0 ? null : assets.Roster[avatar - 1];
            ShowCharacter(avatarStage, character == null ? assets.RenStandee : character.CharacterArt,
                character == null ? BattleUi.Cyan : character.accent);
            SetText("Selected item name", title, 27);
            equip.interactable = item != selected;
            Write(equipLabel, equip.interactable ? "Equip" : "Equipped", 24, BattleUi.Ink);
            for (var i = 0; i < itemTiles.Length; i++)
            {
                itemTiles[i].GetComponent<Image>().sprite = assets.Frame(i == item ? "CardSlotSelected" : "CardSlot");
                equippedMarks[i].enabled = i == selected;
            }
        }
    }
}
