using System;
using Battle.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Battle.Cards
{
    [Serializable]
    internal sealed class SpiritCardFrame
    {
        public string color;
        public Texture2D texture;
    }

    internal sealed class BattleCardFace
    {
        private const float DefaultAspectRatio = 560f / 820;
        private readonly BattleUi ui;
        private readonly BattleCardArt art;
        private readonly Texture2D frame;
        private readonly Texture2D pendingArtwork;
        private readonly SpiritCardFrame[] spiritFrames;

        internal BattleCardFace(BattleUi ui, BattleCardArt art, Texture2D frame, Texture2D pendingArtwork = null,
            SpiritCardFrame[] spiritFrames = null)
        {
            this.ui = ui;
            this.art = art;
            this.frame = frame;
            this.pendingArtwork = pendingArtwork;
            this.spiritFrames = spiritFrames ?? Array.Empty<SpiritCardFrame>();
        }

        internal float AspectRatio(BattleCard card)
        {
            var spirit = FindSpiritFrame(card);
            return spirit == null ? DefaultAspectRatio : (float)spirit.width / spirit.height;
        }

        private Texture2D FindSpiritFrame(BattleCard card)
        {
            if (!string.Equals(card.type, "Spirit", StringComparison.OrdinalIgnoreCase))
                return null;

            return Array.Find(spiritFrames, entry => entry != null &&
                string.Equals(entry.color, card.color, StringComparison.OrdinalIgnoreCase))?.texture;
        }

        internal void Draw(Transform parent, BattleCard card, bool compact)
        {
            var accent = Tint(card.color);
            var spirit = FindSpiritFrame(card);
            if (spirit != null)
            {
                DrawSpirit(parent, card, spirit, accent, compact);
                return;
            }

            BattleUi.Fill(parent, "Base", BattleUi.Deep, 0, 0, 1, 1);
            DrawArtwork(parent, card, accent, compact, .059f, .414f, .941f, .904f);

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

        private void DrawSpirit(Transform parent, BattleCard card, Texture2D spirit, Color accent, bool compact)
        {
            DrawArtwork(parent, card, accent, compact, .052f, .459f, .951f, .977f);
            BattleUi.Picture(parent, "Spirit frame", spirit, 0, 0, 1, 1);

            ui.Label(parent, card.cost.ToString(), compact ? 24 : 48, TextAnchor.MiddleCenter,
                BattleUi.Ink, .04f, .876f, .144f, .977f, true);
            if (card.reduction > 0)
            {
                BattleUi.Fill(parent, "Reduction backing", BattleUi.Deep, .767f, .813f, .909f, .887f);
                ui.Label(parent, $"−{card.reduction}", compact ? 15 : 25, TextAnchor.MiddleCenter, BattleUi.Gold,
                    .767f, .813f, .909f, .887f, true);
            }

            ui.Label(parent, card.family ?? "", compact ? 11 : 19, TextAnchor.MiddleCenter, BattleUi.Muted,
                .368f, .465f, .63f, .488f);
            ui.Label(parent, card.name, compact ? 17 : 34, TextAnchor.MiddleCenter, BattleUi.Ink,
                .061f, .403f, .945f, .458f, true);

            var levels = card.levels ?? Array.Empty<CardLevel>();
            for (var i = 0; i < Math.Min(3, levels.Length); i++)
            {
                var level = levels[i];
                if (level == null)
                    continue;

                var y = .341f - .101f * i;
                ui.Label(parent, level.cores.ToString(), compact ? 11 : 18, TextAnchor.MiddleCenter,
                    BattleUi.Ink, .084f, y, .124f, y + .035f, true).resizeTextMinSize = 7;
                ui.Label(parent, $"LV{level.level}", compact ? 10 : 16, TextAnchor.MiddleCenter,
                    BattleUi.Ink, .127f, y, .20f, y + .035f, true).resizeTextMinSize = 7;
                ui.Label(parent, level.bp.ToString(), compact ? 14 : 23, TextAnchor.MiddleCenter,
                    BattleUi.Ink, .073f, y - .044f, .216f, y - .006f, true).resizeTextMinSize = 8;
                if (!compact && level.soulCore)
                    ui.Label(parent, "or Soul Core", 14, TextAnchor.MiddleCenter, BattleUi.Gold,
                        .073f, y - .064f, .216f, y - .044f);
            }

            if (!compact && !string.IsNullOrWhiteSpace(card.rules))
                ui.Label(parent, card.rules, 20, TextAnchor.UpperLeft, BattleUi.Ink,
                    .258f, .141f, .904f, .355f);
            ui.Label(parent, card.id + "  ·  " + card.rarity, compact ? 11 : 17, TextAnchor.MiddleLeft,
                BattleUi.Ink, .258f, .082f, .81f, .124f);
            if (!compact)
                ui.Label(parent, card.illustrator ?? "", 15, TextAnchor.MiddleLeft, BattleUi.Muted,
                    .258f, .052f, .807f, .082f);
        }

        private void DrawArtwork(Transform parent, BattleCard card, Color accent, bool compact,
            float left, float bottom, float right, float top)
        {
            BattleUi.Fill(parent, "Illustration backing", Color.Lerp(BattleUi.Panel, accent, .25f),
                left, bottom, right, top);
            var illustration = art.Illustration(card);
            if (illustration.Available)
            {
                DrawImage(parent, illustration, left, bottom, right, top);
                return;
            }

            var placeholder = BattleUi.Picture(parent, "Missing illustration", pendingArtwork,
                left, bottom, right, top);
            if (placeholder != null)
                placeholder.color = Color.Lerp(Color.white, accent, .30f);
            ui.Label(parent, "Artwork pending", compact ? 14 : 23, TextAnchor.MiddleCenter, BattleUi.Ink,
                left + .03f, bottom + .03f, right - .03f, bottom + .144f);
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
            "yellow" => BattleUi.Gold,
            "white" => new Color(.87f, .92f, 1f),
            _ => BattleUi.Cyan,
        };
    }
}
