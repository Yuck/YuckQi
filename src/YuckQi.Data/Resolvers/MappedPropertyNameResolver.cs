using System.Linq.Expressions;
using YuckQi.Data.Extensions;
using YuckQi.Data.Resolvers.Abstract;
using YuckQi.Data.Resolvers.Abstract.Interfaces;

namespace YuckQi.Data.Resolvers;

public sealed class MappedPropertyNameResolver(IPropertyNameResolver inner, IReadOnlyDictionary<String, String> overrides) : PropertyNameResolverBase
{
    public override String Resolve(String path)
    {
        if (overrides.TryGetValue(path, out var value))
            return value;

        for (var i = path.LastIndexOf('.'); i > 0; i = path.LastIndexOf('.', i - 1))
        {
            if (overrides.TryGetValue(path[..i], out var prefix))
                return $"{prefix}{path[i..]}";
        }

        return inner.Resolve(path);
    }

    public override PropertyNameResolverBase WithMapping<TDomainEntity, TPersistenceModel>(Expression<Func<TDomainEntity, Object>> from, Expression<Func<TPersistenceModel, Object>> to)
    {
        var comparer = overrides is Dictionary<String, String> dictionary ? dictionary.Comparer : null;
        var mappings = new Dictionary<String, String>(overrides, comparer) { [from.GetPath()] = to.GetPath() };

        return new MappedPropertyNameResolver(inner, mappings);
    }
}
