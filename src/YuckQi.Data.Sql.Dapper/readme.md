# YuckQi.Data.Sql.Dapper

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for SQL databases using Dapper. Serves as the base layer for database-specific Dapper implementations.

## Key Types

Provides handlers that operate over an `IDbTransaction` scope and send the SQL an `ISqlGenerator<TRecord>` builds:

- **`CreationHandler`** &ndash; inserts a record with `ISqlGenerator.GenerateInsertCommand`, and reads back a database-generated key; see [Generated Keys](#generated-keys)
- **`RevisionHandler`** &ndash; updates a record by key with `ISqlGenerator.GenerateUpdateCommand`
- **`PhysicalDeletionHandler`** &ndash; deletes a record by key with `ISqlGenerator.GenerateDeleteCommand`
- **`RetrievalHandler`** &ndash; gets by identifier with `ISqlGenerator.GenerateGetByKeyQuery`, and filtered `Get` / `GetList` with `GenerateGetQuery`
- **`SearchHandler`** &ndash; paginated search and count with `ISqlGenerator.GenerateSearchQuery` and `GenerateCountQuery`
- **`ISqlGenerator<TRecord>`** / **`ISqlGenerator`** &ndash; interface for generating provider-specific SQL (implemented by database-specific packages). The handlers take `ISqlGenerator<TRecord>`, so a generator for another record type doesn't compile. The handlers bind filter values with `ToDynamicParameters`, so an implementation must reference them by the names `FilterParameterNames` returns (`@p0`, `@p1_0`), not by field name; any other name fails when the query runs. Record values and keys are bound by the names `RecordSchema<TRecord>.GetParameterName` returns for the generator's `ParameterNaming` (the property name, such as `@DueOn`, or the property's position, such as `:c2` on Oracle)
- **`RecordSchema<TRecord>`** &ndash; resolves a record's table name, schema, selectable, insertable, updatable, key and generated-key properties, and its column and parameter names, for the `SqlGenerator`s, and rejects filter and sort names that are not mapped properties of the record. `RecordSchema<TRecord>.Default` is the one instance for each record type, built on first use and shared by the generators and handlers
- **`RecordParameters<TRecord>`** &ndash; built from a `RecordSchema<TRecord>`, a `DbTypeMap` and a `ParameterNaming`, builds Dapper `DynamicParameters` for a record's insert, update and key values, a get-by-identifier key, and a generated key's output parameter; see [Record Values and Keys](#record-values-and-keys)
- **`FilterCriteriaExtensions`** &ndash; builds Dapper `DynamicParameters` from `FilterCriteria`; `Contains` values are wrapped as `%value%` with `%`, `_`, and `\` escaped so they are literal. SQL Server's `SqlGenerator` also treats `[` as literal (a `LIKE` character-class wildcard on that dialect only)
- **`FilterParameterNames`** (`ForCriterion`, `ForElement`) / **`RecordSchema<TRecord>.GetParameterName`** &ndash; the parameter names shared by the parameter builders and the `SqlGenerator`s; use them in a custom `ISqlGenerator` so its SQL matches the bound parameters
- **`DbTypeMap`** &ndash; the `DbType` each value's CLR type is bound as. Each database-specific package's `SqlGenerator` returns its defaults as `ISqlGenerator.DbTypeMap`, which the handlers use by default; `With(type, dbType)` returns a copy with one entry changed, to pass to a handler's optional `dbTypeMap` constructor parameter
- **`AffectedRowsRetrieval`** &ndash; how an `ISqlGenerator`'s update, delete, and insert without a generated key report the rows they affected: `CommandResult` (the count the driver returns) or `Scalar` (a result row, as on SQL Server)
- **`IdentifierCasing`** &ndash; `Preserve` (default) or `Fold`, taken by the Oracle and PostgreSQL `SqlGenerator`s; see [Identifier Casing](#identifier-casing)
- **`GeneratedKeyRetrieval`** &ndash; how an `ISqlGenerator`'s insert returns a generated key: `Scalar` (a result row, read with `ExecuteScalar`) or `OutputParameter` (named by `RecordSchema<TRecord>.GetParameterName`, as on Oracle)
- **`ParameterNaming`** &ndash; how an `ISqlGenerator` names record parameters: `PropertyName` (`@DueOn`; MySQL, PostgreSQL and SQL Server) or `Ordinal` (`:c0`, `:c1`, by position among the record's mapped properties; Oracle, which rejects a bind variable named after a reserved word such as `Date` or `Level` with `ORA-01745`). The handlers pass it to `RecordParameters<TRecord>`, so the bound names match the SQL
- **Mapping attributes** &ndash; `[Table]`, `[Column]`, `[Key]`, `[Required]` (on a key, or on the record class), `[NotMapped]`, `[IgnoreSelect]`, `[IgnoreInsert]`, `[IgnoreUpdate]`, `[ReadOnly]` and `[Editable]` in `YuckQi.Data.Sql.Dapper.Schema.Attributes`

Database-specific packages (MySql, Oracle, PostgreSql, SqlServer) provide a concrete `SqlGenerator<TRecord>`, whose `DbTypeMap` holds the package's defaults. Every handler takes the generator from the package you use as its first constructor argument, and binds values with the generator's `DbTypeMap` unless you pass a map as the second:

```csharp
var retrieval = new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), mapper);
var search = new SearchHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), mapper);
var creation = new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), options, mapper);
var ansiSearch = new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(), new SqlGenerator<Customer>().DbTypeMap.With(typeof(String), DbType.AnsiString));
```

## Record Mapping

The database-specific `SqlGenerator`s build every statement, reads and writes alike, from `RecordSchema<TRecord>`. A record that follows the conventions below needs no attributes; add them only where a table, column or key departs from them. Attributes are matched by type name, so the `YuckQi.Data.Sql.Dapper.Schema.Attributes` attributes, their `System.ComponentModel.DataAnnotations` / `System.ComponentModel` equivalents and Dapper.SimpleCRUD's all work. When a member carries more than one attribute with the same name, the YuckQi attribute wins:

- **Table and schema** &ndash; `[Table("name", Schema = "schema")]`, defaulting to the record type's name with no schema. Tables without a schema are left unqualified, so the database's default schema applies.
- **Columns** &ndash; `[Column("name")]`, defaulting to the property name. Selected columns are aliased back to the property name.
- **Mapped properties** &ndash; public instance properties with a setter (including `init`), an auto-property backing field, or a name matching a constructor parameter (ignoring case, as Dapper's constructor mapping does), so `class R(Int32 id) { public Int32 Id => id; }` is mapped. `[NotMapped]` properties, other computed properties such as `String Display => ...`, static properties and indexers are not mapped. Properties of any type are mapped, including `DateOnly`, `TimeOnly` and collections such as `IReadOnlyList<Guid>`, with no `[Editable(true)]` needed; mark navigation properties `[NotMapped]`.
- **Key** &ndash; the mapped properties marked `[Key]`, or the property named `Id` (ignoring case) when none is marked. Several `[Key]` properties make a composite key. A domain entity used as its own record (no separate `TRecord`) with neither uses its `Identifier` property as the key, in an `Identifier` column; when it has a mapped `[Key]` or `Id` property, `Identifier` is not mapped at all, so the table needs only one key column. An `Id` that is `[NotMapped]` or computed, such as `Guid Id => Identifier`, doesn't count, so `Identifier` stays the key. Get-by-identifier, revise and delete filter on every key column, and throw `InvalidOperationException` for a record with no key.
- **Generated key** &ndash; a single key the database assigns: a 16-, 32- or 64-bit integer key, signed or unsigned (or a value object wrapping one), unless it or the record class is marked `[Required]`, or any key marked `[IgnoreInsert]`, `[ReadOnly(true)]` or `[Editable(false)]`. See [Generated Keys](#generated-keys).
- **Selected columns** &ndash; every mapped property except `[IgnoreSelect]` ones.
- **Inserted columns** &ndash; every mapped property, key included, except a generated key and `[IgnoreInsert]`, `[ReadOnly(true)]` and `[Editable(false)]` ones.
- **Updated columns** &ndash; every mapped property except the key, `[IgnoreUpdate]`, `[ReadOnly(true)]` and `[Editable(false)]` ones.

## Writes and Get-by-Identifier

`CreationHandler`, `RevisionHandler`, `PhysicalDeletionHandler` and get-by-identifier map the entity to `TRecord` (or use it as is when `TRecord` is the entity type) and send the generator's statement with Dapper, passing the scope's transaction and the call's `CancellationToken`:

| Operation | Statement | Parameters |
| --- | --- | --- |
| Create | `insert into table (columns) values (@Property, ...)`, returning a generated key | the record's inserted columns |
| Revise | `update table set column = @Property, ... where (key = @Key)` | the record's updated columns, then its key |
| Delete | `delete from table where (key = @Key)` | the record's key |
| Get by identifier | `select columns from table where (key = @Key)` | the identifier, mapped to the key as below |

Parameters are named after their property, except on Oracle, which numbers them (`:c0`, `:c1`); see `ParameterNaming`.

`Create` sets the entity's `Identifier` and returns the entity. A single key that isn't generated, holds a `Guid` (directly or in a value object) and is empty, `Guid.Empty` or `null`, is first given a new `Guid.CreateVersion7()` value, as SimpleCRUD did: the record's key property is set and inserted, and `Create` returns it as the identifier. A key with no setter is inserted as it is, and so is `Guid.Empty` when `CreationOptions` is created with `allowDefaultIdentifier: true`. `Create`, `Revise` and `Delete` throw `CreationException`, `RevisionException` and `PhysicalDeletionException` when no row is affected, and a `RecordMappingException<TDomainEntity, TRecord>` (an `InvalidOperationException`) naming both types when the mapper returns `null` for the entity, before anything is sent. Every handler throws `CompletedTransactionException` when the transaction no longer has a connection because it was already committed or rolled back.

### Generated Keys

When the record has a generated key, the insert leaves the key column out and the generator returns the value the database assigned:

| Provider | Statement |
| --- | --- |
| PostgreSQL | `insert ... values (...) returning "Id";` |
| SQL Server | `declare @inserted table ([Id] sql_variant); insert ... output inserted.[Id] into @inserted values (...); select [Id] from @inserted;` |
| MySQL | `do last_insert_id(0); insert ... values (...); select nullif(last_insert_id(), 0);` |
| Oracle | `insert ... values (...) returning "Id" into :c0`, with `:c0` bound as an output parameter |

`Create` converts the returned value to `TIdentifier` and assigns it: a numeric value is converted to the identifier's numeric type, `Byte[]` (16 bytes) or text to `Guid`, and a provider wrapper such as Oracle's `OracleDecimal` is first unwrapped to its `Value`. A value-object identifier is built from the converted value through a public constructor that takes its single property (or the property named `Value`), so `readonly record struct OrderKey(Int32 Value)` works. A value that can't be converted throws an `InvalidOperationException` naming both types, and a `null` result throws `CreationException` unless `CreationOptions` allows a default identifier. An identifier assigned before the insert, directly or by `CreationOptions.IdentifierFactory`, is replaced by the generated one.

Mark an integer key `[Required]` to insert the value the entity already carries, or mark the record class `[Required]` when the key is an entity's inherited `Identifier`, which can't carry the attribute; its `Identifier` is then returned unchanged, as for any other key that isn't generated. MySQL's `last_insert_id()` only reports `AUTO_INCREMENT` columns, so other generated keys can't be read back there, and one that isn't a number throws `InvalidOperationException` before the insert. It also keeps the last value generated on the connection when an insert generates none, so the generator resets it to `0` first and reads `0` as `null`. An insert that generates no `AUTO_INCREMENT` value, such as one whose key comes from a trigger, never returns another row's key. SQL Server captures the key in a table variable because it rejects a plain `OUTPUT` on a table with enabled triggers; the variable is named `@inserted`, with a leading underscore added for each insertable property that already uses that name.

### Identifier Mapping

Get-by-identifier binds the `TIdentifier` value to the record's key property:

1. When the handler was given an identifier converter (`Func<TIdentifier, Object?>`, the last constructor parameter of `RetrievalHandler`), the identifier is replaced by what it returns.
2. A value Dapper can bind as is passes through: one that is already of the key property's type, a primitive, enum, `String`, `Decimal`, `Guid`, `DateTime`, `DateTimeOffset`, `TimeSpan`, `DateOnly`, `TimeOnly`, `Byte[]`, or a type with a registered Dapper `SqlMapper.TypeHandler`.
3. Any other value is unwrapped: a type with a single public property, or with a public property named `Value`, is replaced by that property's value, repeatedly, so `readonly record struct OrderKey(Guid Value)` binds as its `Guid`. A value that can't be unwrapped throws an `InvalidOperationException` that names the type and suggests a converter or type handler.
4. For a composite key, each key property is read from the property of the same name (ignoring case) on the identifier, or on what the converter returns, such as `t => new { t.TenantId, t.Id }`, and unwrapped the same way.

Create, revise and delete read the key from the mapped record and unwrap it the same way, so an entity used as its own record can keep a value-object `Identifier`. With a separate record type, map the identifier to the record's key in your mapper (`Id = order.Identifier.Value`) and the stock handlers work without subclasses:

```csharp
var creation = new CreationHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), options, mapper);
var retrieval = new RetrievalHandler<Order, OrderKey, IDbTransaction, OrderRecord>(new SqlGenerator<OrderRecord>(), mapper);
var order = retrieval.Get(new OrderKey(id), transaction);
```

### Record Values and Keys

Record values are bound by property name, or by position on Oracle. Key values, whether inserted or in a `WHERE` clause, are bound like filter values: with the `DbType` their CLR type has in the handler's `DbTypeMap`, converted as in [Filter Parameter Types](#filter-parameter-types). Column values written by insert and update use the `DbTypeMap` only when its entry needs a different CLR value (`DateOnly`, `TimeOnly`, `Guid` as `Binary`, `Boolean` as a number, `SByte` and unsigned integers as wider types), or when it maps `DateTime` to `DateTime2`, so `DateOnly` and `TimeOnly` columns need no type handler; every other value is left to Dapper and the database provider. The map applies even when a Dapper `SqlMapper.TypeHandler` is registered for the type, because Dapper doesn't call type handlers for `DateOnly`, `TimeOnly`, `DateTime`, `Guid` or `Boolean` parameters. A type handler on a key's type doesn't change whether the key is generated. Collections such as `IReadOnlyList<Guid>` are passed to Dapper unchanged: Npgsql receives them as one array parameter (`uuid[]`), while Dapper expands them into a list of parameters on other providers, which have no array columns.

## Filter and Sort Names

Only `FilterCriteria.FieldName` and `SortCriteria.Expression` values that name a mapped property of the record, or its column, are accepted. Matches are tried in order: property name, column name, property name ignoring case, column name ignoring case; the first rule that matches exactly one property is used. Any other name throws an `ArgumentException` before SQL is built, so filter and sort names taken from user input cannot inject SQL. Filters and sorts on a `[Column]`-mapped property use the mapped column name. Table, schema and column identifiers are quoted with the dialect's quote character doubled. Filtered `Get`, `GetList`, `Search` and `Count` send their queries in the scope's transaction and, when called asynchronously, with the call's `CancellationToken`.

### Filter Parameters

Filter values are bound by position, not by field name: the criterion at index `i` is bound as `p{i}`, and element `j` of an `In` criterion as `p{i}_{j}` (`@p0`, `@p1_0`; `:p0` on Oracle). Several criteria on one field, such as `Age >= 18` and `Age <= 65`, each get their own parameter, and fields named after Oracle reserved words such as `Date` or `Level` bind normally. A criterion with a `null` value is written as SQL `null` and not bound, but still uses its position, so later names don't shift.

`In` takes a collection of values. A `String` or `Byte[]` value throws an `ArgumentException` instead of being split into characters or bytes; wrap it as `new[] { "ABC" }` to match the single value. A `null` member matches `null` values, the same as `Equal` with `null`: it is not bound, and the filter becomes `(column in (...) or column is null)`, or `(column is null)` when every member is `null`. The other members keep their positions, so `new Int32?[] { null, 5 }` binds only `p0_1`. An empty collection matches nothing.

When a generator has a `ParameterLimit` (SQL Server's is 2098) and the criteria need more parameters than that, each `In` criterion whose values are all integers or enums, all `Guid`s or all strings is bound as one JSON array, named `p{i}`. `FilterCriteria.HasJsonInValues` and `ExceedsParameterLimit` tell a custom generator when to expect one. Values of other types still use one parameter each.

### Filter Parameter Types

Each filter value is bound with the `DbType` its CLR type has in the handler's `DbTypeMap`; a type with no entry is left to Dapper and the database provider. When the mapped `DbType` needs a different CLR value, the value is converted before binding, so filters don't depend on type handlers or on which types a driver version accepts:

| Value | Mapped to | Bound as |
| --- | --- | --- |
| `DateOnly` | `Date`, `DateTime`, `DateTime2` | `DateTime` at midnight |
| `TimeOnly` | `Time` | `TimeSpan` |
| `Guid` | `Binary` | `Guid.ToByteArray()` |
| `Boolean` | `Byte`, `Int16`, `Int32`, `Int64`, `Decimal` | `1` / `0` |
| `SByte` | `Int16` | `Int16` |
| `UInt16` | `Int32` | `Int32` |
| `UInt32` | `Int64` | `Int64` |
| `UInt64` | `Decimal`, `Int64` | `Decimal` or `Int64`; a value too large for `Int64` throws `OverflowException` |

Every other value is bound unchanged, except that a map with `ConvertsOffsetsToUtc` set, as PostgreSQL's is, converts `DateTimeOffset` values to UTC, in filters, keys and written columns alike. A `NotEqual` filter with a value also matches rows where the column is `NULL`, as it does in memory, unless the property is a key or `[Required]`. Keys are bound the same way; written column values follow the narrower rule in [Record Values and Keys](#record-values-and-keys). To change one mapping, start from the provider's defaults: `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(), new SqlGenerator<Customer>().DbTypeMap.With(typeof(String), DbType.AnsiString))`.

### Identifier Casing

The generators quote every table, schema and column name, so the name must match the database's stored name exactly. Oracle stores unquoted names in upper case and PostgreSQL in lower case, so a `Customer` record with a `Name` property doesn't match a table created as `create table customer (name ...)` unless the names are folded too. The Oracle and PostgreSQL `SqlGenerator`s take an `IdentifierCasing`:

- **`Preserve`** (default) &ndash; names are quoted as written: `"Customer"`, `"Name"`. Use it when the schema was created with quoted mixed-case names.
- **`Fold`** &ndash; names are folded the way the database folds unquoted names (upper case on Oracle; on PostgreSQL, ASCII `A`&ndash;`Z` to lower case, leaving other characters as they are) and then quoted, so `"CUSTOMER"` / `"customer"`. Reserved words such as `Date` or `Level` still work as column names. Column aliases keep the property name, so Dapper maps the results as before.

Folding applies to every table, schema and column name, including names from `[Table]` and `[Column]`, in every statement: filtered `Get`, `GetList`, `Search` and `Count`, get-by-identifier, insert, update and delete. It doesn't add word separators, so a `DisplayName` property becomes `DISPLAYNAME` / `displayname`; map snake_case columns with `[Column("display_name")]`. Pass the same generator to every handler for the record: `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>(IdentifierCasing.Fold))`.

SQL Server compares identifiers without regard to case under its default collations. MySQL compares column names without regard to case, but table names follow the server's `lower_case_table_names` setting, which is case-sensitive by default on Linux; give `[Table]` the stored name there. The SQL Server and MySQL generators always quote names as written.

### `Contains`

`Contains` is a case-insensitive substring match on every provider, the same as MemDb. MySQL, Oracle and SQL Server compare `lower(column)` with `lower(value)`, so the result does not depend on the column or connection collation; PostgreSQL uses `ILIKE`. It is meant for text columns: a value that is not a `String` is formatted in the invariant culture, and a number or date column is compared as the text the database converts it to, which often differs. SQL Server casts the column to `nvarchar(max)` first so `text` and `ntext` columns work, and MySQL converts it to `utf8mb4` first so binary string columns are lowered too. Wildcard characters in the value are matched literally.

### Search Ordering

A search with no sort criteria orders by the record's key columns so pages don't repeat or skip rows. A record with no key pages in an undefined order: SQL Server orders by `(select null)`, since it rejects `OFFSET ... FETCH` without `ORDER BY`, and the other providers emit no `ORDER BY`. A search with sort criteria orders by those and then by the key columns they leave out, so rows that tie keep the same order on every page. With a sort, a record with no key still needs a unique column as its last sort. `null` values sort first in ascending order and last in descending order on every provider, the same as MemDb; Oracle and PostgreSQL, which do the opposite by default, get `nulls first` / `nulls last` for properties that can be `null`. Keys, `[Required]` properties, non-nullable value types and reference types declared non-nullable can't, so sorting by them still uses a default index; on Oracle, which stores an empty string as `null`, every `String` that isn't a key or `[Required]` can.

Upgrading to 10.6.0:

- `NotEqual` filters with a value now also return rows where the column is `NULL`, unless the property is a key or `[Required]`. SQL's `!=` leaves them out, unlike the other YuckQi.Data providers.
- A search with sort criteria also orders by the key columns, so tied rows no longer repeat or go missing between pages. An index that covered the sort may need the key added.
- A registered Dapper type handler for a key's type no longer stops the key from being treated as generated (an integer in a value object) or assigned (a `Guid` in one). Mark the key `[Required]` to keep inserting it.
- `DateTime` columns are written as `DateTime2` when the map says so, as in filters. Only SQL Server's default map does.
- Handlers take an `ISqlGenerator<TRecord>` instead of an `ISqlGenerator`, so passing the generator of another record no longer compiles. A custom generator implements `ISqlGenerator<TRecord>`, and a variable or registration typed `ISqlGenerator` changes to it.
- `ISqlGenerator` has new members, `AffectedRowsRetrieval` and `ParameterLimit`, which a custom generator must implement. Return `AffectedRowsRetrieval.CommandResult` and `null` to keep the earlier behaviour.
- `[Key]`, `[Column]`, `[NotMapped]` and the other mapping attributes on a property now also apply to a property that overrides it. They used to be ignored.
- `FilterParameterNames` is now an instance class: `FilterParameterNames.ForCriterion(i)` becomes `new FilterParameterNames().ForCriterion(i)`, and the same for `ForElement`. The names are unchanged.
- `ISqlGenerator.DbTypeMap` is now a `DbTypeMap` instead of an `IReadOnlyDictionary<Type, DbType>`. A custom generator returns `new DbTypeMap(dictionary)`.
- The database-specific packages no longer have a `DbTypes` class. Use the generator's `DbTypeMap` (`new SqlGenerator<TRecord>().DbTypeMap`) in place of `DbTypes.Default`.
- `RecordMappingException` moved from `YuckQi.Data.Sql.Dapper.Exceptions` to `YuckQi.Data.Exceptions`, in the YuckQi.Data package. Change the `using`.
- A single `UInt16`, `UInt32` or `UInt64` key is now a generated key, like the signed integer keys, so `Create` leaves it out of the insert and reads it back. Mark it `[Required]` to insert the value the entity carries, as before. `Byte` and `SByte` keys, common in lookup tables, are still inserted; mark an identity one `[IgnoreInsert]`.
- The SQL Server, PostgreSQL and Oracle generators bind `SByte` and unsigned integers as wider signed types, because their drivers reject the originals. See [Filter Parameter Types](#filter-parameter-types).
- `RecordSchema<TRecord>` has new `IsNullable` and `IsRequired` methods.
- `Create` with `CreationOptions` that allow a default identifier now inserts a `Guid.Empty` key as it is. It used to be replaced with a new `Guid`. A `null` key is still given one.
- `ToDynamicParameters` no longer binds a criterion whose value is `null`, because the generators write `null` into the SQL. ODP.NET used to fail with `ORA-01036` for the unused parameter. A custom `ISqlGenerator` must not reference its parameter name.
- `Contains` formats values that are not strings in the invariant culture instead of the current one, so `1.5` searches for `1.5` everywhere.
- The handlers throw `ArgumentNullException` for a `null` `sqlGenerator`.

Upgrading to 10.5.0:

- The SQL Server and PostgreSQL generators no longer qualify tables with `dbo` / `public` by default; add `Schema = "..."` to `[Table]` if reads relied on that.
- Filter and sort names that are not a mapped property or column of the record now throw `ArgumentException` instead of being sent to the database.
- `[NotMapped]` and computed properties are no longer selected, and DataAnnotations `[Table]` / `[Column]` attributes now apply to reads as well as writes.
- Filter parameters are named by position (`p0`, `p1_0`) instead of by field name (`Name`, `Name0`). Custom `ISqlGenerator`s used with these handlers must use `FilterParameterNames` to match.
- `In` with a `String` or `Byte[]` value now throws `ArgumentException` instead of matching each character or byte.
- `In` with a `null` member now matches `null` values. `ToDynamicParameters` no longer binds `null` members, so a custom `ISqlGenerator` must not reference their parameter names.
- `Contains` now ignores case on MySQL, Oracle and SQL Server, where it used to follow the collation. PostgreSQL is unchanged.
- A search with no sort criteria now orders by the record's key columns. Unsorted searches on SQL Server used to fail with "Invalid usage of the option FETCH"; the other providers returned pages in an undefined order.
- `ISqlGenerator.GenerateSearchQuery` takes `IReadOnlyList<SortCriteria>` instead of `IOrderedEnumerable<SortCriteria>`. Custom generators must change their signature; the criteria are in priority order, as the built-in generators already treated them. Dotted sort paths such as `Address.City` are not a mapped property, so they throw `ArgumentException` like any other unknown name.
- Filter values of type `DateOnly`, `TimeOnly`, `Int16` and `Byte[]` are now bound with an explicit `DbType` on every provider (except `TimeOnly` on Oracle), and `DateOnly` / `TimeOnly` values are converted to `DateTime` / `TimeSpan` first, so they no longer need a type handler. The provider type maps are now public as `DbTypes.Default` (a `DbTypeMap`), replacing the internal `DbTypeMap` classes.
- **Dapper.SimpleCRUD is no longer used or referenced.** Create, revise, delete and get-by-identifier send SQL from the provider's `SqlGenerator`, so they follow the same mapping, quoting and `IdentifierCasing` as reads. `DateOnly`, `TimeOnly` and collection properties such as `IReadOnlyList<Guid>` (`uuid[]`) are now written, updated and read by get-by-identifier without `[Editable(true)]`; remove those attributes, and any type handlers registered only to make SimpleCRUD include them. Remove consumer handler subclasses that only unwrapped value-object identifiers; see [Identifier Mapping](#identifier-mapping).
- The handlers are no longer repeated in each database-specific package. `RetrievalHandler` and `SearchHandler` are now in `YuckQi.Data.Sql.Dapper.Handlers.Read` (replacing the abstract `RetrievalHandlerBase` and `SearchHandlerBase` and the database packages' handlers), and `CreationHandler`, `RevisionHandler` and `PhysicalDeletionHandler` stay in `YuckQi.Data.Sql.Dapper.Handlers.Write`. All of them take the database package's `SqlGenerator` as their first constructor parameter, since SimpleCRUD's global dialect is gone, and use its `DbTypeMap` unless a map is passed: `new SearchHandler<Customer, Int32, IDbTransaction>()` becomes `new SearchHandler<Customer, Int32, IDbTransaction>(new SqlGenerator<Customer>())`.
- Mapping attributes are now YuckQi's own, in `YuckQi.Data.Sql.Dapper.Schema.Attributes`. Records annotated with Dapper.SimpleCRUD's attributes (`using Dapper;`) need that `using` changed, or a direct reference to Dapper.SimpleCRUD to keep compiling; the attributes are matched by name either way.
- `ISqlGenerator` has new members: `GenerateInsertCommand`, `GenerateUpdateCommand`, `GenerateDeleteCommand`, `GenerateGetByKeyQuery`, `GeneratedKeyRetrieval`, `ParameterNaming` and `DbTypeMap`. Custom generators must implement them, binding values by `RecordSchema<TRecord>.GetParameterName` with their `ParameterNaming` and returning a generated key from the insert; see [Generated Keys](#generated-keys).
- Integer keys are still treated as database-generated unless marked `[Required]`, as with SimpleCRUD, and the generated value is read back on every provider, now including `Int16` keys and value-object identifiers. An entity used as its own record can mark its class `[Required]` to insert its integer `Identifier` instead. `[IgnoreInsert]` on any key, such as a `Guid` with a database default, now also reads the generated value back. Keys of other types, such as `String`, are now inserted; SimpleCRUD left out every key that wasn't a `Guid` or marked `[Required]`.
- Get-by-identifier now expects at most one row per key and throws `InvalidOperationException` if the key matches several.
- `Create`, `Revise` and `Delete` throw `RecordMappingException<TDomainEntity, TRecord>`, an `InvalidOperationException` naming both types, when the mapper returns `null`. `Delete` used to pass the `null` record on to SimpleCRUD.
- Filtered async `Get`, `GetList`, `Search` and `Count` now pass the call's `CancellationToken` to Dapper, so cancelling stops the database command; it used to be ignored.
- Handlers throw `CompletedTransactionException` instead of a `NullReferenceException` when the transaction has already been committed or rolled back.
- Empty `Guid` keys are still given a new value before the insert, as SimpleCRUD did, now from `Guid.CreateVersion7()` instead of SimpleCRUD's sequential `Guid`. Value-object keys wrapping a `Guid` are now given one too, and `Create` returns the new key when the entity was mapped to a separate record.
- `RecordSchema<TRecord>` is no longer a static class: `RecordSchema<OrderRecord>.TableName` becomes `RecordSchema<OrderRecord>.Default.TableName`, one instance per record type shared by the generators and handlers.
- Unlike SimpleCRUD, all mapped properties are written, not only "simple" types.
- An entity used as its own record (no `TRecord`) with no `[Key]` or `Id` property now uses `Identifier` as its key, so get-by-identifier, revise and delete work for it. When it has one, `Identifier` is no longer selected, so it isn't filled on reads; map such entities to a dedicated record type.

## Dependencies

- [Dapper](https://www.nuget.org/packages/Dapper)
- [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data)

## Installation

```shell
dotnet add package YuckQi.Data.Sql.Dapper
```
