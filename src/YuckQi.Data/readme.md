# YuckQi.Data

A .NET library of lightweight data access handlers which can be used to compose repositories and domain services. Defines the core abstractions and base classes that provider-specific implementations extend.

## Key Concepts

### Handler Architecture

All data operations follow a **Template Method** pattern where public methods call abstract `DoXxx` methods that providers implement.

**Read Handlers**

- **`IRetrievalHandler<TDomainEntity, TIdentifier, TScope>`** &ndash; single-item and list retrieval by identifier, expression predicate, filter criteria, or anonymous object
- **`ISearchHandler<TDomainEntity, TIdentifier, TScope>`** &ndash; paginated search with expression predicate, filter criteria, or anonymous object, plus sort criteria

**Write Handlers**

- **`ICreationHandler<TDomainEntity, TIdentifier, TScope>`** &ndash; single and batch entity creation
- **`IRevisionHandler<TDomainEntity, TIdentifier, TScope>`** &ndash; single and batch entity revision
- **`IPhysicalDeletionHandler<TDomainEntity, TIdentifier, TScope>`** &ndash; hard delete
- **`ILogicalDeletionHandler<TDomainEntity, TIdentifier, TScope>`** &ndash; soft delete and restore (composed over `IRevisionHandler`)
- **`IActivationHandler<TDomainEntity, TIdentifier, TScope>`** &ndash; activate/deactivate (composed over `IRevisionHandler`)

### Supporting Types

- **Filtering** &ndash; `FilterCriteria` and `FilterOperation` for building query predicates (`Contains` is substring match; `In` is set membership). In MemDb (by default), MongoDB and the Dapper providers (MySQL, Oracle, PostgreSQL and SQL Server), `Contains` ignores case and a `null` member of `In` matches `null` values. MongoDB's `Contains` only matches string fields, where MemDb also matches the `ToString()` of other properties; other providers document their own behavior
- **Sorting** &ndash; `SortCriteria` and `SortOrder` for ordering results. Sort criteria are passed as an `IReadOnlyList<SortCriteria>` in priority order: the first criterion is the primary sort and each later one breaks ties in the ones before it. `SortCriteria.Expression` can be a property name or a dotted path such as `Address.City`; `SortExpression` and `ToSortCriteria` produce the same paths from `t => t.Address.City`. Sorting an in-memory query (`EnumerableQuery`, which MemDb and DynamoDB use) compares strings by ordinal, so the order does not depend on the current culture and uppercase letters sort before lowercase ones
- **Options** &ndash; `CreationOptions`, `RevisionOptions`, and `PropertyHandling` for controlling automatic property assignment
- **Unit of Work** &ndash; `IUnitOfWork<TScope>` abstraction; `UnitOfWork<TScope, TDbConnection>` SQL implementation backed by `IDbTransaction` for transactional SQL workflows; provider packages document their own unit of work and transaction behavior. The SQL unit of work opens the connection and begins a transaction the first time `Scope` is read; `SaveChanges` commits that transaction (and does nothing if `Scope` was never read), and the next read of `Scope` begins a new one. `Dispose` rolls back only a transaction that was begun and not saved, and always closes and disposes the connection. When rolling back or disposing the transaction throws `DbException` or `InvalidOperationException`, as providers do after a deadlock or a dropped connection, `Dispose` ignores it so it cannot hide the exception that ended the `using` block; any other exception is thrown after the connection is closed. If `Commit` throws in `SaveChanges`, a failure to dispose the transaction is ignored the same way, so the commit exception is the one thrown. The unit of work is also `IAsyncDisposable`: `SaveChanges(cancellationToken)` and `DisposeAsync` use the asynchronous members of `DbTransaction` and `DbConnection`. `Scope` is a property, so it opens the connection and begins the transaction synchronously; call `OpenAsync` on the connection before reading `Scope` to open it without blocking. `Scope`, `SaveChanges`, `Dispose` and `DisposeAsync` are safe to call from several threads, but the connection and transaction they hand out are not thread-safe: run commands on one unit of work from one thread at a time
- **Exceptions** &ndash; `CreationException`, `RevisionException`, `PhysicalDeletionException`, and `RecordMappingException` for a mapper that returns `null` for an entity being written

### Extending the SQL Unit of Work

