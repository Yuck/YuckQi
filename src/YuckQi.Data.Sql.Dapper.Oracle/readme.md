# YuckQi.Data.Sql.Dapper.Oracle

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for Oracle databases using Dapper and SimpleCRUD.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; Oracle-specific `ISqlGenerator` implementation using double-quoted identifiers (as written, or folded to upper case with `IdentifierCasing.Fold`), `:param` bind variables, `OFFSET ... FETCH` pagination, and `lower(column) LIKE lower(value)` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive substring match whatever the session or column collation). A search with no sort orders by the record's key columns
- **`DbTypes`** &ndash; `DbTypes.Default` is the `DbTypeMap` the handlers use unless you pass one
- **`RetrievalHandler`** &ndash; concrete retrieval handler pre-configured for Oracle
- **`SearchHandler`** &ndash; concrete paginated search handler pre-configured for Oracle

All handlers provide overloads with an explicit `TRecord` type parameter for domain-to-record mapping.

Statements are sent without a trailing `;`, which ODP.NET rejects outside PL/SQL blocks.

## Identifier Casing

By default, table and column names are quoted as written, so a `Customer` record reads from `"Customer"`. A table created without quotes, such as `create table customer (id number, name varchar2(100))`, is stored as `CUSTOMER`, and the query fails with `ORA-00942` / `ORA-00904`. Either create the schema with quoted names that match the record, or fold names to upper case:

```csharp
var handler = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(IdentifierCasing.Fold));
```

Folding doesn't add underscores, so map snake_case columns with `[Column("display_name")]`.

Folding applies only to filtered `Get`, `GetList`, `Search` and `Count`. Create, revise, delete and get-by-identifier go through SimpleCRUD, which quotes names as written, so records that are also written need `[Table]` and `[Column]` names that match the stored names (with the default `Preserve`) instead.

## Filter Value Types

ODP.NET doesn't bind every `DbType` the other providers use, and Oracle before 23ai has no `BOOLEAN` column type, so `DbTypes.Default` differs from the other providers. These apply to filter values only; create, revise, delete and get-by-identifier go through SimpleCRUD and bind `Guid` and `Boolean` values with Dapper's defaults.

- **`Boolean`** &ndash; bound as `DbType.Int16` with `1` / `0`, for the usual `NUMBER(1)` column. On a 23ai `BOOLEAN` column, pass `DbTypes.Default.With(typeof(Boolean), DbType.Boolean)`.
- **`Guid`** &ndash; bound as `DbType.Binary` with `Guid.ToByteArray()`, for a `RAW(16)` column. ODP.NET binds `DbType.Guid` as a `BLOB`, which can't be compared with `RAW(16)`. `ToByteArray()` uses .NET's byte order, so a `RAW(16)` written in a different byte order, such as by `HEXTORAW` of the GUID's text form, won't match.
- **`DateTime`** &ndash; bound as `DbType.DateTime` (`TIMESTAMP`). ODP.NET doesn't list `DbType.DateTime2`.
- **`DateOnly`** &ndash; bound as `DbType.Date` with a `DateTime` at midnight.
- **`TimeOnly`** &ndash; not mapped, because Oracle has no time-of-day type and ODP.NET binds `DbType.Time` as a `TIMESTAMP`. Register a Dapper `SqlMapper.TypeHandler<TimeOnly>` that matches how your columns store it (for example an `INTERVAL DAY TO SECOND`), or add an entry with `With`.
- **`String`** &ndash; bound as `DbType.AnsiString` (`VARCHAR2`). With an `AL32UTF8` database character set, the default since Oracle 12.2, that holds any character. On another character set, pass `DbTypes.Default.With(typeof(String), DbType.String)` to bind `NVARCHAR2`.

Upgrading to 10.5.0:

- Generated queries no longer end with `;`. Filtered `Get`, `GetList`, `Search` and `Count` used to fail with `ORA-00911` / `ORA-00933`.
- **If you filter on 23ai `BOOLEAN` columns**, pass `DbTypes.Default.With(typeof(Boolean), DbType.Boolean)` to the handlers. `Boolean` filter values are now bound as `1` / `0` for `NUMBER(1)` columns, and comparing a `BOOLEAN` column with a number may fail.
- `Boolean` filter values are bound as `1` / `0` instead of `DbType.Boolean`, `Guid` values as `RAW` bytes instead of `DbType.Guid`, and `DateTime` values as `DbType.DateTime` instead of `DbType.DateTime2`. `DateOnly`, `Int16` and `Byte[]` values are bound as `DATE`, `NUMBER` and `RAW`.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.Oracle
```
