using System.Collections.Generic;
using System.Linq;
using RotK.Engine.Board;
using RotK.Engine.Cards;

namespace RotK.Engine
{
    public sealed partial class Game
    {
        /// <summary>Moves a player; positive is forward. If <paramref name="resolve"/>, the space they stop on is resolved (R6.2).</summary>
        void Move(int player, int spaces, bool resolve)
        {
            if (spaces > 0) MoveForward(player, spaces, resolve);
            else if (spaces < 0) MoveBackward(player, -spaces, resolve);
        }

        void MoveForward(int pi, int n, bool resolve)
        {
            var p = State.Players[pi];
            if (p.InHeaven) return;
            var path = new List<string>();
            var after = new List<GameEvent>();

            if (p.Detour != null)
            {
                var route = Routes.DetourRoute(p.Detour.EntranceId);
                int target = p.Detour.Step + n;
                if (target < route.Count)
                {
                    for (int i = p.Detour.Step + 1; i <= target; i++) path.Add(route[i]);
                    p.Detour.Step = target;
                    p.SpaceId = route[target];
                    Emit(new TokenMoved(pi, path));
                    CheckInstantEscapeSpace(pi);
                    return;
                }
                // R8.3: back at the entrance; any remaining steps carry on along the main path.
                for (int i = p.Detour.Step + 1; i < route.Count; i++) path.Add(route[i]);
                path.Add(p.Detour.EntranceId);
                n = target - route.Count;
                p.SpaceId = p.Detour.EntranceId;
                p.Detour = null;
                after.Add(new DetourEnded(pi, "Completed"));
                if (n == 0)
                {
                    Emit(new TokenMoved(pi, path));
                    foreach (var e in after) Emit(e);
                    return; // returning to the entrance does not trigger it again
                }
            }

            int from = p.PathIndex, to = from + n;
            if (to > Routes.HeavenIndex)
            {
                // R12.3: Heaven needs an exact count; the token waits where it is.
                if (path.Count > 0) Emit(new TokenMoved(pi, path));
                foreach (var e in after) Emit(e);
                Emit(new MoveBlocked(pi, "ExactRollForHeaven"));
                return;
            }
            for (int i = from + 1; i <= to; i++)
            {
                var id = Routes.MainPath[i];
                path.Add(id);
                var s = Board.Get(id);
                if (s.Type == SpaceType.Crown && s.Crown != null && !p.Crowns.Contains(s.Crown.Value))
                {
                    p.Crowns.Add(s.Crown.Value); // R5.1, R3.2
                    after.Add(new CrownAwarded(pi, s.Crown.Value));
                }
                if (s.Type == SpaceType.PromotedToGlory && !p.Promoted)
                {
                    p.Promoted = true; // R12.2
                    after.Add(new PromotedToGlory(pi));
                }
            }
            p.PathIndex = to;
            p.SpaceId = Routes.MainPath[to];
            Emit(new TokenMoved(pi, path));
            foreach (var e in after) Emit(e);

            if (to == Routes.HeavenIndex) { EnterHeaven(pi); return; }
            if (resolve) PushFront(new PendingTask { Kind = TaskKind.ResolveLanding, Player = pi });
        }

        void MoveBackward(int pi, int n, bool resolve)
        {
            var p = State.Players[pi];
            if (p.InHeaven) return;
            if (p.Promoted) { Emit(new MoveBlocked(pi, "PromotedToGlory")); return; } // R12.2
            var path = new List<string>();
            if (p.Detour != null)
            {
                var route = Routes.DetourRoute(p.Detour.EntranceId);
                int target = System.Math.Max(-1, p.Detour.Step - n); // [I] never further back than the entrance
                for (int i = p.Detour.Step - 1; i >= target; i--) path.Add(i < 0 ? p.Detour.EntranceId : route[i]);
                p.Detour.Step = target;
                p.SpaceId = target < 0 ? p.Detour.EntranceId : route[target];
                if (path.Count > 0) Emit(new TokenMoved(pi, path));
                CheckInstantEscapeSpace(pi);
                return;
            }
            int from = p.PathIndex, to = System.Math.Max(0, from - n); // R3.5: never behind Gospel Road
            if (to == from) { Emit(new MoveBlocked(pi, "StartOfBoard")); return; }
            for (int i = from - 1; i >= to; i--) path.Add(Routes.MainPath[i]);
            p.PathIndex = to;
            p.SpaceId = Routes.MainPath[to];
            Emit(new TokenMoved(pi, path)); // R3.5: crowns already received are kept
            if (resolve) PushFront(new PendingTask { Kind = TaskKind.ResolveLanding, Player = pi });
        }

