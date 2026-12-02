namespace YuckQi.Domain.Aspects.Abstract.Interfaces;

public interface IRevisedBy<TIdentity> where TIdentity : notnull
{
    TIdentity RevisedBy { get; set; }
}
