# YuckQi.Data.Sql.Dapper.SqlServer

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for SQL Server databases using Dapper.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; SQL Server-specific `ISqlGenerator` implementation using bracket-quoted identifiers, `OFFSET ... FETCH` pagination, and `lower(cast(column as nvarchar(max))) LIKE lower(value)` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive substring match whatever the column collation, including on legacy `text` and `ntext` columns; `[` is treated as a literal via `REPLACE`). Use it on text columns: the cast turns a `float` into scientific notation (`1.23457e+006`) and a `datetime` into `Jan  1 2026 10:00AM`, which rarely contain the value searched for. A search with no sort orders by the record's key columns, or by `(select null)` when the record has no key, because SQL Server rejects `OFFSET ... FETCH` without `ORDER BY`
- **`SqlGenerator.DbTypeMap`** &ndash; the `DbTypeMap` this package's `SqlGenerator` gives the handlers, which use it unless you pass a map; start a custom map from it with `With(type, dbType)`. Strings are bound as `DbType.String` (`nvarchar`), so non-ASCII filter values such as `東京` match on `nvarchar` columns
- **Handlers** &ndash; use `RetrievalHandler`, `SearchHandler`, `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from YuckQi.Data.Sql.Dapper with this package's `SqlGenerator`: `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. They bind values with the generator's `DbTypeMap` unless you pass a map. A generated key is captured with `output inserted.[Id] into` a table variable and then selected, so it is read back for identity columns, sequence and `newsequentialid()` defaults, and tables with enabled triggers. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper) for which columns they read and write and how identifiers are mapped to keys

Each handler has an overload with an explicit `TRecord` type parameter for domain-to-record mapping.

## `varchar` Columns

An `nvarchar` parameter compared with a `varchar` column makes SQL Server convert the column, which can stop it using an index on that column. If your filtered columns are `varchar` and their values fit the column's code page, bind strings as `varchar` instead:

```csharp
var dbTypeMap = new SqlGenerator<Customer>().DbTypeMap.With(typeof(String), DbType.AnsiString);
var handler = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(), dbTypeMap);
```

Characters the code page can't hold become `?` in an `AnsiString` parameter, so those filter values match nothing.

Upgrading to 10.6.0:

- `DbTypes` is removed. Use the generator's `DbTypeMap` (`new SqlGenerator<Customer>().DbTypeMap`) instead of `DbTypes.Default`; it holds the same entries, and every generator returns the same map.
- `SByte`, `UInt16`, `UInt32` and `UInt64` values are bound as `smallint`, `int`, `bigint` and `decimal`. SqlClient rejected them.

Upgrading to 10.5.0:

- This package no longer has handler classes. Use `RetrievalHandler` and `SearchHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Read`, and `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Write`, passing this package's `SqlGenerator` as the first constructor argument: `new RetrievalHandler<Customer, Int32, IDbTransaction>()` becomes `new RetrievalHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. The handlers still use `DbTypes.Default` unless you pass a map.
- Create, revise, delete and get-by-identifier no longer go through Dapper.SimpleCRUD. `DateOnly` and `TimeOnly` properties are written without `[Editable(true)]`. Generated keys are read back from `output inserted.[Id] into` a table variable instead of `scope_identity()`, so `[IgnoreInsert]` keys filled by a column default, such as a `uniqueidentifier` with `newsequentialid()`, are now returned too.
- String filter values are bound as `DbType.String` (`nvarchar`) instead of `DbType.AnsiString` (`varchar`). Non-ASCII values used to become `?` and match nothing. Opt back in to `varchar` as shown above if queries on indexed `varchar` columns get slower.
- `DateOnly`, `TimeOnly`, `Int16` and `Byte[]` filter values are bound as `date`, `time`, `smallint` and `varbinary`.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.SqlServer
```
