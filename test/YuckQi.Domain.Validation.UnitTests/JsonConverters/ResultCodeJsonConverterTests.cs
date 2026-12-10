using System.Text.Json;
using NUnit.Framework;
using YuckQi.Domain.Validation.JsonConverters;

namespace YuckQi.Domain.Validation.UnitTests.JsonConverters;

public class ResultCodeJsonConverterTests
{
    private readonly JsonSerializerOptions _options = new () { Converters = { new ResultCodeJsonConverter() } };

    public record Example(ResultCode A);

    public record NullableExample(ResultCode? A);

    [Test]
    public void ResultCode_CanDeserialize_FromJson()
    {
        var value = Guid.NewGuid();
        var json = $"{{\"A\":\"{value}\"}}";
        var example = JsonSerializer.Deserialize<Example>(json, _options);

        Assert.That(example, Is.Not.Null);
        Assert.That(example, Is.EqualTo(new Example(new ResultCode($"{value}"))));
    }

    [Test]
    public void ResultCode_CanSerialize_ToJson()
    {
        var value = Guid.NewGuid();
        var example = new Example(new ResultCode($"{value}"));
        var json = JsonSerializer.Serialize(example, _options);

        Assert.That(json, Is.Not.Null);
        Assert.That(json, Is.EqualTo($"{{\"A\":\"{value}\"}}"));
    }

    [Test]
    public void ResultCode_CanRoundTripNull_ToJson()
    {
        var example = new NullableExample(null);
        var json = JsonSerializer.Serialize(example, _options);
        var copy = JsonSerializer.Deserialize<NullableExample>(json, _options);

        Assert.That(json, Is.EqualTo("{\"A\":null}"));
        Assert.That(copy, Is.EqualTo(example));
    }

    [Test]
    public void ResultCode_AsDictionaryKey_CanRoundTrip()
    {
        var original = new Dictionary<ResultCode, Int32> { [new ResultCode("a")] = 1, [new ResultCode("b")] = 2 };
        var json = JsonSerializer.Serialize(original, _options);
        var copy = JsonSerializer.Deserialize<Dictionary<ResultCode, Int32>>(json, _options);

        Assert.That(json, Is.EqualTo("{\"a\":1,\"b\":2}"));
        Assert.That(copy, Is.EqualTo(original));
    }
}
