namespace YuckQi.Domain.Validation.Abstract.Interfaces;

public interface IResult
{
    IReadOnlyCollection<ResultDetail> Detail { get; }
    Boolean IsValid { get; }
}

public interface IResult<out T> : IResult
{
    T? Content { get; }
}
