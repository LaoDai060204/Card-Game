using System;
using System.Collections.Generic;
using System.Linq;
using MDPro3.BattleSpirits.Core;

namespace MDPro3
{
    public enum BSCardType { Spirit, Ultimate, Nexus, Brave, Magic }
    public sealed class BSCardData
    {
        private readonly CardDefinition card;
        public BSCardData(CardDefinition card) => this.card = card ?? throw new ArgumentNullException(nameof(card));
        public string CardId => card.id;
        public string CardName => card.DisplayName;
        public BSCardType CardType => (BSCardType)Enum.Parse(typeof(BSCardType), card.type, true);
        public CardColor Color => card.color;
        public int Cost => card.cost;
        public IReadOnlyList<Reduction> ReductionGems => card.reductions;
        public IReadOnlyList<string> Families => card.families;
        public IEnumerable<(int Level, int RequiredCores, int BP)> Levels =>
            card.levels.Select((level, index) => (index + 1, level.cores, level.bp));
        public IEnumerable<string> Effects => (card.effectTextEn ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
