# YuckQi

## Intentional design decisions

These are deliberate. Don't change them, and don't report them as findings in a code review.

- **`TIdentifier` is constrained to `IEquatable<TIdentifier>`** on entities, handlers, identifier extensions and the `NotFound` factories. Don't relax it to `notnull` or remove it, even where the code doesn't call `IEquatable<T>.Equals`. It makes the compiler reject identifier types without value equality (arrays, classes that compare by reference) and `Nullable<T>`. The cost is accepted: enums don't satisfy it, so an enum-keyed entity wraps the enum in a record struct.
