using Raven.Client.Documents.Session;

namespace YuckQi.Data.DocumentDb.RavenDb.Internal;

internal sealed record DocumentField(String Name, OrderingType Ordering, String? IdentifierPrefix = null)
{
    public const String IdentifierName = "id()";

    private static readonly IdentifierConverter Converter = new ();

    public Boolean IsIdentifier => Name == IdentifierName;

    public Object? ToValue(Object? value)
    {
        if (! IsIdentifier || value is null)
            return value;

        var text = Converter.ToText(value);

        return Converter.IsText(value.GetType()) ? text : IdentifierPrefix + text;
    }
}
