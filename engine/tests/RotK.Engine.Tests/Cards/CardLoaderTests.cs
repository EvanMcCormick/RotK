using Newtonsoft.Json;
using RotK.Engine.Board;
using RotK.Engine.Cards;
using Xunit;

namespace RotK.Engine.Tests.Cards
{
    public class CardLoaderTests
    {
        const string Activity = @"{ ""deck"": ""activity"",
  ""cards"": [
    { ""id"": ""A002"", ""image"": ""activity/activity_002.jpg"", ""number"": ""2"", ""title"": ""Witness"",
      ""text"": ""Your life is an example."", ""instruction"": ""Person on your left may draw a Fruit of the Spirit Card."",
      ""stars"": 10, ""keep"": false, ""effects"": [ { ""type"": ""DrawFruit"", ""who"": ""Left"" } ] },
    { ""id"": ""A006"", ""image"": ""activity/activity_006.jpg"", ""number"": ""6"", ""title"": ""Lack of Faithfulness"",
      ""text"": ""Rain!"", ""instruction"": ""All players go back 3 spaces."", ""stars"": 0,
      ""effects"": [ { ""type"": ""MoveAll"", ""spaces"": -3 } ], ""uncertain"": true, ""note"": ""faded"" },
    { ""id"": ""A001"", ""image"": ""activity/activity_001.jpg"", ""title"": ""Scripture Memorization"",
      ""effects"": [ { ""type"": ""GiveScripture"", ""to"": ""Right"", ""count"": ""All"" } ] } ],
  ""skippedPages"": [ { ""image"": ""activity/activity_097.jpg"", ""reason"": ""card back"" } ] }";

        const string Scripture = @"{ ""deck"": ""scripture"", ""cards"": [
    { ""id"": ""S001"", ""image"": ""scripture/scripture_001.jpg"", ""number"": ""1"", ""heading"": ""Scripture Memorization"",
      ""text"": ""Thy word have I hid in mine heart, that I might not sin against thee."", ""reference"": ""Psalm 119:11"" } ] }";

        const string Fruit = @"{ ""deck"": ""fruit"", ""cards"": [
    { ""id"": ""F1A"", ""image"": ""fruit/fruit_001.jpg"", ""code"": ""1A"", ""fruit"": ""Love"",
      ""text"": ""But the fruit of the Spirit is love..."", ""cancels"": [ ""Hate"" ], ""realFruit"": ""Apple"" } ] }";

        const string Crowns = @"{ ""deck"": ""crowns"", ""cards"": [
    { ""id"": ""C-Life"", ""image"": ""crown/crown_001.jpg"", ""crown"": ""Life"", ""stars"": 100,
      ""verse"": ""Blessed is the man that endureth temptation..."", ""reference"": ""James 1:12"" } ] }";

        [Fact]
        public void LoadsEveryDeck()
        {
            var set = CardLoader.FromJson(Activity, Scripture, Fruit, Crowns);
            Assert.Equal(3, set.Activity.Cards.Count);
            Assert.Single(set.Activity.SkippedPages);
            Assert.Equal("Psalm 119:11", set.Scripture.Cards[0].Reference);
            Assert.Equal(FruitType.Love, set.Fruit.Cards[0].Fruit);
            Assert.Equal(new[] { "Hate" }, set.Fruit.Cards[0].Cancels);
            Assert.Equal(CrownType.Life, set.Crowns.Cards[0].Crown);
        }

        [Fact]
        public void ParsesEffects()
        {
            var a = CardLoader.FromJson(Activity, Scripture, Fruit, Crowns).Activity.Cards;
            Assert.Equal(EffectType.DrawFruit, a[0].Effects[0].Type);
            Assert.Equal(Who.Left, a[0].Effects[0].Who);
            Assert.Equal(-3, a[1].Effects[0].Spaces);
            Assert.True(a[1].Uncertain);
            Assert.True(a[2].Effects[0].CountIsAll);
            Assert.Equal(Who.Right, a[2].Effects[0].To);
        }

        [Fact]
        public void NumericCountParses()
        {
            var json = Activity.Replace(@"""count"": ""All""", @"""count"": 2");
            var e = CardLoader.FromJson(json, Scripture, Fruit, Crowns).Activity.Cards[2].Effects[0];
            Assert.False(e.CountIsAll);
            Assert.Equal(2, e.CountNumber);
        }

        [Fact]
        public void UnknownEffectTypeThrows() =>
            Assert.ThrowsAny<JsonException>(() => CardLoader.FromJson(Activity.Replace("DrawFruit", "Teleport"), Scripture, Fruit, Crowns));

        [Fact]
        public void UnknownPropertyThrows() =>
            Assert.ThrowsAny<JsonException>(() => CardLoader.FromJson(Activity.Replace(@"""keep"": false", @"""kep"": false"), Scripture, Fruit, Crowns));
    }
}
