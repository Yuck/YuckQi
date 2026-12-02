# YuckQi.Data.Sql.Dapper.SqlServer

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for SQL Server databases using Dapper and SimpleCRUD.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; SQL Server-specific `ISqlGenerator` implementation using bracket-quoted identifiers, `OFFSET ... FETCH` pagination, and `lower(cast(column as nvarchar(max))) LIKE lower(value)` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive substring match whatever the column collation, including on legacy `text` and `ntext` columns; `[` is treated as a literal via `REPLACE`). A search with no sort orders by the record's key columns, or by `(select null)` when the record has no key, because SQL Server rejects `OFFSET ... FETCH` without `ORDER BY`
- **`DbTypes`** &ndash; `DbTypes.Default` is the `DbTypeMap` the handlers use unless you pass one. Strings are bound as `DbType.String` (`nvarchar`), so non-ASCII filter values such as `東京` match on `nvarchar` columns
- **`RetrievalHandler`** &ndash; concrete retrieval handler pre-configured for SQL Server
- **`SearchHandler`** &ndash; concrete paginated search handler pre-configured for SQL Server

All handlers provide overloads with an explicit `TRecord` type parameter for domain-to-record mapping.

## `varchar` Columns

An `nvarchar` parameter compared with a `varchar` column makes SQL Server convert the column, which can stop it using an index on that column. If your filtered columns are `varchar` and their values fit the column's code page, bind strings as `varchar` instead:

```csharp
var dbTypeMap = DbTypes.Default.With(typeof(String), DbType.AnsiString);
var handler = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(), dbTypeMap);
```

Characters the code page can't hold become `?` in an `AnsiString` parameter, so those filter values match nothing.

Upgrading to 10.5.0:

- String filter values are bound as `DbType.String` (`nvarchar`) instead of `DbType.AnsiString` (`varchar`). Non-ASCII values used to become `?` and match nothing. Opt back in to `varchar` as shown above if queries on indexed `varchar` columns get slower.
- `DateOnly`, `TimeOnly`, `Int16` and `Byte[]` filter values are bound as `date`, `time`, `smallint` and `varbinary`.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.SqlServer
```
