# YuckQi.Data.Sql.Dapper.MySql

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for MySQL databases using Dapper and SimpleCRUD.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; MySQL-specific `ISqlGenerator` implementation using backtick-quoted identifiers, `LIMIT`/`OFFSET` pagination, and `lower(convert(column using utf8mb4)) LIKE lower(value)` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive substring match whatever the connection or column collation, including on `BINARY`, `VARBINARY` and `BLOB` columns, which `lower()` alone leaves unchanged). A search with no sort orders by the record's key columns
- **`RetrievalHandler`** &ndash; concrete retrieval handler pre-configured for MySQL
- **`SearchHandler`** &ndash; concrete paginated search handler pre-configured for MySQL

All handlers provide overloads with an explicit `TRecord` type parameter for domain-to-record mapping.

Table and column names are quoted as written. MySQL compares column names without regard to case, but table names follow the server's `lower_case_table_names` setting, which is case-sensitive by default on Linux, so give `[Table]` the stored name, such as `[Table("customer")]`.

Upgrading to 10.5.0:

- `DateOnly`, `TimeOnly`, `Int16` and `Byte[]` filter values are bound as `date`, `time`, `smallint` and `varbinary`. `DbTypes.Default` exposes the type map the handlers use.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.MySql
```
