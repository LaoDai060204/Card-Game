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
        public enum EffectWindow { General, LevelRange, Level, Burst, Succession, SuperUnleash }
        public IEnumerable<(EffectWindow Window, string Text)> EffectClauses =>
            Effects.Select(text => (WindowFor(text), text));

        private static EffectWindow WindowFor(string text)
        {
            if (text.IndexOf("Super Unleash",StringComparison.OrdinalIgnoreCase)>=0) return EffectWindow.SuperUnleash;
            if (text.IndexOf("Succession",StringComparison.OrdinalIgnoreCase)>=0) return EffectWindow.Succession;
            if (text.IndexOf("Burst",StringComparison.OrdinalIgnoreCase)>=0) return EffectWindow.Burst;
            if (text.StartsWith("[Lv",StringComparison.OrdinalIgnoreCase) || text.StartsWith("Lv",StringComparison.OrdinalIgnoreCase))
            {
                int close=text.IndexOf(']');
                string label=close<0?text.Split(' ')[0]:text.Substring(0,close);
                return label.Contains("-") || label.Contains("–") ? EffectWindow.LevelRange : EffectWindow.Level;
            }
            return EffectWindow.General;
        }
        public IEnumerable<string> Effects => (card.effectTextEn ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
