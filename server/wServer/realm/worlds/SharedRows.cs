using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace wServer.realm.worlds
{
    internal sealed class SharedRows : JsonConverter
    {
        private const int Small = 4096;
        private static readonly object[] boxes = MakeBoxes();
        private readonly Dictionary<string, string> strings = new Dictionary<string, string>(StringComparer.Ordinal);

        private static object[] MakeBoxes()
        {
            var b = new object[2 * Small + 1];
            for (int i = 0; i < b.Length; i++) b[i] = (long)(i - Small);
            return b;
        }

        public static JsonSerializerSettings Settings()
        {
            return new JsonSerializerSettings { Converters = { new SharedRows() } };
        }

        public override bool CanConvert(Type objectType) { return objectType == typeof(object[][]); }

        public override bool CanWrite { get { return false; } }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) { throw new NotSupportedException(); }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            if (reader.TokenType != JsonToken.StartArray) throw new JsonSerializationException("object[][]: an array was expected");
            var rows = new List<object[]>();
            var row = new List<object>();
            while (reader.Read() && reader.TokenType != JsonToken.EndArray)
            {
                if (reader.TokenType == JsonToken.Null) { rows.Add(null); continue; }
                if (reader.TokenType != JsonToken.StartArray) throw new JsonSerializationException("object[][]: a row was expected");
                row.Clear();
                while (reader.Read() && reader.TokenType != JsonToken.EndArray)
                    row.Add(Value(reader));
                rows.Add(row.ToArray());
            }
            return rows.ToArray();
        }

        private object Value(JsonReader reader)
        {
            switch (reader.TokenType)
            {
                case JsonToken.Integer:
                    if (reader.Value is long l && l >= -Small && l <= Small) return boxes[l + Small];
                    return reader.Value;
                case JsonToken.String:
                    var s = (string)reader.Value;
                    string shared;
                    if (strings.TryGetValue(s, out shared)) return shared;
                    strings[s] = s;
                    return s;
                case JsonToken.StartArray:
                case JsonToken.StartObject:
                    return JToken.ReadFrom(reader);
                default:
                    return reader.Value;
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
