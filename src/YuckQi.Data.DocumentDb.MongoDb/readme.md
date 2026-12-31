# YuckQi.Data.DocumentDb.MongoDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for MongoDB databases.

## Key Types

Provides concrete handler implementations that operate over an `IClientSessionHandle` scope:

- **`CreationHandler`** &ndash; inserts documents into MongoDB collections
- **`RevisionHandler`** &ndash; replaces existing documents
- **`PhysicalDeletionHandler`** &ndash; deletes documents
- **`RetrievalHandler`** &ndash; retrieves documents by identifier or filter criteria
- **`SearchHandler`** &ndash; paginated document search
- **`UnitOfWork`** &ndash; unit of work backed by `IClientSessionHandle`; see [Sessions and transactions](#sessions-and-transactions)
- **`DatabaseAttribute`** / **`CollectionAttribute`** &ndash; attributes for specifying database and collection names on document types. A `databaseName` passed to a handler's constructor takes precedence over `[Database]`, so one document type can use a database per environment or tenant, such as `new RetrievalHandler<Customer, ObjectId, IClientSessionHandle>(new MongoUrl(connectionString).DatabaseName)`; without either, the handler throws `InvalidOperationException`. A type without `[Collection]` uses the collection named after it (`Customer`), without its namespace, so give two types with the same name their own `[Collection]`. A generic type must have `[Collection]`, or be derived from by a type that isn't generic
- **`DocumentModelExtensions`** / **`FilterCriteriaExtensions`** &ndash; helpers for collection resolution and filter translation; see [Filtering](#filtering)

All handlers provide overloads with an explicit `TDocument` type parameter for domain-to-document mapping.

The identifier is the member the driver maps to `_id`: one marked `[BsonId]`, one named `Id`, `id` or `_id`, or one set with `BsonClassMap.MapIdMember`. A document type without one throws `InvalidOperationException`, and so does one whose identifier member isn't of type `TIdentifier`, such as an `ObjectId` member for a `String` identifier, when a handler creates, revises, deletes or gets by identifier; nothing is sent to the server. Map it to a member of the identifier's type, such as a `String` with `[BsonRepresentation(BsonType.ObjectId)]`.

`Guid` identifiers and properties need a serializer registered once at startup, because version 3 of the driver doesn't choose a representation and throws "GuidSerializer cannot serialize a Guid when GuidRepresentation is Unspecified":

```csharp
BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
```

Use `GuidRepresentation.CSharpLegacy` instead for data written by an older driver's default.

`Create` whose inserted document has an unset `_id` (`null`, or `0` / `Guid.Empty` for value types unless `CreationOptions` is created with `allowDefaultIdentifier: true`) deletes that document in the same session before throwing `CreationException`. A batch `Create` inserts every document with one `InsertMany` and then sets each entity's `Identifier` from its document, so identifiers the driver generates or the mapper assigns reach the entities; when any document's `_id` is unset, every document of the batch is deleted again in the same session and `CreationException` is thrown. When the mapping leaves an unset `_id` out of the document, such as with `[BsonIgnoreIfDefault]` and no identifier generator, `CreationException` is thrown before anything is inserted, because the server would generate an `_id` that can't be read back. When the insert itself fails partway, such as on a duplicate key, the driver's `MongoBulkWriteException` is thrown; outside a transaction the documents before the failure stay stored, and their entities get their `Identifier` first.

A batch `Revise` replaces every document with one `BulkWrite`. When fewer documents match than were sent, it looks up which one is missing and throws `RevisionException` with that entity's identifier. The documents that do exist are replaced all the same, so outside a transaction those changes stay. With an unacknowledged write concern the match count is unknown, so missing documents are not reported, by a batch `Revise` or a single `Revise` or `Delete`.

`Create`, `Revise` and `Delete` throw `DocumentMappingException<TDomainEntity, TDocument>` (an `InvalidOperationException`) when the mapper returns `null`, or a different number of documents than entities, before anything is sent. `Revise` and `Delete` also throw it when the mapped document's `_id` differs from the entity's `Identifier`, so a mapper that drops the identifier cannot replace or delete the document whose `_id` is `0` or `null`.

`Get` reads at most two documents and throws `InvalidOperationException` when both match. Every read consumes its cursor asynchronously in the async overloads and disposes it.

## Filtering

`FilterCriteriaExtensions.ToFilterDefinition` translates `FilterCriteria` into a MongoDB `FilterDefinition`, combining every criterion with `$and`. No criteria match every document.

- A field name is a property of the document type or the element it is stored as, with dots for nested documents (`Address.City`) and arrays (`Lines.Sku` or `Lines.0.Sku`). `Identifier` is also accepted for the member mapped to `_id`. Members of registered derived types are accepted, and so is any name inside a dictionary, an `Object` or a `BsonDocument`, or on a type with `[BsonExtraElements]`. Any other name throws `ArgumentException`, in sorts as well. When the document's property names differ from the entity's, use an `IPropertyNameResolver` to build the criteria (`ToFilterCriteria<Order, OrderDocument>(resolver)`).
- `DateTimeOffset` properties are compared as instants, to the millisecond, whatever their offsets. The driver stores one as a document, so the filter is on its `DateTime` element: index `Moment.DateTime` rather than `Moment`. The value may be a `DateTime`, which is taken as UTC unless its `Kind` is `Local`, and a `DateTimeOffset` value works on a `DateTime` property too.
- `Contains` is a case-insensitive substring match, the same as MemDb and the Dapper providers. It becomes a `$regex` with the `i` option, and regex metacharacters (and `\0`, which BSON cannot hold in a pattern) in the value are escaped so they match literally. A value that is not a `String` is converted with `Convert.ToString` in the invariant culture, as in MemDb and the Dapper providers. Like `$regex` itself, it only matches string fields (or strings inside array fields), so unlike MemDb it never matches a number or other non-string field; a `null` value throws `ArgumentException`.
- `In` becomes `$in`, so a `null` member matches documents where the field is `null` or missing. Its value must be a collection: a `String` or `Byte[]` throws `ArgumentException` instead of being split into characters or bytes, as does any value that is not `IEnumerable`.
- `Equal`, `NotEqual` and `In` compare strings with regard to case, and sorts use binary order (`Zeta` before `acme`), because the handlers pass no collation. `Contains` ignores case. SQL Server and MySQL ignore case for all of them by default. To ignore case here too, create the collection with a default collation, such as `new CreateCollectionOptions { Collation = new Collation("en", strength: CollationStrength.Secondary) }`; it does not apply to `Contains`.

## Paging

`Search` sorts by the criteria and then by `_id`, so documents with equal sort values keep the same order on every page. Add `_id` to the end of the indexes your sorted searches rely on, such as `{ Status: 1, _id: 1 }`; without one MongoDB sorts in memory.

## Sessions and transactions

`UnitOfWork` starts its session the first time `Scope` is read, and every handler, reads included, runs within that session.

By default (`transactional: true`) the session starts a transaction as soon as it is created, using the `DefaultTransactionOptions` of the `ClientSessionOptions` passed to the constructor. MongoDB only allows primary reads inside a transaction, so unless those options set a read preference the transaction reads from the primary, whatever read preference the client or collection is configured with. Writes stay uncommitted until `SaveChanges()` / `SaveChanges(CancellationToken)` commits them, reads see the transaction's own uncommitted writes, and disposing the unit of work without saving aborts the transaction. MongoDB transactions need a replica set or sharded cluster.

Pass `transactional: false` for a standalone server or to opt out: each write is then persisted immediately and `SaveChanges` commits only a transaction you started yourself with `Scope.StartTransaction()`.

`SaveChanges` waits for the commit, disposes the session and leaves the next `Scope` access to start a new one. If the commit fails, the exception is rethrown and calling `SaveChanges` again retries the commit. Reading `Scope` instead gives up on it and starts a new session. Disposing the unit of work while a commit is in flight leaves that session to the commit, which disposes it when it finishes; calling `SaveChanges` again before the first commit finishes throws `InvalidOperationException`. Disposing a unit of work whose `Scope` was never read starts no session. `Scope` and `SaveChanges` throw `ObjectDisposedException` after `Dispose`.

MongoDB does not make a transaction wait for another one to finish writing a document: the later write fails at once with a `WriteConflict`. Retry the whole unit of work, from a new `Scope` and fresh reads, when an exception has the `TransientTransactionError` label:

```csharp
catch (MongoException exception) when (exception.HasErrorLabel("TransientTransactionError"))
```

An exception with the `UnknownTransactionCommitResult` label comes from the commit, which may have succeeded. Call `SaveChanges` again to retry it: the server commits a transaction only once. Don't read `Scope` or call a handler in between.

## Extending the unit of work

Both `SaveChanges` methods on `UnitOfWork` are `virtual`. Override them to add work after a commit, such as clearing a cache. Neither method calls the other, so override both; the [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) readme has an example.

- When the commit throws, the code after the `base` call does not run. It runs once a retried `SaveChanges` succeeds.
- When there is nothing to commit, because `Scope` was never read or the session has no transaction, the code after the `base` call still runs.
- An exception thrown after the `base` call reaches the caller, but the commit is not undone. Calling `SaveChanges` again then commits nothing and only repeats the added work.

Upgrading to 10.6.1:

- Both `SaveChanges` methods on `UnitOfWork` are `virtual`, so a derived class can add work after a commit. See [Extending the unit of work](#extending-the-unit-of-work).

Upgrading to 10.6.0:

- Filters and sorts on a name that isn't a field of the document type throw `ArgumentException`. They used to match nothing, or sort by nothing. See [Filtering](#filtering).
- A filter on a `DateTimeOffset` property compares instants and uses its `DateTime` element. A `DateTime` value, or the same instant with another offset, used to match nothing. Move indexes on such a property to its `DateTime` element.
- A search with no filters returns every document. The server used to reject its empty `$and`.
- `Search` also sorts by `_id`, so documents no longer repeat or go missing between pages. See [Paging](#paging).
- `Create` throws `CreationException` before inserting a document whose unset `_id` is left out. It used to leave a document with a server-generated `_id` behind.
- `UnitOfWork.SaveChanges` after a failed commit retries the commit. It used to return as if it had succeeded.
- A generic document type without `[Collection]` throws `InvalidOperationException`. `Page<Order>` and `Page<Customer>` used to share the collection ``Page`1``; to keep using it, apply ``[Collection("Page`1")]``.
- `Create` and `Get` throw `InvalidOperationException` when the document's identifier member isn't of type `TIdentifier`, as `Revise` and `Delete` do. `Create` used to throw after inserting the document, and `Get` returned `null` or, for similar types such as `Int32` and `Int64`, worked.
- Every handler takes an optional `databaseName` as its last constructor argument. It takes precedence over `[Database]`, which is no longer required when it is given.
- A single `Revise` or `Delete` with an unacknowledged write concern now succeeds. It used to send the write and then throw `NotSupportedException`.
- When a batch `Create` fails partway outside a transaction, the entities whose documents were inserted get their `Identifier` before the exception is rethrown.
- `Contains` formats values that are not strings in the invariant culture instead of the current one.
- `UnitOfWork.Scope` and `SaveChanges` throw `ObjectDisposedException` (still an `InvalidOperationException`) after `Dispose`, and saving during another commit throws an `InvalidOperationException` that says so. Both used to throw `InvalidOperationException` without a message.
- The package no longer references SharpCompress and Snappier directly; MongoDB.Driver brings the versions it needs.

Upgrading to 10.5.0:

- Creating a document whose `_id` ends up `0` or `Guid.Empty` now deletes it again and throws `CreationException`. It used to be inserted and reported as created.
- `Search` throws `InvalidOperationException` when more than `Int32.MaxValue` documents match, because `TotalCount` cannot hold the count. It used to report a negative total.
- `Search` no longer returns the whole collection for a page size of `0`; invalid pages are rejected before the query runs.
- `UnitOfWork` now starts a transaction with its session by default, so writes are only persisted by `SaveChanges` and disposing an unsaved unit of work rolls them back. Pass `transactional: false` to keep the old behaviour, which you also need against a standalone server. Do not call `Scope.StartTransaction()` yourself while `transactional` is `true`; the transaction has already been started.
- `RetrievalHandler` and `SearchHandler` now read within the scope's session, so inside a transaction they see its uncommitted writes. Inside the default transaction they read from the primary even if the client or collection prefers secondaries; pass `transactional: false` to keep secondary reads.
- `SaveChanges` disposes the committed session instead of abandoning it, and no longer starts a new session until `Scope` is read again.
- `FilterOperation.Contains` is now supported, as a case-insensitive substring match, and so are `String.Contains` calls in the expressions passed to `Get`, `GetList` and `Search`. Both used to throw `ArgumentOutOfRangeException`.
- `FilterOperation.In` with a `String` or `Byte[]` value now throws `ArgumentException`. A string used to be split into its characters, so `In` with `"ABC"` matched `"A"`, `"B"` or `"C"`.
- Document types whose identifier follows the driver's conventions, such as `public ObjectId Id { get; set; }`, or is set with `BsonClassMap.MapIdMember`, now work without `[BsonId]`. They used to throw "does not have an identifier property".
- `Delete` throws when the entity cannot be mapped to a document, instead of deleting the document whose `_id` is `0` or `null`. `Delete` and `Revise` also throw `DocumentMappingException` when the mapped document's `_id` differs from the entity's `Identifier`.
- A batch `Create` now sets each entity's `Identifier` from its inserted document. When an `_id` is unset it deletes every document of the batch and throws `CreationException`. Creating an empty batch no longer calls `InsertMany`, which threw.
- A batch `Revise` now sends one `BulkWrite` instead of one `ReplaceOne` per document, and throws `RevisionException` when a document does not exist. It used to ignore missing documents. Revising an empty batch sends nothing.
- A mapper returning `null` now throws `DocumentMappingException<TDomainEntity, TDocument>`, which is still an `InvalidOperationException`.
- `Get` with filter criteria now throws whenever more than one document matches. It used to look only at the first batch the server returned, so matches in later batches went unnoticed.
- The async `Get` and `GetList` overloads no longer fetch later batches synchronously, and every read disposes its cursor instead of leaving it open on the server until it times out.

## Dependencies

- [MongoDB.Driver](https://www.nuget.org/packages/MongoDB.Driver)
- [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data)

## Installation

```shell
dotnet add package YuckQi.Data.DocumentDb.MongoDb
```
