using System.Collections.Generic;

namespace RotK.Engine
{
    public abstract record Command(int PlayerIndex);

    public sealed record PlayerSetup(string Name, bool IsBot, int Children = 0);

    /// <summary>Seats are listed clockwise.</summary>
    public sealed record StartGame(int PlayerIndex, ulong Seed, IReadOnlyList<PlayerSetup> Players) : Command(PlayerIndex);

    public sealed record RollDie(int PlayerIndex) : Command(PlayerIndex);

    public sealed record ChooseEscape(int PlayerIndex, EscapeKind Kind, string? CardId = null) : Command(PlayerIndex);

    public sealed record DeclineEscape(int PlayerIndex) : Command(PlayerIndex);

    public sealed record PlayFruitCancel(int PlayerIndex, string FruitId) : Command(PlayerIndex);

    public sealed record DeclineFruitCancel(int PlayerIndex) : Command(PlayerIndex);

    /// <summary>Sent by the host when the end timer runs out (R12.4).</summary>
    public sealed record TimeUp(int PlayerIndex) : Command(PlayerIndex);
}
