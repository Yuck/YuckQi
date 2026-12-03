namespace YuckQi.Data.Sql.Dapper.Schema.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class EditableAttribute(Boolean allowEdit) : Attribute
{
    public Boolean AllowEdit { get; } = allowEdit;
}
