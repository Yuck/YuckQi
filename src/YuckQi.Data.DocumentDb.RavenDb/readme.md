# YuckQi.Data.DocumentDb.RavenDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for RavenDB document databases.

## Key Types

Provides concrete handler implementations that operate over an `IAsyncDocumentSession` scope:

- **`CreationHandler`** &ndash; stores documents in RavenDB
- **`RevisionHandler`** &ndash; updates existing documents
- **`PhysicalDeletionHandler`** &ndash; deletes documents
- **`RetrievalHandler`** &ndash; retrieves documents by identifier or filter criteria. `Get` with filter criteria uses `SingleOrDefaultAsync` and throws `InvalidOperationException` when more than one document matches
- **`SearchHandler`** &ndash; paginated document search
- **`UnitOfWork`** &ndash; unit of work backed by `IAsyncDocumentSession`; `SaveChanges()` / `SaveChanges(CancellationToken)` flush all pending session changes to the server using RavenDB's session-level unit of work (not a database transaction in the relational sense)
- **`DatabaseAttribute`** / **`CollectionAttribute`** &ndash; attributes for specifying database and collection names on document types (optional; RavenDB infers collection from type by default)
- **`DocumentModelExtensions`** &ndash; collection and database name resolution, identifier handling, and document ID conversion
- **`DocumentQueryExtensions`** &ndash; applies `FilterCriteria` to RavenDB document queries (`IDocumentQuery` / `IAsyncDocumentQuery`)

All handlers provide overloads with an explicit `TDocument` type parameter for domain-to-document mapping.

Document types should expose a string `Id` property for RavenDB document identity. Use `[DatabaseAttribute]` and `[CollectionAttribute]` when targeting multiple databases or custom collection names.

`Create` copies the entity's `Identifier` into the document `Id` only when the identifier is set; otherwise the session assigns the document id. If the document still has no identifier after `StoreAsync`, it is evicted from the session before `CreationException` is thrown, so a later `SaveChanges` does not write it.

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
