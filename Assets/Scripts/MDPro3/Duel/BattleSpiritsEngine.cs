using System;
using System.Collections.Generic;
using MDPro3.BattleSpirits.Core;

namespace MDPro3.Duel
{
    // Each session owns a separate rules state, also during replay reconstruction.
    internal sealed class BattleSpiritsEngine : IDuelEngine
    {
        private readonly BattleMatch match;
        public BattleSpiritsEngine(BattleMatch match) => this.match = match ?? throw new ArgumentNullException(nameof(match));
        public MatchState State => match.State;
        public int DecisionPlayerIndex => match.DecisionPlayerIndex;
        public IReadOnlyList<BattleEvent> LastEvents => match.LastEvents;
        public IReadOnlyList<string> Log => match.Log;
        public BattleSnapshot GetSnapshot(int seat) => match.GetSnapshot(seat);
        public IReadOnlyList<BattleCommand> GetLegalCommands(int seat) => match.GetLegalCommands(seat);
        public bool TryExecute(int seat, BattleCommand command, out string error) => match.TryExecute(seat, command, out error);
    }
}
