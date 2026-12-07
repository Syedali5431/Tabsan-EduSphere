using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tabsan.EduSphere.API.Services;

/// <summary>
/// Requests may name an enum value ("Present") or give its number (1). Answers keep the number, as clients expect it.
/// Without this a name made the whole request unreadable ("The request field is required").
/// </summary>
public sealed class EnumNameOrNumberConverter : JsonConverterFactory
{
    public override bool CanConvert(Type type) => type.IsEnum;

    public override JsonConverter CreateConverter(Type type, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(type))!;

    private sealed class Converter<T> : JsonConverter<T> where T : struct, Enum
    {
        public override T Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var number)) return (T)Enum.ToObject(typeof(T), number);
            if (reader.TokenType == JsonTokenType.String && Enum.TryParse<T>(reader.GetString(), ignoreCase: true, out var value)) return value;
            throw new JsonException($"This is not a value of {typeof(T).Name}.");
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteNumberValue(Convert.ToInt64(value));
    }
}
