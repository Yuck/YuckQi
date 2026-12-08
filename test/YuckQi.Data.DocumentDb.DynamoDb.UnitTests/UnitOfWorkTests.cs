using Amazon.DynamoDBv2.DataModel;
using Moq;
using NUnit.Framework;

namespace YuckQi.Data.DocumentDb.DynamoDb.UnitTests;

public class UnitOfWorkTests
{
    [Test]
    public void Constructor_WithNullContext_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(Act);

        return;

        void Act() => new UnitOfWork(null!);
    }

    [Test]
    public void Constructor_WithContext_CreatesInstance()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object);

        Assert.That(uow, Is.Not.Null);
    }

    [Test]
    public void Scope_ReturnsContext()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object);

        Assert.That(uow.Scope, Is.SameAs(context.Object));
    }

    [Test]
    public void Dispose_DoesNotDisposeBorrowedContext()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object);

        uow.Dispose();

        context.Verify(t => t.Dispose(), Times.Never);
    }

    [Test]
    public void Dispose_WithOwnsContextFalse_DoesNotDisposeContext()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object, false);

        uow.Dispose();

        context.Verify(t => t.Dispose(), Times.Never);
    }

    [Test]
    public void Dispose_WithOwnedContext_DisposesContext()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object, true);

        uow.Dispose();

        context.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public async Task ScopeAndSaveChanges_AfterDispose_ThrowObjectDisposedException()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object);

        uow.Dispose();

        Assert.Throws<ObjectDisposedException>(() => _ = uow.Scope);
        Assert.Throws<ObjectDisposedException>(uow.SaveChanges);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => uow.SaveChanges(CancellationToken.None));
    }

    [Test]
    public void Dispose_WhenCalledTwice_SecondCallIsNoOp()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object, true);

        uow.Dispose();
        uow.Dispose();

        context.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public void Dispose_AfterDispose_DoesNotThrow()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object);

        uow.Dispose();

        Assert.DoesNotThrow(uow.Dispose);
    }

    [Test]
    public void SaveChanges_DoesNotThrow()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object);

        Assert.DoesNotThrow(uow.SaveChanges);
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_DoesNotThrow()
    {
        var context = new Mock<IDynamoDBContext>();
        var uow = new UnitOfWork(context.Object);

        await Assert.DoesNotThrowAsync(() => uow.SaveChanges(CancellationToken.None));
    }
}
