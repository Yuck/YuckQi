namespace YuckQi.Data.MemDb.Internal.Abstract.Interfaces;

internal interface IStagedEntities : IDisposable
{
    Type EntityType { get; }

    Object Store { get; }

    void Apply();

    void Create();

    void ThrowIfConflicting();

    void UndoCreate();
}
