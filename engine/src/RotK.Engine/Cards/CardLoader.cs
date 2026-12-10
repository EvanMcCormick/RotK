using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace RotK.Engine.Cards
{
    public static class CardLoader
    {
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter { AllowIntegerValues = false } },
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        public static CardDeck<T> Deck<T>(string json) where T : CardBase =>
            JsonConvert.DeserializeObject<CardDeck<T>>(json, Settings)
            ?? throw new InvalidDataException("Card JSON was empty.");

        public static CardSet FromJson(string activity, string scripture, string fruit, string crowns) => new CardSet
        {
            Activity = Deck<ActivityCard>(activity),
            Scripture = Deck<ScriptureCard>(scripture),
            Fruit = Deck<FruitCard>(fruit),
            Crowns = Deck<CrownCard>(crowns),
        };
    }
}
