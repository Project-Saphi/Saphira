using System.Text.Json;
using System.Text.Json.Serialization;

namespace Saphira.Saphi.Api.Json;

/// <summary>
/// Reads a <c>Dictionary&lt;string, T&gt;</c> that PHP may have written as <c>[]</c>: <c>json_encode</c> turns an empty
/// associative array into an empty JSON array, so any map in a response can arrive that way when it has no entries.
/// </summary>
public class PhpDictionaryConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType
        && typeToConvert.GetGenericTypeDefinition() == typeof(Dictionary<,>)
        && typeToConvert.GetGenericArguments()[0] == typeof(string);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var valueType = typeToConvert.GetGenericArguments()[1];
        return (JsonConverter)Activator.CreateInstance(typeof(PhpDictionaryConverter<>).MakeGenericType(valueType))!;
    }

    private class PhpDictionaryConverter<TValue> : JsonConverter<Dictionary<string, TValue>>
    {
        public override Dictionary<string, TValue>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.StartArray)
            {
                reader.Read();

                if (reader.TokenType != JsonTokenType.EndArray)
                {
                    throw new JsonException($"Expected an object or an empty array for a map of {typeof(TValue).Name}, got a non-empty array.");
                }

                return [];
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected an object for a map of {typeof(TValue).Name}, got {reader.TokenType}.");
            }

            var result = new Dictionary<string, TValue>();

            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var key = reader.GetString()!;
                reader.Read();
                result[key] = JsonSerializer.Deserialize<TValue>(ref reader, options)!;
            }

            return result;
        }

        public override void Write(Utf8JsonWriter writer, Dictionary<string, TValue> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();

            foreach (var (key, item) in value)
            {
                writer.WritePropertyName(key);
                JsonSerializer.Serialize(writer, item, options);
            }

            writer.WriteEndObject();
        }
    }
}
