using YuckQi.Application.Core.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Validation;

namespace YuckQi.Application.Core.Behaviors.Validation;

public sealed record ValidationResponse : IHasValidationResults
{
    public IReadOnlyCollection<Result> ValidationResults { get; set; } = [];

    public Boolean Equals(ValidationResponse? other)
    {
        if (ReferenceEquals(this, other))
            return true;
        if (other is null)
            return false;
        if (ValidationResults is null || other.ValidationResults is null)
            return ReferenceEquals(ValidationResults, other.ValidationResults);

        return ValidationResults.SequenceEqual(other.ValidationResults);
    }

    public override Int32 GetHashCode()
    {
        if (ValidationResults is null)
            return 0;

        return HashCode.Combine(ValidationResults.Count);
    }
}

public sealed record ValidationResponse<T> : IHasValidationResults
{
    public IReadOnlyCollection<Result> ValidationResults { get; set; } = [];
    public T? Value { get; set; }

    public Boolean Equals(ValidationResponse<T>? other)
    {
        if (ReferenceEquals(this, other))
            return true;
        if (other is null)
            return false;
        if (! EqualityComparer<T?>.Default.Equals(Value, other.Value))
            return false;
        if (ValidationResults is null || other.ValidationResults is null)
            return ReferenceEquals(ValidationResults, other.ValidationResults);

        return ValidationResults.SequenceEqual(other.ValidationResults);
    }

    public override Int32 GetHashCode()
    {
        if (ValidationResults is null)
            return HashCode.Combine(Value);

        return HashCode.Combine(Value, ValidationResults.Count);
    }
}
