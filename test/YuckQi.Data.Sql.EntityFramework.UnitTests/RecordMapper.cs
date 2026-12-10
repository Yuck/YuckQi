using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal class RecordMapper : IMapper
{
    public Object Map(Object source, Object destination, Type sourceType, Type destinationType)
    {
        throw new NotSupportedException();
    }

    public Object Map(Object source, Type sourceType, Type destinationType)
    {
        throw new NotSupportedException();
    }

    public TDestination Map<TDestination>(Object source)
    {
        var result = source switch
        {
            Customer customer => (Object) ToRecord(customer),
            CustomerRecord record => ToEntity(record),
            Tag tag => ToRecord(tag),
            TagRecord record => ToEntity(record),
            _ => throw new NotSupportedException()
        };

        return (TDestination) result;
    }

    public Object Map<TSource>(TSource source, Type destinationType)
    {
        throw new NotSupportedException();
    }

    public TDestination Map<TSource, TDestination>(TSource source, TDestination destination)
    {
        throw new NotSupportedException();
    }

    public TDestination Map<TSource, TDestination>(TSource source)
    {
        throw new NotSupportedException();
    }

    public Object MapOrNull(Object? source, Object destination, Type sourceType, Type destinationType)
    {
        throw new NotSupportedException();
    }

    public Object? MapOrNull(Object? source, Type sourceType, Type destinationType)
    {
        throw new NotSupportedException();
    }

    public TDestination? MapOrNull<TDestination>(Object? source) where TDestination : class
    {
        throw new NotSupportedException();
    }

    public Object? MapOrNull<TSource>(TSource? source, Type destinationType)
    {
        throw new NotSupportedException();
    }

    public TDestination MapOrNull<TSource, TDestination>(TSource? source, TDestination destination) where TSource : class where TDestination : class
    {
        throw new NotSupportedException();
    }

    public TDestination? MapOrNull<TSource, TDestination>(TSource? source) where TSource : class where TDestination : class
    {
        throw new NotSupportedException();
    }

    private static Customer ToEntity(CustomerRecord record)
    {
        return new Customer { City = record.Address?.City ?? String.Empty, CreationMoment = record.CreationMoment, Identifier = record.Id, Name = record.Name, RevisionMoment = record.RevisionMoment, Version = record.Version };
    }

    private static Tag ToEntity(TagRecord record)
    {
        return new Tag { Identifier = new TagKey(record.Id), Name = record.Name };
    }

    private static CustomerRecord ToRecord(Customer customer)
    {
        return new CustomerRecord { Address = customer.City.Length > 0 ? new CustomerAddress { City = customer.City } : null, CreationMoment = customer.CreationMoment, Id = customer.Identifier, Name = customer.Name, RevisionMoment = customer.RevisionMoment, Version = customer.Version };
    }

    private static TagRecord ToRecord(Tag tag)
    {
        return new TagRecord { Id = tag.Identifier.Value, Name = tag.Name };
    }
}
