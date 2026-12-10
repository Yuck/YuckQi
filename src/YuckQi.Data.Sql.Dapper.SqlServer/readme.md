# YuckQi.Data.Sql.Dapper.SqlServer

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for SQL Server databases using Dapper.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; SQL Server-specific `ISqlGenerator` implementation using bracket-quoted identifiers, `OFFSET ... FETCH` pagination, and `lower(cast(column as nvarchar(max))) LIKE lower(value)` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive substring match whatever the column collation, including on legacy `text` and `ntext` columns; `[` is treated as a literal via `REPLACE`). Use it on text columns: the cast turns a `float` into scientific notation (`1.23457e+006`) and a `datetime` into `Jan  1 2026 10:00AM`, which rarely contain the value searched for. A search orders by its sort and then by the record's key columns, or by `(select null)` when the record has no key, because SQL Server rejects `OFFSET ... FETCH` without `ORDER BY`
- **`SqlGenerator.DbTypeMap`** &ndash; the `DbTypeMap` this package's `SqlGenerator` gives the handlers, which use it unless you pass a map; start a custom map from it with `With(type, dbType)`. Strings are bound as `DbType.String` (`nvarchar`), so non-ASCII filter values such as `東京` match on `nvarchar` columns
- **Handlers** &ndash; use `RetrievalHandler`, `SearchHandler`, `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from YuckQi.Data.Sql.Dapper with this package's `SqlGenerator`: `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. They bind values with the generator's `DbTypeMap` unless you pass a map. A generated key is captured with `output inserted.[Id] into` a table variable and then selected, so it is read back for identity columns, sequence and `newsequentialid()` defaults, and tables with `AFTER` triggers. An `INSTEAD OF INSERT` trigger isn't supported with a generated key: the key is captured before the trigger inserts the row, so `Create` throws `CreationException` even though the trigger may have saved it. Mark the key `[Required]` and assign it, or roll the transaction back. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper) for which columns they read and write and how identifiers are mapped to keys

Each handler has an overload with an explicit `TRecord` type parameter for domain-to-record mapping.

## `varchar` Columns

An `nvarchar` parameter compared with a `varchar` column makes SQL Server convert the column, which can stop it using an index on that column. If your filtered columns are `varchar` and their values fit the column's code page, bind strings as `varchar` instead:

```csharp
var dbTypeMap = new SqlGenerator<Customer>().DbTypeMap.With(typeof(String), DbType.AnsiString);
var handler = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(), dbTypeMap);
```

Characters the code page can't hold become `?` in an `AnsiString` parameter, so those filter values match nothing.

## `datetime` Columns

`DateTime` values are sent as `datetime2`, in filters and in writes, which keeps their full precision in `datetime2` columns. A legacy `datetime` column rounds to 1/300 of a second, so a `datetime2` value with milliseconds rarely equals it. If your columns are `datetime`, bind them as that for every handler of the record:

```csharp
var dbTypeMap = new SqlGenerator<Customer>().DbTypeMap.With(typeof(DateTime), DbType.DateTime);
```

## Limits

SQL Server accepts 2098 parameters in a query, and each value of an `In` filter is one parameter. When a filter needs more, an `In` whose values are all integers or enums, all `Guid`s or all strings is sent as one JSON array and read with `openjson`. That needs database compatibility level 130 (SQL Server 2016) or later, and a string column whose collation differs from the database's can fail with a collation conflict. Other types, such as dates, still fail over the limit; split the filter into several queries.

## Triggers

Inserts, updates and deletes read `@@rowcount` to find out whether they affected a row, so rows written by `AFTER` triggers aren't counted, and the handlers work with `NOCOUNT` on.

Upgrading to 10.6.0:

- `DateTime` values are written as `datetime2`, as filters already bound them, instead of as `datetime`, which rounded them and rejected dates before 1753. For legacy columns, see [`datetime` Columns](#datetime-columns).
- `NotEqual` filters with a value also return rows where the column is `NULL`, and sorted searches also order by the key columns. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper).
- `Create`, `Revise` and `Delete` read `@@rowcount` instead of the driver's row count. `Revise` and `Delete` of a missing row now throw when a trigger writes other rows, and all three succeed with `NOCOUNT` on; they used to throw after writing the row.
- `In` filters with more than 2098 values no longer fail for integers, enums, `Guid`s and strings. See [Limits](#limits).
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
