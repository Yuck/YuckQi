# YuckQi.Data.DocumentDb.RavenDb

An implementation of [YuckQi.Data](https://www.nuget.org/packages/YuckQi.Data) for RavenDB document databases.

## Key Types

Provides concrete handler implementations that operate over an `IAsyncDocumentSession` scope:

- **`CreationHandler`** &ndash; stores new documents in RavenDB; see [Identifiers](#identifiers) and [Writing](#writing)
- **`RevisionHandler`** &ndash; updates existing documents in place; see [Writing](#writing)
- **`PhysicalDeletionHandler`** &ndash; deletes existing documents; see [Writing](#writing)
- **`RetrievalHandler`** &ndash; retrieves documents by identifier or filter criteria. `Get` with filter criteria uses `SingleOrDefaultAsync` and throws `InvalidOperationException` when more than one document matches; see [Reading](#reading)
- **`SearchHandler`** &ndash; paginated document search; see [Reading](#reading)
- **`QueryOptions`** &ndash; options for `RetrievalHandler` and `SearchHandler` queries, such as waiting for non-stale results; see [Reading](#reading)
- **`UnitOfWork`** &ndash; unit of work backed by `IAsyncDocumentSession`; `SaveChanges()` / `SaveChanges(CancellationToken)` flush all pending session changes to the server using RavenDB's session-level unit of work (not a database transaction in the relational sense)
- **`DatabaseAttribute`** / **`CollectionAttribute`** &ndash; optional attributes naming the database and collection of a document type; see [Collections and databases](#collections-and-databases)
- **`DocumentModelExtensions`** &ndash; collection and database name resolution (including `DocumentConventions.UseCollectionAttributes()`), identifier handling, and document ID conversion
- **`DocumentQueryExtensions`** &ndash; applies `FilterCriteria` to RavenDB document queries (`IDocumentQuery` / `IAsyncDocumentQuery`); see [Filtering](#filtering)

All handlers provide overloads with an explicit `TDocument` type parameter for domain-to-document mapping.

## Collections and databases

RavenDB picks a document's collection from the document store's conventions, and a session works on one database. The attributes do not change either; they state what a document type expects, and every handler checks that before it reads or writes:

- `[Collection("name")]` takes effect when the store's conventions use it. Call `UseCollectionAttributes()` on the conventions before initializing the store; types without the attribute keep the store's previous `FindCollectionName` (RavenDB's default unless you set one). The collection then applies to stored documents, generated ids (`name/1-A`) and queries alike.

  ```csharp
  var store = new DocumentStore { Urls = urls, Database = "Inventory" };

  store.Conventions.UseCollectionAttributes();
  store.Initialize();
  ```

- `[Database("name")]` requires the session to be open on that database, such as `new UnitOfWork(store, "name")`. Database and collection names are compared ignoring case, as RavenDB does.

A handler throws `InvalidOperationException` when the store puts a `[Collection]` type in another collection, or the session is open on another database than its `[Database]` (or does not report its database through `Advanced.SessionInfo`), so neither attribute is silently ignored. Types without the attributes are not checked.

RavenDB cannot move a stored document to another collection: `Revise` keeps the collection the document is stored in, and only new documents and queries follow `[Collection]`. When documents already exist in RavenDB's default collection for the type (`WidgetDocument` &rarr; `WidgetDocuments`), either name that collection in the attribute (`[Collection("WidgetDocuments")]`), or move the documents before switching: load each one, delete it, save, and store it again with the new collection. Otherwise `Get` by identifier still finds the old documents, but `GetList` and `Search` no longer return them.

`GetCollectionName()` returns the attribute's name, or RavenDB's default collection name for the type (`Customer` &rarr; `Customers`). `GetDatabaseName()` returns the attribute's name, or `null`.

## Reading

`Get` by identifier loads the document (`LoadAsync`), so it sees documents stored or changed earlier in the session and documents saved by anyone else, as the other providers do.

When the document type is the entity type, so documents are returned without mapping, `Get`, `GetList` and `Search` return a copy of each document the session tracks, made with the store's serializer, instead of the tracked instance. Conversion listeners such as `OnBeforeConversionToEntity` don't run for the copy. A change to the entity is then saved only when it is passed to `Revise`. The session keeps the document as it was read, with its change vector, which `Revise` uses. Copying costs a serialization of each document.

`Get` and `GetList` with filter criteria or an expression, and `Search`, run a RavenDB query against an index instead:

- A query does not see documents stored, changed or deleted in the session but not saved yet; call `SaveChanges` first.
- RavenDB updates indexes in the background, so a query can return stale results that miss documents saved moments earlier, including by the same unit of work. By default the handlers do not wait for the index.

Pass `QueryOptions` to the `RetrievalHandler` or `SearchHandler` constructor (after the mapper, for the overloads with a `TDocument`) to wait for the index instead:

```csharp
var options = new QueryOptions(waitForNonStaleResults: true, waitForNonStaleResultsTimeout: TimeSpan.FromSeconds(5));
var handler = new RetrievalHandler<Customer, Guid, IAsyncDocumentSession>(options);
```

Each query then calls `WaitForNonStaleResults`, and throws `TimeoutException` when the index is still stale after the timeout (`DocumentConventions.WaitForNonStaleResultsTimeout`, 15 seconds by default, when it is `null`). Waiting costs time on every query; to pay it once per write instead, call `scope.Advanced.WaitForIndexesAfterSaveChanges()` on the session before `SaveChanges`.

`Search` sorts by the criteria and then by the document id, so documents with equal sort values keep the same order on every page. Numeric properties sort by value. It takes the total from the statistics of the query that reads the page, so both come from the same state of the index, and it throws `InvalidOperationException` when more than `Int32.MaxValue` documents match.

## Session limits

RavenDB allows 30 requests in a session by default, and throws `InvalidOperationException` ("The maximum number of requests (30) allowed for this session has been reached") on the next one. A `UnitOfWork` keeps one session until it is disposed, also after `SaveChanges`, and each of these is a request unless the session already has the document: `Get`, `GetList`, `Search`, a single `Revise`, a batch `Revise`, and `SaveChanges`. So keep units of work short, such as one for each item of a job, and use the batch overloads. For one that needs more, raise the limit on its session with `unitOfWork.Scope.Advanced.MaxNumberOfRequestsPerSession`, or for every session with `DocumentConventions.MaxNumberOfRequestsPerSession`.

## Filtering

- A field name is a property of the document type, by its own name or the one it is stored under (`[JsonProperty]`), with dots for nested objects (`Address.City`) and brackets for collections (`Lines[].Sku`). The identifier property, and `Identifier` when the document type has no such property, are compared with the document id, converting the value as described in [Identifiers](#identifiers). Any name is accepted inside a dictionary, an `Object` or an abstract type, and under `@metadata`. Any other name throws `ArgumentException`, in sorts as well. When the document's property names differ from the entity's, use an `IPropertyNameResolver` to build the criteria (`ToFilterCriteria<Order, OrderDocument>(resolver)`).
- `Contains` is a case-insensitive substring match, the same as MemDb, MongoDB and the Dapper providers. It becomes `regex(field, '(?i)...')` with the value lower-cased with the invariant culture, as RavenDB stores the index terms it matches, and escaped by `Regex.Escape`, so regex metacharacters match literally. A value that is not a `String` is converted with `Convert.ToString` in the invariant culture, as RavenDB indexes it, so `1.5` stays `1.5` in every culture. A `null` field never matches, and an empty field only matches an empty value; a `null` value throws `ArgumentException`. It is meant for string fields. Like any RavenDB regex query it checks every indexed term of the field, so it is slower than `Equal` on large collections.
- `In` takes a collection of values. A `String` or `Byte[]` value throws `ArgumentException` instead of being split into its characters or bytes, as in MongoDB; wrap a single value in an array.

## Identifiers

RavenDB document ids are strings, so document types must expose a `public String? Id { get; set; }` property, or the property the document store's `FindIdentityProperty` convention finds; any other type throws `InvalidOperationException`. The entity's `Identifier` can be any type with a `TypeConverter` that converts to and from strings, such as `String`, `Guid`, `Int32` or an enum, or a type with a single public property (or one named `Value`) of such a type and a constructor that takes it, such as `record struct CustomerId(Guid Value)`. Any other type throws `InvalidOperationException`. It is converted to the document id with the invariant culture (`Guid` as `00000000-0000-0000-0000-000000000000`, numbers without separators) and converted back the same way.

RavenDB document ids are unique across the whole database, not per collection. So an identifier that isn't a `String`, such as an `Int32`, a `Guid` or a `record struct CustomerId(Guid Value)`, gets the collection's document id prefix: `5` is stored as `customers/5` for `Customer` and `orders/5` for `Order`. The prefix comes from the document store's conventions (`FindCollectionName` or `[Collection]`, `TransformTypeCollectionNameToDocumentIdPrefix` and `IdentityPartsSeparator`), as in the ids RavenDB generates, and is removed again when the id is converted back. A `String` identifier, or one that wraps a `String`, is the document id as it is, so choose ids that are unique across collections, such as `customers/1-A`. `ToDocumentId(documentType)` converts an identifier the same way, and filters on the identifier convert their values with it; a `String` filter value is used as the whole document id.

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

Upgrading to 10.6.0:

- When the document type is the entity type, `Get`, `GetList` and `Search` return copies of the documents the session tracks. They used to return the tracked instances, so a change to a returned entity was saved by the next `SaveChanges` even if it was never passed to `Revise`. Code that relied on that has to call `Revise`. See [Reading](#reading).
- An identifier that isn't a `String` gets the collection's document id prefix, such as `customers/5` instead of `5`. Document types with numeric or `Guid` identifiers used to share one id space, so a `Get`, `Revise` or `Delete` of an `Order` could read, replace or delete the `Customer` with the same number. Documents stored under the old ids are not found by `Get`, `Revise` or `Delete`; store them again under the new ids, such as with a patch that copies each document. `ToDocumentId()` takes the document type, and `SetDocumentId` and `GetIdentifier` add and remove the prefix. See [Identifiers](#identifiers).
- Filters and sorts on a name that isn't a field of the document type throw `ArgumentException`. They used to match nothing, or sort by nothing, and create an index. `Identifier` now stands for the document id. See [Filtering](#filtering).
- `Search` sorts numbers by value instead of as text, and also sorts by the document id, so documents no longer repeat or go missing between pages. A search with no filters or sort now uses an index, whose results can be stale.
- An identifier that wraps one value, such as `record struct CustomerId(Guid Value)`, uses that value as the document id, and any other type without a `TypeConverter` from `String` throws `InvalidOperationException`. Both used to get the result of `ToString()`, which is the same for every value of a class. Documents stored under such ids, such as `CustomerId { Value = ... }`, have to be stored again under the new ones.
- `Search` sends one query instead of two, and throws `InvalidOperationException` when more than `Int32.MaxValue` documents match.
- The identifier property is found with the document store's `FindIdentityProperty` convention instead of always being `Id`. `GetIdentifier` and `SetDocumentId` have overloads that take `DocumentConventions`.
- `UnitOfWork.Scope` and `SaveChanges` throw `ObjectDisposedException` after `Dispose`. `Scope` used to be `null`, and `SaveChanges` threw an `InvalidOperationException` without a message.

Upgrading to 10.5.1:

- Identifiers that are not strings, such as `Guid` and `Int32`, now work with a `String` document `Id`. `Create` used to store the document and then throw "identifier type String does not match declared type Guid", leaving the document to be written by a later `SaveChanges`. A document type whose `Id` is not a `String` now throws `InvalidOperationException`; RavenDB never supported it.
- Identifiers are converted to document ids with the invariant culture instead of `ToString()` in the current culture. Only identifier types whose formatting depends on the culture, such as `Decimal` or `DateTime`, get different ids.
- `Create` now throws `CreationException` when a document with the identifier already exists, also within the same batch. It used to overwrite the stored document on `SaveChanges`.
- `Revise` now replaces the document the session tracks instead of storing a second instance. `Get` followed by `Revise` of a mapped document used to throw `NonUniqueObjectException`. The document's metadata is kept, and `SaveChanges` throws `ConcurrencyException` when the document changed since the session loaded it.
- `Revise` and a batch `Revise` now throw `RevisionException` when the document does not exist. They used to create it.
- `Delete` now throws `PhysicalDeletionException` when the document does not exist. It used to report success. Deleting a loaded document that was changed in the session no longer throws `InvalidOperationException`.
- `Create`, `Revise` and `Delete` now cost a request to the server per document (a batch `Revise` costs one request) unless the session already has the document.
- The synchronous overloads no longer deadlock under a `SynchronizationContext`.
- `[Collection]` and `[Database]` are now checked by every handler. A `[Collection]` type throws `InvalidOperationException` unless the store's conventions call `UseCollectionAttributes()`, and a `[Database]` type throws when the session is open on another database. Both attributes used to be ignored, so such documents went to RavenDB's default collection and the session's database. Existing documents stay where they are: name their current collection in `[Collection]`, or move them before calling `UseCollectionAttributes()`, or `GetList` and `Search` stop returning them; see [Collections and databases](#collections-and-databases).
- `GetCollectionName()` now returns RavenDB's default collection name (`Customers`) for a type without `[Collection]`; it used to return the type name (`Customer`). `GetDatabaseName()` now returns `null` for a type without `[Database]`; it used to throw `InvalidOperationException`.
- `FilterOperation.Contains` is now supported, as a case-insensitive substring match, and so are `String.Contains` calls in the expressions passed to `Get`, `GetList` and `Search`. Both used to throw `ArgumentOutOfRangeException`.
- `In` with a `String` or `Byte[]` value now throws `ArgumentException`. It used to match each character separately.
- `RetrievalHandler` and `SearchHandler` take an optional `QueryOptions` to wait for non-stale results. It comes after the `IMapper`, so existing constructor calls are unchanged.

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
