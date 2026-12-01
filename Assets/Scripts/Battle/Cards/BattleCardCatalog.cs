using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Battle.Cards
{
    [Serializable]
    internal sealed class BattleCard
    {
        public string id;
        public string name;
        public string type;
        public string color;
        public int cost;
        public int reduction;
        public string family;
        public string rarity;
        public string illustrator;
        public string rules;
        public CardLevel[] levels;
        public CardCrop crop;
    }

    [Serializable]
    internal sealed class CardCrop
    {
        public float x, y, width, height;
        internal Rect Uv => new(x, y, width, height);
    }

    [Serializable]
    internal sealed class CardLevel
    {
        public int level;
        public int cores;
        public int bp;
        public bool soulCore;
    }

    [Serializable]
    internal sealed class BattleCardCatalog
    {
        public BattleCard[] cards;

        internal const string CatalogPath = "Data/Cards/catalog.json";
        internal static string RuntimeRoot => Path.GetDirectoryName(Application.dataPath);

        internal static BattleCard[] Load(string root)
        {
            var path = Path.Combine(root, CatalogPath);
            try
            {
                if (!File.Exists(path))
                    return Array.Empty<BattleCard>();

                var catalog = JsonUtility.FromJson<BattleCardCatalog>(File.ReadAllText(path));
                var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var result = new List<BattleCard>();
                foreach (var card in catalog?.cards ?? Array.Empty<BattleCard>())
                {
                    if (card != null && IsCardId(card.id) && !string.IsNullOrWhiteSpace(card.name)
                        && ids.Add(card.id))
                        result.Add(card);
                }
                return result.ToArray();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException)
            {
                Debug.LogWarning("Could not load Battle card catalog. " + exception.Message);
                return Array.Empty<BattleCard>();
            }
        }

        private static bool IsCardId(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;

            foreach (var character in id)
            {
                if (character != '-' && (character < '0' || character > '9')
                    && (character < 'A' || character > 'Z'))
                    return false;
            }
            return true;
        }
    }
}
