using System.Collections.Generic;

namespace MDPro3.CoreDuel
{
    internal enum Faction { Ember, Echo, Tide, Circuit }
    internal enum CardType { Unit, Structure, Spell }
    internal enum CardEffect { None, Draw, Mend, Scorch, Surge }

    internal sealed class DuelCard
    {
        public readonly string Name;
        public readonly Faction Faction;
        public readonly CardType Type;
        public readonly int Cost;
        public readonly int Power;
        public readonly int RankPower;
        public readonly int Strike;
        public readonly bool Guard;
        public readonly CardEffect Effect;
        public readonly int Amount;
        public readonly string ArtKey;

        public DuelCard(string name, Faction faction, CardType type, int cost, int power = 0,
            int rankPower = 0, int strike = 0, bool guard = false, CardEffect effect = CardEffect.None,
            int amount = 0, string artKey = null)
        {
            Name = name;
            Faction = faction;
            Type = type;
            Cost = cost;
            Power = power;
            RankPower = rankPower;
            Strike = strike;
            Guard = guard;
            Effect = effect;
            Amount = amount;
            ArtKey = artKey;
        }

        public string Rules
        {
            get
            {
                if (Type == CardType.Structure)
                    return "Reduces matching Unit costs by 1.";
                var effect = Effect switch
                {
                    CardEffect.Draw => $"Draw {Amount}.",
                    CardEffect.Mend => $"Recover {Amount} Life.",
                    CardEffect.Scorch => $"Destroy the strongest enemy Unit at {Amount * 1000:N0} BP or less.",
                    CardEffect.Surge => $"Gain {Amount} Core, up to the match limit.",
                    _ => "",
                };
                var guard = Guard ? "Guard." : "";
                return string.IsNullOrEmpty(effect) ? guard : (Guard ? guard + " " + effect : effect);
            }
        }
    }

    internal static class DuelDecks
    {
        private static readonly DuelCard[][] decks =
        {
            new[]
            {
                new DuelCard("Ash Courier", Faction.Ember, CardType.Unit, 1, 2, 4, 1),
                new DuelCard("Caldera Sentinel", Faction.Ember, CardType.Unit, 2, 3, 5, 1, true),
                new DuelCard("Varudigaiyā, Roaring Wind", Faction.Ember, CardType.Unit, 7, 7, 10, 3, false,
                    CardEffect.Scorch, 4, "26RBS01-X03"),
                new DuelCard("Cinder Skywarden", Faction.Ember, CardType.Unit, 4, 5, 7, 2),
                new DuelCard("Furnace Gate", Faction.Ember, CardType.Structure, 2),
                new DuelCard("Cinder Wave", Faction.Ember, CardType.Spell, 2, effect: CardEffect.Scorch, amount: 3),
            },
            new[]
            {
                new DuelCard("Duskwatch", Faction.Echo, CardType.Unit, 1, 2, 4, 1, true),
                new DuelCard("Bellkeeper", Faction.Echo, CardType.Unit, 2, 3, 4, 1, false, CardEffect.Draw, 1),
                new DuelCard("Keeper of the Last Bell", Faction.Echo, CardType.Unit, 7, 7, 10, 2, true,
                    CardEffect.Mend, 3),
                new DuelCard("Hollow Lancer", Faction.Echo, CardType.Unit, 4, 5, 8, 2),
                new DuelCard("Twilight Belfry", Faction.Echo, CardType.Structure, 2),
                new DuelCard("Fading Oath", Faction.Echo, CardType.Spell, 2, effect: CardEffect.Scorch, amount: 3),
            },
            new[]
            {
                new DuelCard("Reef Scout", Faction.Tide, CardType.Unit, 1, 2, 4, 1),
                new DuelCard("Breakwater", Faction.Tide, CardType.Unit, 2, 3, 5, 1, true),
                new DuelCard("Undertow Leviathan", Faction.Tide, CardType.Unit, 7, 7, 11, 3, false, CardEffect.Draw, 1),
                new DuelCard("Coral Colossus", Faction.Tide, CardType.Unit, 4, 5, 7, 2, true),
                new DuelCard("Pearl Gate", Faction.Tide, CardType.Structure, 2),
                new DuelCard("Deep Current", Faction.Tide, CardType.Spell, 1, effect: CardEffect.Surge, amount: 2),
            },
            new[]
            {
                new DuelCard("Pulse Runner", Faction.Circuit, CardType.Unit, 1, 2, 4, 1),
                new DuelCard("Signal Guardian", Faction.Circuit, CardType.Unit, 2, 3, 5, 1, true),
                new DuelCard("Kamen Rider Ex-Aid Muteki Gamer", Faction.Circuit, CardType.Unit, 7, 7, 12, 3, false,
                    CardEffect.Draw, 2, "26RCB01-X07"),
                new DuelCard("Flux Vanguard", Faction.Circuit, CardType.Unit, 4, 5, 8, 2),
                new DuelCard("Relay Station", Faction.Circuit, CardType.Structure, 2),
                new DuelCard("Overclock", Faction.Circuit, CardType.Spell, 2, effect: CardEffect.Draw, amount: 2),
            },
        };

        public static IEnumerable<DuelCard> Create(Faction faction)
        {
            foreach (var card in decks[(int)faction])
                for (var copy = 0; copy < 3; copy++)
                    yield return card;
        }
    }
}
