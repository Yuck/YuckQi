# YuckQi.Application.Core

A .NET library for bootstrapping a domain application project. Provides Mediator pipeline behaviors for logging, validation (FluentValidation), and caching with dependency-graph invalidation.

## Key Types

### Abstractions

- **`IHasCacheInvalidationKeys`** &ndash; aspect marker for Mediator *response* types that trigger cache invalidation; exposes `CacheKeys` (`IReadOnlySet<CacheKey>`) as the seeds to invalidate after the handler runs
- **`IHasCacheKey`** &ndash; aspect marker for cacheable Mediator messages (`IMessage`) with a `CacheKey`
- **`IHasValidationResults`** &ndash; aspect marker for Mediator *response* types that carry validation results; exposes `ValidationResults` (`IReadOnlyCollection<Result>`) for validation behavior
- **`ICacheDependencyGraph`** &ndash; expands a set of cache keys by walking a resource dependency graph (transitive); lives in `YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Abstract.Interfaces`

### Behaviors

Pipeline behaviors are organized by purpose in subfolders and namespaces:

**Caching** (`YuckQi.Application.Core.Behaviors.Caching`)

- **`CacheKey`** &ndash; value object wrapping a cache key string, with implicit conversions to/from `String`
- **`DistributedCacheInvalidationBehavior<TRequest, TResponse>`** &ndash; Removes keys from `IDistributedCache` after the handler runs when `TResponse` implements `IHasCacheInvalidationKeys`; expands seeds through required `ICacheDependencyGraph`
- **`DistributedCachingBehavior<TRequest, TResponse>`** &ndash; Uses `IDistributedCache` to cache responses for cacheable requests; configured through `DistributedCachingBehaviorOptions`
- **`DistributedCachingBehaviorOptions`** &ndash; `CacheDuration` (absolute expiration, must be positive; one hour by default, `null` for none) and `SerializerOptions` (`JsonSerializerOptions` used to store and read responses; `null` uses System.Text.Json defaults plus the `YuckQi.Domain.Validation` result converters). Has a parameterless constructor and settable properties, so it works with `services.Configure<T>(...)` and configuration binding
- **`MemoryCacheInvalidationBehavior<TRequest, TResponse>`** &ndash; Removes keys from `IMemoryCache` after the handler runs when `TResponse` implements `IHasCacheInvalidationKeys`; expands seeds through required `ICacheDependencyGraph`
- **`MemoryCachingBehavior<TRequest, TResponse>`** &ndash; Uses `IMemoryCache` to cache responses for cacheable requests; configured through `MemoryCachingBehaviorOptions`
- **`MemoryCachingBehaviorOptions`** &ndash; `CacheDuration` (absolute expiration, must be positive; `null` for none), `SerializerOptions` (`JsonSerializerOptions` used to snapshot responses; `null` uses System.Text.Json defaults plus the `YuckQi.Domain.Validation` result converters) and `Size` (the entry's `MemoryCacheEntryOptions.Size`, default `1`, must not be negative; counts against `MemoryCacheOptions.SizeLimit`; each generation token adds a further `1`, see *Generations* below). Has a parameterless constructor and settable properties, so it works with `services.Configure<T>(...)` and configuration binding

**Caching dependency graph** (`YuckQi.Application.Core.Behaviors.Caching.DependencyGraph`)

- **`CacheKeyParts`** / **`CacheKeyContext`** &ndash; structured cache key parse result and factory callback context
- **`CacheDependencyGraph`** &ndash; default `ICacheDependencyGraph` implementation; use `Create(...)` or `Empty`, then register as `ICacheDependencyGraph`. When a dependency factory throws, expansion continues with the other factories and then throws `CacheDependencyExpansionException`

**Caching dependency graph builders** (`YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Builders`)

- **`CacheDependencyGraphBuilder`** / **`CacheResourceDependencyBuilder`** &ndash; fluent configuration of which resources invalidate which dependents

**Caching dependency graph exceptions** (`YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Exceptions`)

- **`CacheDependencyExpansionException`** &ndash; an `AggregateException` of the factory failures whose `ExpandedCacheKeys` holds every key that could still be expanded; the invalidation behaviors invalidate those keys

**Caching dependency graph factories** (`YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories`)

- **`CacheKeyFactory`** &ndash; creates and parses structured cache keys (`resource`, `resource:identifier`, `resource:identifier;name=value`). Segments are percent-escaped, values are formatted with the invariant culture, and parameters are sorted by name, so `TryParse` returns exactly what `Create` was given

**Logging** (`YuckQi.Application.Core.Behaviors.Logging`)

- **`LoggingBehavior<TRequest, TResponse>`** &ndash; Logs when message handling starts and when it completes, fails or is canceled, with the elapsed time. A failure is logged as an error with the exception and then rethrown; an `OperationCanceledException` thrown after the request's token is canceled is logged at information level and rethrown.

**Validation** (`YuckQi.Application.Core.Behaviors.Validation`)

- **`ValidationResponse`** / **`ValidationResponse<T>`** &ndash; recommended Mediator `TResponse` for use with `ValidationBehavior`. Implements `IHasValidationResults`. On validation failure the behavior returns `new ValidationResponse` / `new ValidationResponse<T> { ValidationResults = … }` with `Value` left null; on success handlers return the envelope with `Value` set. Keep payload/`T` free of validation concerns (and free of the `new()` constraint), so `required` members on payloads remain valid. Two responses are equal when their `Value` and their `ValidationResults`, compared item by item in order, are equal.
- **`ValidationBehavior<TRequest, TResponse>`** &ndash; Runs FluentValidation validators and short-circuits on error when `TResponse` implements `IHasValidationResults` (prefer `ValidationResponse` / `ValidationResponse<T>` as `TResponse`). Validators are resolved as `IEnumerable<IValidator<TRequest>>`, the service type that `AddValidatorsFromAssembly` / `AddValidatorsFromAssemblyContaining` register, and run one at a time in registration order, so validators can share a scoped `DbContext` or connection. Only results that have details are reported, as plain `Result` instances that carry the details but not the request. When none of them has an error, the handler runs and the behavior returns a shallow copy of its response with those results (warnings) appended to `ValidationResults`. The handler's own instance is not changed, so a response held in a cache or shared between requests does not pick up warnings. A `null` response is returned as is.

Upgrading to 10.6.0:

- `CacheKeyFactory.Create` formats collections, tuples, records, anonymous types, and classes and structs without their own `ToString()` by the values they hold. They used to become their type name, such as `System.Int32[]`, or go through the culture-sensitive `ToString()` of a record, so requests with different lists shared a key and were served each other's responses. Such a value without public properties now throws `ArgumentException`. Keys with these values are spelled differently, so entries cached before are not read.
- Invalidating a key with an identifier invalidates every key with that resource and identifier, whatever its parameters. `order:42;customer=7` used to leave `order:42` cached, and the other way round. A cached read of a key with parameters reads one more token, see *Generations*, so its entries from earlier versions are not read.
- The invalidation behaviors finish invalidating after the request's token is canceled. The distributed one used to stop and throw `OperationCanceledException`, which left stale entries and reported a completed command as failed.
- `DistributedCachingBehaviorOptions.CacheDuration` is one hour by default. It used to be `null`, so entries orphaned by an invalidation stayed in the distributed cache forever. Set it to `null` to keep entries without an expiration.
- A cached entry is only read while the JSON shape of the response type is the same: its properties and theirs, enum members, derived types and custom converters. After a deploy that changes it, entries written before are misses. They used to be read with default values in the new properties. Entries from earlier versions are not read.
- `MemoryCachingBehaviorOptions.CacheDuration` and `DistributedCachingBehaviorOptions.CacheDuration` throw `ArgumentOutOfRangeException` when set to zero or less. Such a value used to be accepted, and every cached request then threw after its handler had run. Use `null` for no expiration.
- A request whose `CacheKey` is `default` is not cached, and a warning is logged. All such requests used to share one entry and get each other's responses. `default(CacheKey)` converts to an empty string instead of `null`.
- `CacheKeyFactory.TryParse` rejects lowercase escapes such as `%3a`, which `Create` never writes. A hand-written key that uses them is treated as an opaque key.
- `ValidationResponse` and `ValidationResponse<T>` equality compares `ValidationResults` item by item, in order, instead of by reference.

Upgrading to 10.5.0:

- `ValidationBehavior` depends on `IEnumerable<IValidator<TRequest>>` instead of `IEnumerable<AbstractValidator<TRequest>>`. Validators registered through FluentValidation's DI extensions now run; before, they were never resolved and requests reached handlers unvalidated. Validators registered only as `AbstractValidator<TRequest>` must be registered as `IValidator<TRequest>`.
- Validators run sequentially instead of concurrently.
- A failed validation's `ValidationResults` no longer include empty results from validators that passed.
- On success, warning results are returned on a shallow copy of the handler's response instead of being dropped. When there are warnings, the returned instance is not the one the handler returned.
- Validator rules with `Severity.Warning` or `Severity.Info` no longer short-circuit; the handler runs and those failures are returned as warnings. Validation results carry the failure's FluentValidation `ErrorCode` instead of always `InvalidRequestDetail` (see `YuckQi.Domain.Validation`).
- `LoggingBehavior` logs failures (error level, with the exception) and cancellations, with the elapsed time.
- `MemoryCachingBehaviorOptions` and `DistributedCachingBehaviorOptions` are no longer positional records. They have a parameterless constructor and settable `CacheDuration` / `SerializerOptions` properties (plus `Size` on the memory options), so `services.Configure<T>(...)` and configuration binding work; before, both threw `MissingMethodException`. `new MemoryCachingBehaviorOptions(duration)` still compiles, but deconstruction and positional `with` patterns do not. Each type moved to its own file.
- Cached entries carry the response type. A response cached under a key is only returned to a request with the same `TResponse`; any other type, and entries written by earlier versions, are treated as a miss and overwritten. Before, `DistributedCachingBehavior` deserialized another type's JSON into a mostly default `TResponse` and returned it as a hit.
- `MemoryCachingBehavior` stores a JSON snapshot of the response and returns a fresh copy on every hit, as `DistributedCachingBehavior` does. Mutating a returned response no longer changes what later callers get. Responses cached in memory must now round-trip through `System.Text.Json`.
- Both caching behaviors check every response before storing it: it is serialized as `TResponse`, compared with its serialization as its runtime type, read back, and serialized again. A response that loses data on the way (non-public setters, get-only properties backed by private fields, a derived type returned for a base `TResponse`) or cannot be read back is returned uncached and a warning is logged, instead of being cached and later returned with missing data.
- When `SerializerOptions` is `null`, the behaviors use System.Text.Json defaults plus `AddResultJsonConverters()`, so `ValidationResponse<T>` with warnings is cached without extra setup. Custom `SerializerOptions` must call `AddResultJsonConverters()` themselves if responses carry `Result` values.
- Responses that are `null`, or that implement `IHasValidationResults` and contain a result that is not valid, are no longer cached.
- `MemoryCachingBehavior` sets `MemoryCacheEntryOptions.Size` (`MemoryCachingBehaviorOptions.Size`, default `1`). Before, a memory cache with `SizeLimit` rejected every entry and caching was silently disabled.
- `DistributedCachingBehavior` and `DistributedCacheInvalidationBehavior` rethrow an `OperationCanceledException` raised after the request's token is canceled. Before, a canceled read fell through to the handler with the canceled token, and invalidation logged one warning per key and returned normally.
- `CacheKeyFactory.Create` percent-escapes `%`, `:`, `;`, `=` and `#` in the resource, identifier, parameter names and parameter values (`%25`, `%3A`, `%3B`, `%3D`, `%23`), and `TryParse` decodes them. `Create("order", "A;region=eu")` is `order:A%3Bregion%3Deu` and parses back to identifier `A;region=eu`; before, it parsed as identifier `A` with parameter `region=eu`, and dependents were built from the wrong identifier. Keys whose segments contain these characters are spelled differently than before.
- `CacheKeyFactory.Create` formats identifiers and parameter values with `CultureInfo.InvariantCulture`, and `DateTime`, `DateTimeOffset`, `DateOnly` and `TimeOnly` with the round-trip `"O"` format. Before, they used the current culture, so nodes with different cultures sharing a distributed cache built different keys (`price:1.5` and `price:1,5`).
- `CacheKeyFactory.Create` sorts parameters by name (ordinal), so `("page", 1), ("size", 20)` and `("size", 20), ("page", 1)` produce the same key. A parameter name given more than once throws `ArgumentException`.
- `CacheKeyFactory.TryParse` only accepts keys in the form `Create` produces (parameters may be in any order). It returns `false` for segments that are empty or white space, contain an unescaped `%`, `:`, `;`, `=` or `#`, or contain an escape other than the five above, and for repeated parameter names. It no longer trims parameter names and values. Keys it cannot parse are still cached and invalidated exactly, but the dependency graph does not expand them.
- The caching behaviors store each response under its key plus the current generation token of the key's resource (`order:42#<token>`), and keep the token under `#g:<resource>` (no expiration; in memory, `CacheItemPriority.NeverRemove` and `Size` `1`). Keys `TryParse` rejects are stored under `#r:<key>`, so they cannot collide with tokens or generation-scoped entries. Every cached read first reads the token, which is one more cache round trip for `IDistributedCache`; when the read has to create the token, the entry lookup is skipped. Entries written by earlier versions are not read.
- Invalidating a resource-only key (`CacheKeyFactory.Create("customer-list")`, or `InvalidatesGlobal("customer-list")`) now removes the resource's generation token, which invalidates every key of that resource, including parameterized ones such as `customer-list:search;page=2`. Before, only the entry stored under exactly `customer-list` was removed and parameterized entries were unreachable. In memory, every entry of the resource is evicted at the same time. In a distributed cache, the resource-only entry is removed and the others stay until they expire. Keys with an identifier are still invalidated one at a time. A seed or dependent without an identifier (for example `Invalidates("order-detail")` from a seed that has none) therefore invalidates the whole resource.
- Invalidation also removes the entry stored under exactly the `CacheKey`, so entries written by earlier versions (for example by nodes not yet upgraded that share a distributed cache) or written directly are still invalidated. Nodes on earlier versions do not invalidate entries written by 10.5.0; upgrade every node sharing a cache together, or flush the cache after the upgrade.
- When `MemoryCachingBehavior` cannot store a resource's generation token (a memory cache with `SizeLimit` that is full), the response is returned uncached instead of being stored under a token no later read can find.
- The invalidation behaviors no longer fail a completed command when reading `CacheKeys` or expanding the dependency graph throws. When some dependency factories throw, `CacheDependencyGraph` still expands the others, and the behaviors log a warning and invalidate every key that was expanded. When expansion fails completely, only the seed keys are invalidated (or nothing, if `CacheKeys` threw). A `null` response is returned without invalidating anything instead of throwing `NullReferenceException`.

## Caching guide

Caching is opt-in at the Mediator message/response layer. Reads declare a cache key; writes declare *seed* keys for what changed. A dependency graph expands those seeds so related cached queries are invalidated without listing every dependent key in every handler.

### Mental model

| Role | Responsibility |
|------|----------------|
| **`IHasCacheKey`** (on the *request*) | “This query’s response may be cached under this key.” |
| **`IHasCacheInvalidationKeys`** (on the *response*) | “This command changed these resources” — the **seeds**. |
| **`ICacheDependencyGraph`** | “Given these seeds, also invalidate these related keys.” |
| **Caching behaviors** | Get/set on cache hit/miss (reads). |
| **Invalidation behaviors** | After the handler, expand seeds and remove keys (writes). |

The graph does **not** discover what changed. Handlers (via the response) still supply seeds. The graph only expands them.

### Cache key format

Use `CacheKeyFactory` so read keys and invalidation seeds share one vocabulary.

| Form | Example | Meaning |
|------|---------|---------|
| Resource only | `order-list` | Global / aggregate key (no entity id); invalidating it invalidates every key of the resource |
| Resource + identifier | `order:42` | Entity-scoped key |
| Resource + identifier + parameters | `order:42;customer=7` | Entity key plus context used when expanding dependents, or a query's arguments |

```csharp
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Factories;

CacheKeyFactory.Create("order-list");
CacheKeyFactory.Create("order", orderId);
CacheKeyFactory.Create("order", orderId, ("customer", customerId));
```

`CacheKeyFactory` makes keys that mean the same thing compare equal on every node:

- `%`, `:`, `;`, `=` and `#` inside a segment are percent-escaped with uppercase digits (`%25`, `%3A`, `%3B`, `%3D`, `%23`), so any identifier or parameter value round-trips through `Create` and `TryParse`: `Create("order", "A;region=eu")` is `order:A%3Bregion%3Deu`.
- Identifiers and parameter values are formatted with `CultureInfo.InvariantCulture` (`IFormattable`), and dates and times with the round-trip `"O"` format, so `1.5m` is always `1.5`.
- Parameters are sorted by name (ordinal), so the order they are passed in does not matter. A name may appear once.
- Other values are formatted by what they hold. A collection becomes `["1","2"]` and a tuple `("1","a")`, with each element formatted the same way and quoted. Elements of a set or dictionary are sorted (ordinal), so equal sets get the same key whatever order they were filled in; other collections keep their order. A record, an anonymous type, or a class or struct that doesn't override `ToString()` becomes its public properties in name order, such as `{Ids=..., Minimum="1.5"}`. A type with its own `ToString()` uses it as it is. A value with no public properties and no `ToString()` of its own, or nested more than 16 levels deep, throws `ArgumentException`. Collections are formatted in the order they enumerate, so two sets or dictionaries that hold the same items in another order make different keys, and miss each other's entries.

`TryParse` only accepts keys in that form; anything else (for example a hand-written `discount:50%`) is cached and invalidated as an opaque key, without dependency expansion.

`CacheKey` is a value object over that string. It converts implicitly to/from `String`. The behaviors own every cache read, write and removal; the store key for an entry is not the `CacheKey` itself (see *Generations* below), so do not read or remove entries directly.

### Generations

`IMemoryCache` and `IDistributedCache` cannot remove keys by prefix, so a write cannot enumerate every cached page of a search. Instead each resource has a generation token stored in the cache under `#g:<resource>`, and the caching behaviors store a response under its key plus the token (`customer-list:search;page=2#<token>`). Invalidating the resource-only key `customer-list` removes the token; the next read creates a new one, so every entry stored under the old token is no longer reachable.

- Put parameterized queries (lists, searches, pages) under a resource of their own, such as `customer-list`, and invalidate it with `InvalidatesGlobal("customer-list")`. Invalidating `customer` this way would also invalidate every `customer:<id>` entry.
- Invalidating a key with an identifier (`order:42` or `order:42;customer=7`) invalidates every key with that identifier, with or without parameters. Keys with parameters have a second token for this, stored under `#g:<resource>:<identifier>`. It expires when it has not been used for `CacheDuration`.
- Every cached read reads the token first: one more round trip for `IDistributedCache`, or two for a key with parameters. A read that has to create a token skips the entry lookup.
- In memory, entries are linked to their generation and evicted as soon as it is invalidated (or the token is evicted).
- In a distributed cache, invalidation removes the resource-only entry, but other entries under the old token stay until they expire, so don't set `CacheDuration` to `null` there unless the cache evicts old entries itself.
- Resource tokens have no expiration. If one is evicted anyway, the next read creates a new one and the resource's entries are treated as misses. If a memory cache with `SizeLimit` is too full to store a token, responses for that resource are not cached until there is room.
- Keys `TryParse` rejects have no generation; they are stored under `#r:<key>` and removed as they are.
- Invalidation also removes anything stored under exactly the `CacheKey`, for entries written by earlier versions or written directly.

### Configuring the dependency graph

Register one `ICacheDependencyGraph` for the host. Edges are authored by **resource name** (the segment before `:`), not by full key strings.

```csharp
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph;
using YuckQi.Application.Core.Behaviors.Caching.DependencyGraph.Abstract.Interfaces;

services.AddSingleton<ICacheDependencyGraph>(CacheDependencyGraph.Create(graph => graph
    .When("order", order => order
        .Invalidates("order-detail")                          // same identifier → order-detail:42
        .InvalidatesGlobal("order-list")                      // always → order-list
        .InvalidatesFromParameter("customer-summary", "customer")) // from ;customer=… → customer-summary:7
    .When("customer-summary", summary => summary
        .InvalidatesGlobal("dashboard"))));
```

If you are not using graph edges yet, still register a graph — invalidation behaviors require it:

```csharp
services.AddSingleton(CacheDependencyGraph.Empty);
```

#### Builder methods on a resource

For a seed whose resource is `order` (e.g. `order:42;customer=7`):

| Method | Resulting key(s) |
|--------|------------------|
| **`Invalidates("order-detail")`** | Same identifier as the seed → `order-detail:42`. If the seed has no identifier, produces the resource-only key `order-detail`, which invalidates every `order-detail` key. |
| **`InvalidatesGlobal("order-list")`** | Always `order-list` (no identifier). |
| **`InvalidatesFromParameter("customer-summary", "customer")`** | Uses parameter `customer` from the seed → `customer-summary:7`. Skipped if the parameter is missing. |
| **`Invalidates(ctx => …)`** | Custom single key (`CacheKey?`; return `null` to skip) or many keys (`IEnumerable<CacheKey>`). `CacheKeyContext` exposes `Resource`, `Identifier`, `Parameter(name)`, `Key(...)`, and `Global(...)`. |

Expansion is **transitive** and cycle-safe: if `order` invalidates `customer-summary`, and `customer-summary` invalidates `dashboard`, a seed of `order:7` yields `order:7`, `customer-summary:7`, and `dashboard`.

Seeds themselves are always included in the expanded set.

### Wiring pipeline behaviors

The library does not register Mediator behaviors for you. In the host:

1. Register `IMemoryCache` and/or `IDistributedCache`.
2. Register `ICacheDependencyGraph` (configured or `Empty`).
3. Register caching options if you use the caching behaviors.
4. Register the open-generic pipeline behaviors you want (Mediator DI).

Example (memory cache + invalidation):

```csharp
services.AddMemoryCache(t => t.SizeLimit = 1_000);
services.Configure<MemoryCachingBehaviorOptions>(t => t.CacheDuration = TimeSpan.FromMinutes(5));
// or bind from configuration:
// services.Configure<MemoryCachingBehaviorOptions>(configuration.GetSection("Caching:Memory"));
services.AddSingleton<ICacheDependencyGraph>(CacheDependencyGraph.Create(/* … */));

// Register with your Mediator pipeline registration of choice, e.g.:
// services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(MemoryCachingBehavior<,>));
// services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(MemoryCacheInvalidationBehavior<,>));
```

**Pipeline order** is host-defined. Typical expectations:

- **Caching** should run so that on a hit it can short-circuit before the handler (and before invalidation for that same request, which would not apply to a pure read anyway).
- **Invalidation** must run *after* the handler so seeds come from the completed response.
- **Invalidation must wrap the commit.** If the transaction is committed by another behavior (or by the caller, after `Send` returns), a read that runs between the invalidation and the commit caches the old data again, and nothing invalidates it afterwards. Register the invalidation behavior *before* the behavior that commits, so it is the outer of the two, or commit inside the handler.
- Pair memory *or* distributed behaviors with the matching store; do not assume one store’s keys are visible to the other.

### What happens at runtime

#### Cached read (`IHasCacheKey`)

1. `MemoryCachingBehavior` / `DistributedCachingBehavior` reads `request.CacheKey`. A key that is not set (`default(CacheKey)`) makes the request uncacheable: a warning is logged and the handler runs.
2. **Hit** — returns the cached response; the handler is not invoked. Both behaviors store a JSON snapshot tagged with the response type and its JSON shape and return a fresh copy on every hit, so callers can mutate what they get.
3. **Miss** — invokes `next`, then stores the response under the key and the resource's current generation token (optional absolute expiration from options; the memory behavior also sets the entry `Size`). If the token could not be read, the response is returned uncached. A response is stored only if it round-trips through `System.Text.Json` unchanged with the configured `SerializerOptions`; otherwise it is returned uncached and a warning is logged. Responses must therefore be serializable data: public settable properties or constructor parameters, and `TResponse` matching the returned type's shape (collection interfaces such as `IReadOnlyList<T>` are fine).
4. An entry stored for a different `TResponse` under the same key is a miss and is overwritten. Two queries with different response types that share a key evict each other, so give them distinct keys (for example `customer-summary:42` and `customer-detail:42`) and let the dependency graph invalidate both.
5. `null` responses and responses implementing `IHasValidationResults` with a result that is not valid are returned without being cached. Warnings alone do not prevent caching.
6. Cache get/set failures are fail-soft (logged; the request still proceeds). Cancellation of the request's token is not a failure: the `OperationCanceledException` propagates.

#### Write / invalidating response (`IHasCacheInvalidationKeys`)

1. `MemoryCacheInvalidationBehavior` / `DistributedCacheInvalidationBehavior` always invokes `next` first.
2. Reads `response.CacheKeys` (the seeds).
3. Calls `dependencyGraph.GetExpandedCacheKeys(seeds)`. If some dependency factories throw (`CacheDependencyExpansionException`), a warning is logged and the keys that could be expanded are invalidated; if reading the seeds or expanding them fails otherwise, only the seeds are invalidated. The command's response is always returned.
4. Invalidates every expanded key: a resource-only key removes the resource's generation token (invalidating every key of that resource); any other key invalidates every key with the same resource and identifier. The entry stored under exactly the key, if any, is removed too.
5. Remove failures are fail-soft (logged; other keys still attempted). The command has already run, so canceling the request's token does not stop the invalidation.

Handlers never call the cache APIs directly; behaviors own get/set/remove.

### End-to-end example

**Graph** (startup):

```csharp
services.AddSingleton<ICacheDependencyGraph>(CacheDependencyGraph.Create(graph => graph
    .When("order", order => order
        .InvalidatesGlobal("order-list")
        .InvalidatesFromParameter("customer-summary", "customer"))));
```

**Cached query** — same key vocabulary as invalidation:

```csharp
public sealed class GetOrderListQuery : IRequest<IReadOnlyList<OrderDto>>, IHasCacheKey
{
    public CacheKey CacheKey => CacheKeyFactory.Create("order-list");
}

public sealed class GetCustomerSummaryQuery : IRequest<CustomerSummaryDto>, IHasCacheKey
{
    public required Int32 CustomerId { get; init; }

    public CacheKey CacheKey => CacheKeyFactory.Create("customer-summary", CustomerId);
}
```

**Command response** — seed what changed (include parameters the graph needs):

```csharp
public sealed record ReviseOrderResponse(OrderDto? Value, IReadOnlySet<CacheKey> CacheKeys) : IHasCacheInvalidationKeys;

// In the handler, after a successful revise of order 42 for customer 7:
return new ReviseOrderResponse(
    orderDto,
    new HashSet<CacheKey>
    {
        CacheKeyFactory.Create("order", 42, ("customer", 7))
    });
```

**Resulting invalidation** for that seed:

1. Seed: `order:42;customer=7`
2. Graph expands to: `order:42;customer=7`, `order-list`, `customer-summary:7`
3. Invalidation behavior invalidates every `order:42` and `customer-summary:7` key, with or without parameters, and removes the `order-list` generation token, so every `order-list` key is invalidated

Subsequent `GetOrderListQuery` and `GetCustomerSummaryQuery` for customer `7` miss cache and re-run their handlers.

### Practical tips

- Prefer `CacheKeyFactory` everywhere keys are authored so separators, escaping, culture and parameter order stay consistent.
- Give list and search queries their own resource and invalidate it globally (see *Generations*).
- Put on the seed every parameter a dependent edge might need (`InvalidatesFromParameter` / custom factories); missing parameters simply skip that edge.
- Over-invalidation (clearing a list when one row changes) is intentional for correctness; tune edges if that is too aggressive.
- `CacheDependencyGraph.Empty` still invalidates the seeds — useful before you add edges.
- Data-layer handlers stay cache-unaware; keep caching at the application/Mediator boundary.

## Dependencies

- [FluentValidation](https://www.nuget.org/packages/FluentValidation)
- [Mediator.Abstractions](https://www.nuget.org/packages/Mediator.Abstractions)
- [Microsoft.Extensions.Caching.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Caching.Abstractions)
- [Microsoft.Extensions.Caching.Memory](https://www.nuget.org/packages/Microsoft.Extensions.Caching.Memory)
- [Microsoft.Extensions.Logging.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Abstractions)
- [Microsoft.Extensions.Options](https://www.nuget.org/packages/Microsoft.Extensions.Options)
- [YuckQi.Domain.Validation](https://www.nuget.org/packages/YuckQi.Domain.Validation) (project reference)

## Installation

```shell
dotnet add package YuckQi.Application.Core
```
