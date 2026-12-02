namespace YuckQi.Data.MemDb.Internal.Abstract.Interfaces;

internal interface IStagedEntities
{
    void Apply();

    void ThrowIfConflicting();
}
