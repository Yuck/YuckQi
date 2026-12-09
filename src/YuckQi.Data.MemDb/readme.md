# YuckQi.Data.MemDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for an in-memory "database" backed by `ConcurrentDictionary`, ideal for rapid development and testing without external dependencies.

## Key Types

- **`CreationHandler`** &ndash; adds entities to the in-memory store
- **`RevisionHandler`** &ndash; replaces stored entities
- **`PhysicalDeletionHandler`** &ndash; removes entities from the store
- **`RetrievalHandler`** &ndash; retrieves entities by identifier, expression or filter criteria
- **`SearchHandler`** &ndash; paginated search with filtering and sorting
- **`UnitOfWork` / `UnitOfWork<TScope>`** &ndash; stages writes per entity type and applies them to the shared store on `SaveChanges`; `GetEntities<TDomainEntity, TIdentifier>()` returns the staged `ConcurrentDictionary` to construct handlers with

## Behavior

The handlers follow the other providers, so code that works against MemDb also works against a database:

- Expressions passed to `RetrievalHandler` and `SearchHandler` are translated into filter criteria the same way as in the other providers. Only `&&`, comparisons between a member and a value, a `Boolean` member or its negation, `String.Contains`, and `Contains` on a collection of values are supported; `||`, other method calls and comparisons between two members throw `NotSupportedException`.
- Every handler throws `ArgumentNullException` for a `null` scope, and its constructor does for a `null` store. The async overloads throw `OperationCanceledException` for a canceled token without reading or writing anything.
- Searches sort strings by ordinal, so the order does not depend on the current culture and uppercase letters sort before lowercase ones. SQL databases usually sort by a collation that ignores case.
- Searches order entities by `Identifier` when there are no sort criteria, and among those the sort criteria leave equal, so pages do not overlap. Strings compare by ordinal, other identifiers by their own order (`IComparable`), and identifiers without one, such as a plain record struct, by their `ToString()`.
- `Get` with an expression, filter criteria or an object throws `InvalidOperationException` when more than one entity matches, as every other provider does; use `GetList` when several entities can match.
- Entities are copied when they are stored and when they are returned, so changing an entity after `Create`, `Revise` or a read does not change the store until it is passed to `Revise`. The copy is deep: nested objects, collections and arrays are copied, and references shared within one entity, including cycles, stay shared in the copy. Strings, delegates and `Type` instances are not copied. Objects that depend on their reference identity, such as dictionary keys that use reference equality, do not keep working in the copy.

### Unit of Work

`UnitOfWork` takes the shared store: a dictionary from each entity type to its `ConcurrentDictionary<TIdentifier, TDomainEntity>`. The first `GetEntities<TDomainEntity, TIdentifier>()` for an entity type copies that type's store into a staged `ConcurrentDictionary`, and later calls return the same one. Handlers constructed with it read and write the staged entities only.

- `SaveChanges` applies the staged creations, revisions and deletions to the shared store, then reloads the staged entities from the shared store so that changes saved by other units of work become visible. Disposing without `SaveChanges` discards the staged writes.
- When another unit of work saved an entity with an identifier this unit of work created, `SaveChanges` throws `CreationException` and applies nothing. When the entity this unit of work revised is no longer in the store, it throws `RevisionException` and applies nothing. Other conflicts are not detected: the last `SaveChanges` wins. Units of work that save to the same `ConcurrentDictionary` run one after the other, even when each has its own map.
- `GetEntities` and `SaveChanges` throw `ObjectDisposedException` after `Dispose`. So do `Get` by identifier, `Create`, `Revise` and `Delete` in handlers constructed with its staged entities; filtered reads still return what was staged.
- The constructor without a scope creates one with the parameterless constructor of `TScope`, and throws `MissingMethodException` when there is none. `TScope` can be an interface or any other type when you pass the scope yourself.
- `GetEntities` throws `KeyNotFoundException` when the entity type is not in the store, and `InvalidCastException` naming the expected type when its store is not a `ConcurrentDictionary<TIdentifier, TDomainEntity>`.

Handlers constructed with a `ConcurrentDictionary` directly, without a unit of work, write to it immediately.

## Filtering

`RetrievalHandler` and `SearchHandler` compile all filter criteria into one predicate per query and reuse it for every entity; a search reuses it for the total count too.

