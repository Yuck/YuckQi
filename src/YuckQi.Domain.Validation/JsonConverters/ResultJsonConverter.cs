using System.Text.Json;
using YuckQi.Domain.Validation.JsonConverters.Abstract;

namespace YuckQi.Domain.Validation.JsonConverters;

public class ResultJsonConverter : ResultJsonConverterBase<Result>
{
    public override Result Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        EnsureTokenType(ref reader, JsonTokenType.StartObject, typeToConvert);

        var names = CreatePropertyNames(options);
        var detail = default(IReadOnlyCollection<ResultDetail>);

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = ReadName(ref reader, names, typeToConvert);

            reader.Read();

            if (IsName(options, name, nameof(Result.Detail)))
                detail = ReadDetailCollection(ref reader, options);
            else if (IsName(options, name, nameof(Result.IsValid)))
                reader.Skip();
            else
                SkipUnmapped(ref reader, options, name, typeToConvert);
        }

        return new Result(detail);
    }

    public override void Write(Utf8JsonWriter writer, Result value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        WriteDetailAndIsValid(writer, value, options);

        writer.WriteEndObject();
    }
}

public class ResultJsonConverter<T> : ResultJsonConverterBase<Result<T>>
{
    public override Result<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        EnsureTokenType(ref reader, JsonTokenType.StartObject, typeToConvert);

        var names = CreatePropertyNames(options);
        var content = default(T);
        var detail = default(IReadOnlyCollection<ResultDetail>);

        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = ReadName(ref reader, names, typeToConvert);

            reader.Read();

            if (IsName(options, name, nameof(Result<T>.Content)))
                content = ReadValue<T>(ref reader, options);
            else if (IsName(options, name, nameof(Result<T>.Detail)))
                detail = ReadDetailCollection(ref reader, options);
            else if (IsName(options, name, nameof(Result<T>.IsValid)))
                reader.Skip();
            else
                SkipUnmapped(ref reader, options, name, typeToConvert);
        }

        return new Result<T>(content, detail);
    }

    public override void Write(Utf8JsonWriter writer, Result<T> value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        WriteValue(writer, options, nameof(Result<T>.Content), value.Content);

        WriteDetailAndIsValid(writer, value, options);

        writer.WriteEndObject();
    }
}
