using System;
using System.Collections.Generic;
using System.Linq;

namespace MDPro3.CoreDuel
{
    internal enum DuelPhase { Deploy, Battle, Reinforce, Finished }

    internal sealed class DuelPiece
    {
        public readonly int Id;
        public readonly DuelCard Card;
        public int Cores { get; internal set; }
        public bool Exhausted { get; internal set; }

        public DuelPiece(int id, DuelCard card)
        {
            Id = id;
            Card = card;
        }

        public bool Ranked => Cores >= 2;
        public int Power => Ranked ? Card.RankPower : Card.Power;
    }

    internal sealed class DuelSide
    {
        internal readonly List<DuelPiece> Deck = new();
        internal readonly List<DuelPiece> Hand = new();
        internal readonly List<DuelPiece> Field = new();
        internal readonly List<DuelPiece> Discard = new();
        public int Life { get; internal set; } = CoreDuelMatch.StartingLife;
        public int Reserve { get; internal set; } = 3;
        public int Spent { get; internal set; }
        public readonly Faction Faction;

        public DuelSide(Faction faction)
        {
            Faction = faction;
        }

        public int CoreTotal => Reserve + Spent + Field.Sum(piece => piece.Cores);
    }

    internal sealed class CoreDuelMatch
    {
        public const int StartingLife = 14;
        public const int FieldLimit = 6;
        public const int HandLimit = 7;
        public const int CoreLimit = 12;
        public readonly DuelSide[] Sides;
        public int Active { get; private set; }
        public int Turn { get; private set; } = 1;
        public DuelPhase Phase { get; private set; } = DuelPhase.Deploy;
        public int Winner { get; private set; } = -1;
        public string LastAction { get; private set; } = "Choose a card to play.";
        public event Action<DuelCard> UnitDeployed;

        public CoreDuelMatch(Faction player, Faction rival, int seed, IReadOnlyList<DuelCard> customDeck = null)
        {
            Sides = new[] { new DuelSide(player), new DuelSide(rival) };
            var rng = new Random(seed);
            var id = 0;
            foreach (var side in Sides)
            {
                var cards = side == Sides[0] && IsValidDeck(side.Faction, customDeck)
                    ? customDeck : DuelDecks.Create(side.Faction);
                foreach (var card in cards)
                    side.Deck.Add(new DuelPiece(++id, card));
                for (var i = side.Deck.Count - 1; i > 0; i--)
                {
                    var j = rng.Next(i + 1);
                    var value = side.Deck[i];
                    side.Deck[i] = side.Deck[j];
                    side.Deck[j] = value;
                }
                Draw(side, 4);
            }
        }

        public static bool IsValidDeck(Faction faction, IReadOnlyList<DuelCard> cards)
        {
            if (cards == null || cards.Count != DuelDecks.Size)
                return false;
            var catalogue = DuelDecks.Catalogue(faction);
            return cards.All(catalogue.Contains)
                && cards.GroupBy(card => card).All(group => group.Count() <= DuelDecks.CopyLimit);
        }

        public int Price(int player, DuelCard card)
        {
            if (card.Type != CardType.Unit)
                return card.Cost;
            var discount = Sides[player].Field.Count(piece =>
                piece.Card.Type == CardType.Structure && piece.Card.Faction == card.Faction);
            return Math.Max(0, card.Cost - Math.Min(discount, 2));
        }

        public bool CanPlay(int player, DuelPiece piece)
        {
            if (!IsPlanning(player) || piece == null || !Sides[player].Hand.Contains(piece))
                return false;
            var side = Sides[player];
            var card = piece.Card;
            if (card.Type != CardType.Spell && side.Field.Count >= FieldLimit)
                return false;
            var required = Price(player, card) + (card.Type == CardType.Unit ? 1 : 0);
            return side.Reserve >= required;
        }

        public bool TryPlay(int player, DuelPiece piece)
        {
            if (!CanPlay(player, piece))
                return false;
            var side = Sides[player];
            var card = piece.Card;
            var price = Price(player, card);
            side.Hand.Remove(piece);
            side.Reserve -= price;
            side.Spent += price;
            if (card.Type == CardType.Spell)
                side.Discard.Add(piece);
            else
            {
                side.Field.Add(piece);
                if (card.Type == CardType.Unit)
                {
                    piece.Cores = 1;
                    side.Reserve--;
                    piece.Exhausted = true;
                }
            }

            LastAction = $"{card.Name} played.";
            ApplyEffect(player, card);
            if (card.Type == CardType.Unit)
                UnitDeployed?.Invoke(card);
            return true;
        }

        public bool CanChangeRank(int player, DuelPiece unit, bool raise)
        {
            if (!IsPlanning(player) || unit == null || !Sides[player].Field.Contains(unit)
                || unit.Card.Type != CardType.Unit)
                return false;
            return raise ? !unit.Ranked && Sides[player].Reserve > 0 : unit.Ranked;
        }

        public bool TryChangeRank(int player, DuelPiece unit, bool raise)
        {
            if (!CanChangeRank(player, unit, raise))
                return false;
            unit.Cores += raise ? 1 : -1;
            Sides[player].Reserve += raise ? -1 : 1;
            LastAction = raise ? $"{unit.Card.Name} reached rank 2." : $"Core returned from {unit.Card.Name}.";
            return true;
        }

