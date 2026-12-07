using System.Diagnostics.CodeAnalysis;

namespace YuckQi.Domain.Validation;

public record ResultCode
{
    public static readonly ResultCode InvalidRequestDetail = new (nameof(InvalidRequestDetail));
    public static readonly ResultCode NotFound = new (nameof(NotFound));

    private readonly String _code;

    [return: NotNullIfNotNull(nameof(code))]
    public static implicit operator ResultCode?(String? code) => code is null ? null : new ResultCode(code);

    [return: NotNullIfNotNull(nameof(code))]
    public static implicit operator String?(ResultCode? code) => code?._code;

    public ResultCode() : this(Guid.NewGuid().ToString()) { }

    public ResultCode(String code)
    {
        ArgumentNullException.ThrowIfNull(code);

        _code = code;
    }

    public override Int32 GetHashCode() => _code.GetHashCode();

    public override String ToString() => _code;
}
