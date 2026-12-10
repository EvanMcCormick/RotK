using System;
using System.Collections.Generic;
using System.Linq;
using RotK.Engine.Board;
using RotK.Engine.Cards;

namespace RotK.Engine
{
    public sealed partial class Game
    {
        void Execute(PendingTask t)
        {
            switch (t.Kind)
            {
                case TaskKind.Move: Move(t.Player, t.Spaces, t.Resolve); break;
                case TaskKind.ResolveLanding: ResolveLanding(t.Player); break;
                case TaskKind.ApplyActivity: ApplyActivity(t.Player, t.CardId!); break;
                case TaskKind.ApplyEffect: ApplyEffect(t.Player, t.CardId!, t.EffectIndex); break;
            }
        }

        /// <summary>What happens on the space a player stops on.</summary>
        void ResolveLanding(int pi)
        {
            var p = State.Players[pi];
            if (p.InHeaven || p.Detour != null) return;
            var s = Board.Get(p.SpaceId);
            switch (s.Type)
            {
                case SpaceType.Activity: DrawActivity(pi); break;                       // R6.1
                case SpaceType.Scripture: DrawScriptureCard(pi); break;                 // R7.1
                case SpaceType.Fruit: DrawFruitCard(pi); break;                         // R10.1
                case SpaceType.BonusPoints:                                              // R4.1
                    if (s.Stars is int stars && stars > 0) AwardStars(pi, stars, "Bonus:" + s.Id);
                    break;
                case SpaceType.TemptationSidetrack:                                      // R8.1
                    OfferEscape(pi, DetourKind.TemptationSidetrack, s.Id, noScripture: false);
                    break;
            }
        }

        void AwardStars(int pi, int amount, string reason)
        {
            var p = State.Players[pi];
            if (!p.Righteous || amount <= 0) return; // R3.3
            p.Stars += amount;                        // R4.3: stars are never taken away
            Emit(new StarsAwarded(pi, amount, reason));
        }

        // ---------- Drawing ----------

        string? TakeActivity()
        {
            if (State.ActivityDeck.Count == 0)
            {
                if (State.ActivityDiscard.Count == 0) return null;
                // R6.5 [I]: when the deck runs out, the discard pile is shuffled into a new deck.
                State.ActivityDeck = State.ActivityDiscard.ToList();
                State.ActivityDiscard.Clear();
                State.Rng.Shuffle(State.ActivityDeck);
                Emit(new DeckReshuffled("Activity"));
            }
            var id = State.ActivityDeck[0];
            State.ActivityDeck.RemoveAt(0);
            return id;
        }

        void DrawActivity(int pi)
        {
            var id = TakeActivity();
            if (id == null) return;
            Emit(new CardDrawn(pi, "Activity", id));
            var card = Activity(id);
            if (card.Effects.Any(e => e.Type == EffectType.Rapture)) // R6.4, R11.1
            {
                Emit(new RaptureDrawn(pi));
                State.ActivityDiscard.Add(id);
                EndGame("Rapture");
                return;
            }
            // R10.2: a drawer holding a Fruit card that names this card may cancel it.
            var cancelling = State.Players[pi].Fruit.Where(f => Cancels(Fruit(f), card)).ToList();
            if (cancelling.Count > 0)
            {
                State.Decision = new Decision { Kind = DecisionKind.FruitCancel, Player = pi, ActivityCardId = id, FruitIds = cancelling };
                return;
            }
            PushFront(new PendingTask { Kind = TaskKind.ApplyActivity, Player = pi, CardId = id });
        }

        static bool Cancels(FruitCard fruit, ActivityCard card) =>
            fruit.Cancels.Any(t => string.Equals(t, card.Title, StringComparison.OrdinalIgnoreCase)
                                || card.AlsoKnownAs.Any(a => string.Equals(t, a, StringComparison.OrdinalIgnoreCase)));

        void ApplyActivity(int pi, string id)
        {
            var card = Activity(id);
            var p = State.Players[pi];
            AwardStars(pi, card.Stars, "Activity:" + id); // R4.2
            if (card.Keep && p.Righteous)                 // R6.3, R3.4
            {
                p.KeptActivity.Add(id);
                Emit(new CardKept(pi, id));
            }
            else State.ActivityDiscard.Add(id);
            var tasks = Enumerable.Range(0, card.Effects.Count)
                .Select(i => new PendingTask { Kind = TaskKind.ApplyEffect, Player = pi, CardId = id, EffectIndex = i }).ToArray();
            PushFront(tasks);
        }

