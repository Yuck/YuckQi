using MongoDB.Driver;
using YuckQi.Data.DocumentDb.MongoDb.Extensions;
using YuckQi.Data.DocumentDb.MongoDb.Filtering.Extensions;
using YuckQi.Data.DocumentDb.MongoDb.Internal;
using YuckQi.Data.Filtering;
using YuckQi.Data.Handlers.Read.Abstract;
using YuckQi.Data.Sorting;
using YuckQi.Domain.Entities.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Abstract.Interfaces;
using YuckQi.Domain.ValueObjects.Extensions;
using YuckQi.Extensions.Mapping.Abstractions.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.Handlers.Read;

public class SearchHandler<TDomainEntity, TIdentifier, TScope>(String? databaseName = null) : SearchHandler<TDomainEntity, TIdentifier, TScope?, TDomainEntity>(null, databaseName) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?;

public class SearchHandler<TDomainEntity, TIdentifier, TScope, TDocument>(IMapper? mapper = null, String? databaseName = null) : SearchHandlerBase<TDomainEntity, TIdentifier, TScope?, TDocument>(mapper) where TDomainEntity : IDomainEntity<TIdentifier> where TIdentifier : IEquatable<TIdentifier> where TScope : IClientSessionHandle?
{
    private const String IdentifierElementName = "_id";

    private static readonly Type DocumentType = typeof(TDocument);

    protected override Int32 DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        var total = collection.CountDocuments(scope, filter);

        return ToTotalCount(total);
    }

    protected override async Task<Int32> DoCount(IReadOnlyCollection<FilterCriteria> parameters, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        var total = await collection.CountDocumentsAsync(scope, filter, cancellationToken: cancellationToken);

        return ToTotalCount(total);
    }

    protected override IReadOnlyCollection<TDomainEntity> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        var documents = collection.Find(scope, filter)
                                  .Sort(GetSortDefinition(sort))
                                  .Skip(page.GetOffset())
                                  .Limit(page.PageSize)
                                  .ToList();
        var entities = MapToEntityCollection(documents);

        return entities;
    }

    protected override async Task<IReadOnlyCollection<TDomainEntity>> DoSearch(IReadOnlyCollection<FilterCriteria> parameters, IPage page, IReadOnlyList<SortCriteria> sort, TScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var database = scope.Client.GetDatabase(databaseName ?? DocumentType.GetDatabaseName());
        var collection = database.GetCollection<TDocument>(DocumentType.GetCollectionName());
        var filter = parameters.ToFilterDefinition<TDocument>();
        var documents = await collection.Find(scope, filter)
                                        .Sort(GetSortDefinition(sort))
                                        .Skip(page.GetOffset())
                                        .Limit(page.PageSize)
                                        .ToListAsync(cancellationToken);
        var entities = MapToEntityCollection(documents);

        return entities;
    }

    private static SortDefinition<TDocument> GetSortDefinition(IEnumerable<SortCriteria> criteria)
    {
        var builder = Builders<TDocument>.Sort;
        var resolver = new DocumentFieldResolver<TDocument>();
        var fields = criteria.Select(t => (Field: resolver.Resolve(t.Expression), t.Order)).ToList();
        var sorts = fields.Select(t => t.Order == SortOrder.Ascending ? builder.Ascending(t.Field.Path) : builder.Descending(t.Field.Path)).ToList();
        if (fields.All(t => t.Field.ElementPath != IdentifierElementName))
            sorts.Add(builder.Ascending(IdentifierElementName));

        return builder.Combine(sorts);
    }

    private static Int32 ToTotalCount(Int64 total)
    {
        if (total > Int32.MaxValue)
            throw new InvalidOperationException($"The search matched {total} documents, more than the largest total count a page can report ({Int32.MaxValue}).");

        return (Int32) total;
    }
}
