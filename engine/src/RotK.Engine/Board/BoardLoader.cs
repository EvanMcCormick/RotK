using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace RotK.Engine.Board
{
    public static class BoardLoader
    {
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter() },
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        public static BoardDefinition FromJson(string json) =>
            JsonConvert.DeserializeObject<BoardDefinition>(json, Settings)
            ?? throw new InvalidDataException("Board JSON was empty.");
    }
}
