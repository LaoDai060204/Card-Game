using Battle.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Battle.Cards
{
    internal sealed class BattleCardFace
    {
        internal const float WidthPerHeight = 560f / 820;
        private readonly BattleUi ui;
        private readonly BattleCardArt art;
        private readonly Texture2D frame;
        private readonly Texture2D pendingArtwork;

        internal BattleCardFace(BattleUi ui, BattleCardArt art, Texture2D frame, Texture2D pendingArtwork = null)
        {
            this.ui = ui;
            this.art = art;
            this.frame = frame;
            this.pendingArtwork = pendingArtwork;
        }

        internal void Draw(Transform parent, BattleCard card, bool compact)
        {
            var accent = Tint(card.color);
            BattleUi.Fill(parent, "Base", BattleUi.Deep, 0, 0, 1, 1);
            BattleUi.Fill(parent, "Illustration backing", Color.Lerp(BattleUi.Panel, accent, .25f),
                .053f, .407f, .947f, .908f);
            var illustration = art.Illustration(card);
            if (illustration.Available)
                DrawImage(parent, illustration, .059f, .414f, .941f, .904f);
            else
            {
                var placeholder = BattleUi.Picture(parent, "Missing illustration", pendingArtwork,
                    .059f, .414f, .941f, .904f);
                if (placeholder != null)
                    placeholder.color = Color.Lerp(Color.white, accent, .30f);
                ui.Label(parent, "Artwork pending", compact ? 14 : 23, TextAnchor.MiddleCenter, BattleUi.Ink,
                    .076f, .441f, .924f, .558f);
            }

            var outline = BattleUi.Picture(parent, "Card frame", frame, 0, 0, 1, 1);
            if (outline != null)
                outline.color = Color.Lerp(BattleUi.Ink, accent, .43f);

            BattleUi.Fill(parent, "Cost plate", accent, .077f, .851f, .253f, .969f);
            ui.Label(parent, card.cost.ToString(), compact ? 25 : 44, TextAnchor.MiddleCenter, BattleUi.Deep,
                .077f, .853f, .253f, .965f, true);
            ui.Label(parent, $"{card.color?.ToUpperInvariant()}  /  {card.type?.ToUpperInvariant()}",
                compact ? 15 : 27, TextAnchor.MiddleRight, BattleUi.Ink, .27f, .914f, .92f, .967f, true);
            if (card.reduction > 0)
            {
                BattleUi.Fill(parent, "Reduction plate", new Color(.018f, .044f, .074f, .87f),
                    .728f, .845f, .92f, .912f);
                ui.Label(parent, "−" + card.reduction, compact ? 17 : 25, TextAnchor.MiddleCenter, accent,
                    .733f, .846f, .915f, .911f, true);
            }

            BattleUi.Fill(parent, "Title band", Color.Lerp(BattleUi.Deep, accent, .16f),
                .047f, .317f, .953f, .409f);
            ui.Label(parent, card.name, compact ? 18 : 36, TextAnchor.MiddleCenter, BattleUi.Ink,
                .075f, .323f, .925f, .403f, true);
            BattleUi.Fill(parent, "Title rule", accent, .059f, .31f, .941f, .316f);

            if (compact)
            {
                ui.Label(parent, card.id, 15, TextAnchor.MiddleLeft, BattleUi.Muted,
                    .077f, .056f, .931f, .16f);
                var level = card.levels != null && card.levels.Length != 0 ? card.levels[0] : null;
                var detail = level == null ? $"{card.reduction} reduction" : $"{level.bp:N0} BP";
                ui.Label(parent, detail, 17, TextAnchor.MiddleLeft, accent, .077f, .181f, .927f, .28f, true);
                return;
            }

            ui.Label(parent, card.family ?? "", 20, TextAnchor.MiddleLeft, BattleUi.Muted,
                .076f, .258f, .938f, .305f);

            if (card.levels != null && card.levels.Length != 0)
            {
                for (var i = 0; i < card.levels.Length && i < 3; i++)
                {
                    var level = card.levels[i];
                    if (level == null)
                        continue;
                    var y = .206f - .042f * i;
                    var cores = level.soulCore ? " or Soul Core" : "";
                    ui.Label(parent, $"Lv{level.level}    {level.cores} core{(level.cores == 1 ? "" : "s")}{cores}",
                        20, TextAnchor.MiddleLeft, accent, .076f, y, .63f, y + .04f, true);
                    ui.Label(parent, $"{level.bp:N0} BP", 22, TextAnchor.MiddleRight, BattleUi.Ink,
                        .61f, y, .923f, y + .04f, true);
                }
            }
            else
                ui.Label(parent, $"Cost reduction  {card.reduction}", 22, TextAnchor.MiddleLeft,
                    accent, .076f, .199f, .922f, .243f, true);

            ui.Label(parent, card.id + "  ·  " + card.rarity, 19, TextAnchor.MiddleLeft, BattleUi.Ink,
                .076f, .052f, .923f, .092f);
            ui.Label(parent, card.illustrator ?? "", 16, TextAnchor.MiddleRight, BattleUi.Muted,
                .076f, .018f, .923f, .05f);
        }

        internal static void DrawImage(Transform parent, CardArtwork artwork, float left, float bottom,
            float right, float top)
        {
            var container = BattleUi.Box(parent, "Artwork viewport", left, bottom, right, top);
            var image = BattleUi.Picture(container, "Original artwork", artwork.Texture, 0, 0, 1, 1);
            if (image == null)
                return;

            image.uvRect = artwork.Uv;
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = artwork.Texture.width * artwork.Uv.width
                / (artwork.Texture.height * artwork.Uv.height);
        }

        internal static void DrawCard(Transform parent, CardArtwork artwork)
        {
            DrawImage(parent, artwork, 0, 0, 1, 1);
        }

        internal static Color Tint(string color) => color?.ToLowerInvariant() switch
        {
            "red" => new Color(.99f, .52f, .39f),
            "purple" => new Color(.78f, .59f, 1f),
            "green" => new Color(.43f, .9f, .58f),
            "blue" => new Color(.34f, .72f, 1f),
            _ => BattleUi.Cyan,
        };
    }
}
