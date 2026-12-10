# YuckQi.Extensions.Mapping.Mapster

An `IMapper` implementation backed by the [Mapster](https://www.nuget.org/packages/Mapster) framework.

## Key Types

- **`DefaultMapper`** &ndash; implements `IMapper` by delegating to a Mapster `IMapper` instance; `Map` requires non-null sources and throws if the mapped result is null, `MapOrNull` short-circuits null sources to null, or to the existing destination for the overloads that take one; accepts an optional `TypeAdapterConfig` (defaults to the global configuration when null); `DefaultMapper.FromMapper` wraps a Mapster `IMapper` you already have

The non-generic overloads check their type arguments before mapping. A source that is not an instance of `sourceType`, or a destination that is not an instance of `destinationType`, throws an `ArgumentException` naming the parameter and both types. Derived types, interface implementations and boxed values for a `Nullable<T>` type pass the check. `MapOrNull` with a null source maps nothing, so it does not check the type arguments.

Mapping into an existing destination updates it, except when its type is a record or otherwise immutable: Mapster then returns a new instance and leaves the destination unchanged. Always use the result. `Map<TSource, TDestination>` maps by `TSource` even when the source is of a derived type, while `Map<TDestination>` maps by the type of the source object.

### Mappings that use dependency injection

`new DefaultMapper(configuration)` uses a plain Mapster `Mapper`, so a mapping that calls `MapContext.Current.GetService<T>()` fails. For those mappings, register Mapster's `ServiceMapper` from [Mapster.DependencyInjection](https://www.nuget.org/packages/Mapster.DependencyInjection) and wrap it:

```csharp
services.AddSingleton(configuration);
services.AddScoped<MapsterMapper.IMapper, ServiceMapper>();
services.AddScoped<IMapper>(t => DefaultMapper.FromMapper(t.GetRequiredService<MapsterMapper.IMapper>()));
```

Upgrading to 10.6.0:

- `DefaultMapper.FromMapper` is new.
- `Map(source, destinationType)` and `MapOrNull(source, destinationType)` are new. `mapper.Map(source, typeof(Order))` used to treat the `Type` object as the destination and throw a Mapster `CompileException`.

Upgrading to 10.5.0:

- `MapOrNull(source, destination)` and `MapOrNull(source, destination, sourceType, destinationType)` return `destination` unchanged when `source` is null. They used to return null.
- The non-generic `Map` and `MapOrNull` overloads throw `ArgumentException` for mismatched type arguments, and `ArgumentNullException` for a null `sourceType` or `destinationType`, whenever the source is not null. Mismatches used to surface as an `InvalidCastException` from inside Mapster.

## Dependencies

- [Mapster](https://www.nuget.org/packages/Mapster)
- [YuckQi.Extensions.Mapping.Abstractions](https://www.nuget.org/packages/YuckQi.Extensions.Mapping.Abstractions)

## Installation

```shell
dotnet add package YuckQi.Extensions.Mapping.Mapster
```
