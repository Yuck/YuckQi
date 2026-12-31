# YuckQi.Data.Sql.EntityFramework

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for SQL databases using Entity Framework Core. Handlers operate over a `DbContext` scope.

## Key Types

- **`UnitOfWork<TContext>`** &ndash; implements `IUnitOfWork<TContext>` for a `DbContext`; `SaveChanges()` / `SaveChanges(CancellationToken)` persist all tracked changes in the underlying `DbContext` (transaction semantics are those of the configured EF Core provider). `Dispose` disposes the context only when the unit of work owns it: pass `ownsContext: true` for a context you created for it, such as `new UnitOfWork<TContext>(factory.CreateDbContext(), ownsContext: true)`; `new UnitOfWork<TContext>(context)` borrows it. A context injected from a DI scope is left for the scope to dispose.
- **`CreationHandler`** &ndash; inserts entities via `DbSet.Add`; like Dapper, does not call `SaveChanges` (caller commits via `UnitOfWork.SaveChanges()`). See [Identifiers on create](#identifiers-on-create).
- **`RevisionHandler`** &ndash; finds the stored record by the mapped record's primary key and copies the mapped values onto it, so only properties that changed are written. See [Revising and deleting](#revising-and-deleting).
- **`PhysicalDeletionHandler`** &ndash; finds the stored record by the mapped record's primary key and removes it via `DbSet.Remove`
- **`RetrievalHandler`** &ndash; retrieval by identifier or filter criteria using `DbSet.Find` and LINQ. See [Identifiers and unsaved changes](#identifiers-and-unsaved-changes). `Get` with filter criteria uses `SingleOrDefault` and throws `InvalidOperationException` when more than one record matches
- **`SearchHandler`** &ndash; paginated search with filtering and sorting via LINQ. A search orders by its sort criteria and then by the entity's primary key, so pages don't repeat or skip rows; keyless entity types page in an undefined order
- **Filtering** &ndash; the handlers build `Expression<Func<T, Boolean>>` predicates from `FilterCriteria` for their `IQueryable` queries; `FilterOperation.Contains` maps to `String.Contains` (case sensitivity follows the EF provider/collation); a value that is not a `String` is formatted in the invariant culture. See [Filtering](#filtering).

## Extending the unit of work

Both `SaveChanges` methods on `UnitOfWork<TContext>` are `virtual`. Override them to add work after a save, such as clearing a cache. Neither method calls the other, so override both; the [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) readme has an example.

- When the save throws, the code after the `base` call does not run.
- When you began a transaction with `Database.BeginTransaction()`, `SaveChanges` does not commit it, so the code after the `base` call runs before your commit.
- Calling `SaveChanges` on the `DbContext` itself skips the override. Use an EF Core `SaveChangesInterceptor` for work that must follow every save.

## Filtering

- Filter values are sent to the database as parameters, the way EF treats variables captured in a LINQ query, so queries that differ only in their values share one compiled query and one database plan. A `null` value is compared with `IS NULL`.
- `In` lists are parameterized collections, so the EF provider's collection setting applies. EF 10 sends each member as its own parameter, such as `IN (@Value1, @Value2)`; call `UseParameterizedCollectionMode(ParameterTranslationMode.Constant)` on the provider options to inline them instead.
- Values are converted to the property's type: numbers are widened or narrowed (`Int64` for an `Int32` property; a fraction for an integer property throws `ArgumentException`), integers and names (case-insensitive) become enum values, and strings are parsed into `Guid`, `DateOnly`, `DateTime`, `DateTimeOffset` and similar types with the invariant culture. A `DateTime` for a `DateTimeOffset` property is read as UTC unless its `Kind` is `Local`, a `DateOnly` for a `DateTime` property is midnight, and a `DateTime` for a `DateOnly` property must be midnight. A value that cannot be converted throws `ArgumentException`.
- `GreaterThan`, `GreaterThanOrEqual`, `LessThan` and `LessThanOrEqual` on enum properties compare the enum's underlying number. They throw `NotSupportedException` when the model stores the enum as something other than a number, such as with `HasConversion<String>()`, because the database would compare the stored names instead. `Equal`, `NotEqual` and `In` work for any storage.
- The same operations on `String` properties compare text by the database's collation. On types with no order, such as `Boolean`, they throw `ArgumentException`.
- `In` takes any collection; each member is converted as above. A `null` member matches `null` values of a nullable property and is ignored for a non-nullable one. A `String` value is a single value, not a collection of characters, unless the property is a `Char`.
- Field names match the property with the same case first. When there is none, a case-insensitive match is used if exactly one property matches; when several do (such as `Url` and `URL`), `InvalidOperationException` is thrown.

## Identifiers and unsaved changes

`Get` by identifier converts the identifier to the record's primary key: numbers are converted (such as `Int32` for an `Int64` key), a value object such as `record struct OrderKey(Guid Value)` is unwrapped to its single property or the one named `Value`, and enums become numbers and back. For a composite key, the identifier needs a public property for each key property, with the same name ignoring case, such as `record struct LineKey(Int32 OrderId, Int32 Number)`. An identifier that cannot be converted throws `InvalidOperationException`.

Before `SaveChanges`, reads in the same `DbContext` treat pending changes like this:

- An entity deleted in the context is not returned by `Get`, `GetList` or `Search`.
- An entity created in the context is returned by `Get` by identifier only.
- Filters, sorts, pages and counts run in the database, so they use the saved values: `Search` still counts a deleted entity in its total, and a filtered `Get` that matches both a deleted and another record throws.

## Identifiers on create

- When the entity's identifier is already set (by the caller or `CreationOptions.IdentifierFactory`), `Create` returns it.
- Otherwise `Create` reads the record's key after `Add`. A key EF generates on the client (such as a `Guid`) is returned as is. A key the database generates (identity, sequence) only has an EF temporary value until `SaveChanges`: `Create` returns that temporary value, and the entity's `Identifier` is replaced with the real key when the context next saves successfully. Treat identifiers of such entities as valid only after save. For these keys the identifier type must be the key's type or have a public constructor that takes it; otherwise `Create` throws `NotSupportedException`, so a conversion never fails after the rows are committed. Revising such an entity before the save keeps the key temporary.
- The key value is converted to the identifier type: numeric keys are converted (such as `Int64` to `Int32`), and a value-object identifier is built through a public constructor that takes the key value (such as `record struct OrderKey(Guid Value)`). A key that cannot be converted throws `InvalidOperationException`.
- Records with a composite primary key need the identifier set before `Create`; reading a composite key back throws `NotSupportedException`.

When the key read back after `Add` is unset (`null`, or `0` / `Guid.Empty` for value types unless `CreationOptions` is created with `allowDefaultIdentifier: true`), `CreationHandler` detaches the record before throwing `CreationException`, so a later `SaveChanges` does not insert it.

## Revising and deleting

`Revise` and `Delete` look the record up by the primary key of the mapped record: first in the change tracker, then in the database through `DbSet.Find`. A missing record raises `RevisionException` / `PhysicalDeletionException`. Records read through `RetrievalHandler` or `SearchHandler` stay tracked, so `Get` &rarr; modify &rarr; `Revise` (or `Delete`) works whether or not the entity is mapped to a separate record type. When the record type is the entity type, so records are returned without mapping, the handlers return a copy of the tracked record instead of the record itself, so a change to the entity is saved only when it is passed to `Revise`. The context still tracks the record as it was read, which `Revise` compares with. Owned types and the related records the context has loaded are copied with it, each tracked record once, so the copies refer to each other as the records do. A navigation that wasn't loaded stays empty on the copy, and lazy loading doesn't fill it. Keyless entity types are never tracked, so they are returned as read.

`Revise` copies the mapped values onto the tracked record with `PropertyValues.SetValues`, including owned references, so `SaveChanges` writes only the columns that differ. When the record was read in the same context, they are compared with the values read; otherwise with the values loaded by `Find`. Other navigations (collections, related entities) are not changed.

Concurrency tokens are honoured. The token value on the revised or deleted entity is taken as the value the caller read: it becomes the original value in the `WHERE` clause, whether or not the record was read in the same context, so a store-generated token such as `rowversion` detects changes made since the caller's read. Conflicts surface as `DbUpdateConcurrencyException` from `SaveChanges`. Because the entity's token is the expected value, an application-managed token must not be changed on the entity before `Revise`; set its new value in the database or in a `SavingChanges` handler instead. Shadow-property tokens cannot be read from the entity: they are checked against the value read in the same context, and not checked at all when `Find` loads the record.

Revising a batch with `Revise(IEnumerable<TDomainEntity>, ...)` loads the untracked records with one query per 1,000 entities when the record has a single-column key, instead of one `Find` per entity.

Upgrading to 10.6.1:

- Both `SaveChanges` methods on `UnitOfWork<TContext>` are `virtual`, so a derived class can add work after a save. See [Extending the unit of work](#extending-the-unit-of-work).

Upgrading to 10.6.0:

- When the record type is the entity type, `Get`, `GetList` and `Search` return copies of the records the context tracks, with copies of the related records it has loaded. Navigations that weren't loaded are not lazy-loaded on the copies. They used to return the tracked records, so a change to a returned entity was saved by the next `SaveChanges` even if it was never passed to `Revise`. Code that relied on that has to call `Revise`.
- A search with sort criteria also orders by the primary key, so rows with equal sort values no longer repeat or go missing between pages.
- `Get`, `GetList` and `Search` no longer return an entity that was deleted in the same context and not yet saved.
- `Get` by identifier accepts identifiers of another type than the key: other numeric types, value objects, and composite identifiers. They used to throw `ArgumentException`. See [Identifiers and unsaved changes](#identifiers-and-unsaved-changes).
- Range filters on `String` properties work, and on types with no order, such as `Boolean`, throw `ArgumentException`. Both used to throw `InvalidOperationException`.
- `DateTime` filter values work on `DateTimeOffset` and `DateOnly` properties, and `DateOnly` values on `DateTime` properties.
- `Create`, `Revise` and `Delete` throw `RecordMappingException<TDomainEntity, TRecord>` (an `InvalidOperationException`) naming both types when the mapper returns `null`. `Create` used to throw an `InvalidOperationException` without a message, and `Revise` and `Delete` reported that the record does not exist.
- `Contains` formats values that are not strings in the invariant culture instead of the current one.
- A batch `Revise` sends the keys it loads as parameters, in queries of up to 1,000 keys to stay under database limits. They used to be inlined as literals, so every distinct set of keys compiled a new query and added a database plan.

Upgrading to 10.5.0:

- `Create` with a key that EF does not generate and that is left at `0` / `Guid.Empty` now throws `CreationException` and detaches the record. It used to be tracked and inserted with the default key on `SaveChanges`.
- Searches with several sort criteria now sort by all of them in order, using `ThenBy` for every criterion after the first. Only the last criterion used to be applied.
- Sorts on dotted paths such as `Address.City` now work for owned types and reference navigations; they used to throw `ArgumentException`.
- `Get` with filter criteria now throws `InvalidOperationException` when more than one record matches, as the other providers do. It used to return the first match in an undefined order; use `GetList` when several records can match.
- A search with no sort criteria now orders by the primary key. It used to page with a constant ordering, so rows could repeat or be skipped between pages.
- `UnitOfWork.Dispose` no longer disposes a context passed to the constructor. Use `new UnitOfWork<TContext>(context, true)` for the old behaviour. A context from a DI scope used to be disposed and then threw `ObjectDisposedException` when used again in the same request.
- `Create` with a database-generated key now copies the real key onto the entity after `SaveChanges`. A mapped entity used to keep the temporary key. Such keys need an identifier of the key's type or one with a constructor that takes it; other combinations throw `NotSupportedException` (they used to throw `InvalidCastException`).
- Keys that are not database-generated are converted to the identifier type instead of cast, so `Int64` keys with `Int32` identifiers and value-object identifiers work.
- `Create` now returns the entity's identifier when it is already set, instead of reading back the record's key.
- `Create` throws `NotSupportedException` when the identifier is unset and the record has a composite primary key. It used to read the first key column only.
- `Revise` and `Delete` now raise `RevisionException` / `PhysicalDeletionException` when no record has the key. They used to report success, and the missing row surfaced as `DbUpdateConcurrencyException` from `SaveChanges`.
- `Revise` and `Delete` no longer throw when the record is already tracked, such as after `Get` with a mapped record type.
- `Revise` writes only changed columns instead of every column, and no longer attaches related entities reachable from the record. Owned references are still revised.
- `Revise` and `Delete` look the record up in the database when it is not tracked, which costs a query (one query per batch for `Revise` of several entities).
- The concurrency token on the revised entity is now always the expected value, also after `Get` in the same context. Changing an application-managed token on the entity before `Revise` now causes `DbUpdateConcurrencyException`.
- Filter values are now sent as SQL parameters. They used to be inlined as literals, so every distinct value compiled a new query and added a plan to the database's plan cache. `In` lists follow the provider's parameterized collection mode (separate parameters by default in EF 10).
- Filter values of another type than the property are now converted, such as `Int64` for `Int32`, `Int32` or a name for an enum, and a string for a `Guid` or `DateOnly`. They used to throw `ArgumentException` ("Argument types do not match"). A value that cannot be converted throws `ArgumentException` with the field name.
- Range filters (`GreaterThan` and the like) on enum properties stored as numbers now work; they used to throw `InvalidOperationException`. On enums stored as strings they throw `NotSupportedException`.
- `In` now works on nullable and enum properties, converts members such as `Int64` for `Int32`, and accepts `null` members. It used to throw `InvalidCastException`. A `String` value for `In` is now one value; it used to be split into characters.
- A field name that matches several properties when case is ignored (such as `url` for `Url` and `URL`) now throws `InvalidOperationException` naming them, instead of `AmbiguousMatchException`. An exact-case name such as `Url` now resolves to that property.

## Dependencies

- [Microsoft.EntityFrameworkCore](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore)
- [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.EntityFramework
```
