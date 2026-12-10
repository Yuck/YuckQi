using System.Text.Json;
using YuckQi.Domain.Validation.JsonConverters.Abstract;

namespace YuckQi.Domain.Validation.JsonConverters;

public class ResultDetailJsonConverter : ResultJsonConverterBase<ResultDetail>
{
    public override ResultDetail Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return ReadDetail(ref reader, options);
    }

    public override void Write(Utf8JsonWriter writer, ResultDetail value, JsonSerializerOptions options)
    {
        WriteDetail(writer, value, options);
    }
}
