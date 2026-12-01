using UnityEngine;
using UnityEngine.UI;

namespace MDPro3.CoreDuel
{
    public sealed partial class CoreDuelScreen
    {
        private const int BoosterPrice = 300;
        private const int DuelReward = 100;
        private static readonly string[] packNames = { "Crimson Current", "Night Echoes", "Deep Signal", "Circuit Drive" };

        private Faction packFaction;
        private DuelCard revealedCard;

        private int Credits => Mathf.Max(0, PlayerPrefs.GetInt(PrefPrefix + "Credits", BoosterPrice));

        private void RecordMatchResult()
        {
            if (matchResultRecorded || match.Phase != DuelPhase.Finished)
                return;
            matchResultRecorded = true;
            if (match.Winner != 0)
                return;

            PlayerPrefs.SetInt(PrefPrefix + "Credits", (int)System.Math.Min((long)Credits + DuelReward, int.MaxValue));
            if (returnFromMatch == ScreenPage.Story && chapter == CompletedChapters)
                PlayerPrefs.SetInt(PrefPrefix + "StoryCompleted", chapter + 1);
            PlayerPrefs.Save();
        }

        private int Collected(Faction faction) => Setting("Revealed." + faction, DuelDecks.Catalogue(faction).Count + 1);

        private void ShowShop() => DrawShop();

        private void DrawShop(bool focusPack = false)
        {
            OpenPage(ScreenPage.Shop);
            Header("CARD SHOP", $"{Credits:N0} BC");

            var shelf = Box(content, "Boosters", .035f, .305f, .591f, .885f);
            Button selected = null;
            for (var i = 0; i < factions.Length; i++)
            {
                var faction = factions[i];
                var chosen = faction == packFaction;
                var x = .014f + (i % 2) * .5f;
                var y = .529f - (i / 2) * .51f;
                var pack = Box(shelf, packNames[i], x, y, x + .473f, y + .453f);
                var button = MakeButton(pack, "", () =>
                {
                    packFaction = faction;
                    revealedCard = null;
                    DrawShop(true);
                });
                Tint(button, Color.Lerp(Panel, Accent(faction), chosen ? .38f : .18f));
                Line(pack, .029f, .06f, .046f, .937f, chosen ? Gold : Accent(faction));
                Picture(pack, FeatureArt(faction), .069f, .093f, .43f, .941f);
                Label(pack, packNames[i], 23, Ink, TextAnchor.MiddleLeft, .448f, .42f, .958f, .891f);
                Label(pack, $"{Collected(faction)} / {DuelDecks.Catalogue(faction).Count}", 17, Teal,
                    TextAnchor.MiddleLeft, .45f, .12f, .968f, .448f);
                if (chosen)
                    selected = button;
            }

            var preview = Box(content, "Booster preview", .616f, .151f, .966f, .886f);
            Surface(preview, 0, 0, 1, 1, Panel, Accent(packFaction));
            var title = revealedCard?.Name ?? packNames[(int)packFaction];
            var art = revealedCard == null ? FeatureArt(packFaction) : Preview(revealedCard);
            Picture(preview, art, .045f, .235f, .957f, .963f);
            Label(preview, title, 28, Ink, TextAnchor.MiddleLeft, .069f, .109f, .944f, .223f);
            var complete = Collected(packFaction) >= DuelDecks.Catalogue(packFaction).Count;
            var detail = complete ? "Booster complete" : (revealedCard == null ? "Reveal a card in this set" : "Card revealed");
            Label(preview, detail, 18, Teal, TextAnchor.MiddleLeft, .07f, .039f, .946f, .107f);
            var collection = ButtonAt(content, "Card Library", .041f, .132f, .282f, .222f, ShowLibrary);
            var price = ButtonAt(content, $"Open booster   {BoosterPrice} BC", .303f, .132f, .586f, .222f, OpenBooster);
            Tint(price, new Color(.35f, .248f, .113f));
            price.interactable = !complete && Credits >= BoosterPrice;
            if (revealedCard != null)
                ButtonAt(preview, "Inspect", .69f, .039f, .944f, .094f, () => ShowCardZoom(revealedCard));
            Footer("Duel Terminal", ShowHub);
            Focus(focusPack ? selected : (price.interactable ? price : collection));
        }

        private void OpenBooster()
        {
            var set = DuelDecks.Catalogue(packFaction);
            var opened = Collected(packFaction);
            var credits = Credits;
            if (opened == set.Count || credits < BoosterPrice)
                return;

            revealedCard = set[opened];
            PlayerPrefs.SetInt(PrefPrefix + "Revealed." + packFaction, opened + 1);
            PlayerPrefs.SetInt(PrefPrefix + "Credits", credits - BoosterPrice);
            PlayerPrefs.Save();
            DrawShop();
        }
    }
}
