using MDPro3.BattleSpirits.Visuals;
using UnityEngine;

namespace MDPro3
{
    public class GameCardMono : MonoBehaviour
    {
        public GameCard cookieCard;
        public int CurrentCores { get; private set; }
        public int CurrentLevel { get; private set; }
        public int CurrentBP { get; private set; }
        public bool IsExhausted { get; private set; }

        public void ApplyBattleState(BattleCardPresentation card)
        {
            CurrentCores = card.normalCores + (card.soul ? 1 : 0);
            CurrentLevel = card.level;
            CurrentBP = card.bp;
            IsExhausted = card.exhausted;
        }
    }
}
