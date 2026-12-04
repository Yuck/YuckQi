# YuckQi.Data.DocumentDb.RavenDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for RavenDB document databases.

## Key Types

Provides concrete handler implementations that operate over an `IAsyncDocumentSession` scope:

- **`CreationHandler`** &ndash; stores new documents in RavenDB; see [Identifiers](#identifiers) and [Writing](#writing)
- **`RevisionHandler`** &ndash; updates existing documents in place; see [Writing](#writing)
- **`PhysicalDeletionHandler`** &ndash; deletes existing documents; see [Writing](#writing)
- **`RetrievalHandler`** &ndash; retrieves documents by identifier or filter criteria. `Get` with filter criteria uses `SingleOrDefaultAsync` and throws `InvalidOperationException` when more than one document matches
- **`SearchHandler`** &ndash; paginated document search
- **`UnitOfWork`** &ndash; unit of work backed by `IAsyncDocumentSession`; `SaveChanges()` / `SaveChanges(CancellationToken)` flush all pending session changes to the server using RavenDB's session-level unit of work (not a database transaction in the relational sense)
- **`DatabaseAttribute`** / **`CollectionAttribute`** &ndash; attributes for specifying database and collection names on document types (optional; RavenDB infers collection from type by default)
- **`DocumentModelExtensions`** &ndash; collection and database name resolution, identifier handling, and document ID conversion
- **`DocumentQueryExtensions`** &ndash; applies `FilterCriteria` to RavenDB document queries (`IDocumentQuery` / `IAsyncDocumentQuery`)

All handlers provide overloads with an explicit `TDocument` type parameter for domain-to-document mapping.

Use `[DatabaseAttribute]` and `[CollectionAttribute]` when targeting multiple databases or custom collection names.

## Identifiers

RavenDB document ids are strings, so document types must expose a `public String? Id { get; set; }` property; any other `Id` type throws `InvalidOperationException`. The entity's `Identifier` can be any type with a `TypeConverter` that converts to and from strings, such as `String`, `Guid` or `Int32`. It is converted to the document id with the invariant culture (`Guid` as `00000000-0000-0000-0000-000000000000`, numbers without separators) and converted back the same way.

`Create` copies the entity's `Identifier` into the document `Id` only when the identifier is set; otherwise the session assigns the document id, such as `customers/1-A`, and converts it to the identifier type. An id that cannot be converted (a generated `customers/1-A` for an `Int32` or `Guid` identifier) throws `CreationException` with the conversion error as its inner exception, so set the identifier yourself or use `CreationOptions.IdentifierFactory` for those types. When the document is left without an identifier, or the id cannot be converted, it is evicted from the session before `CreationException` is thrown, so a later `SaveChanges` does not write it.

## Writing

- `Create` with a set identifier checks that no document has that id (`Advanced.ExistsAsync`, which also sees documents stored earlier in the session) and throws `CreationException` when one does. It then stores the document with an empty change vector, so a document created by someone else before `SaveChanges` makes `SaveChanges` throw `ConcurrencyException` instead of overwriting it.
- `Create` throws `CreationException` when the session refuses to store the document, such as for an id deleted earlier in the same session, and when the document instance is already tracked by the session under any id.
- A batch `Create` checks every document and identifier before storing anything, and throws `CreationException` when one already exists, is already tracked or occurs twice in the batch. The entities' identifiers are only set once every document is stored; when storing one fails, every document of the batch is evicted from the session again and the entities keep their identifiers.
- `Revise` loads the stored document, which comes from the session when `Get` or `Search` has already read it, and replaces it in the session with the mapped document: the stored instance is evicted and the mapped one is stored under the same id with the stored instance's change vector. The stored document's metadata, such as `@expires` and custom keys, and its collection are carried over. `Get` &rarr; modify &rarr; `Revise` works whether or not the entity is mapped to a separate document type; when the entity itself is the instance the session tracks, it is left as it is.
- Because the stored document's change vector is kept, `SaveChanges` throws `ConcurrencyException` when someone else changed or deleted the document after the session loaded it, instead of overwriting their change or creating it again.
- After `Revise`, as after `Create`, the session tracks the mapped document itself. When the document type is the entity type, that is the caller's entity, so changes made to it before `SaveChanges` are saved too.
- A missing document raises `RevisionException`. A batch `Revise` loads every document in one request and throws `RevisionException` before changing anything when a document is missing, an id occurs twice in the batch, or a mapped document is already tracked by the session under another id.
- `Delete` checks that the document exists and raises `PhysicalDeletionException` when it does not. A document already loaded in the session is deleted through its tracked instance, whatever type it was loaded as, so changes made to it do not make the delete throw.
- The synchronous overloads, including `UnitOfWork.SaveChanges()`, run the asynchronous RavenDB calls on the thread pool and wait for them, so they do not deadlock under a `SynchronizationContext` (UI threads, legacy ASP.NET). They still block the calling thread; prefer the asynchronous overloads where you can.

Upgrading to 10.5.1:

- Identifiers that are not strings, such as `Guid` and `Int32`, now work with a `String` document `Id`. `Create` used to store the document and then throw "identifier type String does not match declared type Guid", leaving the document to be written by a later `SaveChanges`. A document type whose `Id` is not a `String` now throws `InvalidOperationException`; RavenDB never supported it.
- Identifiers are converted to document ids with the invariant culture instead of `ToString()` in the current culture. Only identifier types whose formatting depends on the culture, such as `Decimal` or `DateTime`, get different ids.
- `Create` now throws `CreationException` when a document with the identifier already exists, also within the same batch. It used to overwrite the stored document on `SaveChanges`.
- `Revise` now replaces the document the session tracks instead of storing a second instance. `Get` followed by `Revise` of a mapped document used to throw `NonUniqueObjectException`. The document's metadata is kept, and `SaveChanges` throws `ConcurrencyException` when the document changed since the session loaded it.
- `Revise` and a batch `Revise` now throw `RevisionException` when the document does not exist. They used to create it.
- `Delete` now throws `PhysicalDeletionException` when the document does not exist. It used to report success. Deleting a loaded document that was changed in the session no longer throws `InvalidOperationException`.
- `Create`, `Revise` and `Delete` now cost a request to the server per document (a batch `Revise` costs one request) unless the session already has the document.
- The synchronous overloads no longer deadlock under a `SynchronizationContext`.

Upgrading to 10.5.0:

- A value-type `Identifier` left at its default (`0`, `Guid.Empty`) no longer becomes the document id (`"0"`, `"00000000-0000-0000-0000-000000000000"`). Every unset create used to target that same document.
- `Get` with filter criteria now throws `InvalidOperationException` when more than one document matches, as the other providers do. It used to return the first match; use `GetList` when several documents can match.

## Dependencies

- [RavenDB.Client](https://www.nuget.org/packages/RavenDB.Client)
- [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data)

## Installation

```shell
dotnet add package YuckQi.Data.DocumentDb.RavenDb
```
