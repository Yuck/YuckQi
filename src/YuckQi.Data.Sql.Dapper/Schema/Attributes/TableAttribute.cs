namespace YuckQi.Data.Sql.Dapper.Schema.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class TableAttribute(String name) : Attribute
{
    public String Name { get; } = name;

    public String? Schema { get; set; }
}