Both `SaveChanges` methods on `UnitOfWork<TScope, TDbConnection>` are `virtual`. Override them to add work after a commit, such as clearing a cache of the rows that were just written. Neither method calls the other, so override both:

```csharp
public class CacheClearingUnitOfWork(DbConnection connection, IMemoryCache cache) : UnitOfWork<DbTransaction, DbConnection>(connection)
{
    public override void SaveChanges()
    {
        base.SaveChanges();

        cache.Remove("customers");
    }

    public override async Task SaveChanges(CancellationToken cancellationToken)
    {
        await base.SaveChanges(cancellationToken);

        cache.Remove("customers");
    }
}
```

When the commit throws, the code after the `base` call does not run. When `Scope` was never read, the `base` call commits nothing and returns, so the code after it still runs. An exception thrown after the `base` call reaches the caller, but the commit is not undone.

The Entity Framework and MongoDB units of work can be extended the same way; their readmes describe the differences. The `SaveChanges` methods in the DynamoDB, MemDb and RavenDB packages are not `virtual`, because one overload calls the other there and overriding both would run the added work twice.

### Filter Parameters

The `Object parameters` overloads of `Get`, `GetList` and `Search` accept a `FilterCriteria`, a collection of `FilterCriteria`, a dictionary of field names to values, or an object whose public readable properties name the fields to filter on (indexers are skipped). Every property becomes a filter, including the ones that are `null`: `new CustomerFilter { Name = "x" }` with an unset `City` finds the customers whose `City` is null, not those in any city. For optional filters, build a list of `FilterCriteria` and add only the ones that are set. Every filter in a collection must specify a `FilterOperation`; `FilterOperation.Unknown` (the default value) is rejected with an `ArgumentException`.

Anything else throws instead of becoming an empty filter: `null` throws `ArgumentNullException`; primitives, enums, types from `System` namespaces (such as `String`, `Guid`, `DateTime`, `BigInteger`, `Uri` and `KeyValuePair<,>`), other collections, objects with no readable properties, and inputs that produce no filters (such as an empty dictionary) throw `ArgumentException`. A `null` filter, one with a blank field name, one whose operation is `FilterOperation.Unknown` or undefined, and a `Contains` or `In` filter with a `null` value also throw `ArgumentException`. `Search` checks its sort criteria too: `null` criteria throw `ArgumentNullException`, and a `null` criterion, a blank expression or an undefined `SortOrder` throws `ArgumentException`. A value of the handler's identifier type passed to `Get(Object, ...)`, such as a boxed `Int32` or a non-null `Int32?` for an `Int32` key, is looked up by identifier.

`Get` and `GetList` with an empty filter collection throw `ArgumentException`; call `GetList(scope)` to get every entity. `Search` still accepts an empty `FilterCriteria` collection and pages through every entity.

The page size has no upper limit by default. When it comes from a request, limit it in a handler of your own:

```csharp
public class CustomerSearchHandler(ISqlGenerator<Customer> sqlGenerator) : SearchHandler<Customer, Int32, IDbTransaction>(sqlGenerator)
{
    protected override Int32 MaximumPageSize => 100;
}
```

`Get` with filter parameters returns the one matching entity, or `null` when none match. Every built-in provider throws `InvalidOperationException` when more than one entity matches; use `GetList` when several can match.

Expression predicates support `&&`, comparisons between a member and a value, a `Boolean` member or its negation (`t => t.IsActive && ! t.IsDeleted`), `String.Contains`, and `Contains` on a collection: `t => ids.Contains(t.Identifier)` becomes an `In` filter. The collection must not depend on the lambda parameter. A set with its own comparer, such as a case-insensitive `HashSet<String>`, throws `NotSupportedException`, because the database compares in its own way.

Upgrading to 10.6.1:

- Both `SaveChanges` methods on the SQL `UnitOfWork<TScope, TDbConnection>` are `virtual`, so a derived class can add work after a commit. Override both; neither calls the other.

Upgrading to 10.6.0:

