using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace RotK.Engine
{
    /// <summary>Commands as JSON with a "type" field: used for replays now and for network messages later.</summary>
    public static class CommandJson
    {
        static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter() },
        });

        static readonly Dictionary<string, Type> Types = new[]
        {
            typeof(StartGame), typeof(RollDie), typeof(ChooseEscape), typeof(DeclineEscape),
            typeof(PlayFruitCancel), typeof(DeclineFruitCancel), typeof(TimeUp),
        }.ToDictionary(t => t.Name);

        public static JObject ToJObject(Command c)
        {
            var o = JObject.FromObject(c, Serializer);
            o.AddFirst(new JProperty("type", c.GetType().Name));
            return o;
        }

        public static Command FromJObject(JObject o)
        {
            var name = (string?)o["type"] ?? throw new InvalidDataException("Command has no type.");
            if (!Types.TryGetValue(name, out var t)) throw new InvalidDataException($"Unknown command type '{name}'.");
            var copy = (JObject)o.DeepClone();
            copy.Remove("type");
            return (Command)(copy.ToObject(t, Serializer) ?? throw new InvalidDataException("Empty command."));
        }

        public static string Serialize(IEnumerable<Command> commands) =>
            new JArray(commands.Select(ToJObject)).ToString(Formatting.Indented);

        public static List<Command> Deserialize(string json) =>
            JArray.Parse(json).Cast<JObject>().Select(FromJObject).ToList();
    }
}
