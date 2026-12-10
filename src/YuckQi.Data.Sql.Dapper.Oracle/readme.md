# YuckQi.Data.Sql.Dapper.Oracle

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for Oracle databases using Dapper.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; Oracle-specific `ISqlGenerator` implementation using double-quoted identifiers (as written, or folded to upper case with `IdentifierCasing.Fold`), `:param` bind variables numbered by position (`:c0` for record values, `:p0` for filter values, so properties named after reserved words such as `Date` or `Level` bind), `OFFSET ... FETCH` pagination, and `lower(column) LIKE lower(value)` with `ESCAPE` for `FilterOperation.Contains` (a case-insensitive substring match whatever the session or column collation). A search orders by its sort and then by the record's key columns
- **`SqlGenerator.DbTypeMap`** &ndash; the `DbTypeMap` this package's `SqlGenerator` gives the handlers, which use it unless you pass a map; start a custom map from it with `With(type, dbType)`
- **Handlers** &ndash; use `RetrievalHandler`, `SearchHandler`, `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from YuckQi.Data.Sql.Dapper with this package's `SqlGenerator`: `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. They bind values with the generator's `DbTypeMap` unless you pass a map. A generated key is read back with `returning ... into` an output parameter. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper) for which columns they read and write and how identifiers are mapped to keys

Each handler has an overload with an explicit `TRecord` type parameter for domain-to-record mapping.

Statements are sent without a trailing `;`, which ODP.NET rejects outside PL/SQL blocks.

## Identifier Casing

By default, table and column names are quoted as written, so a `Customer` record reads from `"Customer"`. A table created without quotes, such as `create table customer (id number, name varchar2(100))`, is stored as `CUSTOMER`, and the query fails with `ORA-00942` / `ORA-00904`. Either create the schema with quoted names that match the record, or fold names to upper case:

```csharp
var handler = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(IdentifierCasing.Fold));
```

Folding doesn't add underscores, so map snake_case columns with `[Column("display_name")]`.

Folding applies to every statement the generator builds, including get-by-identifier, insert, update and delete, so pass the same generator to every handler for the record.

## Filter Value Types

ODP.NET doesn't bind every `DbType` the other providers use, and Oracle before 23ai has no `BOOLEAN` column type, so the generator's `DbTypeMap` differs from the other providers. These apply to filter values and keys, and the `Guid`, `Boolean` and `DateOnly` entries also apply to column values written by create and revise.

- **`Boolean`** &ndash; bound as `DbType.Int16` with `1` / `0`, for the usual `NUMBER(1)` column. On a 23ai `BOOLEAN` column, pass `new SqlGenerator<Customer>().DbTypeMap.With(typeof(Boolean), DbType.Boolean)`.
- **`Guid`** &ndash; bound as `DbType.Binary` with `Guid.ToByteArray()`, for a `RAW(16)` column. ODP.NET binds `DbType.Guid` as a `BLOB`, which can't be compared with `RAW(16)`. `ToByteArray()` uses .NET's byte order, so a `RAW(16)` written in a different byte order, such as by `HEXTORAW` of the GUID's text form, won't match.
- **`DateTime`** &ndash; bound as `DbType.DateTime` (`TIMESTAMP`). ODP.NET doesn't list `DbType.DateTime2`. Comparing a `DATE` column with a `TIMESTAMP` makes Oracle convert the column, which stops it using an index on it. If your filtered columns are `DATE`, pass `new SqlGenerator<Customer>().DbTypeMap.With(typeof(DateTime), DbType.Date)`; values are then bound to the whole second, which is all a `DATE` column holds.
- **`DateOnly`** &ndash; bound as `DbType.Date` with a `DateTime` at midnight.
- **`TimeOnly`** &ndash; not mapped, because Oracle has no time-of-day type and ODP.NET binds `DbType.Time` as a `TIMESTAMP`. Dapper passes `TimeOnly` parameters to ODP.NET as they are and doesn't call a `SqlMapper.TypeHandler<TimeOnly>` for them, so give the record a `TimeSpan` property for an `INTERVAL DAY TO SECOND` column, or add an entry with `With`.
- **`String`** &ndash; bound as `DbType.AnsiString` (`VARCHAR2`). With an `AL32UTF8` database character set, the default since Oracle 12.2, that holds any character. On another character set, pass `new SqlGenerator<Customer>().DbTypeMap.With(typeof(String), DbType.String)` to bind `NVARCHAR2`.