        void DrawScriptureCard(int pi)
        {
            if (State.ScriptureDeck.Count == 0) return;
            var id = State.ScriptureDeck[0];
            State.ScriptureDeck.RemoveAt(0);
            Emit(new CardDrawn(pi, "Scripture", id));
            var p = State.Players[pi];
            if (p.Righteous) { p.Scripture.Add(id); Emit(new CardKept(pi, id)); } // R7.1
            else { State.ScriptureDeck.Add(id); Emit(new CardReturned(pi, "Scripture", id)); } // R3.4
        }

        void DrawFruitCard(int pi)
        {
            if (State.FruitDeck.Count == 0) return;
            var id = State.FruitDeck[0];
            State.FruitDeck.RemoveAt(0);
            Emit(new CardDrawn(pi, "Fruit", id));
            var p = State.Players[pi];
            if (p.Righteous) { p.Fruit.Add(id); Emit(new CardKept(pi, id)); } // R10.1
            else { State.FruitDeck.Add(id); Emit(new CardReturned(pi, "Fruit", id)); } // R3.4
        }

        // ---------- Card effects (RULES.md, "Card effect types") ----------

        void ApplyEffect(int pi, string cardId, int index)
        {
            var e = Activity(cardId).Effects[index];
            var p = State.Players[pi];
            switch (e.Type)
            {
                case EffectType.Move:
                    Move(pi, e.Spaces ?? 0, resolve: true);
                    break;
                case EffectType.MoveAll:
                    {
                        // R6.2: clockwise from the drawer's left, ending with the drawer; each resolves where they land.
                        var order = Enumerable.Range(1, State.Players.Count).Select(k => (pi + k) % State.Players.Count);
                        var tasks = order.Where(q => InScope(q, e.Scope))
                            .Select(q => new PendingTask { Kind = TaskKind.Move, Player = q, Spaces = e.Spaces ?? 0 }).ToArray();
                        PushFront(tasks);
                        break;
                    }
                case EffectType.MoveRolled:
                    {
                        int v = State.Rng.RollDie();
                        Emit(new DieRolled(pi, v));
                        Move(pi, v * (e.Multiplier ?? 1), resolve: true);
                        break;
                    }
                case EffectType.MoveTo:
                    if (e.SpaceId != null && Routes.OnMainPath(e.SpaceId) && !p.InHeaven && p.Detour == null)
                    {
                        int delta = Routes.IndexOf(e.SpaceId) - p.PathIndex;
                        Move(pi, delta, resolve: true);
                    }
                    break;
                case EffectType.LoseTurns:
                    p.MissTurns += e.Turns ?? 1;
                    Emit(new TurnsLost(pi, e.Turns ?? 1));
                    break;
                case EffectType.ExtraTurn:
                    State.ExtraTurn = true;
                    break;
                case EffectType.DrawFruit:
                    foreach (var q in Recipients(pi, e.Who ?? Who.Self)) DrawFruitCard(q);
                    break;
                case EffectType.DrawScripture:
                    foreach (var q in Recipients(pi, e.Who ?? Who.Self)) DrawScriptureCard(q);
                    break;
                case EffectType.GiveScripture:
                    Give(pi, e.To ?? Who.Left, e, p.Scripture, "Scripture", State.ScriptureDeck, q => State.Players[q].Scripture);
                    break;
                case EffectType.GiveFruit:
                    Give(pi, e.To ?? Who.Left, e, p.Fruit, "Fruit", State.FruitDeck, q => State.Players[q].Fruit);
                    break;
                case EffectType.LoseScripture:
                    Lose(pi, e, p.Scripture, "Scripture", State.ScriptureDeck);
                    break;
                case EffectType.LoseFruit:
                    Lose(pi, e, p.Fruit, "Fruit", State.FruitDeck);
                    break;
                case EffectType.BackToSidetrack:
                    BackToSidetrack(pi, e.NoScripture);
                    break;
                case EffectType.MoveIfHoldsFruit:
                    if (e.Fruit != null && p.Fruit.Any(f => Fruit(f).Fruit == e.Fruit.Value)) Move(pi, e.Spaces ?? 0, resolve: true);
                    break;
                case EffectType.MovePerChild:
                    if (p.Children > 0) Move(pi, p.Children * (e.Spaces ?? 0), resolve: true); // D5
                    break;
                case EffectType.InstantEscape: // held in hand (R6.3); used when escaping (R8.1d)
                case EffectType.Rapture:       // handled when drawn
                    break;
            }
        }

