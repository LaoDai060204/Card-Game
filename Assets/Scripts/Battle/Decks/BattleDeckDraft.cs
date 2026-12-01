using System;
using System.Collections.Generic;
using System.Linq;

namespace Battle.Decks
{
    internal sealed class BattleDeckDraft
    {
        internal const int CardLimit = 40;
        internal const int CopiesPerCard = 3;
        private readonly HashSet<string> knownCards;
        private readonly Dictionary<string, int> copies = new(StringComparer.Ordinal);

        internal BattleDeckDraft(IEnumerable<string> cardIds)
        {
            knownCards = new HashSet<string>(cardIds, StringComparer.Ordinal);
        }

        internal int Total => copies.Values.Sum();

        internal int Count(string id) => copies.TryGetValue(id, out var count) ? count : 0;

        internal bool CanAdd(string id) => id != null && knownCards.Contains(id)
            && Total < CardLimit && Count(id) < CopiesPerCard;

        internal bool Add(string id)
        {
            if (!CanAdd(id))
                return false;

            copies[id] = Count(id) + 1;
            return true;
        }

        internal bool Remove(string id)
        {
            if (id == null || !copies.TryGetValue(id, out var count))
                return false;
            if (count == 1)
                copies.Remove(id);
            else
                copies[id] = count - 1;
            return true;
        }

        internal string Encode()
        {
            var cards = copies.OrderBy(entry => entry.Key, StringComparer.Ordinal);
            return string.Join(",", cards.SelectMany(entry => Enumerable.Repeat(entry.Key, entry.Value)));
        }

        internal void Restore(string serialized)
        {
            copies.Clear();
            if (string.IsNullOrEmpty(serialized))
                return;
            foreach (var id in serialized.Split(','))
            {
                if (Total == CardLimit)
                    break;
                Add(id);
            }
        }
    }
}
