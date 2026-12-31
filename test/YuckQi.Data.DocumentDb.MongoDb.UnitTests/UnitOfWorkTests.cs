using MongoDB.Driver;
using Moq;
using NUnit.Framework;
using YuckQi.Data.Abstract.Interfaces;

namespace YuckQi.Data.DocumentDb.MongoDb.UnitTests;

public class UnitOfWorkTests
{
    [Test]
    public void Constructor_WithNullClient_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new UnitOfWork(null!));
    }

    [Test]
    public void Constructor_WithClient_CreatesInstance()
    {
        var client = new Mock<IMongoClient>();
        var uow = new UnitOfWork(client.Object);

        Assert.That(uow, Is.Not.Null);
    }

    [Test]
    public void Scope_ReturnsClientSession()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        Assert.That(uow.Scope, Is.SameAs(session.Object));
    }

    [Test]
    public void Dispose_WhenInTransaction_AbortsTransaction()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(true);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        uow.Dispose();

        session.Verify(t => t.AbortTransaction(CancellationToken.None), Times.Once);
        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public void Dispose_WhenNotInTransaction_DisposesWithoutAborting()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(false);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        uow.Dispose();

        session.Verify(t => t.AbortTransaction(CancellationToken.None), Times.Never);
        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public void Dispose_WhenCalledTwice_SecondCallIsNoOp()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(false);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        uow.Dispose();
        uow.Dispose();

        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public void SaveChanges_WhenInTransaction_CommitsTransaction()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(true);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        uow.SaveChanges();

        session.Verify(t => t.CommitTransaction(CancellationToken.None), Times.Once);
    }

    [Test]
    public void SaveChanges_WhenNotInTransaction_DoesNotCommit()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(false);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        uow.SaveChanges();

        session.Verify(t => t.CommitTransaction(CancellationToken.None), Times.Never);
    }

    [Test]
    public void SaveChanges_AfterDispose_ThrowsObjectDisposedException()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(false);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        uow.Dispose();

        Assert.Throws<ObjectDisposedException>(() => uow.SaveChanges());
    }

    [Test]
    public void Scope_AfterDispose_ThrowsObjectDisposedException()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(false);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        uow.Dispose();

        Assert.Throws<ObjectDisposedException>(() => _ = uow.Scope);
    }

    [Test]
    public void SaveChanges_CreatesNewSession()
    {
        var session1 = new Mock<IClientSessionHandle>();
        var session2 = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session1.Setup(t => t.IsInTransaction).Returns(false);
        client.SetupSequence(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None))
              .Returns(session1.Object)
              .Returns(session2.Object);

        var uow = new UnitOfWork(client.Object);
        var first = uow.Scope;

        uow.SaveChanges();
        var second = uow.Scope;

        Assert.That(second, Is.SameAs(session2.Object));
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_WhenInTransaction_CommitsTransactionAndCreatesNewSession()
    {
        var session1 = new Mock<IClientSessionHandle>();
        var session2 = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session1.Setup(t => t.IsInTransaction).Returns(true);
        client.SetupSequence(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None))
              .Returns(session1.Object)
              .Returns(session2.Object);
        session1.Setup(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var uow = new UnitOfWork(client.Object);

        var first = uow.Scope;

        await uow.SaveChanges(CancellationToken.None);
        var second = uow.Scope;

        session1.Verify(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(second, Is.SameAs(session2.Object));
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_WhenNotInTransaction_DoesNotCommitButCreatesNewSession()
    {
        var session1 = new Mock<IClientSessionHandle>();
        var session2 = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session1.Setup(t => t.IsInTransaction).Returns(false);
        client.SetupSequence(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None))
              .Returns(session1.Object)
              .Returns(session2.Object);

        var uow = new UnitOfWork(client.Object);

        var first = uow.Scope;

        await uow.SaveChanges(CancellationToken.None);
        var second = uow.Scope;

        session1.Verify(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.That(second, Is.SameAs(session2.Object));
    }

    [Test]
    public void Constructor_DoesNotStartSession()
    {
        var client = new Mock<IMongoClient>();

        _ = new UnitOfWork(client.Object);

        client.Verify(t => t.StartSession(It.IsAny<ClientSessionOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Scope_ByDefault_StartsTransaction()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        _ = uow.Scope;

        session.Verify(t => t.StartTransaction(It.IsAny<TransactionOptions>()), Times.Once);
        client.Verify(t => t.StartSession(It.IsAny<ClientSessionOptions>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Scope_ByDefault_StartsTransactionWithPrimaryReadPreference()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        session.Verify(t => t.StartTransaction(It.Is<TransactionOptions>(o => ReadPreference.Primary.Equals(o.ReadPreference))), Times.Once);
    }

    [Test]
    public void Scope_WithDefaultTransactionOptionsWithoutReadPreference_KeepsThemAndUsesPrimary()
    {
        var options = new ClientSessionOptions { DefaultTransactionOptions = new TransactionOptions(writeConcern: WriteConcern.WMajority) };
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        client.Setup(t => t.StartSession(options, CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object, options);

        _ = uow.Scope;

        session.Verify(t => t.StartTransaction(It.Is<TransactionOptions>(o => ReadPreference.Primary.Equals(o.ReadPreference) && WriteConcern.WMajority.Equals(o.WriteConcern))), Times.Once);
    }

    [Test]
    public void Scope_WithDefaultTransactionReadPreference_UsesIt()
    {
        var transaction = new TransactionOptions(readPreference: ReadPreference.Nearest);
        var options = new ClientSessionOptions { DefaultTransactionOptions = transaction };
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        client.Setup(t => t.StartSession(options, CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object, options);

        _ = uow.Scope;

        session.Verify(t => t.StartTransaction(transaction), Times.Once);
    }

    [Test]
    public void Scope_WhenNotTransactional_DoesNotStartTransaction()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object, transactional: false);

        _ = uow.Scope;

        session.Verify(t => t.StartTransaction(It.IsAny<TransactionOptions>()), Times.Never);
    }

    [Test]
    public void Scope_WhenStartTransactionThrows_DisposesSession()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.StartTransaction(It.IsAny<TransactionOptions>())).Throws(new NotSupportedException());
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        Assert.Throws<NotSupportedException>(() => _ = uow.Scope);
        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public void Dispose_WithoutScope_DoesNotStartSession()
    {
        var client = new Mock<IMongoClient>();
        var uow = new UnitOfWork(client.Object);

        uow.Dispose();

        client.Verify(t => t.StartSession(It.IsAny<ClientSessionOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Dispose_WhenAbortThrows_StillDisposesSession()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(true);
        session.Setup(t => t.AbortTransaction(It.IsAny<CancellationToken>())).Throws(new InvalidOperationException());
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        Assert.Throws<InvalidOperationException>(() => uow.Dispose());
        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public void SaveChanges_WithoutScope_DoesNotStartSession()
    {
        var client = new Mock<IMongoClient>();
        var uow = new UnitOfWork(client.Object);

        uow.SaveChanges();

        client.Verify(t => t.StartSession(It.IsAny<ClientSessionOptions>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void SaveChanges_Repeated_DisposesEverySession()
    {
        var sessions = new[] { new Mock<IClientSessionHandle>(), new Mock<IClientSessionHandle>(), new Mock<IClientSessionHandle>() };
        var client = new Mock<IMongoClient>();

        foreach (var session in sessions)
            session.Setup(t => t.IsInTransaction).Returns(true);

        client.SetupSequence(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None))
              .Returns(sessions[0].Object)
              .Returns(sessions[1].Object)
              .Returns(sessions[2].Object);

        var uow = new UnitOfWork(client.Object);

        foreach (var session in sessions)
        {
            Assert.That(uow.Scope, Is.SameAs(session.Object));

            uow.SaveChanges();
        }

        foreach (var session in sessions)
        {
            session.Verify(t => t.CommitTransaction(It.IsAny<CancellationToken>()), Times.Once);
            session.Verify(t => t.Dispose(), Times.Once);
        }
    }

    [Test]
    public void SaveChanges_WhenCommitThrows_StartsNewSessionOnNextScopeAndDisposesFailedOne()
    {
        var session1 = new Mock<IClientSessionHandle>();
        var session2 = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session1.Setup(t => t.IsInTransaction).Returns(true);
        session1.Setup(t => t.CommitTransaction(It.IsAny<CancellationToken>())).Throws(new InvalidOperationException());
        client.SetupSequence(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None))
              .Returns(session1.Object)
              .Returns(session2.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        Assert.Throws<InvalidOperationException>(() => uow.SaveChanges());
        session1.Verify(t => t.Dispose(), Times.Never);
        Assert.That(uow.Scope, Is.SameAs(session2.Object));
        session1.Verify(t => t.Dispose(), Times.Once);

        uow.SaveChanges();

        session1.Verify(t => t.CommitTransaction(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void SaveChanges_AfterCommitThrows_CommitsSameSessionAgain()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.SetupSequence(t => t.IsInTransaction).Returns(true).Returns(false);
        session.SetupSequence(t => t.CommitTransaction(It.IsAny<CancellationToken>())).Throws(new TimeoutException()).Throws(new TimeoutException()).Pass();
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<TimeoutException>(() => uow.SaveChanges());
            Assert.Throws<TimeoutException>(() => uow.SaveChanges());
            Assert.DoesNotThrow(() => uow.SaveChanges());
        }

        uow.SaveChanges();

        session.Verify(t => t.CommitTransaction(It.IsAny<CancellationToken>()), Times.Exactly(3));
        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_AfterCommitThrows_CommitsSameSessionAgain()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.SetupSequence(t => t.IsInTransaction).Returns(true).Returns(false);
        session.SetupSequence(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException()).Returns(Task.CompletedTask);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        await Assert.ThrowsAsync<OperationCanceledException>(() => uow.SaveChanges(CancellationToken.None));
        await uow.SaveChanges(CancellationToken.None);

        session.Verify(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public void SaveChanges_WhenOverridden_RunsAddedBehaviorAfterCommit()
    {
        var calls = new List<String>();
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(true);
        session.Setup(t => t.CommitTransaction(It.IsAny<CancellationToken>())).Callback(() => calls.Add("Commit"));
        session.Setup(t => t.Dispose()).Callback(() => calls.Add("Dispose"));
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        using IUnitOfWork<IClientSessionHandle> uow = new FakeDerivedUnitOfWork(client.Object, calls);

        _ = uow.Scope;
        uow.SaveChanges();

        Assert.That(calls, Is.EqualTo(new[] { "Commit", "Dispose", "AfterSaveChanges" }));
    }

    [Test]
    public void SaveChanges_WhenOverriddenAndCommitThrows_RunsAddedBehaviorOnlyAfterRetrySucceeds()
    {
        var calls = new List<String>();
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.SetupSequence(t => t.IsInTransaction).Returns(true).Returns(false);
        session.SetupSequence(t => t.CommitTransaction(It.IsAny<CancellationToken>())).Throws(new TimeoutException()).Pass();
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        using IUnitOfWork<IClientSessionHandle> uow = new FakeDerivedUnitOfWork(client.Object, calls);

        _ = uow.Scope;

        Assert.Throws<TimeoutException>(() => uow.SaveChanges());
        Assert.That(calls, Is.Empty);

        uow.SaveChanges();

        session.Verify(t => t.CommitTransaction(It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.That(calls, Is.EqualTo(new[] { "AfterSaveChanges" }));
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_WhenOverridden_RunsAddedBehaviorAfterCommit()
    {
        var calls = new List<String>();
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(true);
        session.Setup(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).Callback(() => calls.Add("CommitAsync")).Returns(Task.CompletedTask);
        session.Setup(t => t.Dispose()).Callback(() => calls.Add("Dispose"));
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        using IUnitOfWork<IClientSessionHandle> uow = new FakeDerivedUnitOfWork(client.Object, calls);

        _ = uow.Scope;
        await uow.SaveChanges(CancellationToken.None);

        Assert.That(calls, Is.EqualTo(new[] { "CommitAsync", "Dispose", "AfterSaveChangesAsync" }));
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_WhenOverriddenAndCommitThrows_RunsAddedBehaviorOnlyAfterRetrySucceeds()
    {
        var calls = new List<String>();
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.SetupSequence(t => t.IsInTransaction).Returns(true).Returns(false);
        session.SetupSequence(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException()).Returns(Task.CompletedTask);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        using IUnitOfWork<IClientSessionHandle> uow = new FakeDerivedUnitOfWork(client.Object, calls);

        _ = uow.Scope;

        await Assert.ThrowsAsync<TimeoutException>(() => uow.SaveChanges(CancellationToken.None));
        Assert.That(calls, Is.Empty);

        await uow.SaveChanges(CancellationToken.None);

        session.Verify(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.That(calls, Is.EqualTo(new[] { "AfterSaveChangesAsync" }));
    }

    [Test]
    public void Dispose_AfterCommitThrows_DisposesSession()
    {
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.SetupSequence(t => t.IsInTransaction).Returns(true).Returns(false);
        session.Setup(t => t.CommitTransaction(It.IsAny<CancellationToken>())).Throws(new TimeoutException());
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        Assert.Throws<TimeoutException>(() => uow.SaveChanges());

        uow.Dispose();

        session.Verify(t => t.Dispose(), Times.Once);
        Assert.Throws<ObjectDisposedException>(() => uow.SaveChanges());
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_DisposesSessionOnlyAfterCommitCompletes()
    {
        var commit = new TaskCompletionSource();
        var session1 = new Mock<IClientSessionHandle>();
        var session2 = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session1.Setup(t => t.IsInTransaction).Returns(true);
        session1.Setup(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(commit.Task);
        client.SetupSequence(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None))
              .Returns(session1.Object)
              .Returns(session2.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        var saving = uow.SaveChanges(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(saving.IsCompleted, Is.False);
            Assert.That(uow.Scope, Is.SameAs(session1.Object));
        }

        session1.Verify(t => t.Dispose(), Times.Never);

        commit.SetResult();
        await saving;

        session1.Verify(t => t.Dispose(), Times.Once);
        Assert.That(uow.Scope, Is.SameAs(session2.Object));
    }

    [Test]
    public async Task Dispose_WhileCommitInFlight_LeavesSessionToCommit()
    {
        var commit = new TaskCompletionSource();
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(true);
        session.Setup(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(commit.Task);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        var saving = uow.SaveChanges(CancellationToken.None);

        uow.Dispose();

        session.Verify(t => t.AbortTransaction(It.IsAny<CancellationToken>()), Times.Never);
        session.Verify(t => t.Dispose(), Times.Never);
        Assert.Throws<ObjectDisposedException>(() => _ = uow.Scope);

        commit.SetResult();
        await saving;

        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public async Task SaveChanges_WhileCommitInFlight_ThrowsInvalidOperationException()
    {
        var commit = new TaskCompletionSource();
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session.Setup(t => t.IsInTransaction).Returns(true);
        session.Setup(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(commit.Task);
        client.Setup(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;

        var saving = uow.SaveChanges(CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.SaveChanges(CancellationToken.None));
        Assert.That(() => uow.SaveChanges(), Throws.InvalidOperationException.With.Message.Contains("still committing"));

        commit.SetResult();
        await saving;

        session.Verify(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        session.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public async Task SaveChanges_AfterCommitCompletes_CanSaveAgain()
    {
        var session1 = new Mock<IClientSessionHandle>();
        var session2 = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        session1.Setup(t => t.IsInTransaction).Returns(true);
        session2.Setup(t => t.IsInTransaction).Returns(true);
        session1.Setup(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        session2.Setup(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        client.SetupSequence(t => t.StartSession(It.IsAny<ClientSessionOptions>(), CancellationToken.None))
              .Returns(session1.Object)
              .Returns(session2.Object);

        var uow = new UnitOfWork(client.Object);

        _ = uow.Scope;
        await uow.SaveChanges(CancellationToken.None);
        _ = uow.Scope;
        await uow.SaveChanges(CancellationToken.None);

        session2.Verify(t => t.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        session2.Verify(t => t.Dispose(), Times.Once);
    }

    [Test]
    public async Task SaveChanges_WithCancellationToken_AfterDispose_ThrowsObjectDisposedException()
    {
        var client = new Mock<IMongoClient>();
        var uow = new UnitOfWork(client.Object);

        uow.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => uow.SaveChanges(CancellationToken.None));
    }

    [Test]
    public void Constructor_WithOptions_PassesOptionsToStartSession()
    {
        var options = new ClientSessionOptions();
        var session = new Mock<IClientSessionHandle>();
        var client = new Mock<IMongoClient>();

        client.Setup(t => t.StartSession(options, CancellationToken.None)).Returns(session.Object);

        var uow = new UnitOfWork(client.Object, options);

        _ = uow.Scope;

        client.Verify(t => t.StartSession(options, CancellationToken.None), Times.Once);
    }
}
