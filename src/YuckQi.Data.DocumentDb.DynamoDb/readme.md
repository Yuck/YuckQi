# YuckQi.Data.DocumentDb.DynamoDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for Amazon DynamoDB databases.

## Key Types

Provides concrete handler implementations that operate over an `IDynamoDBContext` scope:

- **`CreationHandler`** &ndash; creates items that do not exist yet; see [Writing](#writing)
- **`RevisionHandler`** &ndash; replaces existing items; see [Writing](#writing)
- **`PhysicalDeletionHandler`** &ndash; deletes existing items; see [Writing](#writing)
- **`RetrievalHandler`** &ndash; retrieves documents by identifier or filter criteria
- **`SearchHandler`** &ndash; paged, sorted document search
- **`UnitOfWork`** &ndash; unit of work backed by `IDynamoDBContext`; DynamoDB operations are persisted immediately by `IDynamoDBContext`, and `SaveChanges()` / `SaveChanges(CancellationToken)` are no-ops (no transaction aggregation). `Dispose` disposes the context only when the unit of work owns it: pass `ownsContext: true` for a context you created for it, such as `new UnitOfWork(new DynamoDBContextBuilder().WithDynamoDBClient(() => client).Build(), ownsContext: true)`; `new UnitOfWork(context)` borrows it, so a context shared as a singleton is left for its owner to dispose. `Scope` and `SaveChanges` throw `ObjectDisposedException` after `Dispose` either way
- **`ReadOptions`** &ndash; options for `RetrievalHandler` and `SearchHandler`: consistent reads and filters on unmapped fields; see [Reads](#reads)
- **`DynamoDBContextBuilderExtensions`** / **`DateTimeOffsetConverter`** &ndash; store `DateTimeOffset` properties; see [Moments](#moments)
- **`FilterCriteriaExtensions`** / **`FilterOperationExtensions`** &ndash; translate `FilterCriteria` into legacy `QueryFilter` / `ScanFilter` conditions for your own requests; the handlers do not use them. Values are converted with `DynamoDBEntryConversion.V1`, the conversion a default `DynamoDBContext` stores items with (numbers stay `N`, booleans become `N` `1` / `0`); pass the context's conversion to the overload that takes a `DynamoDBEntryConversion` when it is configured otherwise (for example `V2`, which stores booleans as `BOOL`). A value with no conversion throws `NotSupportedException`. `ToScanFilter` supports every operation, and `ToQueryFilter` uses `QueryOperator` for `Equal`, `GreaterThan`, `GreaterThanOrEqual`, `LessThan`, `LessThanOrEqual` and `ScanOperator` for `NotEqual`, `In` and `Contains`. `Equal` / `NotEqual` with `null` become `NULL` / `NOT_NULL`, which match a missing / present attribute: `DynamoDBContext` leaves null properties out of the item, but an attribute written elsewhere with the `NULL` type counts as present. `In` needs a non-empty collection. A legacy filter holds one condition per attribute, so two filters on the same field throw `ArgumentException`.

All handlers provide overloads with an explicit `TDocument` type parameter for domain-to-document mapping.

The synchronous overloads run the asynchronous DynamoDB calls on the thread pool and block the calling thread until they finish, because the AWS SDK has no synchronous `ITable` API on .NET Core. They do not deadlock under a `SynchronizationContext` (UI threads, legacy ASP.NET), but prefer the asynchronous overloads where you can.

## Moments

`DynamoDBContext` can't store `DateTimeOffset` properties, such as the `CreationMoment` and `RevisionMoment` of an entity used as its own document, and throws `InvalidOperationException`. Register the converter when building the context:

```csharp
var context = new DynamoDBContextBuilder().WithDynamoDBClient(() => client).AddDateTimeOffsetConverter().Build();
```

Values are stored as UTC text with a fixed width (`2026-01-01T10:00:00.0000000Z`), so they compare and sort in time order, and are read back with an offset of zero. It covers `DateTimeOffset` and `DateTimeOffset?` properties, not collections of them.

## Reads

Reads are eventually consistent unless the handler is given `new ReadOptions(consistentRead: true)`: a `Get` right after a `Create` or `Revise` can return `null` or the earlier item. Consistent reads cost twice the read capacity.

`Get(identifier)` reads one item by its hash key (and range key, when a range key factory is given) and returns `null` when the item does not exist.

Filtered reads (`Get(parameters)`, `GetList`, `Search`) are translated into DynamoDB condition expressions:

- When the filters pin every hash key of the table with a single `Equal` (and at most one key-compatible condition &ndash; `Equal`, `GreaterThan`, `GreaterThanOrEqual`, `LessThan`, `LessThanOrEqual` &ndash; per range key), the handler issues a `Query` with those as the key condition and the rest as a filter.
- Otherwise it issues a `Scan` with every filter in the filter expression. `GetList(scope)` scans the whole table. A scan reads, and is billed for, every item in the table.
- `FilterCriteria.FieldName` is a property of the document type; a name set with `[DynamoDBProperty]`, `[DynamoDBHashKey]` or `[DynamoDBRangeKey]` is used as the attribute name, and is accepted as the field name too. A dotted name (`Address.City`) addresses a nested map attribute. Any other name throws `ArgumentException`, except inside a dictionary, an `Object`, an abstract type or a property with a converter. To filter on attributes the document type doesn't have, pass `new ReadOptions(allowUnmappedFields: true)`, which uses unknown names as given.
- `Equal` with a `null` value matches a missing or `NULL` attribute, and `NotEqual` with `null` matches a present, non-`NULL` one; other operations with `null` throw `ArgumentException`. `In` takes a collection of values, which is read once; an empty collection returns nothing without a request, and more than 100 values are split into `IN` groups joined with `OR`. All the groups share one filter expression, which DynamoDB limits to 4 KB, so a request with more than about 400 values is rejected; split larger collections into several calls. A `String` or `Byte[]` is a single value and throws `ArgumentException`. `Contains` uses the DynamoDB `contains` function (substring or set membership), which is case-sensitive, unlike `Contains` on MemDb and the Dapper providers; to ignore case, store a lower-cased copy of the field and search that. Values are converted the way `DynamoDBContext` stores them: with the property's converter or its `StoreAsEpochLong` setting, with a default converter registered on the context, and otherwise with `DynamoDBEntryConversion.V1` (the context's default, which stores booleans as `N` `1` / `0`) unless another conversion is passed as the `RetrievalHandler` or `SearchHandler` constructor's `conversion`; pass the conversion your context is configured with, such as `DynamoDBEntryConversion.V2` (booleans as `BOOL`), or filters on those values match nothing. A value with no DynamoDB conversion throws `NotSupportedException`. Filters don't follow `StoreAsEpoch`, which the SDK marks obsolete, so a filter on such a property matches nothing; use `StoreAsEpochLong`.

A filtered `Get` stops reading after a second match and throws `InvalidOperationException` when more than one item matches.

DynamoDB cannot sort or skip by page number on the server, so `Search` reads every matching item, sorts by the `SortCriteria` (property names of the document type; strings by ordinal, so uppercase letters come before lowercase ones) and pages in memory; the total comes from the same read. Keep searches narrow (ideally pinned to a hash key) on large tables.

## Writing

DynamoDB does not generate keys, so `Create` throws `InvalidOperationException` before writing when an entity's `Identifier` is unset: `null`, or the default value for value-type identifiers (`0`, `Guid.Empty`) unless `CreationOptions` is created with `allowDefaultIdentifier: true`. Set the identifier yourself or pass an `IdentifierFactory` in `CreationOptions`.

Every write is conditional on the table's hash key, which identifies the item together with the range key on tables that have one:

- `Create` puts the item with `attribute_not_exists(<hash key>)`, so an existing item is never overwritten: `CreationException` is thrown, with an `InvalidOperationException` naming the identifier as its inner exception.
- `Revise` puts the item with `attribute_exists(<hash key>)` and throws `RevisionException` when the item does not exist, instead of creating it.
- `Delete` deletes the item with `attribute_exists(<hash key>)` and throws `PhysicalDeletionException` when the item does not exist.
- Other failures, such as throttling, are thrown as the AWS SDK raises them.

The batch `Create` and `Revise` overloads apply `CreationOptions` and `RevisionOptions` to every entity like the single-entity overloads, then write the items in `TransactWriteItems` requests of up to 100 items, each item with the same condition as a single write:

- Before writing, they throw `InvalidOperationException` when a mapped document is `null` (and, for `Create`, when an identifier is unset), and `CreationException` / `RevisionException` when two entities have the same key, since a transaction cannot write one item twice. Nothing is written in those cases, and an empty batch makes no request.
- Each request is all or nothing. When an item's condition fails, nothing of that request is written and `CreationException` / `RevisionException` is thrown for the entity whose condition failed.
- A batch of more than 100 entities is written as one transaction per 100 entities, in order. When one fails, the items of the transactions before it stay written.
- A transaction cancelled for another reason, such as `TransactionConflict` with a concurrent transaction on the same item, throws the SDK's `TransactionCanceledException`.
- A transaction costs twice the write capacity of a plain write, is limited to 4 MB in total, and is authorized with `dynamodb:PutItem` on the table for each item.

### Versions

A document property marked `[DynamoDBVersion]` (a nullable numeric property, as `DynamoDBContext` requires) turns on optimistic concurrency, compatible with `DynamoDBContext.SaveAsync`:

- `Create` stores version `0` when the property is `null`, and the given version otherwise.
- `Revise` requires the stored version to equal the document's, or the stored item to have no version when the document's is `null`, and stores the next version (`0` after `null`). A changed version throws `RevisionException`, so a revision based on a stale read no longer overwrites a newer one.
- `Delete` requires the stored version to equal the document's when the document has one. A document without a version is deleted by key alone.
- The new version is set on the document after the write succeeds. When the document type is the entity type, that is the caller's entity. With a separate document type the entity keeps its old version, so read it again, or set the version yourself, before revising it again.
- A version that would not fit the property's type throws `OverflowException` before writing, and a `[DynamoDBVersion]` property that is not numeric throws `InvalidOperationException`.

## Upgrading

Upgrading to 10.6.0:

- Filters on a name that isn't a property of the document type throw `ArgumentException`. They used to match nothing unless an item had such an attribute; pass `new ReadOptions(allowUnmappedFields: true)` to keep filtering on those. See [Reads](#reads).
- Filter values are converted with the property's converter and `StoreAsEpochLong` setting. They used to ignore both, and match nothing. `StoreAsEpoch` is still not followed; use `StoreAsEpochLong`.
- `RetrievalHandler` and `SearchHandler` take an optional `ReadOptions` as their last constructor argument, for consistent reads.
- `AddDateTimeOffsetConverter()` on the context builder makes `DateTimeOffset` properties work, so `Create` and `Revise` no longer need a separate document type for `CreationMoment` and `RevisionMoment`. See [Moments](#moments).
- `Search` sorts strings by ordinal instead of by the current culture.
- `In` with a `Byte[]` value throws `ArgumentException`. It used to be split into one number per byte, which matched nothing.
- `UnitOfWork.Scope` and `SaveChanges` throw `ObjectDisposedException` after `Dispose`. `Scope` used to be `null`, and `SaveChanges` succeeded.

Upgrading to 10.5.1:

- `Get(identifier)` returns `null` for a missing item instead of passing `null` to `FromDocument`.
- Filtered `Get` and `GetList` scan when the filters do not pin the hash key, instead of issuing a `Query` that DynamoDB rejects. `GetList(scope)` scans the whole table instead of throwing.
- `Search` is implemented (it used to throw `NotImplementedException`), and its total count reads every page asynchronously with the cancellation token instead of a synchronous call that counted only the first 1 MB page.
- Filter values keep their DynamoDB types (numbers stay numbers), `NotEqual`, `In` and `Contains` are supported, and a value that cannot be converted throws `NotSupportedException` instead of the filter being dropped silently. Values are converted with `DynamoDBEntryConversion.V1`, as a default `DynamoDBContext` stores them; `RetrievalHandler` and `SearchHandler` take an optional `conversion` (after the `IMapper`, so existing constructor calls are unchanged) for a context configured with another, such as `V2`.
- Filter field names are mapped to attribute names set with `[DynamoDBProperty]`, `[DynamoDBHashKey]` and `[DynamoDBRangeKey]`.
- A filtered `Get` reads at most two matches instead of every match.
- `ToQueryFilter` no longer skips values of other types (`Guid`, `DateTime`, enums, `null`, collections): each is converted or throws `NotSupportedException`. It supports `NotEqual`, `In` and `Contains` instead of throwing `ArgumentOutOfRangeException`.
- `ToScanFilter` sends typed values instead of strings, converted as a default `DynamoDBContext` stores them (or with the conversion passed to the new overload), so numeric and boolean attributes match and numbers are formatted with the invariant culture. `In` sends each value of the collection (a scalar value throws `ArgumentException`), and `null` checks for a missing or present attribute instead of sending an invalid value.
- `ToComparisonOperator` maps `Contains` to `CONTAINS`. `FilterOperationExtensions.ToScanOperator` and the `ToQueryFilter` / `ToScanFilter` overloads that take a `DynamoDBEntryConversion` are new.
- `ToQueryFilter` and `ToScanFilter` throw `ArgumentException` for two filters on the same field instead of keeping only the last one.
- `Create` now throws `CreationException` when an item with the same key exists. It used to overwrite the stored item.
- `Revise` now throws `RevisionException` when the item does not exist. It used to create it.
- `Delete` now throws `PhysicalDeletionException` when the item does not exist. It used to report success.
- The batch `Create` and `Revise` overloads write with conditional `TransactWriteItems` requests of up to 100 items instead of `BatchWriteItem`. They cost twice the write capacity, each request is all or nothing, and an IAM policy that only grants `dynamodb:BatchWriteItem` now needs `dynamodb:PutItem`. A batch `Create` checks that every identifier is set, like the single-entity `Create`.
- A batch with two entities of the same key now throws `CreationException` / `RevisionException` before writing, and a `null` mapped document throws `InvalidOperationException` instead of `NullReferenceException`.
- `[DynamoDBVersion]` properties are now honoured: `Revise` and `Delete` check the stored version and `Create` and `Revise` write the next one. They used to be written as given, so concurrent revisions overwrote each other.
- `UnitOfWork.Dispose` no longer disposes a context passed to the constructor. Use `new UnitOfWork(context, true)` for the old behaviour. A context shared as a singleton used to be disposed with the first unit of work.

Upgrading to 10.5.0:

- A single-entity `Create` with an unset identifier now throws instead of writing an item keyed `0` / `Guid.Empty`.
- The batch `Create` and `Revise` overloads apply `CreationOptions` and `RevisionOptions` before writing: `IdentifierFactory` fills unset identifiers, `PropertyHandling.Auto` assigns moments, and an unset moment under `PropertyHandling.Manual` throws `ArgumentException` with nothing written. They used to write the entities exactly as given. See the [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) readme.

## Dependencies

- [AWSSDK.DynamoDBv2](https://www.nuget.org/packages/AWSSDK.DynamoDBv2)
- [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data)

## Installation

```shell
dotnet add package YuckQi.Data.DocumentDb.DynamoDb
```
