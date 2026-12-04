using UnityEngine;
using UnityEngine.UI;

namespace Battle.UI
{
    public sealed partial class BattleModeScreen
    {
        private static readonly string[] opponentNames = { "Sola", "Niko", "Kade", "Vesper", "Marlow", "Jun" };
        private static readonly string[] opponentDecks = { "Sunline Draw", "Tidal Control", "Ash Rush", "Night Archive", "Iron Ward", "Jade Current" };
        private static readonly string[] opponentFrames = { "Red", "Green", "Purple", "Purple", "Slate", "Yellow" };
        private static readonly int[] opponentDifficulty = { 2, 3, 3, 4, 2, 5 };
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
        private AspectRatioFitter opponentArtFit;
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
        }

        private void SetupFreeBattle()
        {
            SetText("Screen title", "FREE BATTLE", 44);
            SetText("Difficulty label", "DIFFICULTY", 22, BattleUi.Muted, TextAnchor.MiddleLeft);
            SetText("Deck label", "CPU DECK", 22, BattleUi.Muted, TextAnchor.MiddleLeft);
            opponentArtFit = Node("Opponent standee").Find("Artwork").gameObject.AddComponent<AspectRatioFitter>();
            opponentArtFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            opponentTiles = Grid("Opponent grid");
            for (var i = 0; i < opponentTiles.Length; i++)
            {
                var index = i;
                var tile = opponentTiles[index];
                Media(tile.transform, assets.Opponents[index], 1.25f);
                Write(tile.GetComponentInChildren<Text>(), opponentNames[index], 29);
                tile.onClick.AddListener(() => SelectOpponent(index));
            }
            SetText("Start duel", "Battle coming soon", 34, BattleUi.Muted);
            FindButton("Start duel").interactable = false;
            SelectOpponent(0);
            opponentTiles[0].Select();
        }

        private void SelectOpponent(int index)
        {
            var difficulty = opponentDifficulty[index];
            var artwork = assets.OpponentStandee(index);
            Media(Node("Opponent standee"), artwork);
            opponentArtFit.aspectRatio = artwork.width / (float)artwork.height;
            SetText("Opponent name", opponentNames[index], 40);
            SetText("Difficulty value", $"{difficulty}/5", 28, BattleUi.Gold);
            SetText("Deck name", opponentDecks[index], 29, null, TextAnchor.MiddleLeft);
            for (var i = 0; i < 5; i++)
                Node($"Difficulty star {i + 1}").GetComponent<Image>().color =
                    i < difficulty ? BattleUi.Gold : new Color(.52f, .55f, .59f);
            for (var i = 0; i < opponentTiles.Length; i++)
                opponentTiles[i].GetComponent<Image>().sprite = assets.Frame(i == index
                    ? "PortraitSelected" : "Portrait" + opponentFrames[i]);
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
            Media(Node("Standee"), assets.RenStandee, .48f);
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

        private int ItemCount() => category switch
        {
            0 => assets.Sleeves.Length,
            1 => assets.Playmats.Length,
            _ => assets.Opponents.Length + 1
        };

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
                _ => item == 0 ? "Ren" : opponentNames[item - 1]
            };
            var selected = Mathf.Clamp(BattleModeAssets.Equipped(categories[category]), 0, ItemCount() - 1);
            var ratio = category == 0 ? .71f : category == 1 ? 1.78f : 1;
            var preview = Media(Node("Selected sleeve"), ItemArt(item), ratio);
            var media = preview.rectTransform;
            var bottom = category == 1 ? .31f : category == 2 ? .19f : .07f;
            media.anchorMin = new Vector2(.07f, bottom);
            media.anchorMax = new Vector2(.93f, 1 - bottom);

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
