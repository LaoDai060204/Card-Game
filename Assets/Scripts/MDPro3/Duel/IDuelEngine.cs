using System.Collections.Generic;
using MDPro3.BattleSpirits.Core;

namespace MDPro3.Duel
{
    public interface IDuelEngine
    {
        MatchState State { get; }
        int DecisionPlayerIndex { get; }
        IReadOnlyList<BattleEvent> LastEvents { get; }
        IReadOnlyList<string> Log { get; }
        BattleSnapshot GetSnapshot(int seat);
        IReadOnlyList<BattleCommand> GetLegalCommands(int seat);
        bool TryExecute(int seat, BattleCommand command, out string error);
    }
}
