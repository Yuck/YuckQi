using System.Runtime.ExceptionServices;

namespace YuckQi.Data.DocumentDb.RavenDb.UnitTests;

public sealed class BlockedSynchronizationContext : SynchronizationContext
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public override void Post(SendOrPostCallback d, Object? state) { }

    public Boolean Run(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            SetSynchronizationContext(this);

            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };

        thread.Start();

        if (! thread.Join(Timeout))
            return false;
        if (failure is not null)
            ExceptionDispatchInfo.Throw(failure);

        return true;
    }
}
