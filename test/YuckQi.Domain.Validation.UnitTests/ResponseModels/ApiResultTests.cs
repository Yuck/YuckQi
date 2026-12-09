using System.Text.Json;
using System.Text.Json.Serialization;
using NUnit.Framework;
using YuckQi.Domain.Validation.Extensions;
using YuckQi.Domain.Validation.JsonConverters;
using YuckQi.Domain.Validation.ResponseModels;

namespace YuckQi.Domain.Validation.UnitTests.ResponseModels;

public class ApiResultTests
{
    [Test]
    public void Result_CanBeDeserialized_ToApiResult()
    {
        var message = "a test message";
        var code = "a test code";
        var property = "property";
        var type = ResultType.Warning;
        var detail = new ResultDetail(message, code, property, type);
        var content = "this is some test content";
        var result = new Result<String>(content, [detail]);
        var options = new JsonSerializerOptions { Converters = { new ResultCodeJsonConverter(), new ResultMessageJsonConverter() } };
        var json = JsonSerializer.Serialize(result, options);
        var response = JsonSerializer.Deserialize<ApiResult<String>>(json, options);

        Assert.That(response, Is.Not.Null);
        Assert.That(response?.Content, Is.Not.Null);
        Assert.That(response?.Content, Is.EqualTo(content));
        Assert.That(response?.Detail, Is.Not.Null);
        Assert.That(response?.Detail, Is.Not.Empty);
        Assert.That(response?.Detail, Has.Count.EqualTo(1));
        Assert.That(response?.Detail, Has.Exactly(1).Matches<ApiResultDetail>(t => t?.Message == message));
        Assert.That(response?.Detail, Has.Exactly(1).Matches<ApiResultDetail>(t => t?.Code == code));
        Assert.That(response?.Detail, Has.Exactly(1).Matches<ApiResultDetail>(t => t?.Property == property));
        Assert.That(response?.Detail, Has.Exactly(1).Matches<ApiResultDetail>(t => t?.Type == type));
    }

    [Test]
    public void ApiResult_NewInstance_HasEmptyDetail()
    {
        var result = new ApiResult();

        Assert.That(result.Detail, Is.Not.Null);
        Assert.That(result.Detail, Is.Empty);
    }

    [Test]
    public void ApiResult_Generic_Content_HasMatchingValue()
    {
        var content = 42;
        var result = new ApiResult<Int32> { Content = content };

        Assert.That(result.Content, Is.EqualTo(content));
    }

    [Test]
    public void ApiResult_Generic_DefaultContent_IsDefault()
    {
        var result = new ApiResult<String>();

        Assert.That(result.Content, Is.Null);
    }

    [Test]
    public void ApiResult_IsValid_WhenDetailIsEmptyOrNull_IsTrue()
    {
        Assert.That(new ApiResult().IsValid, Is.True);
        Assert.That(new ApiResult { Detail = null! }.IsValid, Is.True);
    }

    [TestCase(ResultType.Error, false)]
    [TestCase(ResultType.Unknown, false)]
    [TestCase(ResultType.Warning, true)]
    public void ApiResult_IsValid_WhenDetailHasType_MatchesResult(ResultType type, Boolean expected)
    {
        var result = new Result([new ResultDetail("message", "code", "property", type)]);
        var response = new ApiResult { Detail = [new ApiResultDetail { Type = ResultType.Warning }, new ApiResultDetail { Type = type }] };

        Assert.That(response.IsValid, Is.EqualTo(expected));
        Assert.That(result.IsValid, Is.EqualTo(expected));
    }

    [Test]
    public void ApiResult_WhenUnmappedMembersAreDisallowed_ReadsSerializedResult()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow }.AddResultJsonConverters();
        var json = JsonSerializer.Serialize(Result<String>.Failure(new ResultDetail("message", "code")), options);

        var response = JsonSerializer.Deserialize<ApiResult<String>>(json, options);

        Assert.That(response?.IsValid, Is.False);
        Assert.That(response?.Detail, Has.Count.EqualTo(1));
    }

    [Test]
    public void ApiResult_Equality_IsBasedOnDetail()
    {
        var a = new ApiResult();
        var b = new ApiResult();

        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
    }

    [Test]
    public void ApiResult_WithEqualDetailInDifferentCollections_IsEqual()
    {
        var a = new ApiResult { Detail = [new ApiResultDetail { Code = "code", Message = "msg", Property = "prop", Type = ResultType.Error }] };
        var b = new ApiResult { Detail = new List<ApiResultDetail> { new () { Code = "code", Message = "msg", Property = "prop", Type = ResultType.Error } } };

        Assert.That(a, Is.EqualTo(b));
        Assert.That(a == b, Is.True);
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
    }

    [Test]
    public void ApiResult_WithDifferentDetail_IsNotEqual()
    {
        var a = new ApiResult { Detail = [new ApiResultDetail { Code = "code" }] };
        var b = new ApiResult { Detail = [new ApiResultDetail { Code = "other" }] };

        Assert.That(a, Is.Not.EqualTo(b));
        Assert.That(a != b, Is.True);
    }

    [Test]
    public void ApiResult_WithNullDetail_IsEqualOnlyToNullDetail()
    {
        var a = new ApiResult { Detail = null! };
        var b = new ApiResult { Detail = null! };
        var c = new ApiResult();

        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        Assert.That(a, Is.Not.EqualTo(c));
        Assert.That(c, Is.Not.EqualTo(a));
    }

    [Test]
    public void ApiResult_AndGenericApiResult_WithEqualDetail_AreNotEqual()
    {
        var a = new ApiResult { Detail = [new ApiResultDetail { Code = "code" }] };
        var b = new ApiResult<String> { Detail = [new ApiResultDetail { Code = "code" }] };

        Assert.That(a, Is.Not.EqualTo(b));
        Assert.That(b, Is.Not.EqualTo(a));
    }

    [Test]
    public void ApiResult_Generic_WithEqualContentAndDetail_IsEqual()
    {
        var a = new ApiResult<String> { Content = "content", Detail = [new ApiResultDetail { Code = "code" }] };
        var b = new ApiResult<String> { Content = "content", Detail = new List<ApiResultDetail> { new () { Code = "code" } } };

        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
    }

    [Test]
    public void ApiResult_Generic_WithDifferentContent_IsNotEqual()
    {
        var a = new ApiResult<String> { Content = "content", Detail = [new ApiResultDetail { Code = "code" }] };
        var b = new ApiResult<String> { Content = "other", Detail = [new ApiResultDetail { Code = "code" }] };

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void ApiResult_Generic_Equality_IsBasedOnContent()
    {
        var a = new ApiResult<Int32> { Content = 1 };
        var b = new ApiResult<Int32> { Content = 1 };

        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
    }

    [Test]
    public void ApiResult_WithExpression_CopiesDetail()
    {
        var original = new ApiResult();
        var copy = original with { };

        Assert.That(copy.Detail, Is.EqualTo(original.Detail));
    }

    [Test]
    public void ApiResult_Generic_WithExpression_CopiesContent()
    {
        var original = new ApiResult<Int32> { Content = 42 };
        var copy = original with { Content = 99 };

        Assert.That(copy.Content, Is.EqualTo(99));
    }

    [Test]
    public void ApiResult_ToString_IsNotEmpty()
    {
        var result = new ApiResult();

        Assert.That(result.ToString(), Is.Not.Empty);
    }

    [Test]
    public void ApiResult_Generic_ToString_IsNotEmpty()
    {
        var result = new ApiResult<Int32> { Content = 5 };

        Assert.That(result.ToString(), Is.Not.Empty);
    }
}