- `SearchHandlerBase` has a new virtual `MaximumPageSize`. Override it to make `Search` throw `ArgumentOutOfRangeException` for a larger page; it defaults to `Int32.MaxValue`.
- `SearchHandlerBase` has a new virtual `DoSearchPage`, which calls `DoSearch` and `DoCount`. Override it in a custom handler that gets the page and the total together.
- The four-parameter `ActivationHandler<TDomainEntity, TIdentifier, TScope, TData>` and `LogicalDeletionHandler<TDomainEntity, TIdentifier, TScope, TData>` are removed; `TData` was never used. Use the three-parameter classes, which take the same `IRevisionHandler`.
- An empty `String` identifier is now unset, so `IdentifierFactory` runs for it and `Create` rejects it unless `allowDefaultIdentifier` is `true`. See the [YuckQi.Domain](https://www.nuget.org/packages/YuckQi.Domain) readme.
- Expression predicates translate `Contains` on a collection to an `In` filter; it used to throw `NotSupportedException`. `t.Name.Contains('x')` now filters on the string `"x"` instead of a `Char`.
- Expression predicates accept a `Boolean` member, which becomes an `Equal` filter on `true`, and its negation, which becomes one on `false`. They used to throw `NotSupportedException`.
- Expression predicates on a `Char` or integral member produce a filter value of the member's type, when the value fits. `t => t.Grade == 'A'` used to filter on the `Int32` `65`, and members of type `Int16`, `Byte` and so on got `Int32` values.
- `WithMapping` on a property name resolver returns `PropertyNameResolverBase`, so calls can be chained. A mapping also applies to the paths below it: after mapping `Address` to `Location`, `Address.City` resolves to `Location.City`. The longest mapped path wins.
- The SQL unit of work is `IAsyncDisposable`, and `SaveChanges(cancellationToken)` commits asynchronously. It used to block. A canceled token now surfaces when the returned task is awaited.
- `Get`, `GetList` and `Search` throw `ArgumentException` for filters with a blank field name, an undefined operation, or a `null` value for `Contains` or `In`, and `Search` does the same for malformed sort criteria. These used to reach the provider, and each failed in its own way. To match `null` with `In`, pass a collection that contains `null`.
- The write handlers throw `ArgumentNullException` for a `null` entity or a `null` batch. They used to throw `NullReferenceException`.
- `SortCriteriaExtensions` sorts strings by ordinal for in-memory queries. The order used to follow the current culture.
- `RecordMappingException` is new here; it moved from `YuckQi.Data.Sql.Dapper.Exceptions` to `YuckQi.Data.Exceptions`.
- `CreationHandlerBase` has a new protected `AllowsDefaultIdentifier` property.

Upgrading to 10.5.0:

- `FilterOperation.Unknown = 0` is new, and `NotEqual` is now `8` (it was `0`). A `FilterCriteria` deserialized or bound without an operation used to mean `NotEqual`; it is now rejected. Operations stored or sent as numbers must use the new value for `NotEqual`; other values are unchanged.
- `ToFilterCollection` and the `Object parameters` overloads throw for `null`, scalar values, non-filter collections and objects with no readable properties, where they used to produce no filters and run an unfiltered query.
- `Get` with an empty filter collection throws instead of returning the first entity, and `GetList` with one throws instead of returning every entity; use `GetList(scope)` for that.
- `Get` with filter parameters throws `InvalidOperationException` in every built-in provider when more than one entity matches. Entity Framework and RavenDB used to return the first match.
- Empty dictionaries and other `Object` parameters that produce no filters throw in `Get`, `GetList` and `Search`.
- Dictionaries are now read as field name/value pairs instead of filtering on `Comparer`, `Count`, `Keys` and `Values`.
- `Create` throws `CreationException` when the provider returns `default(TIdentifier)` (such as `0` or `Guid.Empty`), not only `null`. The provider's result is not assigned to the entity's `Identifier` when this happens; an identifier set before the provider call, including one assigned by `IdentifierFactory`, stays. See the [YuckQi.Domain](https://www.nuget.org/packages/YuckQi.Domain) readme for how unset identifiers are defined. Providers undo their write where they can before the exception is raised; each provider readme says how.
- `CreationOptions` has a new `allowDefaultIdentifier` parameter (default `false`). Set it to `true` when `0`, `Guid.Empty` or another default value is a real identifier, such as an enum-backed lookup whose `Unknown` member is `0`; only `null` then counts as unset. Revision and deletion handlers do not reject default identifiers.
- The batch `Create` and `Revise` overloads in `CreationHandlerBase` and `RevisionHandlerBase` write every entity before returning and return a materialized list. They used to return a lazy sequence, so nothing was written until the result was enumerated, and each enumeration wrote again. Code that relied on discarding the result to skip the write must stop calling the batch overload.
- The async batch `Create` and `Revise` overloads in the base classes await each entity in turn instead of running them all at once with `Task.WhenAll`. Concurrent operations on one `DbContext` or `IDbTransaction` used to fail. A failing entity now stops the batch: later entities are not attempted, and earlier ones stay written unless the scope is rolled back. Providers that override the batch overloads with real batching are unchanged.
- The sync batch `Create` throws `ArgumentNullException` for a `null` scope before writing anything, like the other overloads.
- `Search` checks the page with `PageExtensions.ThrowIfInvalid()` from [YuckQi.Domain](https://www.nuget.org/packages/YuckQi.Domain) and throws `ArgumentOutOfRangeException` before `DoSearch` or `DoCount` run when the page number or page size is below 1 or the page starts past `Int32.MaxValue`. A `null` page throws `ArgumentNullException`. The built-in providers compute their offset with `IPage.GetOffset()`; custom providers should do the same instead of computing `(PageNumber - 1) * PageSize` themselves.
- `IdentifierFactory` only runs when the entity's `Identifier` is `null` or `default` (`0`, `Guid.Empty`). It used to replace identifiers that callers set themselves. This check ignores `allowDefaultIdentifier`, so a factory still runs for a default value-type identifier; don't combine a factory with entities whose real identifier is the default value. An identifier the factory assigned stays on the entity if creation fails, so a retry reuses it.
- `ActivationHandler` and `LogicalDeletionHandler` put `ActivationMoment` / `DeletionMoment` back to its previous value when `Revise` throws. A failed `Activate`, `Deactivate`, `Delete` or `Restore` used to leave the new value on the entity, so a retry returned early and reported success without saving.
- Expression predicates with the value on the left now flip the operator. `t => 18 <= t.Age` used to become `Age <= 18` and now becomes `Age >= 18`. Code that worked around this by writing the reversed operator must change it back.
- The value side of a comparison or `Contains` can now be any expression that does not use the lambda parameter, and it is evaluated when the predicate is translated. This covers captured variables (`t => t.Email == email`), members of captured objects (`request.Name`), static members (`DateTimeOffset.MaxValue`) and computed values (`cutoff.AddDays(-1)`). Comparisons on nullable members (`t => t.Age == 5` on an `Int32?`) now work too. All of these used to throw `NotSupportedException`.
- Comparing an enum member to an enum value now produces a filter value of the enum type. It used to be the enum's underlying integer.
- The member side must be a chain of properties or fields on the lambda parameter, such as `t.Name` or `t.Address.City`. A cast inside the chain is skipped, so `((Derived) t.Base).Prop` becomes `Base.Prop`; it used to resolve to `Prop`. `.Value` on a nullable member is skipped too, so `t => t.Age.Value > 18` filters on `Age`; it used to filter on a field named `Age.Value`. `.HasValue` throws `NotSupportedException`; compare the member to `null` instead. Method calls (`t.Name.ToLower()`), the parameter itself, and members of captured or static objects now throw `NotSupportedException`. They used to produce an empty or partial field name. The same rule applies to the expressions passed to `IPropertyNameResolver.Resolve`, `WithMapping`, `FilterExpression` and `SortExpression`. A comparison where both sides use the parameter, such as `t => t.Name == t.Nickname`, or where neither side does, throws `NotSupportedException`.
- `ISearchHandler.Search` and `SearchHandlerBase.DoSearch` take `IReadOnlyList<SortCriteria>` instead of `IOrderedEnumerable<SortCriteria>`, and the list order is the sort priority. Pass the criteria as an array or list, such as `new[] { new SortCriteria("LastName", SortOrder.Descending), new SortCriteria("FirstName", SortOrder.Ascending) }`, instead of calling `.OrderBy(...)` on them. Code that sorted the criteria themselves, for example by `Expression`, changes the priority of the sort and must stop doing so.
- `ToSortCriteria` keeps the order of the sort expressions and returns `IReadOnlyList<SortCriteria>`. It used to sort the criteria by `SortOrder`, putting ascending criteria before descending ones, so `[LastName desc, FirstName asc]` became `[FirstName asc, LastName desc]`.
- `SortCriteriaExtensions.OrderBy(IQueryable<T>, IReadOnlyList<SortCriteria>)` applies the first criterion with `OrderBy` / `OrderByDescending` and the rest with `ThenBy` / `ThenByDescending`. Each criterion used to call `OrderBy` again, so Entity Framework sorted by the last criterion only and MemDb made the last criterion the primary sort. It now returns `IQueryable<T>` instead of `IOrderedQueryable<T>`, returns the source unchanged when there are no criteria (it used to add a constant `OrderBy(t => 1)`), and throws `ArgumentNullException` for `null` criteria. `ThenBy` and `ThenByDescending` overloads that take a field name are new.
- Dotted sort paths such as `Address.City` now work in MemDb and Entity Framework. They used to throw `ArgumentException`. For in-memory queries (`EnumerableQuery`, such as `AsQueryable()` over a collection), a `null` object along the path gives a `null` sort value instead of throwing; other providers handle `null` navigations themselves. A blank `SortCriteria.Expression` throws `ArgumentException`, as an unknown property name already did.
- The SQL `UnitOfWork<TScope, TDbConnection>` no longer opens the connection and begins a transaction just to roll it back when it is disposed unused or right after `SaveChanges`. A rollback that fails during `Dispose` with `DbException` or `InvalidOperationException` (for example after a deadlock or a dropped connection) is ignored instead of thrown. The transaction and connection are disposed even when the rollback fails; a failed rollback used to leak the connection and replace the original exception.
- `SaveChanges` on the SQL unit of work does nothing when `Scope` was never read. It used to begin a transaction and commit it straight away. When `Commit` throws, the transaction is still disposed and the next read of `Scope` begins a new one.
- `Scope` and `SaveChanges` on a disposed SQL unit of work throw `ObjectDisposedException`, a subclass of the `InvalidOperationException` they threw before. Calling `Dispose` more than once is safe.
- The SQL unit of work guards its own state with a single lock. Reading `Scope` on one thread while another called `SaveChanges` could deadlock before.
- `Create` throws `ArgumentException` when `CreationMoment` is unset and `CreationMomentAssignment` is `PropertyHandling.Manual` (the default), and when the entity implements `IRevisionMoment`, its `RevisionMoment` is unset and `RevisionMomentAssignment` is `Manual`. `Revise` throws the same way for an unset `RevisionMoment` when `RevisionOptions.RevisionMomentAssignment` is `Manual`. A moment is unset when it falls on 0001-01-01 in UTC, which covers `default(DateTimeOffset)` and `DateTime.MinValue` converted at any offset. These used to write `0001-01-01`, which SQL Server rejects for `datetime` columns and other stores kept silently. Set the moments yourself, or pass `PropertyHandling.Auto` to have the handler assign them.
- The moment check runs for each entity before that entity is written or assigned anything, including an `IdentifierFactory` identifier. The batch overloads in the DynamoDB, MongoDB and RavenDB providers check every entity before writing, so they write nothing when one fails; entities ahead of the failing one keep the identifiers and `Auto` moments already assigned to them. The base-class batch overloads have already written the entities ahead of the one that fails.
- The DynamoDB batch `Create` and `Revise` overloads now apply `CreationOptions` and `RevisionOptions` like the single-entity overloads: `IdentifierFactory` and `Auto` moments are assigned, and unset moments are rejected. They used to write the entities as given.
- `ActivationHandler` and `LogicalDeletionHandler` call `Revise` without setting `RevisionMoment`, so with the default `Manual` revision handling `Activate`, `Deactivate`, `Delete` and `Restore` throw `ArgumentException` for an entity whose `RevisionMoment` is unset, such as a record saved as `0001-01-01` by an earlier version or a document with no `RevisionMoment` field. The entity's `ActivationMoment` or `DeletionMoment` is put back when this happens. Set `RevisionMoment` before calling them, or give their revision handler `new RevisionOptions(PropertyHandling.Auto)`.

### Design Patterns

- **Scope pattern** &ndash; all operations accept a `TScope?` representing the data store context (e.g., `IDbTransaction`)
- **Sync + async parity** &ndash; every operation has both synchronous and `Task`-returning async overloads
- **Optional mapper** &ndash; `IMapper?` enables mapping between domain entities and data records; null implies identity mapping

## Dependencies

- [YuckQi.Domain](https://www.nuget.org/packages/YuckQi.Domain)
- [YuckQi.Extensions.Mapping.Abstractions](https://www.nuget.org/packages/YuckQi.Extensions.Mapping.Abstractions)

## Installation

```shell
dotnet add package YuckQi.Data
```
