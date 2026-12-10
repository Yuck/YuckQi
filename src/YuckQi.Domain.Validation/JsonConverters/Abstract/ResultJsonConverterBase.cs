using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace YuckQi.Domain.Validation.JsonConverters.Abstract;

public abstract class ResultJsonConverterBase<TValue> : JsonConverter<TValue>
{
    private protected ResultJsonConverterBase()
    {
    }

    private protected static HashSet<String>? CreatePropertyNames(JsonSerializerOptions options)
    {
        if (options.AllowDuplicateProperties)
            return null;

        return new HashSet<String>(options.PropertyNameCaseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    }

    private protected static void EnsureTokenType(ref Utf8JsonReader reader, JsonTokenType tokenType, Type typeToConvert)
    {
        if (reader.TokenType == tokenType)
            return;

        throw new JsonException($"Expected '{tokenType}' but found '{reader.TokenType}' while reading '{typeToConvert.Name}'.");
    }

    private protected static String GetName(JsonSerializerOptions options, String name)
    {
        if (options.PropertyNamingPolicy is null)
            return name;

        return options.PropertyNamingPolicy.ConvertName(name);
    }

    private protected static Boolean IsName(JsonSerializerOptions options, String? actual, String name)
    {
        var comparison = options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        return String.Equals(actual, GetName(options, name), comparison);
    }

    private protected static ResultDetail ReadDetail(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        EnsureTokenType(ref reader, JsonTokenType.StartObject, typeof(ResultDetail));

        var names = CreatePropertyNames(options);
        var code = default(String?);
        var message = default(String?);
        var property = default(String?);
        var type = ResultType.Unknown;

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = ReadName(ref reader, names, typeof(ResultDetail));

            reader.Read();

            if (IsName(options, name, nameof(ResultDetail.Code)))
                code = ReadValue<String>(ref reader, options);
            else if (IsName(options, name, nameof(ResultDetail.Message)))
                message = ReadValue<String>(ref reader, options);
            else if (IsName(options, name, nameof(ResultDetail.Property)))
                property = ReadValue<String>(ref reader, options);
            else if (IsName(options, name, nameof(ResultDetail.Type)))
                type = ReadValue<ResultType>(ref reader, options);
            else
                SkipUnmapped(ref reader, options, name, typeof(ResultDetail));
        }

        return new ResultDetail(message, code, property, type);
    }

    private protected static IReadOnlyCollection<ResultDetail> ReadDetailCollection(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return [];

        EnsureTokenType(ref reader, JsonTokenType.StartArray, typeof(IReadOnlyCollection<ResultDetail>));

        var detail = new List<ResultDetail>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            detail.Add(ReadDetail(ref reader, options));

        return detail;
    }

    private protected static String? ReadName(ref Utf8JsonReader reader, HashSet<String>? names, Type typeToConvert)
    {
        var name = reader.GetString();
        if (name is null || names is null || names.Add(name))
            return name;

        throw new JsonException($"The JSON property '{name}' appears more than once while reading '{typeToConvert.Name}'.");
    }

    private protected static TProperty? ReadValue<TProperty>(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        return JsonSerializer.Deserialize(ref reader, GetTypeInfo<TProperty>(options));
    }

    private protected static void SkipUnmapped(ref Utf8JsonReader reader, JsonSerializerOptions options, String? name, Type typeToConvert)
    {
        if (options.UnmappedMemberHandling == JsonUnmappedMemberHandling.Disallow)
            throw new JsonException($"The JSON property '{name}' could not be mapped to any member of '{typeToConvert.Name}'.");

        reader.Skip();
    }

    private protected static void WriteDetail(Utf8JsonWriter writer, ResultDetail value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        WriteValue<String?>(writer, options, nameof(ResultDetail.Code), value.Code);
        WriteValue<String?>(writer, options, nameof(ResultDetail.Message), value.Message);
        WriteValue(writer, options, nameof(ResultDetail.Property), value.Property);
        WriteValue(writer, options, nameof(ResultDetail.Type), value.Type);

        writer.WriteEndObject();
    }

    private protected static void WriteDetailAndIsValid(Utf8JsonWriter writer, Result value, JsonSerializerOptions options)
    {
        writer.WritePropertyName(GetName(options, nameof(Result.Detail)));

        WriteDetailCollection(writer, value.Detail, options);

        WriteValue(writer, options, nameof(Result.IsValid), value.IsValid);
    }

    private protected static void WriteDetailCollection(Utf8JsonWriter writer, IReadOnlyCollection<ResultDetail> detail, JsonSerializerOptions options)
    {
        writer.WriteStartArray();

        foreach (var item in detail)
            WriteDetail(writer, item, options);

        writer.WriteEndArray();
    }

    private protected static void WriteValue<TProperty>(Utf8JsonWriter writer, JsonSerializerOptions options, String name, TProperty value)
    {
        if (! ShouldWrite(options, value is null, EqualityComparer<TProperty>.Default.Equals(value, default)))
            return;

        writer.WritePropertyName(GetName(options, name));

        JsonSerializer.Serialize(writer, value, GetTypeInfo<TProperty>(options));
    }

    private static JsonTypeInfo<TProperty> GetTypeInfo<TProperty>(JsonSerializerOptions options)
    {
        return (JsonTypeInfo<TProperty>) options.GetTypeInfo(typeof(TProperty));
    }

    private static Boolean ShouldWrite(JsonSerializerOptions options, Boolean isNull, Boolean isDefault)
    {
        return options.DefaultIgnoreCondition switch
        {
            JsonIgnoreCondition.WhenWritingNull => ! isNull,
            JsonIgnoreCondition.WhenWritingDefault => ! isDefault,
            _ => true
        };
    }
}
