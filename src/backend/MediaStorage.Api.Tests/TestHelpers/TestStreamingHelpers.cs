using Grpc.Core;

namespace MediaStorage.Api.Tests.TestHelpers;

public class TestAsyncStreamReader<T> : IAsyncStreamReader<T>
{
    private readonly IEnumerator<T> _enumerator;

    public TestAsyncStreamReader(IEnumerable<T> items)
    {
        _enumerator = items.GetEnumerator();
    }

    public T Current => _enumerator.Current;

    public Task<bool> MoveNext(CancellationToken cancellationToken)
    {
        return Task.FromResult(_enumerator.MoveNext());
    }
}

public class TestServerStreamWriter<T> : IServerStreamWriter<T>
{
    public List<T> WrittenItems { get; } = new();

    public WriteOptions? WriteOptions { get; set; }

    public Task WriteAsync(T message)
    {
        WrittenItems.Add(message);
        return Task.CompletedTask;
    }
}
