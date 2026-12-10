using System.Linq;
using RotK.Engine.Cards;

namespace RotK.Engine.Bots
{
    /// <summary>A computer player. <see cref="Choose"/> always returns one of <c>game.LegalCommands(player)</c>.</summary>
    public interface IBot
    {
        Command Choose(Game game, int player);
    }

    /// <summary>Picks uniformly among the legal commands, with its own random source.</summary>
    public sealed class EasyBot : IBot
    {
        readonly Rng _rng;
        public EasyBot(ulong seed) { _rng = new Rng(seed); }

        public Command Choose(Game game, int player)
        {
            var legal = game.LegalCommands(player);
            return legal[_rng.Next(0, legal.Count)];
        }
    }

    /// <summary>
    /// Plays sensibly: escapes a Path of Sin with Scripture first; escapes a Temptation Sidetrack with an
    /// Instant Escape card, then a Fruit card, then Scripture; cancels Activity cards that cost moves, turns or cards.
    /// </summary>
    public sealed class NormalBot : IBot
    {
        public Command Choose(Game game, int player)
        {
            var legal = game.LegalCommands(player);
            var d = game.State.Decision;
            if (d == null || d.Player != player) return legal[0];

            if (d.Kind == DecisionKind.Escape)
            {
                var order = d.DetourKind == DetourKind.PathOfSin
                    ? new[] { EscapeKind.ScriptureTrio, EscapeKind.InstantEscapeCard }
                    : new[] { EscapeKind.InstantEscapeCard, EscapeKind.Fruit, EscapeKind.ScriptureTrio };
                foreach (var kind in order)
                {
                    var pick = legal.OfType<ChooseEscape>().FirstOrDefault(c => c.Kind == kind);
                    if (pick != null) return pick;
                }
                return new DeclineEscape(player);
            }

            var card = game.Activity(d.ActivityCardId!);
            bool costly = card.Effects.Any(e =>
                (e.Type == EffectType.Move || e.Type == EffectType.MoveAll) && (e.Spaces ?? 0) < 0
                || e.Type == EffectType.LoseTurns || e.Type == EffectType.BackToSidetrack
                || e.Type == EffectType.LoseScripture || e.Type == EffectType.LoseFruit
                || e.Type == EffectType.GiveScripture || e.Type == EffectType.GiveFruit);
            return costly ? legal.OfType<PlayFruitCancel>().First() : (Command)new DeclineFruitCancel(player);
        }
    }
}