## `In` Filters

Oracle accepts at most 1000 values in an `in` list, so an `In` filter with more is written as several lists joined with `or`.

## Empty Strings

Oracle stores `''` as `NULL`, so a property saved as `""` is read back as `null`. Filters follow suit: `Equal` with `""` matches `NULL`, `NotEqual` with `""` matches everything else, `NotEqual` with any other value also matches `NULL`, and an empty string in an `In` collection matches `NULL`.

Upgrading to 10.6.0:

- `NotEqual` filters with a value also return rows where the column is `NULL`, and sorted searches also order by the key columns. See the [YuckQi.Data.Sql.Dapper readme](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper).
- `In` filters with more than 1000 values no longer fail with `ORA-01795`.
- `DbTypes` is removed. Use the generator's `DbTypeMap` (`new SqlGenerator<Customer>().DbTypeMap`) instead of `DbTypes.Default`; it holds the same entries, and every generator returns the same map.
- `SByte`, `UInt16`, `UInt32` and `UInt64` values are bound as `DbType.Int16`, `Int32`, `Int64` and `Decimal`. ODP.NET doesn't accept the originals.
- Ascending sorts now put `NULL` values first and descending sorts put them last, as the other providers do, with `nulls first` / `nulls last` on properties that can be `null`, which includes every `String` that isn't a key or `[Required]`, because Oracle stores an empty string as `NULL`. Oracle's default is the opposite.
- `Equal`, `NotEqual` and `In` with an empty string now compare with `NULL`, which is how Oracle stores it. They used to match nothing.

Upgrading to 10.5.0:

- This package no longer has handler classes. Use `RetrievalHandler` and `SearchHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Read`, and `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` from `YuckQi.Data.Sql.Dapper.Handlers.Write`, passing this package's `SqlGenerator` as the first constructor argument: `new RetrievalHandler<Customer, Int32, IDbTransaction>()` becomes `new RetrievalHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`. The handlers still use `DbTypes.Default` unless you pass a map.
- Create, revise, delete and get-by-identifier no longer go through Dapper.SimpleCRUD. Their statements have no trailing `;`, and `Guid` and `Boolean` column values are written as `RAW` bytes and `1` / `0`, the same as filter values.
- Record values and keys are bound by position (`:c0`, `:c1`) instead of by property name, so properties named after reserved words such as `Date`, `Level` or `Comment` no longer fail with `ORA-01745`. A custom `ISqlGenerator` for Oracle should return `ParameterNaming.Ordinal`.
- Generated queries no longer end with `;`. Filtered `Get`, `GetList`, `Search` and `Count` used to fail with `ORA-00911` / `ORA-00933`.
- **If you filter on 23ai `BOOLEAN` columns**, pass `DbTypes.Default.With(typeof(Boolean), DbType.Boolean)` to the handlers. `Boolean` filter values are now bound as `1` / `0` for `NUMBER(1)` columns, and comparing a `BOOLEAN` column with a number may fail.
- `Boolean` filter values are bound as `1` / `0` instead of `DbType.Boolean`, `Guid` values as `RAW` bytes instead of `DbType.Guid`, and `DateTime` values as `DbType.DateTime` instead of `DbType.DateTime2`. `DateOnly`, `Int16` and `Byte[]` values are bound as `DATE`, `NUMBER` and `RAW`.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.Oracle
```