        /// <summary>R8.4: stopping on an Instant Escape space in a lane returns the token to the entrance at once.</summary>
        void CheckInstantEscapeSpace(int pi)
        {
            var p = State.Players[pi];
            if (p.Detour == null || p.Detour.Step < 0) return;
            if (Board.Get(p.SpaceId).Type != SpaceType.InstantEscape) return;
            var entrance = p.Detour.EntranceId;
            p.Detour = null;
            p.SpaceId = entrance;
            Emit(new TokenMoved(pi, new[] { entrance }));
            Emit(new DetourEnded(pi, "InstantEscapeSpace"));
        }

        void EnterHeaven(int pi)
        {
            var p = State.Players[pi];
            p.InHeaven = true;
            p.Detour = null;
            Emit(new EnteredHeaven(pi));
            if (State.TimerMinutes == null)
            {
                // R12.4: odd gives 5 more minutes, even gives 10.
                int v = State.Rng.RollDie();
                State.TimerMinutes = v % 2 == 1 ? 5 : 10;
                Emit(new EndTimerStarted(State.TimerMinutes.Value, v));
            }
        }

        /// <summary>R9.0: a card sends the player back to the nearest sidetrack behind them, which becomes a Path of Sin.</summary>
        void BackToSidetrack(int pi, bool noScripture)
        {
            var p = State.Players[pi];
            if (p.InHeaven || p.Detour != null) return;
            if (p.Promoted) { Emit(new MoveBlocked(pi, "PromotedToGlory")); return; } // R12.2
            int idx = -1;
            for (int i = p.PathIndex - 1; i >= 0; i--)
                if (Board.Get(Routes.MainPath[i]).Type == SpaceType.TemptationSidetrack) { idx = i; break; }
            if (idx < 0) { Emit(new MoveBlocked(pi, "NoSidetrackBehind")); return; }
            var path = new List<string>();
            for (int i = p.PathIndex - 1; i >= idx; i--) path.Add(Routes.MainPath[i]);
            p.PathIndex = idx;
            p.SpaceId = Routes.MainPath[idx];
            Emit(new TokenMoved(pi, path));
            OfferEscape(pi, DetourKind.PathOfSin, p.SpaceId, noScripture);
        }

        /// <summary>R8.1 / R9.2: offer the escapes the player can actually use, or start the trip.</summary>
        void OfferEscape(int pi, DetourKind kind, string entranceId, bool noScripture)
        {
            var p = State.Players[pi];
            var options = new List<EscapeOption>();
            if (p.Scripture.Count >= 3 && !noScripture) options.Add(new EscapeOption { Kind = EscapeKind.ScriptureTrio }); // R7.2
            var instant = p.KeptActivity.FirstOrDefault(id => Activity(id).Effects.Any(e => e.Type == EffectType.InstantEscape));
            if (instant != null) options.Add(new EscapeOption { Kind = EscapeKind.InstantEscapeCard, CardId = instant }); // R8.1d
            if (kind == DetourKind.TemptationSidetrack) // R8.1e, R10.3: Temperance; never for a Path of Sin (R9.2)
            {
                var temperance = p.Fruit.FirstOrDefault(id => Fruit(id).Fruit == FruitType.Temperance);
                if (temperance != null) options.Add(new EscapeOption { Kind = EscapeKind.Fruit, CardId = temperance });
            }
            if (options.Count == 0) { StartDetour(pi, kind, entranceId, noScripture); return; }
            State.Decision = new Decision
            {
                Kind = DecisionKind.Escape, Player = pi, EntranceId = entranceId, DetourKind = kind, NoScripture = noScripture, Escapes = options,
            };
        }

        void UseEscape(Decision d, ChooseEscape c)
        {
            var p = State.Players[d.Player];
            switch (c.Kind)
            {
                case EscapeKind.ScriptureTrio: // R7.2: three cards to the bottom of the deck
                    foreach (var id in p.Scripture.Take(3).ToList())
                    {
                        p.Scripture.Remove(id);
                        State.ScriptureDeck.Add(id);
                        Emit(new CardReturned(d.Player, "Scripture", id));
                    }
                    break;
                case EscapeKind.InstantEscapeCard:
                    p.KeptActivity.Remove(c.CardId!);
                    State.ActivityDiscard.Add(c.CardId!);
                    Emit(new CardReturned(d.Player, "Activity", c.CardId!));
                    break;
                case EscapeKind.Fruit:
                    p.Fruit.Remove(c.CardId!);
                    State.FruitDeck.Add(c.CardId!);
                    Emit(new CardReturned(d.Player, "Fruit", c.CardId!));
                    break;
            }
            Emit(new DetourEnded(d.Player, c.Kind.ToString())); // R7.3: the player stays where they are
        }

        void StartDetour(int pi, DetourKind kind, string entranceId, bool noScripture)
        {
            var p = State.Players[pi];
            p.Detour = new Detour { EntranceId = entranceId, Kind = kind, Step = -1, NoScripture = noScripture };
            p.SpaceId = entranceId;
            Emit(new DetourStarted(pi, kind, entranceId));
        }
    }
}
