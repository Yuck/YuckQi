# YuckQi.Data.DocumentDb.DynamoDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for Amazon DynamoDB databases.

## Key Types

Provides concrete handler implementations that operate over an `IDynamoDBContext` scope:

- **`CreationHandler`** &ndash; creates documents in DynamoDB
- **`RevisionHandler`** &ndash; updates existing documents
- **`PhysicalDeletionHandler`** &ndash; deletes documents
- **`RetrievalHandler`** &ndash; retrieves documents by identifier or filter criteria
- **`SearchHandler`** &ndash; paged, sorted document search
- **`UnitOfWork`** &ndash; unit of work backed by `IDynamoDBContext`; DynamoDB operations are persisted immediately by `IDynamoDBContext`, and `SaveChanges()` / `SaveChanges(CancellationToken)` are no-ops (no transaction aggregation)
- **`FilterCriteriaExtensions`** / **`FilterOperationExtensions`** &ndash; translate `FilterCriteria` into legacy `QueryFilter` / `ScanFilter` conditions for your own requests; the handlers do not use them. Values are converted with `DynamoDBEntryConversion.V1`, the conversion a default `DynamoDBContext` stores items with (numbers stay `N`, booleans become `N` `1` / `0`); pass the context's conversion to the overload that takes a `DynamoDBEntryConversion` when it is configured otherwise (for example `V2`, which stores booleans as `BOOL`). A value with no conversion throws `NotSupportedException`. `ToScanFilter` supports every operation, and `ToQueryFilter` uses `QueryOperator` for `Equal`, `GreaterThan`, `GreaterThanOrEqual`, `LessThan`, `LessThanOrEqual` and `ScanOperator` for `NotEqual`, `In` and `Contains`. `Equal` / `NotEqual` with `null` become `NULL` / `NOT_NULL`, which match a missing / present attribute: `DynamoDBContext` leaves null properties out of the item, but an attribute written elsewhere with the `NULL` type counts as present. `In` needs a non-empty collection. A legacy filter holds one condition per attribute, so two filters on the same field throw `ArgumentException`.

All handlers provide overloads with an explicit `TDocument` type parameter for domain-to-document mapping.

## Reads

`Get(identifier)` reads one item by its hash key (and range key, when a range key factory is given) and returns `null` when the item does not exist.

Filtered reads (`Get(parameters)`, `GetList`, `Search`) are translated into DynamoDB condition expressions:

- When the filters pin every hash key of the table with a single `Equal` (and at most one key-compatible condition &ndash; `Equal`, `GreaterThan`, `GreaterThanOrEqual`, `LessThan`, `LessThanOrEqual` &ndash; per range key), the handler issues a `Query` with those as the key condition and the rest as a filter.
- Otherwise it issues a `Scan` with every filter in the filter expression. `GetList(scope)` scans the whole table. A scan reads, and is billed for, every item in the table.
- `FilterCriteria.FieldName` is a property of the document type; a name set with `[DynamoDBProperty]`, `[DynamoDBHashKey]` or `[DynamoDBRangeKey]` is used as the attribute name, and any other name is used as given. A dotted name (`Address.City`) addresses a nested map attribute.
- `Equal` with a `null` value matches a missing or `NULL` attribute, and `NotEqual` with `null` matches a present, non-`NULL` one; other operations with `null` throw `ArgumentException`. `In` takes a collection of values, which is read once; an empty collection returns nothing without a request, and more than 100 values are split into `IN` groups joined with `OR`. `Contains` uses the DynamoDB `contains` function (substring or set membership). Values are converted the way `DynamoDBContext` stores them, with `DynamoDBEntryConversion.V1` (the context's default, which stores booleans as `N` `1` / `0`) unless another conversion is passed as the `RetrievalHandler` or `SearchHandler` constructor's `conversion`; pass the conversion your context is configured with, such as `DynamoDBEntryConversion.V2` (booleans as `BOOL`), or filters on those values match nothing. A value with no DynamoDB conversion throws `NotSupportedException`.

A filtered `Get` stops reading after a second match and throws `InvalidOperationException` when more than one item matches.

DynamoDB cannot sort or skip by page number on the server, so `Search` reads every matching item, sorts by the `SortCriteria` (property names of the document type) and pages in memory; the total comes from the same read. Keep searches narrow (ideally pinned to a hash key) on large tables.

## Creation

DynamoDB does not generate keys, so a single-entity `Create` throws `InvalidOperationException` before writing when `Identifier` is unset: `null`, or the default value for value-type identifiers (`0`, `Guid.Empty`) unless `CreationOptions` is created with `allowDefaultIdentifier: true`. Set the identifier yourself or pass an `IdentifierFactory` in `CreationOptions`.

## Upgrading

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
