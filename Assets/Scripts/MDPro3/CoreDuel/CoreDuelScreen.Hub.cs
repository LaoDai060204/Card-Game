using UnityEngine;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    public sealed partial class CoreDuelScreen
    {
        private static readonly string[] factionTactics =
        {
            "Remove small Units and open a lane to strike Life.",
            "Hold the line with Guards and recover Life.",
            "Build a Core advantage and deploy heavy Units.",
            "Draw extra cards to maintain a steady supply of Units.",
        };

        private static readonly string[] chapterNames = { "The first signal", "The night watch", "Across the floodgate" };
        private static readonly Faction[] storyOpponents = { Faction.Ember, Faction.Echo, Faction.Tide };
        private static readonly string[] chapterText =
        {
            "The Harbour Academy opens its gates. Win your first duel by deploying Units and bringing your rival’s Life to zero.",
            "Challenge the night watch at the academy bridge. A ready Guard protects your rival’s Life until you defeat or exhaust it.",
            "Win at the floodgate to finish the story. Add a second Core to your strongest Unit to raise its BP before battle.",
        };

        private int chapter;
        private int appearanceTab;
        private ScreenPage returnFromMatch;

        private void ShowHub()
        {
            OpenPage(ScreenPage.Hub);
            var stage = Box(content, "Animated arena background", 0, 0, 1, 1);
            stage.gameObject.AddComponent<CoreDuelMenuStage>().raycastTarget = false;
            if (duelist == null && terminalFallback != null)
                Backdrop(content, terminalFallback, .014f, .069f, .576f, .883f);
            else
            {
                heroMotion = Box(content, "Duelist portrait", .015f, .058f, .546f, .911f);
                Picture(heroMotion, duelist ?? Closeup("26RBS01-X03"), 0, 0, 1, 1);
            }
            var particles = Box(content, "Animated foreground sparks", 0, 0, 1, 1)
                .gameObject.AddComponent<CoreDuelMenuStage>();
            particles.raycastTarget = false;
            particles.SetForeground();

            var profile = Box(content, "Player identity", .023f, .876f, .403f, .983f);
            profile.gameObject.AddComponent<CoreDuelMenuPlate>().Style(Teal);
            Picture(profile, ProfileArt() ?? Closeup("26RBS01-X03"), .04f, .13f, .185f, .865f);
            var identity = Label(profile, "CORE DUEL", 40, Ink, TextAnchor.MiddleLeft,
                .19f, .37f, .943f, .866f);
            identity.fontStyle = FontStyle.Bold;
            Label(profile, $"{playerFaction.ToString().ToUpperInvariant()} DECK  /  {DuelDecks.Size} CARDS", 17, Teal,
                TextAnchor.MiddleLeft, .194f, .134f, .943f, .418f);

            var credits = Box(content, "Balance", .786f, .892f, .972f, .974f);
            credits.gameObject.AddComponent<CoreDuelMenuPlate>().Style(Teal);
            Label(credits, $"{Credits:N0} BC", 36, Ink, TextAnchor.MiddleCenter, .08f, .07f, .92f, .93f)
                .fontStyle = FontStyle.Bold;

            var rail = Box(content, "Mode navigation", .561f, .104f, .961f, .858f);
            var actions = new (string title, string detail, Color accent, UnityEngine.Events.UnityAction open)[]
            {
                ("Story Mode", $"{CompletedChapters} / {chapterNames.Length} chapters", Teal, () => ShowStory()),
                ("Free Battle", "CPU opponents", Teal, () => ShowFreeBattle()),
                ("Ranked Match", "Offline", new Color(.72f, .61f, .96f), ShowRanked),
                ("Deck Builder", playerFaction.ToString(), Teal, () => ShowCollection(true, playerFaction)),
                ("Card Shop", "Boosters", new Color(.46f, .87f, .56f), ShowShop),
                ("Customization", "Sleeve, playmat, avatar", new Color(.96f, .59f, .34f), () => ShowAppearance()),
            };
            Button initial = null;
            for (var i = 0; i < actions.Length; i++)
            {
                var action = actions[i];
                var bottom = .838f - i * .165f;
                var box = Box(rail, action.title, 0, bottom, 1, bottom + .149f);
                var plate = box.gameObject.AddComponent<CoreDuelMenuPlate>();
                var button = box.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = plate;
                button.onClick.AddListener(action.open);
                plate.Style(action.accent, button);
                Label(box, action.title.ToUpperInvariant(), 38, Ink, TextAnchor.MiddleLeft,
                    .093f, .30f, .907f, .895f).fontStyle = FontStyle.Bold;
                Label(box, action.detail, 17, action.accent, TextAnchor.MiddleRight,
                    .093f, .101f, .908f, .336f);
                if (i == 0)
                    initial = button;
            }

            Paint(content, "Footer band", 0, 0, 1, .069f, new Color(.013f, .034f, .058f, .95f)).raycastTarget = false;
            Line(content, 0, .069f, 1, .072f, MeshShape.Alpha(Teal, .68f));
            Label(content, "ENTER   SELECT    /    ESC   BACK", 16, Muted, TextAnchor.MiddleLeft,
                .032f, .007f, .48f, .062f);
            var quit = ButtonAt(content, "Quit game", .831f, .012f, .967f, .059f, ShowQuitDialog);
            Tint(quit, new Color(.031f, .137f, .176f));
            Focus(initial);
        }

        private Button MenuTile(Transform parent, string title, string detail, float left, float bottom,
            float right, float top, UnityEngine.Events.UnityAction open, bool primary = false)
        {
            var box = Box(parent, title, left, bottom, right, top);
            var button = MakeButton(box, "", open);
            Tint(button, primary ? new Color(.28f, .21f, .115f) : new Color(.051f, .116f, .146f));
            Line(box, .032f, .15f, .049f, .85f, primary ? Gold : Teal);
            var name = Label(box, title, 33, Ink, TextAnchor.MiddleLeft, .075f, .407f, .96f, .92f);
            name.fontStyle = FontStyle.Bold;
            Label(box, detail, 16, primary ? Gold : Muted, TextAnchor.MiddleLeft, .078f, .091f, .96f, .41f);
            return button;
        }

        private static void Backdrop(Transform parent, Texture texture, float left, float bottom, float right, float top)
        {
            if (texture == null)
                return;
            var panel = Box(parent, "Scene illustration", left, bottom, right, top).gameObject.AddComponent<RawImage>();
            panel.texture = texture;
            panel.raycastTarget = false;
            var frameRatio = (right - left) * 16f / ((top - bottom) * 9f);
            var imageRatio = (float)texture.width / texture.height;
            var width = Mathf.Min(1, frameRatio / imageRatio);
            var height = Mathf.Min(1, imageRatio / frameRatio);
            panel.uvRect = new Rect((1 - width) / 2, (1 - height) / 2, width, height);
        }

        private void ShowFreeBattle(int focusRival = -1)
        {
            OpenPage(ScreenPage.FreeBattle);
            Header("FREE BATTLE", "OFFLINE RIVAL");
            var profile = Box(content, "Chosen rival", .035f, .101f, .405f, .895f);
            Surface(profile, 0, 0, 1, 1, Color.Lerp(Panel, Accent(rivalFaction), .19f), Accent(rivalFaction));
            Picture(profile, FeatureArt(rivalFaction), .06f, .245f, .94f, .969f);
            Paint(profile, "Rival caption", 0, 0, 1, .231f, Panel);
            Label(profile, rivalFaction.ToString().ToUpperInvariant(), 31, Ink, TextAnchor.MiddleLeft,
                .061f, .115f, .92f, .215f);
            Label(profile, factionTactics[(int)rivalFaction], 18, Muted, TextAnchor.UpperLeft,
                .061f, .025f, .94f, .104f);

            Label(content, "SELECT RIVAL", 22, Teal, TextAnchor.MiddleLeft, .446f, .832f, .951f, .894f);
            Button rivalFocus = null;
            for (var i = 0; i < factions.Length; i++)
            {
                var faction = factions[i];
                var left = .437f + (i % 2) * .264f;
                var bottom = .556f - (i / 2) * .243f;
                var tile = Box(content, "Rival faction", left, bottom, left + .25f, bottom + .226f);
                var button = MakeButton(tile, "", () =>
                {
                    rivalFaction = faction;
                    ShowFreeBattle((int)faction);
                });
                Tint(button, Color.Lerp(Panel, Accent(faction), faction == rivalFaction ? .37f : .15f));
                Picture(tile, FeatureArt(faction), .04f, .07f, .54f, .95f);
                Label(tile, faction.ToString(), 26, Ink, TextAnchor.MiddleLeft, .57f, .44f, .953f, .783f);
                Line(tile, .565f, .343f, .942f, .359f, faction == rivalFaction ? Gold : Accent(faction));
                if (i == focusRival)
                    rivalFocus = button;
            }

            Label(content, "YOUR DECK", 18, Teal, TextAnchor.MiddleLeft, .446f, .253f, .958f, .304f);
            playerChoices = DeckChoices(.185f);
            UpdateDeckChoices();
            Footer("Duel Terminal", ShowHub);
            var start = ButtonAt(content, "Start duel", .755f, .1f, .967f, .169f, StartMatch);
            Tint(start, new Color(.15f, .35f, .33f));
            Focus(rivalFocus ?? start);
        }

        private Texture FeatureArt(Faction faction)
        {
            return faction switch
            {
                Faction.Ember => Closeup("26RBS01-X03"),
                Faction.Echo => Illustration("26RBS03-X05"),
                Faction.Tide => Illustration("26RBS03-097"),
                _ => Closeup("26RCB01-X07"),
            };
        }

        private int CompletedChapters => Setting("StoryCompleted", chapterNames.Length + 1);

        private void ShowStory(int focusChapter = -1)
        {
            OpenPage(ScreenPage.Story);
            var completed = CompletedChapters;
            Header("STORY MODE", "HARBOUR ACADEMY");
            Backdrop(content, storyBackdrop, .355f, .287f, .966f, .893f);
            Line(content, .355f, .889f, .966f, .894f, Teal);
            Button focused = null;
            for (var i = 0; i < chapterNames.Length; i++)
            {
                var selection = i;
                var bottom = .714f - i * .199f;
                var detail = i < completed ? "Cleared" : (i == completed ? "Available" : "Locked");
                var button = MenuTile(content, chapterNames[i], detail, .035f, bottom, .331f, bottom + .155f, () =>
                {
                    chapter = selection;
                    ShowStory(selection);
                }, i == chapter);
                button.interactable = i <= completed;
                if (i == focusChapter)
                    focused = button;
            }
            var panel = Box(content, "Chapter briefing", .355f, .093f, .966f, .279f);
            Paint(panel, "Briefing surface", 0, 0, 1, 1, Panel).raycastTarget = false;
            Label(panel, chapterNames[chapter], 26, Ink, TextAnchor.MiddleLeft, .037f, .62f, .634f, .94f);
            Label(panel, chapterText[chapter], 19, Muted, TextAnchor.UpperLeft, .037f, .08f, .667f, .61f);
            var playChapter = ButtonAt(panel, "Start chapter", .704f, .16f, .968f, .66f, StartMatch);
            Tint(playChapter, new Color(.36f, .248f, .103f));
            Footer("Duel Terminal", ShowHub);
            Focus(focused ?? playChapter);
        }

        private void ShowRanked()
        {
            OpenPage(ScreenPage.Ranked);
            Header("RANKED MATCH", "OFFLINE");
            var player = Box(content, "Local profile", .035f, .162f, .418f, .89f);
            Surface(player, 0, 0, 1, 1, Color.Lerp(Panel, Accent(playerFaction), .29f), Teal);
            Picture(player, ProfileArt() ?? FeatureArt(playerFaction), .04f, .24f, .96f, .96f);
            Label(player, "YOUR PROFILE", 28, Ink, TextAnchor.MiddleLeft, .07f, .115f, .95f, .231f);
            Label(player, $"{playerFaction} deck  /  Unranked", 19, Teal, TextAnchor.MiddleLeft,
                .07f, .05f, .95f, .12f);
            var rival = Box(content, "Ranked availability", .45f, .162f, .966f, .89f);
            Surface(rival, 0, 0, 1, 1, Panel, Gold);
            Label(rival, "Matchmaking offline", 39, Ink, TextAnchor.MiddleLeft, .07f, .637f, .94f, .861f);
            Label(rival, "Ranked matches require a matchmaking server.", 22, Muted, TextAnchor.UpperLeft,
                .07f, .429f, .94f, .618f);
            var local = ButtonAt(rival, "Free Battle", .07f, .12f, .475f, .26f, () => ShowFreeBattle());
            Footer("Duel Terminal", ShowHub);
            Focus(local);
        }

        private void ShowAppearance(int focusTab = -1, int focusOption = -1)
        {
            OpenPage(ScreenPage.Appearance);
            Header("CUSTOMIZATION", "LOCAL PROFILE");
            var tabs = new[] { "Sleeve", "Playmat", "Avatar" };
            Button focused = null;
            for (var i = 0; i < tabs.Length; i++)
            {
                var tab = i;
                var left = .42f + i * .181f;
                var button = ButtonAt(content, tabs[i], left, .805f, left + .163f, .881f, () =>
                {
                    appearanceTab = tab;
                    ShowAppearance(tab);
                });
                Tint(button, tab == appearanceTab ? new Color(.14f, .28f, .29f) : Panel);
                if (i == focusTab)
                    focused = button;
            }
            var key = appearanceTab switch { 0 => "Sleeve", 1 => "Mat", _ => "Emblem" };
            var names = appearanceTab switch { 0 => sleeveNames, 1 => matNames, _ => emblemNames };
            var selectedIndex = Setting(key, names.Length);
            var preview = Box(content, "Appearance preview", .04f, .116f, .388f, .878f);
            DrawAppearanceSample(preview, appearanceTab, selectedIndex);
            Label(preview, names[selectedIndex], 24, Ink, TextAnchor.MiddleCenter, .03f, .005f, .97f, .12f);

            for (var i = 0; i < names.Length; i++)
            {
                var index = i;
                var left = .416f + i * .184f;
                var tile = Box(content, "Appearance option", left, .311f, left + .167f, .745f);
                var button = MakeButton(tile, "", () =>
                {
                    SaveSetting(key, index);
                    ShowAppearance(focusOption: index);
                });
                DrawAppearanceSample(Box(tile, "Sample", .08f, .165f, .92f, .94f), appearanceTab, index);
                Label(tile, names[index], 18, Ink, TextAnchor.MiddleCenter, .05f, .036f, .95f, .16f);
                Line(tile, .075f, .96f, .925f, .978f, index == selectedIndex ? Gold : Teal);
                if (index == focusOption || focused == null && index == selectedIndex)
                    focused = button;
            }
            Footer("Duel Terminal", ShowHub);
            Focus(focused);
        }

        private void DrawAppearanceSample(Transform box, int tab, int index)
        {
            if (tab == 0)
                CardBack(box, .18f, .132f, .82f, .925f, sleeves[index]);
            else if (tab == 1)
                Surface(box, .05f, .294f, .95f, .742f, mats[index], Teal, true);
            else
            {
                Surface(box, .061f, .135f, .939f, .937f, Panel, Teal);
                var texture = index == 0 ? null : Closeup(index == 1 ? "26RBS01-X03" : "26RCB01-X07");
                Picture(box, texture, .091f, .185f, .909f, .918f);
                if (texture == null)
                    Label(box, playerFaction.ToString(), 31, Accent(playerFaction), TextAnchor.MiddleCenter,
                        .07f, .368f, .93f, .672f);
            }
        }

        private void LeaveBattle()
        {
            if (match != null)
                match.UnitDeployed -= OnSummon;
            match = null;
            selected = null;
            if (returnFromMatch == ScreenPage.Story)
                ShowStory();
            else
                ShowFreeBattle();
        }
    }
}
