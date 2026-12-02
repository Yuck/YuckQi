# YuckQi.Data.MemDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for an in-memory "database" backed by `ConcurrentDictionary`, ideal for rapid development and testing without external dependencies.

## Key Types

- **`CreationHandler`** &ndash; adds entities to the in-memory store
- **`RevisionHandler`** &ndash; updates entities in-place
- **`PhysicalDeletionHandler`** &ndash; removes entities from the store
- **`RetrievalHandler`** &ndash; retrieves entities by identifier or filter criteria using compiled expression predicates
- **`SearchHandler`** &ndash; paginated search with filtering and sorting
- **`UnitOfWork` / `UnitOfWork<TScope>`** &ndash; manages typed `ConcurrentDictionary` instances per entity type; `GetEntities<TDomainEntity, TIdentifier>()` provides direct access to the underlying store; changes are applied immediately and `SaveChanges()` / `SaveChanges(CancellationToken)` are no-ops (no transactional semantics)

## Filtering

`RetrievalHandler` and `SearchHandler` compile all filter criteria into one predicate per query and reuse it for every entity; a search reuses it for the total count too.

- Filters apply to public instance properties. Each segment of `FieldName` matches a property name exactly first, then ignoring case; fields and non-public properties throw `ArgumentException`.
- Filter values are converted to the property type: `30` matches an `Int32?` property, `30L` or `2.0` an `Int32` property, `CustomerStatus.Active` an `Int32` property, `1` or `"Active"` an enum property, `0.1` a `Single` property, and a `String` a `Guid` property. A fractional value for an integer property, such as `1.5` for an `Int32` property, an out-of-range value, or a value that cannot be converted throws `ArgumentException`.
- A `String` for a `DateTime` property is parsed with the invariant culture. When it ends in `Z` or an offset, such as `2024-01-01T02:00:00+02:00`, it is converted to UTC; otherwise it is used as written. `DateTime` comparisons ignore `DateTimeKind`, so store UTC values to compare them with zoned strings.
- A `null` value matches `null` property values. Against a non-nullable value-type property it never matches `Equal` or an ordering operation, and always matches `NotEqual`.
- Enum properties support ordering operations, which compare the underlying values.
- `Equal`, `NotEqual` and `In` on an `Object` or interface property compare with `Object.Equals`, so a boxed `5` matches `5`.
- `In` takes any `IEnumerable` and converts each item to the property type; a `null` item matches `null` property values. A `String` or other non-enumerable value is compared with `Equal`, except that a `String` for a `Char` property matches any of its characters.
- Dotted paths such as `Address.City` filter on nested properties. When an object along the path is `null`, the value is `null`.
- `Contains` is a substring match on the property value, or on its `ToString()` for a non-string property. A `null` property value never matches. The comparison is `StringComparison.OrdinalIgnoreCase` by default; pass another `StringComparison` as `containsComparison` to the `RetrievalHandler` or `SearchHandler` constructor, such as `StringComparison.Ordinal` for a case-sensitive match.
- Unknown field names, unsupported operations and unconvertible values throw when the query runs, even when the store is empty.

Entities are stored by `Identifier`. `Create` throws `InvalidOperationException` when it is unset: `null`, or the default value for value-type identifiers (`0`, `Guid.Empty`) unless `CreationOptions` is created with `allowDefaultIdentifier: true`. Set the identifier yourself or pass an `IdentifierFactory` in `CreationOptions`. `Revise` and `Delete` reject only `null` identifiers, so an entity stored under `0` can still be revised and deleted.

Upgrading to 10.5.0:

- `Create` with a value-type identifier left at its default now throws `InvalidOperationException`, as it does for `null`. The entity used to be stored under key `0` / `Guid.Empty`, and the next unset entity then failed with `CreationException`. Pass `allowDefaultIdentifier: true` to keep storing default identifiers.
- Searches with several sort criteria now sort by the first criterion and break ties with the later ones. The last criterion used to be the primary sort.
- Sorts on dotted paths such as `Address.City` now work; they used to throw `ArgumentException`. When an object along the path is `null`, such as an entity whose `Address` is `null`, the sort value is `null`, which sorts first when ascending and last when descending.
- Filter values are converted to the property type. Values such as `30` for an `Int32?` property, `30L` for an `Int32` property, an `Int32` for an enum property, a `null` for a value-type property, or a `List<Object>` for `In` used to throw `InvalidOperationException` or `ArgumentException`. Values that cannot be converted, or would lose precision, now throw `ArgumentException`.
- Filters are compiled once per query instead of once per entity and criterion. Unknown field names, unsupported operations and invalid `Contains` values now throw even when the store is empty.
- Filters on dotted paths such as `Address.City` now work; they used to throw `ArgumentException`.
- `Contains` no longer matches a `null` string property when the search text is empty, and no longer throws `NullReferenceException` for a `null` non-string property. Its comparison can be set with the new `RetrievalHandler` and `SearchHandler` constructors that take a `containsComparison`; the constructors that take only the entities are unchanged and keep `StringComparison.OrdinalIgnoreCase`.
- Filters on non-public properties now throw `ArgumentException`; they used to be matched.

## Dependencies

- [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data)

## Installation

```shell
dotnet add package YuckQi.Data.MemDb
```
