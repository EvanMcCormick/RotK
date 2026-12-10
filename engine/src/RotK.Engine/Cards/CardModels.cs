using System.Collections.Generic;
using RotK.Engine.Board;

namespace RotK.Engine.Cards
{
    /// <summary>Card effect types. See docs/rules/RULES.md, "Card effect types".</summary>
    public enum EffectType
    {
        Move, MoveAll, MoveRolled, MoveTo, LoseTurns, ExtraTurn,
        DrawFruit, DrawScripture, GiveScripture, GiveFruit, LoseScripture, LoseFruit,
        InstantEscape, Rapture,
        /// <summary>Move back to the nearest Temptation Sidetrack behind the drawer and go down it.</summary>
        BackToSidetrack,
        /// <summary>Move <c>spaces</c> only if the drawer holds a Fruit card of type <c>fruit</c>.</summary>
        MoveIfHoldsFruit,
        /// <summary>Move <c>spaces</c> for each child the player has (set per player at game setup, D5).</summary>
        MovePerChild,
    }

    public enum Who { Self, Left, Right, All, PlayersWithNoScripture, PlayersWithNoFruit }

    public enum FruitType { Love, Joy, Peace, Longsuffering, Gentleness, Goodness, Faith, Meekness, Temperance }

    public sealed class CardEffect
    {
        public EffectType Type { get; set; }
        public int? Spaces { get; set; }
        public int? Multiplier { get; set; }
        public int? Turns { get; set; }
        public Who? Who { get; set; }
        public Who? To { get; set; }
        /// <summary>"All" or a number, as written on the card.</summary>
        public string? Count { get; set; }
        /// <summary>Limits who an all-player effect applies to, e.g. "PathOfLife".</summary>
        public string? Scope { get; set; }
        public string? SpaceId { get; set; }
        public FruitType? Fruit { get; set; }
        /// <summary>For BackToSidetrack: the player may not hand in Scripture cards to get out.</summary>
        public bool NoScripture { get; set; }

        public bool CountIsAll => Count == "All";
        public int CountNumber => int.TryParse(Count, out var n) ? n : 0;
    }

    /// <summary>Fields shared by every transcribed card. One entry per physical card.</summary>
    public abstract class CardBase
    {
        public string Id { get; set; } = "";
        /// <summary>Path of the original scan under Art/Cards/Original/.</summary>
        public string Image { get; set; } = "";
        public int? Page { get; set; }
        public string Number { get; set; } = "";
        /// <summary>True if words on the card were crossed out and rewritten; the final wording is used.</summary>
        public bool Edited { get; set; }
        /// <summary>True if any word is a best reading, marked "[?]" in the text.</summary>
        public bool Uncertain { get; set; }
        public string Note { get; set; } = "";
    }

    public sealed class ActivityCard : CardBase
    {
        public string Title { get; set; } = "";
        /// <summary>Other names Fruit cards use for this card (e.g. "Lack of Prayer" for the Prayer card).</summary>
        public List<string> AlsoKnownAs { get; set; } = new List<string>();
        public string Text { get; set; } = "";
        public string Instruction { get; set; } = "";
        public int Stars { get; set; }
        /// <summary>The player keeps the card in hand (e.g. an Instant Means of Escape).</summary>
        public bool Keep { get; set; }
        public List<CardEffect> Effects { get; set; } = new List<CardEffect>();
        /// <summary>Set when the instruction cannot be expressed as effects yet; the card then only awards stars.</summary>
        public string? Todo { get; set; }
    }

    public sealed class ScriptureCard : CardBase
    {
        public string Heading { get; set; } = "";
        public string Text { get; set; } = "";
        public string Reference { get; set; } = "";
        public bool KjvChecked { get; set; }
    }

    public sealed class FruitCard : CardBase
    {
        public string Code { get; set; } = "";
        public FruitType Fruit { get; set; }
        public string Text { get; set; } = "";
        /// <summary>Titles of the activity cards this fruit cancels (e.g. "Hate"), as written on the card.</summary>
        public List<string> Cancels { get; set; } = new List<string>();
        public string RealFruit { get; set; } = "";
    }

    public sealed class CrownCard : CardBase
    {
        public CrownType Crown { get; set; }
        public int Stars { get; set; }
        public string Verse { get; set; } = "";
        public string Reference { get; set; } = "";
    }

    public sealed class SkippedPage
    {
        public int? Page { get; set; }
        public string Image { get; set; } = "";
        public string Reason { get; set; } = "";
    }

    public sealed class CardDeck<T> where T : CardBase
    {
        public string Deck { get; set; } = "";
        public List<T> Cards { get; set; } = new List<T>();
        public List<SkippedPage> SkippedPages { get; set; } = new List<SkippedPage>();
        public List<string> CountNotes { get; set; } = new List<string>();
    }

    public sealed class CardSet
    {
        public CardDeck<ActivityCard> Activity { get; set; } = new CardDeck<ActivityCard>();
        public CardDeck<ScriptureCard> Scripture { get; set; } = new CardDeck<ScriptureCard>();
        public CardDeck<FruitCard> Fruit { get; set; } = new CardDeck<FruitCard>();
        public CardDeck<CrownCard> Crowns { get; set; } = new CardDeck<CrownCard>();
    }
}
