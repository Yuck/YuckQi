namespace YuckQi.Data.Sql.Dapper.Schema.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ReadOnlyAttribute(Boolean isReadOnly) : Attribute
{
    public Boolean IsReadOnly { get; } = isReadOnly;
}
