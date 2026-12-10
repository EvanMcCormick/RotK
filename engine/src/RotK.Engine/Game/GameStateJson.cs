using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace RotK.Engine
{
    public static class GameStateJson
    {
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter() },
            MissingMemberHandling = MissingMemberHandling.Error,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        public static string Serialize(GameState state) => JsonConvert.SerializeObject(state, Settings);

        public static GameState Deserialize(string json) =>
            JsonConvert.DeserializeObject<GameState>(json, Settings) ?? throw new InvalidDataException("Empty game state.");

        /// <summary>SHA-256 of the serialised state, as lowercase hex. Equal hashes mean identical games.</summary>
        public static string Hash(GameState state)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Serialize(state)));
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
