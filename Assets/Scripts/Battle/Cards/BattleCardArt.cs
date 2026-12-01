using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Battle.Cards
{
    internal readonly struct CardArtwork
    {
        internal readonly Texture2D Texture;
        internal readonly Rect Uv;
        internal bool Available => Texture != null;

        internal CardArtwork(Texture2D texture, Rect uv)
        {
            Texture = texture;
            Uv = uv;
        }
    }

    internal sealed class BattleCardArt : IDisposable
    {
        internal const string ArtFolder = "Picture/Art";
        internal const string CloseupFolder = "Picture/Closeup";
        internal const string PrintFolder = "Picture/OverFrame";
        private static readonly string[] extensions = { ".png", ".jpg", ".jpeg" };
        private static readonly Rect fullImage = new(0, 0, 1, 1);
        private readonly string root;
        private readonly Dictionary<string, Texture2D> cache = new();

        internal BattleCardArt(string root)
        {
            this.root = root;
        }

        internal CardArtwork Illustration(BattleCard card)
        {
            var file = Read(ArtFolder, card.id);
            if (file != null)
                return new CardArtwork(file, fullImage);

            var crop = card.crop?.Uv ?? default;
            if (crop.width > 0 && crop.height > 0 && crop.xMin >= 0 && crop.yMin >= 0
                && crop.xMax <= 1 && crop.yMax <= 1)
            {
                var print = Read(PrintFolder, card.id);
                if (print != null)
                    return new CardArtwork(print, crop);
            }
            return Closeup(card);
        }

        internal CardArtwork Print(BattleCard card) => new(Read(PrintFolder, card.id), fullImage);

        internal CardArtwork Closeup(BattleCard card) => new(Read(CloseupFolder, card.id), fullImage);

        private Texture2D Read(string folder, string id)
        {
            var stem = Path.Combine(root, folder, id);
            if (cache.TryGetValue(stem, out var texture))
                return texture;

            foreach (var extension in extensions)
            {
                var path = stem + extension;
                if (!File.Exists(path))
                    continue;

                try
                {
                    var bytes = File.ReadAllBytes(path);
                    var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (image.LoadImage(bytes, true))
                    {
                        image.wrapMode = TextureWrapMode.Clamp;
                        image.filterMode = FilterMode.Bilinear;
                        texture = image;
                        break;
                    }

                    UnityEngine.Object.Destroy(image);
                    Debug.LogWarning("Could not decode card image " + id + ".");
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                {
                    Debug.LogWarning("Could not read card image " + id + ". " + exception.Message);
                }
            }

            cache.Add(stem, texture);
            return texture;
        }

        public void Dispose()
        {
            foreach (var image in cache.Values)
                if (image != null)
                    UnityEngine.Object.Destroy(image);
            cache.Clear();
        }
    }
}