        public bool CanRecycle(int player, DuelPiece piece) =>
            IsPlanning(player) && piece != null && Sides[player].Field.Contains(piece);

        public bool TryRecycle(int player, DuelPiece piece)
        {
            if (!CanRecycle(player, piece))
                return false;
            Destroy(Sides[player], piece);
            LastAction = $"{piece.Card.Name} moved to discard.";
            return true;
        }

        public bool CanAttack(int player, DuelPiece unit) =>
            Active == player && Phase == DuelPhase.Battle && unit != null
            && Sides[player].Field.Contains(unit) && unit.Card.Type == CardType.Unit && !unit.Exhausted;

        public bool CanTarget(int player, DuelPiece target)
        {
            var defenders = Sides[1 - player].Field;
            var guarding = defenders.Any(IsGuarding);
            if (target == null)
                return !guarding;
            return defenders.Contains(target) && target.Card.Type == CardType.Unit
                && (!guarding || IsGuarding(target));
        }

        public bool TryAttack(int player, DuelPiece unit, DuelPiece target)
        {
            if (!CanAttack(player, unit) || !CanTarget(player, target))
                return false;

            unit.Exhausted = true;
            var rival = Sides[1 - player];
            if (target == null)
            {
                rival.Life = Math.Max(0, rival.Life - unit.Card.Strike);
                LastAction = $"{unit.Card.Name} dealt {unit.Card.Strike} Life damage.";
                if (rival.Life == 0)
                    End(player);
                return true;
            }
            var attack = unit.Power;
            var defense = target.Power;
            if (attack >= defense)
                Destroy(rival, target);
            if (defense >= attack)
                Destroy(Sides[player], unit);
            LastAction = $"{unit.Card.Name} challenged {target.Card.Name} ({attack * 1000:N0} vs {defense * 1000:N0} BP).";
            return true;
        }

        public bool TryAdvance(int player)
        {
            if (Active != player || Phase == DuelPhase.Finished)
                return false;

            switch (Phase)
            {
                case DuelPhase.Deploy:
                    Phase = DuelPhase.Battle;
                    LastAction = "Choose a ready Unit to attack.";
                    return true;
                case DuelPhase.Battle:
                    Phase = DuelPhase.Reinforce;
                    LastAction = "Play cards or adjust ranks before ending the turn.";
                    return true;
                default:
                    StartTurn(1 - player);
                    return true;
            }
        }

        private bool IsPlanning(int player) =>
            Active == player && (Phase == DuelPhase.Deploy || Phase == DuelPhase.Reinforce);

        private static bool IsGuarding(DuelPiece piece) =>
            piece.Card.Type == CardType.Unit && piece.Card.Guard && !piece.Exhausted;

        private void StartTurn(int player)
        {
            Active = player;
            Turn++;
            var side = Sides[player];
            if (side.Deck.Count == 0)
            {
                LastAction = "The deck is empty.";
                End(1 - player);
                return;
            }
            side.Reserve += side.Spent;
            side.Spent = 0;
            if (side.CoreTotal < CoreLimit)
                side.Reserve++;
            foreach (var piece in side.Field)
                piece.Exhausted = false;
            Draw(side, 1);
            Phase = DuelPhase.Deploy;
            LastAction = player == 0 ? "Your turn. Choose a card to play." : "Rival's turn.";
        }

        private static void Draw(DuelSide side, int amount)
        {
            while (amount-- > 0 && side.Deck.Count > 0)
            {
                var last = side.Deck.Count - 1;
                var card = side.Deck[last];
                side.Deck.RemoveAt(last);
                var zone = side.Hand.Count < HandLimit ? side.Hand : side.Discard;
                zone.Add(card);
            }
        }

        private static void Destroy(DuelSide side, DuelPiece piece)
        {
            side.Field.Remove(piece);
            side.Reserve += piece.Cores;
            piece.Cores = 0;
            piece.Exhausted = false;
            side.Discard.Add(piece);
        }

        private void ApplyEffect(int player, DuelCard card)
        {
            var side = Sides[player];
            switch (card.Effect)
            {
                case CardEffect.Draw:
                    Draw(side, card.Amount);
                    break;
                case CardEffect.Mend:
                    side.Life = Math.Min(StartingLife, side.Life + card.Amount);
                    break;
                case CardEffect.Surge:
                    side.Reserve += Math.Min(card.Amount, Math.Max(0, CoreLimit - side.CoreTotal));
                    break;
                case CardEffect.Scorch:
                    var rival = Sides[1 - player];
                    var target = rival.Field.Where(piece => piece.Card.Type == CardType.Unit && piece.Power <= card.Amount)
                        .OrderByDescending(piece => piece.Power).FirstOrDefault();
                    if (target != null)
                    {
                        Destroy(rival, target);
                        LastAction = $"{card.Name} destroyed {target.Card.Name}.";
                    }
                    break;
            }
        }

        private void End(int winner)
        {
            Winner = winner;
            Phase = DuelPhase.Finished;
        }
    }
}
