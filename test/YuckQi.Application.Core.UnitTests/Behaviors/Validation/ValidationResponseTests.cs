using NUnit.Framework;
using YuckQi.Application.Core.Behaviors.Validation;
using YuckQi.Domain.Validation;

namespace YuckQi.Application.Core.UnitTests.Behaviors.Validation;

public class ValidationResponseTests
{
    [Test]
    public void Equals_WithDifferentResults_IsFalse()
    {
        var first = new ValidationResponse { ValidationResults = [CreateResult("a")] };
        var second = new ValidationResponse { ValidationResults = [CreateResult("b")] };

        Assert.That(first, Is.Not.EqualTo(second));
    }

    [Test]
    public void Equals_WithNullResults_ComparesOnlyWithNull()
    {
        var first = new ValidationResponse { ValidationResults = null! };
        var second = new ValidationResponse { ValidationResults = null! };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(second));
            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
            Assert.That(first, Is.Not.EqualTo(new ValidationResponse()));
        }
    }

    [Test]
    public void Equals_WithSameResultsInDifferentCollections_IsTrue()
    {
        var first = new ValidationResponse { ValidationResults = new List<Result> { CreateResult("a") } };
        var second = new ValidationResponse { ValidationResults = new[] { CreateResult("a") } };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(second));
            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        }
    }

    [Test]
    public void EqualsOfT_WithDifferentValue_IsFalse()
    {
        var first = new ValidationResponse<String> { Value = "a" };
        var second = new ValidationResponse<String> { Value = "b" };

        Assert.That(first, Is.Not.EqualTo(second));
    }

    [Test]
    public void EqualsOfT_WithSameValueAndResults_IsTrue()
    {
        var first = new ValidationResponse<String> { ValidationResults = new List<Result> { CreateResult("a") }, Value = "a" };
        var second = new ValidationResponse<String> { ValidationResults = new[] { CreateResult("a") }, Value = "a" };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(second));
            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        }
    }

    private static Result CreateResult(String message)
    {
        return new Result([new ResultDetail(message)]);
    }
}
