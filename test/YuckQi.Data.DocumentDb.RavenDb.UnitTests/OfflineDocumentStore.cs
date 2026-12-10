using Raven.Client.Documents;
using Raven.Client.Documents.Session;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests;

public sealed class OfflineDocumentStore : IDisposable
{
    private readonly DocumentStore _store;

    public event EventHandler<BeforeConversionToEntityEventArgs> BeforeConversionToEntity
    {
        add => _store.OnBeforeConversionToEntity += value;
        remove => _store.OnBeforeConversionToEntity -= value;
    }

    public OfflineDocumentStore(String database)
    {
        _store = new DocumentStore { Urls = ["http://127.0.0.1:1"], Database = database };
        _store.Conventions.DisableTopologyUpdates = true;
        _store.Initialize();
    }

    public void Dispose()
    {
        _store.Dispose();
    }

    public IAsyncDocumentSession OpenAsyncSession()
    {
        return _store.OpenAsyncSession();
    }

    public IAsyncDocumentSession OpenAsyncSession(String database)
    {
        return _store.OpenAsyncSession(database);
    }
}
