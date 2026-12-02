# YuckQi.Data.Sql.Dapper.PostgreSql

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for PostgreSQL databases using Dapper and SimpleCRUD.

## Key Types

- **`SqlGenerator<TRecord>`** &ndash; PostgreSQL-specific `ISqlGenerator` implementation using double-quoted identifiers (as written, or folded to lower case with `IdentifierCasing.Fold`), `LIMIT`/`OFFSET` pagination, and `ILIKE` with `ESCAPE` for `FilterOperation.Contains` (case-insensitive substring match). A search with no sort orders by the record's key columns
- **`DbTypes`** &ndash; `DbTypes.Default` is the `DbTypeMap` the handlers use unless you pass one
- **`RetrievalHandler`** &ndash; concrete retrieval handler pre-configured for PostgreSQL
- **`SearchHandler`** &ndash; concrete paginated search handler pre-configured for PostgreSQL

All handlers provide overloads with an explicit `TRecord` type parameter for domain-to-record mapping.

## Identifier Casing

By default, table and column names are quoted as written, so a `Customer` record reads from `"Customer"`. A table created without quotes, such as `create table customer (id int, name text)`, is stored as `customer`, and the query fails with "relation does not exist". Either create the schema with quoted names that match the record, or fold ASCII letters in names to lower case, as PostgreSQL does for unquoted names:

```csharp
var handler = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(IdentifierCasing.Fold));
```

Folding doesn't add underscores, so map snake_case columns with `[Column("display_name")]`.

Folding applies only to filtered `Get`, `GetList`, `Search` and `Count`. Create, revise, delete and get-by-identifier go through SimpleCRUD, which quotes names as written, so records that are also written need `[Table]` and `[Column]` names that match the stored names (with the default `Preserve`) instead.

Upgrading to 10.5.0:

- `DateOnly`, `TimeOnly`, `Int16` and `Byte[]` filter values are bound as `date`, `time`, `smallint` and `bytea`.

## Dependencies

- [YuckQi.Data.Sql.Dapper](https://www.nuget.org/packages/YuckQi.Data.Sql.Dapper)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper.PostgreSql
```
