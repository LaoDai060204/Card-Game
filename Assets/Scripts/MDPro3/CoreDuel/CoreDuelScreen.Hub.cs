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

        private static readonly string[] lessons = { "Deploy a Unit", "Deal with a Guard", "Control your Core" };
        private static readonly string[] lessonText =
        {
            "In Deploy, select a card in your hand. A Unit needs its cost plus one Core to enter. New Units become Ready at the start of your next turn.",
            "Enter Battle and choose a Ready Unit. While a rival Guard is Ready, challenge a Guard before striking Life. Compare BP to resolve combat.",
            "Add a second Core to rank up a Unit. Return the second Core or recycle a card in Deploy or Reinforce if you need that Core for a different play.",
        };

        private int lesson;
        private int appearanceTab;
        private ScreenPage returnFromMatch;

        private void ShowHub()
        {
            OpenPage(ScreenPage.Hub);
            Header("CORE DUEL", "LOCAL PLAY");

            var rail = Box(content, "Navigation", .034f, .123f, .325f, .897f);
            var commands = new (string title, UnityEngine.Events.UnityAction open)[]
            {
                ("Free Battle", () => ShowFreeBattle()),
                ("Training", () => ShowTraining()),
                ("Ranked Match", ShowRanked),
                ("Deck Builder", () => ShowCollection(true, playerFaction)),
                ("Card Library", ShowLibrary),
                ("Customization", () => ShowAppearance()),
            };
            Button initial = null;
            for (var i = 0; i < commands.Length; i++)
            {
                var bottom = .825f - i * .15f;
                var button = ButtonAt(rail, commands[i].title, 0, bottom, 1, bottom + .126f, commands[i].open);
                if (i == 0)
                {
                    initial = button;
                    Tint(button, new Color(.14f, .28f, .29f));
                }
                Line(button.transform, 0, .18f, .012f, .82f, i == 0 ? Teal : Muted);
            }

            var hero = Box(content, "Featured Spirit", .357f, .105f, .968f, .896f);
            Surface(hero, 0, 0, 1, 1, new Color(.095f, .185f, .213f), Teal);
            var profile = ProfileArt() ?? LoadTexture("Art-26RBS01-X03");
            Picture(hero, profile, .08f, .075f, .94f, .965f);
            Line(hero, .038f, .942f, .329f, .946f, Teal);
            Line(hero, .67f, .057f, .962f, .061f, Teal);
            Label(hero, "DUEL TERMINAL", 23, Ink, TextAnchor.MiddleLeft, .045f, .825f, .405f, .926f);
            var emblem = Setting("Emblem", emblemNames.Length);
            Label(hero, emblem == 0 ? "Varudigaiyā" : emblemNames[emblem], 22, Ink, TextAnchor.MiddleRight,
                .49f, .068f, .951f, .139f);

            Footer("Back to MDPro3", Close);
            Focus(initial);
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
                Faction.Ember => LoadTexture("Art-26RBS01-X03"),
                Faction.Echo => LoadTexture("Face-26RBS03-X05"),
                Faction.Tide => LoadTexture("Face-26RBS03-091"),
                _ => LoadTexture("Art-26RCB01-X07"),
            };
        }

        private void ShowTraining(int focusLesson = -1)
        {
            OpenPage(ScreenPage.Training);
            Header("TRAINING", "PRACTICE DUELS");
            Button last = null;
            for (var i = 0; i < lessons.Length; i++)
            {
                var chapter = i;
                var bottom = .687f - i * .165f;
                var button = ButtonAt(content, lessons[i], .04f, bottom, .365f, bottom + .119f, () =>
                {
                    lesson = chapter;
                    ShowTraining(chapter);
                });
                Tint(button, chapter == lesson ? new Color(.14f, .28f, .29f) : Panel);
                if (i == focusLesson)
                    last = button;
            }
            var panel = Box(content, "Lesson", .401f, .104f, .964f, .883f);
            Surface(panel, 0, 0, 1, 1, Panel, Teal);
            Picture(panel, FeatureArt((Faction)lesson), .48f, .173f, .95f, .972f);
            Label(panel, lessons[lesson], 32, Ink, TextAnchor.MiddleLeft, .045f, .77f, .49f, .946f);
            Label(panel, lessonText[lesson], 23, Ink, TextAnchor.UpperLeft, .045f, .25f, .48f, .72f);
            var practice = ButtonAt(panel, "Start practice", .55f, .037f, .956f, .156f, StartMatch);
            Tint(practice, new Color(.15f, .35f, .33f));
            Footer("Duel Terminal", ShowHub);
            Focus(last ?? practice);
        }

        private void ShowRanked()
        {
            OpenPage(ScreenPage.Ranked);
            Header("RANKED MATCH", "NETWORK STATUS");
            var card = Box(content, "Ranked availability", .166f, .198f, .834f, .818f);
            Surface(card, 0, 0, 1, 1, Panel, Teal);
            Picture(card, ProfileArt() ?? FeatureArt(playerFaction), .025f, .05f, .419f, .959f);
            Label(card, "Offline build", 43, Ink, TextAnchor.MiddleLeft, .43f, .604f, .953f, .851f);
            Label(card, "Ranked matchmaking requires a server. You can play a full match against an offline rival.",
                22, Muted, TextAnchor.UpperLeft, .43f, .322f, .953f, .58f);
            var local = ButtonAt(card, "Free Battle", .43f, .125f, .932f, .27f, () => ShowFreeBattle());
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
                var texture = index == 0 ? null : LoadTexture(index == 1 ? "Art-26RBS01-X03" : "Art-26RCB01-X07");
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
            if (returnFromMatch == ScreenPage.Training)
                ShowTraining();
            else
                ShowFreeBattle();
        }
    }
}
