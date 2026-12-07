using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Internal;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Handlers.Read.Abstract;

public abstract class HandlerBase<TDomainEntity>(IMapper? mapper = null) : HandlerBase<TDomainEntity, TDomainEntity>(mapper);

public abstract class HandlerBase<TDomainEntity, TData>(IMapper? mapper = null)
{
    protected IMapper? Mapper { get; } = mapper;

    protected virtual TDomainEntity? MapToEntity(TData? data)
    {
        return DataMapper.Default.MapToTarget<TData, TDomainEntity>(data, Mapper);
    }

    protected virtual IReadOnlyCollection<TDomainEntity> MapToEntityCollection(IEnumerable<TData>? data)
    {
        return DataMapper.Default.MapToTargetCollection<TData, TDomainEntity>(data, Mapper);
    }

    private protected static void ThrowIfEmptyOrInvalid(IReadOnlyCollection<FilterCriteria> parameters)
    {
        ThrowIfInvalid(parameters);

        if (parameters.Count == 0)
            throw new ArgumentException("At least one filter is required. To get every entity, call GetList with only a scope.", nameof(parameters));
    }

    private protected static void ThrowIfInvalid(IReadOnlyCollection<FilterCriteria> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var index = 0;

        foreach (var parameter in parameters)
        {
            if (parameter is null)
                throw new ArgumentException($"The filter at index {index} is null.", nameof(parameters));

            if (parameter.Operation == FilterOperation.Unknown)
                throw new ArgumentException($"The filter on '{parameter.FieldName}' does not specify a {nameof(FilterOperation)}.", nameof(parameters));

            index++;
        }
    }
}
