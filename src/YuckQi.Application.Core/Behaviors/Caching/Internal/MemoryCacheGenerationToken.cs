using Microsoft.Extensions.Primitives;

namespace YuckQi.Application.Core.Behaviors.Caching.Internal;

internal sealed class MemoryCacheGenerationToken
{
    private readonly CancellationTokenSource _source = new();

    public IChangeToken ChangeToken { get; }

    public String Value { get; }

    public MemoryCacheGenerationToken(String value)
    {
        ChangeToken = new CancellationChangeToken(_source.Token);
        Value = value;
    }

    public void Expire()
    {
        _source.Cancel();
    }
}
