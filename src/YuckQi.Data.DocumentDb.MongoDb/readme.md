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
- **`DatabaseAttribute`** / **`CollectionAttribute`** &ndash; attributes for specifying database and collection names on document types
- **`DocumentModelExtensions`** / **`FilterCriteriaExtensions`** &ndash; helpers for collection resolution and filter translation; see [Filtering](#filtering)

All handlers provide overloads with an explicit `TDocument` type parameter for domain-to-document mapping.

The identifier is the member the driver maps to `_id`: one marked `[BsonId]`, one named `Id`, `id` or `_id`, or one set with `BsonClassMap.MapIdMember`. A document type without one throws `InvalidOperationException`.

`Create` whose inserted document has an unset `_id` (`null`, or `0` / `Guid.Empty` for value types unless `CreationOptions` is created with `allowDefaultIdentifier: true`) deletes that document in the same session before throwing `CreationException`. A batch `Create` inserts every document with one `InsertMany` and then sets each entity's `Identifier` from its document, so identifiers the driver generates or the mapper assigns reach the entities; when any document's `_id` is unset, every document of the batch is deleted again in the same session and `CreationException` is thrown.

A batch `Revise` replaces every document with one `BulkWrite`. When fewer documents match than were sent, it looks up which one is missing and throws `RevisionException` with that entity's identifier. With an unacknowledged write concern the match count is unknown, so missing documents are not reported.

`Create`, `Revise` and `Delete` throw `DocumentMappingException<TDomainEntity, TDocument>` (an `InvalidOperationException`) when the mapper returns `null`, or a different number of documents than entities, before anything is sent. `Revise` and `Delete` also throw it when the mapped document's `_id` differs from the entity's `Identifier`, so a mapper that drops the identifier cannot replace or delete the document whose `_id` is `0` or `null`.

`Get` reads at most two documents and throws `InvalidOperationException` when both match. Every read consumes its cursor asynchronously in the async overloads and disposes it.

## Filtering

`FilterCriteriaExtensions.ToFilterDefinition` translates `FilterCriteria` into a MongoDB `FilterDefinition`, combining every criterion with `$and`.

- `Contains` is a case-insensitive substring match, the same as MemDb and the Dapper providers. It becomes a `$regex` with the `i` option, and regex metacharacters (and `\0`, which BSON cannot hold in a pattern) in the value are escaped so they match literally. A value that is not a `String` is converted with `Convert.ToString` in the current culture, as in MemDb and the Dapper providers. Like `$regex` itself, it only matches string fields (or strings inside array fields), so unlike MemDb it never matches a number or other non-string field; a `null` value throws `ArgumentException`.
- `In` becomes `$in`, so a `null` member matches documents where the field is `null` or missing. Its value must be a collection: a `String` or `Byte[]` throws `ArgumentException` instead of being split into characters or bytes, as does any value that is not `IEnumerable`.

## Sessions and transactions

`UnitOfWork` starts its session the first time `Scope` is read, and every handler, reads included, runs within that session.

By default (`transactional: true`) the session starts a transaction as soon as it is created, using the `DefaultTransactionOptions` of the `ClientSessionOptions` passed to the constructor. MongoDB only allows primary reads inside a transaction, so unless those options set a read preference the transaction reads from the primary, whatever read preference the client or collection is configured with. Writes stay uncommitted until `SaveChanges()` / `SaveChanges(CancellationToken)` commits them, reads see the transaction's own uncommitted writes, and disposing the unit of work without saving aborts the transaction. MongoDB transactions need a replica set or sharded cluster.

Pass `transactional: false` for a standalone server or to opt out: each write is then persisted immediately and `SaveChanges` commits only a transaction you started yourself with `Scope.StartTransaction()`.

`SaveChanges` waits for the commit, disposes the session and leaves the next `Scope` access to start a new one. If the commit fails, the session is still disposed and the exception is rethrown. Disposing the unit of work while a commit is in flight leaves that session to the commit, which disposes it when it finishes; calling `SaveChanges` again before the first commit finishes throws `InvalidOperationException`. Disposing a unit of work whose `Scope` was never read starts no session.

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
- [SharpCompress](https://www.nuget.org/packages/SharpCompress)
- [Snappier](https://www.nuget.org/packages/Snappier)
- [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data)

## Installation

```shell
dotnet add package YuckQi.Data.DocumentDb.MongoDb
```
