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
        public readonly string Code;

        public DuelCard(string name, Faction faction, CardType type, int cost, int power = 0,
            int rankPower = 0, int strike = 0, bool guard = false, CardEffect effect = CardEffect.None,
            int amount = 0, string artKey = null, string code = null)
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
            Code = code ?? artKey;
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
        public const int Size = 18;
        public const int CopyLimit = 3;
        private const int StarterTypes = Size / CopyLimit;
        private static readonly DuelCard[][] decks =
        {
            new[]
            {
                new DuelCard("Raraia", Faction.Ember, CardType.Unit, 1, 2, 4, 1, code: "26RSD09-001"),
                new DuelCard("Farutekkusu", Faction.Ember, CardType.Unit, 2, 3, 5, 1, true, code: "26RSD09-004"),
                new DuelCard("Varudigaiyā, Roaring Wind", Faction.Ember, CardType.Unit, 7, 7, 10, 3, false,
                    CardEffect.Scorch, 4, "26RBS01-X03"),
                new DuelCard("LUMIUS", Faction.Ember, CardType.Unit, 4, 5, 7, 2, code: "26RBS03-004"),
                new DuelCard("Gorge of Mighty Winds", Faction.Ember, CardType.Structure, 2, code: "26RSD09-011"),
                new DuelCard("Flame Storm", Faction.Ember, CardType.Spell, 2, effect: CardEffect.Scorch, amount: 3, code: "26RBS03-087"),
                new DuelCard("Scud Beast", Faction.Ember, CardType.Unit, 3, 4, 6, 1, code: "26RBS01-003"),
                new DuelCard("Zekūga, Infernal Phoenix", Faction.Ember, CardType.Unit, 7, 8, 11, 3, code: "26RBS03-X03"),
                new DuelCard("Blaze Draw", Faction.Ember, CardType.Spell, 3, effect: CardEffect.Draw, amount: 2, code: "26RSD09-012"),
                new DuelCard("Roppu=Yāra", Faction.Ember, CardType.Unit, 2, 2, 3, 1, code: "26RBS02-002"),
                new DuelCard("Ritenia, Crimson Bladeflower", Faction.Ember, CardType.Unit, 6, 6, 8, 2, code: "26RBS03-X01"),
            },
            new[]
            {
                new DuelCard("Nidori the Assassin", Faction.Echo, CardType.Unit, 1, 2, 4, 1, true, code: "26RBS03-009"),
                new DuelCard("Gasha Hound", Faction.Echo, CardType.Unit, 2, 3, 4, 1, false, CardEffect.Draw, 1, code: "26RBS03-010"),
                new DuelCard("Twilight Empress Kuramagurama", Faction.Echo, CardType.Unit, 7, 7, 10, 2, true,
                    CardEffect.Mend, 3, code: "26RBS03-X05"),
                new DuelCard("Irurion", Faction.Echo, CardType.Unit, 4, 5, 8, 2, code: "26RBS03-014"),
                new DuelCard("Twilight Belfry", Faction.Echo, CardType.Structure, 2),
                new DuelCard("Grand Theft", Faction.Echo, CardType.Spell, 2, effect: CardEffect.Scorch, amount: 3, code: "26RBS03-089"),
                new DuelCard("Burukureiten", Faction.Echo, CardType.Unit, 3, 4, 6, 1, true, code: "26RBS01-019"),
                new DuelCard("Garudi", Faction.Echo, CardType.Unit, 2, 3, 5, 1, code: "26RBS03-012"),
                new DuelCard("Aster Bladeflower Rindorin", Faction.Echo, CardType.Unit, 6, 6, 10, 2, false,
                    CardEffect.Draw, 1, code: "26RBS03-X04"),
                new DuelCard("Desperado of the Demon Realm’s Seven Generals", Faction.Echo, CardType.Unit, 8, 6, 9, 2,
                    code: "26RBS03-X06"),
            },
            new[]
            {
                new DuelCard("Puffer", Faction.Tide, CardType.Unit, 1, 2, 4, 1, code: "26RSD03-002"),
                new DuelCard("Sharky", Faction.Tide, CardType.Unit, 2, 3, 5, 1, true, code: "26RSD10-003"),
                new DuelCard("Dantecreo, the Deep Nest", Faction.Tide, CardType.Unit, 7, 7, 11, 3, false,
                    CardEffect.Draw, 1, code: "26RSD03-X02"),
                new DuelCard("Rashead", Faction.Tide, CardType.Unit, 4, 5, 7, 2, true, code: "26RSD03-003"),
                new DuelCard("The Innermost Depths: Green Abyss", Faction.Tide, CardType.Structure, 2, code: "26RSD03-010"),
                new DuelCard("Bubble Shield", Faction.Tide, CardType.Spell, 1, effect: CardEffect.Surge, amount: 2, code: "26RBS03-091"),
                new DuelCard("Mola Mola", Faction.Tide, CardType.Unit, 4, 5, 8, 2, code: "26RSD03-005"),
                new DuelCard("Monocaul", Faction.Tide, CardType.Unit, 3, 4, 7, 1, code: "26RSD10-004"),
                new DuelCard("Vortex Shave", Faction.Tide, CardType.Spell, 3, effect: CardEffect.Scorch, amount: 4, code: "26RSD03-013"),
                new DuelCard("Sharp Thorn", Faction.Tide, CardType.Spell, 5, effect: CardEffect.Scorch, amount: 6,
                    code: "26RBS03-097"),
            },
            new[]
            {
                new DuelCard("Kamen Rider Lazer Bike Gamer Level 2", Faction.Circuit, CardType.Unit, 1, 2, 4, 1, code: "26RCB01-040"),
                new DuelCard("Kamen Rider Brave Quest Gamer Level 2", Faction.Circuit, CardType.Unit, 2, 3, 5, 1, true, code: "26RCB01-044"),
                new DuelCard("Kamen Rider Ex-Aid Muteki Gamer", Faction.Circuit, CardType.Unit, 7, 7, 12, 3, false,
                    CardEffect.Draw, 2, "26RCB01-X07"),
                new DuelCard("Kamen Rider Para-DX Perfect Knock Out Gamer Level 99", Faction.Circuit, CardType.Unit, 4, 5, 8, 2, code: "26RCB01-X06"),
                new DuelCard("Genm Corporation", Faction.Circuit, CardType.Structure, 2, code: "26RCB01-060"),
                new DuelCard("Feeding Draw", Faction.Circuit, CardType.Spell, 2, effect: CardEffect.Draw, amount: 2, code: "26RSD06-012"),
                new DuelCard("Kamen Rider Poppy Tokimeki Crisis Gamer Level X", Faction.Circuit, CardType.Unit, 3, 4, 6, 1, false,
                    CardEffect.Draw, 1, code: "26RCB01-046"),
                new DuelCard("Kamen Rider Ex-Aid Maximum Gamer Level 99", Faction.Circuit, CardType.Unit, 6, 6, 9, 2, code: "26RCB01-052"),
                new DuelCard("Stem Lance", Faction.Circuit, CardType.Spell, 4, effect: CardEffect.Scorch, amount: 5, code: "26RSD06-013"),
            },
        };

        public static IEnumerable<DuelCard> Create(Faction faction)
        {
            var cards = Catalogue(faction);
            for (var i = 0; i < StarterTypes; i++)
                for (var copy = 0; copy < CopyLimit; copy++)
                    yield return cards[i];
        }

        public static IReadOnlyList<DuelCard> Catalogue(Faction faction) => decks[(int)faction];
    }
}
