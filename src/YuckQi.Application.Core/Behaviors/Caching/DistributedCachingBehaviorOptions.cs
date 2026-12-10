using System.Text.Json;

namespace YuckQi.Application.Core.Behaviors.Caching;

public record DistributedCachingBehaviorOptions
{
    private TimeSpan? _cacheDuration = TimeSpan.FromHours(1);

    public TimeSpan? CacheDuration
    {
        get => _cacheDuration;
        set
        {
            if (value.HasValue)
                ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value.Value, TimeSpan.Zero, nameof(CacheDuration));

            _cacheDuration = value;
        }
    }

    public JsonSerializerOptions? SerializerOptions { get; set; }

    public DistributedCachingBehaviorOptions() { }

    public DistributedCachingBehaviorOptions(TimeSpan? cacheDuration)
    {
        CacheDuration = cacheDuration;
    }
}
