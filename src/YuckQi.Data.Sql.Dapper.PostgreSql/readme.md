# YuckQi.Data.Sql.Dapper.PostgreSql

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for PostgreSQL databases using Dapper.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; PostgreSQL-specific `ISqlGenerator` implementation using double-quoted identifiers (as written, or folded to lower case with `IdentifierCasing.Fold`), `LIMIT`/`OFFSET` pagination, and `cast(column as text) ILIKE value` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive substring match, on columns of any type). A search orders by its sort and then by the record's key columns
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

## Dates and Times

Npgsql chooses a `DateTime` value's type from its `Kind`: `Utc` is sent as `timestamp with time zone`, and `Unspecified` and `Local` as `timestamp without time zone`. Use `Utc` values with `timestamptz` columns and `Unspecified` values with `timestamp` columns.

`DateTimeOffset` values are converted to UTC, because Npgsql rejects any other offset and `timestamptz` doesn't store one. If you pass your own dictionary instead of a map made from the generator's `DbTypeMap`, wrap it in a `DbTypeMap` with `ConvertsOffsetsToUtc = true`.

## Limits

PostgreSQL accepts at most 65535 parameters in a statement, and each value of an `In` filter is one parameter. A filter with more values throws `NpgsqlException`; split it into several queries.

PostgreSQL keeps only the first 63 bytes of a name. A record with a longer property name can't be read back, because the property's name is the name of its column in the result, so creating a `SqlGenerator` for it throws `InvalidOperationException`. Shorten the property's name and map it to its column with `[Column]`.

Upgrading to 10.6.0:

- `DateTimeOffset` values with an offset other than zero are converted to UTC. They used to throw. See [Dates and Times](#dates-and-times).
- `DateTime` filter and key values are sent as the type their `Kind` calls for, as written columns already were, instead of always as `timestamp without time zone`, which threw for `Utc` values.
- `NotEqual` filters with a value also return rows where the column is `NULL`, and sorted searches also order by the key columns. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper).
- `Contains` works on columns that aren't text, such as `integer` and `uuid`. It used to fail with "operator does not exist".
- `SqlGenerator` throws `InvalidOperationException` for a record with a property name over 63 bytes, which used to read back as `null`. See [Limits](#limits).
- `DbTypes` is removed. Use the generator's `DbTypeMap` (`new SqlGenerator<Customer>().DbTypeMap`) instead of `DbTypes.Default`; it holds the same entries, and every generator returns the same map.
- `SByte`, `UInt16`, `UInt32` and `UInt64` values are bound as `smallint`, `integer`, `bigint` and `bigint`. Npgsql rejected them. A `UInt64` too large for `bigint` throws `OverflowException`; for a `numeric` column, pass `new SqlGenerator<Customer>().DbTypeMap.With(typeof(UInt64), DbType.Decimal)`.
- Ascending sorts now put `NULL` values first and descending sorts put them last, as the other providers do, with `nulls first` / `nulls last` on properties that can be `null`. PostgreSQL's default is the opposite. Properties that are keys, `[Required]` or declared non-nullable are sorted as before, so declare a property for a `not null` column non-nullable (`String`, not `String?`). For the others, an index only serves such a sort when it is created in the same order, such as `create index on customer (name nulls first)`.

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
