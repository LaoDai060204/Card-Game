using System.Linq;

namespace MDPro3.CoreDuel
{
    internal static class CoreDuelBot
    {
        public static void Act(CoreDuelMatch match, int player)
        {
            var own = match.Sides[player];
            var foe = match.Sides[1 - player];
            if (match.Phase == DuelPhase.Battle)
            {
                var ready = own.Field.Where(piece => match.CanAttack(player, piece))
                    .OrderByDescending(piece => piece.Power).ToArray();
                foreach (var unit in ready)
                {
                    if (match.CanTarget(player, null))
                    {
                        match.TryAttack(player, unit, null);
                        return;
                    }
                    var target = foe.Field.Where(piece => match.CanTarget(player, piece) && piece.Power <= unit.Power)
                        .OrderByDescending(piece => piece.Power).FirstOrDefault();
                    if (target == null)
                        continue;
                    match.TryAttack(player, unit, target);
                    return;
                }
            }
            else
            {
                var playable = own.Hand.Where(piece => match.CanPlay(player, piece))
                    .Where(piece => piece.Card.Effect != CardEffect.Scorch
                        || foe.Field.Any(target => target.Card.Type == CardType.Unit && target.Power <= piece.Card.Amount))
                    .OrderByDescending(piece => piece.Card.Type == CardType.Unit ? 10 + piece.Card.Power : 2)
                    .FirstOrDefault();
                if (playable != null)
                {
                    match.TryPlay(player, playable);
                    return;
                }
                var champion = own.Hand.Where(piece => piece.Card.Type == CardType.Unit && piece.Card.Cost >= 7)
                    .OrderByDescending(piece => piece.Card.Power).FirstOrDefault();
                var reserve = champion == null ? 0 : match.Price(player, champion.Card) + 1;
                var recyclable = own.Field.Where(piece => piece.Card.Type == CardType.Unit
                    && piece.Card.Power < 6 && match.CanRecycle(player, piece)
                    && reserve > 0 && own.Reserve + piece.Cores >= reserve)
                    .OrderBy(piece => piece.Power).FirstOrDefault();
                if (recyclable != null)
                {
                    match.TryRecycle(player, recyclable);
                    return;
                }
                if (champion != null)
                {
                    match.TryAdvance(player);
                    return;
                }
                var upgrade = own.Field.Where(piece => match.CanChangeRank(player, piece, true))
                    .OrderByDescending(piece => piece.Card.RankPower).FirstOrDefault();
                if (upgrade != null)
                {
                    match.TryChangeRank(player, upgrade, true);
                    return;
                }
            }
            match.TryAdvance(player);
        }
    }
}
