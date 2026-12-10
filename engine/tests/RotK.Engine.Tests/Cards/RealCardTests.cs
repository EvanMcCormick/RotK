using System.IO;
using System.Linq;
using RotK.Engine.Board;
using RotK.Engine.Cards;
using Xunit;

namespace RotK.Engine.Tests.Cards
{
    public class RealCardTests
    {
        static string Read(string name) => File.ReadAllText(RepoPaths.Data("cards", name));
        static CardSet Load() => CardLoader.FromJson(Read("activity.json"), Read("scripture.json"), Read("fruit.json"), Read("crowns.json"));

        static string ArtRoot => Path.Combine(RepoPaths.Root, "game", "Assets", "_Project", "Art", "Cards", "Original");

        [Fact]
        public void ActivityDeckHas79CardsOrExplainsWhy()
        {
            var deck = Load().Activity;
            Assert.True(deck.Cards.Count == 79 || deck.CountNotes.Any(n => n.StartsWith("Activity:")),
                $"Activity deck has {deck.Cards.Count} cards; the board margin says 79 (78 + Rapture).");
        }

        [Fact] public void ExactlyOneRaptureCard() =>
            Assert.Single(Load().Activity.Cards, c => c.Effects.Any(e => e.Type == EffectType.Rapture));

        [Fact] public void ScriptureDeckHas72Cards() => Assert.Equal(72, Load().Scripture.Cards.Count);

        [Fact] public void FruitDeckHas54Cards() => Assert.Equal(54, Load().Fruit.Cards.Count);

        [Fact]
        public void EveryCrownTypeHasACard() =>
            Assert.Equal(System.Enum.GetValues(typeof(CrownType)).Cast<CrownType>().OrderBy(c => c),
                         Load().Crowns.Cards.Select(c => c.Crown).OrderBy(c => c));

        [Fact]
        public void IdsAreUnique()
        {
            var s = Load();
            var ids = s.Activity.Cards.Select(c => c.Id).Concat(s.Scripture.Cards.Select(c => c.Id))
                .Concat(s.Fruit.Cards.Select(c => c.Id)).Concat(s.Crowns.Cards.Select(c => c.Id)).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
        }

        [Fact]
        public void EveryFruitCancelsAnActivityCardThatExists()
        {
            var s = Load();
            var titles = s.Activity.Cards.SelectMany(c => c.AlsoKnownAs.Append(c.Title)).Select(t => t.ToLowerInvariant()).ToHashSet();
            var missing = s.Fruit.Cards.SelectMany(f => f.Cancels).Distinct().Where(t => !titles.Contains(t.ToLowerInvariant())).ToList();
            Assert.Empty(missing);
        }

        [Fact]
        public void EveryImageExists()
        {
            var s = Load();
            var images = s.Activity.Cards.Select(c => c.Image).Concat(s.Scripture.Cards.Select(c => c.Image))
                .Concat(s.Fruit.Cards.Select(c => c.Image)).Concat(s.Crowns.Cards.Select(c => c.Image));
            Assert.Empty(images.Where(i => !File.Exists(Path.Combine(ArtRoot, i))));
        }

        [Fact]
        public void InstantEscapeCardsAreKept() =>
            Assert.All(Load().Activity.Cards.Where(c => c.Effects.Any(e => e.Type == EffectType.InstantEscape)), c => Assert.True(c.Keep, c.Id));
    }
}