- Filters apply to public instance properties. Each segment of `FieldName` matches a property name exactly first, then ignoring case; fields and non-public properties throw `ArgumentException`.
- Filter values are converted to the property type: `30` matches an `Int32?` property, `30L` or `2.0` an `Int32` property, `CustomerStatus.Active` an `Int32` property, `1` or `"Active"` an enum property, `0.1` a `Single` property, and a `String` a `Guid` property. A fractional value for an integer property, such as `1.5` for an `Int32` property, an out-of-range value, or a value that cannot be converted throws `ArgumentException`.
- A `String` for a `DateTime` property is parsed with the invariant culture. When it ends in `Z` or an offset, such as `2024-01-01T02:00:00+02:00`, it is converted to UTC; otherwise it is used as written. `DateTime` comparisons ignore `DateTimeKind`, so store UTC values to compare them with zoned strings.
- A `null` value matches `null` property values. Against a non-nullable value-type property it never matches `Equal` or an ordering operation, and always matches `NotEqual`.
- `Equal` and `NotEqual` use the `==` and `!=` operators of the property type, or its `Equals` method when it has none.
- Ordering operations compare strings by ordinal, enums by their underlying values and other types by their operators or `IComparable` implementation. A `null` property value never matches. On a property whose type has no order, they throw `ArgumentException`.
- String `Equal`, `NotEqual` and `In` are ordinal and case-sensitive, and `containsComparison` does not change that, while `Contains` ignores case by default. SQL Server and MySQL ignore case for all of them with their default collations, so a filter that finds `"Acme"` by `"acme"` there finds nothing here.
- `Equal`, `NotEqual` and `In` on an `Object` or interface property compare with `Object.Equals`, so a boxed `5` matches `5`.
- `In` takes any `IEnumerable` and converts each item to the property type; a `null` item matches `null` property values. A `String` or other non-enumerable value is compared with `Equal`, except that a `String` for a `Char` property matches any of its characters.
- Dotted paths such as `Address.City` filter on nested properties. When an object along the path is `null`, the value is `null`.
- `Contains` is a substring match on the property value, or, for a non-string property, on its text in the invariant culture. A collection, whether the property or the filter value, throws `ArgumentException`. A `null` property value never matches. The comparison is `StringComparison.OrdinalIgnoreCase` by default; pass another `StringComparison` as `containsComparison` to the `RetrievalHandler` or `SearchHandler` constructor, such as `StringComparison.Ordinal` for a case-sensitive match.
- Unknown field names, unsupported operations and unconvertible values throw when the query runs, even when the store is empty.

Entities are stored by `Identifier`. `Create` throws `InvalidOperationException` when it is unset: `null`, or the default value for value-type identifiers (`0`, `Guid.Empty`) unless `CreationOptions` is created with `allowDefaultIdentifier: true`. Set the identifier yourself or pass an `IdentifierFactory` in `CreationOptions`. `Revise` and `Delete` reject only `null` identifiers, so an entity stored under `0` can still be revised and deleted.

Upgrading to 10.6.0:

- Searches without sort criteria order by `Identifier`, and other searches use it to break ties. They used to follow the internal order of the store, so pages could repeat or skip entities as it grew.
- `SaveChanges` throws `RevisionException` when another unit of work deleted an entity that this one revised. It used to put the entity back.
- `SaveChanges` detects conflicting creations by units of work that share a store but not the map passed to the constructor. The last one used to win silently.
- Handlers that use the staged entities of a disposed unit of work throw `ObjectDisposedException`. They used to accept writes that were never saved.
- `Equal` and `NotEqual` filters on a property whose type has no `==` operator compare with `Equals`. On a class they used to compare references, so `Equal` never matched; on a struct they threw `InvalidOperationException`.
- Ordering filters on `String`, `Boolean` and other `IComparable` properties work, and throw `ArgumentException` for types with no order. They used to throw `InvalidOperationException`.
- Entities with a long chain of references, such as a `LinkedList<T>` with thousands of items, can be stored. Copying them used to overflow the stack, which ends the process.
- Searches sort strings by ordinal instead of by the current culture, so `A, B, a, b` where it used to be `a, A, b, B`.
- `Contains` formats numbers, dates and other non-string values in the invariant culture instead of the current one. On a collection property it throws `ArgumentException`; it used to search the name of the collection's type. A collection as the value throws too.
- A number for an enum property is checked like one for an integer property: out-of-range and fractional values throw `ArgumentException`, where an out-of-range one used to wrap around, and `1.0` matches `1`, where it used to throw.
- The async overloads observe their `CancellationToken`; they used to ignore it.
- The handler constructors throw `ArgumentNullException` for a `null` store. They used to accept it and throw `NullReferenceException` on first use.
- `UnitOfWork<TScope>` no longer requires `TScope : new()`.
- `SaveChanges` updates the staged entities in place. A read running at the same time could see them all missing for a moment.

Upgrading to 10.5.0:

- `UnitOfWork` now stages writes: they reach the shared store on `SaveChanges` and are discarded on `Dispose`. Writes used to be applied immediately and `SaveChanges` did nothing. Call `SaveChanges` where the writes should be kept.
- `UnitOfWork.GetEntities` returns the unit of work's staged `ConcurrentDictionary<TIdentifier, TDomainEntity>` instead of the shared store as an `IDictionary<TIdentifier, TDomainEntity>`, so it can be passed to the handler constructors without a cast, and requires `TIdentifier : notnull`. A store of the wrong type throws `InvalidCastException` with a message naming the expected type instead of a bare one.
- `RetrievalHandler` now derives from `RetrievalHandlerBase`. `Get` and `GetList` with an expression throw `NotSupportedException` for predicates the other providers cannot translate, such as `||` or method calls other than `String.Contains`; they used to compile and run any expression. Every `RetrievalHandler` method now throws `ArgumentNullException` for a `null` scope, as `SearchHandler` and the write handlers did.
- Entities are copied when stored and returned. Changing an entity after `Create` or after reading it used to change the store without `Revise`, and `Create` and `Revise` used to store the caller's instance.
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
