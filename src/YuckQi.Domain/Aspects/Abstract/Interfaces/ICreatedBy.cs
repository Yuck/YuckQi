namespace YuckQi.Domain.Aspects.Abstract.Interfaces;

public interface ICreatedBy<TIdentity> where TIdentity : notnull
{
    TIdentity CreatedBy { get; set; }
}
