# YuckQi.Extensions.Mapping.Abstractions

Mapping abstractions for an object-to-object mapper. Defines the `IMapper` interface consumed by other YuckQi libraries to decouple domain-to-data mapping from any specific mapping framework.

## Key Types

- **`IMapper`** &ndash; interface with generic and non-generic `Map` overloads for non-null sources (non-null results; throws if mapping yields null) and matching `MapOrNull` overloads that accept null sources; generic `MapOrNull` methods are constrained to reference types, except `MapOrNull(source, destinationType)`

`MapOrNull` overloads without a destination return null when the source is null. The overloads that take an existing destination return that destination unchanged when the source is null, so `target = mapper.MapOrNull(source, target)` keeps `target`. They never return null.

Always use the result of the overloads that take an existing destination. An implementation may update the destination and return it, or return a new instance and leave the destination as it was, which is what happens for records and other immutable types:

```csharp
order = mapper.Map(changes, order);
```

The overloads differ in which source type picks the mapping:

- `Map<TDestination>(source)` and `Map(source, destinationType)` use the type of the object itself.
- `Map<TSource, TDestination>(source)`, `Map(source, destination)` and the overloads with a `sourceType` use the declared type, `TSource` or `sourceType`. Members that only a derived type has are not mapped, so `Map<Base, Target>(derived)` drops them.

Upgrading to 10.6.0:

- `Map(source, destinationType)` and `MapOrNull(source, destinationType)` are new. `mapper.Map(source, typeof(Order))` used to call the overload that maps into an existing destination, with the `Type` object as the destination. A custom `IMapper` must implement both. Map by the type of the object itself: `TSource` is only there so that the compiler picks these overloads over the ones that take a destination.

Upgrading to 10.5.0:

- The `MapOrNull` overloads that take an existing destination return the destination instead of null when the source is null, and their return types are no longer nullable. Code that checked their result for null to detect a null source must check the source instead.
- Custom `IMapper` implementations must change those two overloads to return `Object` / `TDestination` instead of `Object?` / `TDestination?` (otherwise the compiler reports CS8766) and return the destination when the source is null. Mocks that return null from them need the same change.

## Installation

```shell
dotnet add package YuckQi.Extensions.Mapping.Abstractions
```
