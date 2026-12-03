namespace YuckQi.Data.Sql.Dapper.Schema.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ColumnAttribute(String name) : Attribute
{
    public String Name { get; } = name;
}
