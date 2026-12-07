# YuckQi.Data.Sql.Dapper.PostgreSql

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for PostgreSQL databases using Dapper.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; PostgreSQL-specific `ISqlGenerator` implementation using double-quoted identifiers (as written, or folded to lower case with `IdentifierCasing.Fold`), `LIMIT`/`OFFSET` pagination, and `ILIKE` with `ESCAPE` for `FilterOperation.Contains` (case-insensitive substring match). A search with no sort orders by the record's key columns
- **`SqlGenerator.DbTypeMap`** &ndash; the `DbTypeMap` this package's `SqlGenerator` gives the handlers, which use it unless you pass a map; start a custom map from it with `With(type, dbType)`
- **Handlers** &ndash; use `RetrievalHandler`, `SearchHandler`, `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from YuckQi.Data.Sql.Dapper with this package's `SqlGenerator`: `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. They bind values with the generator's `DbTypeMap` unless you pass a map. A generated key is read back with `returning`. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper) for which columns they read and write and how identifiers are mapped to keys

Each handler has an overload with an explicit `TRecord` type parameter for domain-to-record mapping.

## Identifier Casing

By default, table and column names are quoted as written, so a `Customer` record reads from `"Customer"`. A table created without quotes, such as `create table customer (id int, name text)`, is stored as `customer`, and the query fails with "relation does not exist". Either create the schema with quoted names that match the record, or fold ASCII letters in names to lower case, as PostgreSQL does for unquoted names:

```csharp
var handler = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(IdentifierCasing.Fold));
```

Folding doesn't add underscores, so map snake_case columns with `[Column("display_name")]`.

Folding applies to every statement the generator builds, including get-by-identifier, insert, update and delete, so pass the same generator to every handler for the record.

Upgrading to 10.6.0:

- `DbTypes` is removed. Use the generator's `DbTypeMap` (`new SqlGenerator<Customer>().DbTypeMap`) instead of `DbTypes.Default`; it holds the same entries, and every generator returns the same map.

Upgrading to 10.5.0:

- This package no longer has handler classes. Use `RetrievalHandler` and `SearchHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Read`, and `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Write`, passing this package's `SqlGenerator` as the first constructor argument: `new RetrievalHandler<Customer, Int32, IDbTransaction>()` becomes `new RetrievalHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. The handlers still use `DbTypes.Default` unless you pass a map.
- Create, revise, delete and get-by-identifier no longer go through Dapper.SimpleCRUD. `DateOnly`, `TimeOnly` and array properties such as `IReadOnlyList<Guid>` (`uuid[]`) are written without `[Editable(true)]`; arrays go to Npgsql as one parameter.
- `DateOnly`, `TimeOnly`, `Int16` and `Byte[]` filter values are bound as `date`, `time`, `smallint` and `bytea`.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.PostgreSql
```
