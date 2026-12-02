using YuckQi.Data.Handlers.Write.Options;

namespace YuckQi.Data.Handlers.Internal;

internal static class MomentGuard
{
    public static void ThrowIfUnset<TDomainEntity>(DateTimeOffset moment, String property, String option)
    {
        if (moment.UtcDateTime.Date != DateTime.MinValue.Date)
            return;

        throw new ArgumentException($"{property} on '{typeof(TDomainEntity).Name}' is not set. Assign it before writing the entity, or set {option} to {nameof(PropertyHandling)}.{nameof(PropertyHandling.Auto)}.");
    }
}
