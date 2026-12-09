using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Data.Sql.EntityFramework.UnitTests;

internal record KeyedEntity<TIdentifier> : DomainEntityBase<TIdentifier> where TIdentifier : IEquatable<TIdentifier>;
