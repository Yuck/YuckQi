using NUnit.Framework;
using YuckQi.Domain.Aspects.Abstract.Interfaces;
using YuckQi.Domain.Entities.Abstract;

namespace YuckQi.Domain.UnitTests.Aspects;

public class AuditIdentityAspectTests
{
    private record GuidAuditedEntity : DomainEntityBase<Int32>, ICreatedBy<Guid>, IRevisedBy<Guid>
    {
        public Guid CreatedBy { get; set; }

        public Guid RevisedBy { get; set; }
    }

    private record StringAuditedEntity : DomainEntityBase<Int32>, ICreatedBy<String>, IRevisedBy<String>
    {
        public required String CreatedBy { get; set; }

        public required String RevisedBy { get; set; }
    }

    [Test]
    public void CreatedBy_WhenReferenceIdentityRequired_IsReadThroughInterface()
    {
        var aspect = (ICreatedBy<String>) new StringAuditedEntity { CreatedBy = "creator", RevisedBy = "reviser" };

        Assert.That(aspect.CreatedBy, Is.EqualTo("creator"));
    }

    [Test]
    public void CreatedBy_WhenAssignedThroughInterface_IsSetOnEntity()
    {
        var entity = new StringAuditedEntity { CreatedBy = "creator", RevisedBy = "reviser" };
        var aspect = (ICreatedBy<String>) entity;

        aspect.CreatedBy = "other";

        Assert.That(entity.CreatedBy, Is.EqualTo("other"));
    }

    [Test]
    public void CreatedBy_WhenValueIdentityAssigned_IsReadThroughInterface()
    {
        var identity = Guid.NewGuid();
        var aspect = (ICreatedBy<Guid>) new GuidAuditedEntity { CreatedBy = identity };

        Assert.That(aspect.CreatedBy, Is.EqualTo(identity));
    }

    [Test]
    public void RevisedBy_WhenReferenceIdentityRequired_IsReadThroughInterface()
    {
        var aspect = (IRevisedBy<String>) new StringAuditedEntity { CreatedBy = "creator", RevisedBy = "reviser" };

        Assert.That(aspect.RevisedBy, Is.EqualTo("reviser"));
    }

    [Test]
    public void RevisedBy_WhenAssignedThroughInterface_IsSetOnEntity()
    {
        var entity = new StringAuditedEntity { CreatedBy = "creator", RevisedBy = "reviser" };
        var aspect = (IRevisedBy<String>) entity;

        aspect.RevisedBy = "other";

        Assert.That(entity.RevisedBy, Is.EqualTo("other"));
    }

    [Test]
    public void RevisedBy_WhenValueIdentityAssigned_IsReadThroughInterface()
    {
        var identity = Guid.NewGuid();
        var aspect = (IRevisedBy<Guid>) new GuidAuditedEntity { RevisedBy = identity };

        Assert.That(aspect.RevisedBy, Is.EqualTo(identity));
    }
}