        bool InScope(int q, string? scope)
        {
            var p = State.Players[q];
            if (p.InHeaven) return false;
            if (scope == "PathOfLife") return p.Righteous && p.Detour == null;
            return true;
        }

        IEnumerable<int> Recipients(int pi, Who who)
        {
            IEnumerable<int> all = Enumerable.Range(0, State.Players.Count).Where(q => !State.Players[q].InHeaven);
            switch (who)
            {
                case Who.Self: return new[] { pi };
                case Who.Left: return new[] { LeftOf(pi) };
                case Who.Right: return new[] { RightOf(pi) };
                case Who.All: return all;
                case Who.PlayersWithNoScripture: return all.Where(q => State.Players[q].Scripture.Count == 0).ToList();
                case Who.PlayersWithNoFruit: return all.Where(q => State.Players[q].Fruit.Count == 0).ToList();
                default: return Array.Empty<int>();
            }
        }

        void Give(int pi, Who to, CardEffect e, List<string> hand, string deck, List<string> deckList, Func<int, List<string>> handOf)
        {
            var target = to == Who.Right ? RightOf(pi) : LeftOf(pi);
            var cards = (e.CountIsAll ? hand : hand.Take(Math.Max(0, e.CountNumber))).ToList();
            foreach (var id in cards)
            {
                hand.Remove(id);
                if (State.Players[target].Righteous) { handOf(target).Add(id); Emit(new CardGiven(pi, target, deck, id)); }
                else { deckList.Add(id); Emit(new CardReturned(pi, deck, id)); } // R3.4
            }
        }

        void Lose(int pi, CardEffect e, List<string> hand, string deck, List<string> deckList)
        {
            var cards = (e.CountIsAll ? hand : hand.Take(Math.Max(0, e.CountNumber))).ToList();
            foreach (var id in cards)
            {
                hand.Remove(id);
                deckList.Add(id);
                Emit(new CardReturned(pi, deck, id));
            }
        }

        // ---------- End of the game and scoring (R11, R13, R14) ----------

        void EndGame(string reason)
        {
            State.Phase = Phase.GameOver;
            State.Pending.Clear();
            State.Decision = null;
            State.EndReason = reason;
            bool rapture = reason == "Rapture";
            var crownStars = Cards.Crowns.Cards.ToDictionary(c => c.Crown, c => c.Stars);
            var allFruits = Enum.GetValues(typeof(FruitType)).Cast<FruitType>().ToList();

            State.Scores = State.Players.Select((p, i) =>
            {
                var s = new PlayerScore { Player = i, Stars = p.Stars };
                if (rapture && p.Detour?.Kind == DetourKind.PathOfSin) { s.Lost = true; return s; } // R11.2
                bool sidetracked = rapture && p.Detour?.Kind == DetourKind.TemptationSidetrack;   // R11.3
                var crowns = sidetracked ? p.Crowns.Where(c => c == CrownType.Righteousness) : p.Crowns;
                s.CrownStars = crowns.Sum(c => crownStars.TryGetValue(c, out var v) ? v : 100); // R14.1, R4.4
                if (!sidetracked)
                {
                    s.CardBonus = 5 * (p.Scripture.Count + p.Fruit.Count); // R14.2
                    var held = p.Fruit.Select(f => Fruit(f).Fruit).ToHashSet();
                    if (allFruits.All(held.Contains)) s.AllFruitBonus = 150; // R14.3
                }
                s.Total = s.Stars + s.CrownStars + s.CardBonus + s.AllFruitBonus;
                return s;
            }).ToList();

            // R14.4: the highest total wins; ties are settled by rolling the die.
            var tieRolls = new List<int>();
            var contenders = State.Scores.Where(s => !s.Lost).ToList();
            int? winner = null;
            if (contenders.Count > 0)
            {
                int best = contenders.Max(s => s.Total);
                var tied = contenders.Where(s => s.Total == best).Select(s => s.Player).ToList();
                while (tied.Count > 1)
                {
                    var rolls = tied.ToDictionary(t => t, t => State.Rng.RollDie());
                    tieRolls.AddRange(rolls.Values);
                    int top = rolls.Values.Max();
                    tied = tied.Where(t => rolls[t] == top).ToList();
                }
                winner = tied[0];
            }
            State.Winner = winner;
            Emit(new GameEnded(reason, State.Scores, winner, tieRolls));
        }
    }
}
