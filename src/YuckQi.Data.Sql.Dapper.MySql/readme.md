# YuckQi.Data.Sql.Dapper.MySql

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for MySQL databases using Dapper.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; MySQL-specific `ISqlGenerator` implementation using backtick-quoted identifiers, `LIMIT`/`OFFSET` pagination, and `lower(convert(column using utf8mb4)) collate utf8mb4_bin LIKE lower(value)` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive, accent-sensitive substring match whatever the connection or column collation, including on `BINARY`, `VARBINARY` and `BLOB` columns, which `lower()` alone leaves unchanged). A search orders by its sort and then by the record's key columns
- **Handlers** &ndash; use `RetrievalHandler`, `SearchHandler`, `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from YuckQi.Data.Sql.Dapper with this package's `SqlGenerator`: `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. They bind values with the generator's `DbTypeMap` unless you pass a map. A generated key is read back with `last_insert_id()`, which only reports `AUTO_INCREMENT` columns, so the generated key must be the table's `AUTO_INCREMENT` column: with another numeric key, `Create` returns the `AUTO_INCREMENT` value as the key, and a key that isn't a number throws `InvalidOperationException` before the insert. The insert resets it to `0` first and reads `0` as `null`, so a key filled by a trigger or a column default, on a table with no `AUTO_INCREMENT` column, makes `Create` throw `CreationException` instead of returning the key of an earlier insert on the same connection. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper) for which columns they read and write and how identifiers are mapped to keys

Each handler has an overload with an explicit `TRecord` type parameter for domain-to-record mapping.

Table and column names are quoted as written. MySQL compares column names without regard to case, but table names follow the server's `lower_case_table_names` setting, which is case-sensitive by default on Linux, so give `[Table]` the stored name, such as `[Table("customer")]`.

## Connection Settings

- **`UseAffectedRows`** must stay `false`, its default. When it is `true`, MySQL counts only the rows an update changed, so revising an entity without changing anything reports no rows and `Revise` throws `RevisionException`.
- **Multi-statement commands** must be allowed. `Create` for a record with a generated key sends `do last_insert_id(0); insert ...; select ...` as one command, which fails with a syntax error under `AllowBatch=false` in MySql.Data, or through a proxy that rejects batches. Records with other keys are inserted with a single statement.
- **`NO_BACKSLASH_ESCAPES`** &ndash; `Contains` works when `sql_mode` includes it. With MySqlConnector, also set `NoBackslashEscapes=true`, so the driver doesn't double the backslashes in parameter values.

Upgrading to 10.6.0:

- `NotEqual` filters with a value also return rows where the column is `NULL`, and sorted searches also order by the key columns. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper).
- `Create` throws `InvalidOperationException` before the insert when the generated key isn't a number, such as an `[IgnoreInsert]` `Guid` or `String`. It used to insert the row and then fail, or return the value of another `AUTO_INCREMENT` column.
- `DbTypes` is removed. Use the generator's `DbTypeMap` (`new SqlGenerator<Customer>().DbTypeMap`) instead of `DbTypes.Default`; it holds the same entries, and every generator returns the same map.
- `Contains` no longer ignores accents: `resume` used to match `résumé` under MySQL 8's default collation, unlike the other providers.
- `Contains` no longer fails with "Incorrect arguments to ESCAPE" when `sql_mode` includes `NO_BACKSLASH_ESCAPES`.

Upgrading to 10.5.0:

- This package no longer has handler classes. Use `RetrievalHandler` and `SearchHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Read`, and `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Write`, passing this package's `SqlGenerator` as the first constructor argument: `new RetrievalHandler<Customer, Int32, IDbTransaction>()` becomes `new RetrievalHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. The handlers still use `DbTypes.Default` unless you pass a map.
- Create, revise, delete and get-by-identifier no longer go through Dapper.SimpleCRUD. `DateOnly` and `TimeOnly` properties are written without `[Editable(true)]`.
- `DateOnly`, `TimeOnly`, `Int16` and `Byte[]` filter values are bound as `date`, `time`, `smallint` and `varbinary`. `DbTypes.Default` exposes the type map the handlers use.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.MySql
```
