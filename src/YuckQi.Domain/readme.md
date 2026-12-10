# YuckQi.Domain

A .NET library for bootstrapping a domain model project. Provides base entity types, value objects, and aspect interfaces for building rich domain models.

## Key Types

### Entities

- **`IDomainEntity<TIdentifier>`** &ndash; interface for entities with a typed `Identifier` that may be unset
- **`DomainEntityBase<TIdentifier>`** &ndash; abstract record implementing `IDomainEntity`
- **`TypeEntityBase<TIdentifier>`** &ndash; abstract record for lookup/type entities with `Name` and optional `ShortName`
- **`IIdentifier`** &ndash; optional interface for value-object identifiers that decide for themselves, through `HasValue`, whether they are set
- **`IdentifierExtensions.IsSet()`** &ndash; returns whether an identifier has been assigned

#### Unset identifiers

`Identifier` is declared `TIdentifier?`, but that only makes it nullable for reference types. For value types it is never null: an unassigned `Int32` identifier is `0` and an unassigned `Guid` is `Guid.Empty`. `identifier.IsSet()` therefore treats both `null` and `default(TIdentifier)` as unset, along with an empty `String`.

A value-object identifier counts as unset only when it equals `default`: a `record struct` wrapping `Guid.Empty` is unset, while a non-null class instance is always set. Implement `IIdentifier` to make both forms agree. `IsSet()` then returns `HasValue` for any non-null identifier:

```csharp
public sealed record OrderId(Guid Value) : IIdentifier
{
    Boolean IIdentifier.HasValue => Value != Guid.Empty;
}
```

Implementing `HasValue` explicitly, as here, keeps it out of serialized and mapped output.

Identifier types must implement `IEquatable<T>` for themselves, as `Int32`, `Guid`, `String` and every record do. The constraint makes the compiler reject types that compare only by reference, such as arrays, which MemDb lookups and identifier checks would not match. Enums don't implement `IEquatable<T>` either; to key a lookup entity by one, wrap it in a record struct:

```csharp
public readonly record struct OrderStatusId(OrderStatus Value);
```

#### Equality

Entities are records, so they compare by value: two instances are equal when their runtime type and every property, including `Identifier`, are equal. Two distinct unsaved entities with the same values are equal, and the same entity before and after a change is not. Assigning `Identifier` (which creation handlers do after an insert) or changing any other property also changes the hash code. Don't keep entities in a `HashSet`, a dictionary key or anything else that relies on a stable hash code while they can still change; key by `Identifier` instead.

Upgrading to 10.6.0:

- An empty `String` identifier is unset. It used to count as set, so an entity bound from a blank form field skipped `IdentifierFactory` and was stored under an empty key.
- `IIdentifier` is new. Identifiers that don't implement it behave as before.

Upgrading to 10.5.0:

- `IdentifierExtensions.IsSet()` is new. The creation handlers in [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) use it by default, so a created entity whose identifier is `0` or `Guid.Empty` is treated like one whose identifier is `null`. Entities that really use the default value as an identifier need `CreationOptions` with `allowDefaultIdentifier: true`.

### Value Objects

- **`IPage` / `IPage<T>`** &ndash; interfaces for paging metadata (`PageNumber`, `PageSize`, `Items`, `TotalCount`)
- **`Page` / `Page<T>`** &ndash; record implementations of the paging interfaces
- **`PageExtensions.GetOffset()`** &ndash; returns the number of items before a page, `(PageNumber - 1) * PageSize`, after checking that the page is valid
- **`PageExtensions.ThrowIfInvalid()`** &ndash; checks any `IPage`, including your own implementations, against the paging rules; `ThrowIfInvalid(maximumPageSize)` also rejects a larger page

#### Paging rules

`PageNumber` and `PageSize` must be at least 1, and the page must not start past `Int32.MaxValue` items. `ThrowIfInvalid()` and `GetOffset()` throw `ArgumentOutOfRangeException` for a page that breaks these rules. `Page` itself holds whatever values it is given, so a page built from a query string is checked where it is used: the search handlers in [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) call `ThrowIfInvalid()` on the page before querying. Call it yourself to reject a bad page earlier, for example while binding a request. `PageSize` has no upper limit by default, so a page size taken from a request can load a whole table: limit it with `page.ThrowIfInvalid(100)`, or by overriding `MaximumPageSize` in a search handler.

`Page<T>` throws `ArgumentNullException` for `null` `Items`, both in its constructor and in a `with` expression. Two `Page<T>` instances are equal when their page number, page size, total count and items are equal, with items compared in order using the default equality of `T`. Because order matters, use an ordered collection such as a list or an array for `Items`: two pages that hold the same items in a `HashSet<T>` can enumerate them differently and compare unequal.

Upgrading to 10.6.0:

- `Page<T>` throws `ArgumentNullException` when a `with` expression or object initializer sets `Items` to `null`. It used to store the `null` and throw `NullReferenceException` later.
- `ThrowIfInvalid(maximumPageSize)` is new. It throws `ArgumentOutOfRangeException` when `PageSize` is larger.
- `PageGuard` is removed. Call the `ThrowIfInvalid()` extension method in `PageExtensions` instead: `PageGuard.ThrowIfInvalid(page)` becomes `page.ThrowIfInvalid()`. It throws the same exceptions.

Upgrading to 10.5.0:

- `Page<T>` throws `ArgumentNullException` when `Items` is `null`.
- `Page<T>` equality compares `Items` by content. It used to compare the collection by reference, so pages with the same items were not equal.

### Aspects

Optional audit interfaces that domain entities can implement:

| Interface | Purpose |
|-----------|---------|
| `ICreationMoment` | Creation timestamp |
| `IRevisionMoment` | Last-revised timestamp |
| `IDeletionMoment` | Soft-delete timestamp |
| `IActivationMoment` | Activation timestamp |
| `ICreatedBy<TIdentity>` | Creator identity |
| `IRevisedBy<TIdentity>` | Last-reviser identity |

`ICreatedBy<TIdentity>` and `IRevisedBy<TIdentity>` constrain `TIdentity` to `notnull`: an entity that implements them always has a creator and reviser, and code that reads `CreatedBy` or `RevisedBy` does not check for `null`. Assigning them is the entity's job. For a reference-type identity, declare the property `required` so the compiler makes every caller that creates the entity assign it:

```csharp
public record Order : DomainEntityBase<Int32>, ICreatedBy<String>, IRevisedBy<String>
{
    public required String CreatedBy { get; set; }

    public required String RevisedBy { get; set; }
}
```

The creation and revision handlers in [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) reject an unset `CreationMoment` or `RevisionMoment` unless they are set to assign it themselves; see that readme. They do not check `CreatedBy` or `RevisedBy`: only the application knows who is acting, and a value such as `0` can be a real identity. `required` guards against that for value types too, so declare `public required Guid CreatedBy { get; set; }` rather than leaving it to default to `Guid.Empty`, which is saved without an error.

Upgrading to 10.5.0:

- `ICreatedBy<TIdentity>` and `IRevisedBy<TIdentity>` have a `where TIdentity : notnull` constraint. A nullable identity such as `ICreatedBy<String?>` now produces nullable warning CS8714; use a non-nullable identity and assign it. Generic code that passes its own type parameter, such as `class AuditService<TEntity, TId> where TEntity : ICreatedBy<TId>`, produces the same warning until it adds `where TId : notnull`. Value-type identities such as `Guid` are unchanged.

## Installation

```shell
dotnet add package YuckQi.Domain
```
