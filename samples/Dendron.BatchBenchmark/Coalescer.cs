namespace Dendron.BatchBenchmark;

/// <summary>
/// A minimal automatic batcher: the first command into an empty queue schedules a flush,
/// and later ones ride along until it happens. A prototype for measurement only.
/// </summary>
internal sealed class Coalescer(IWebViewHost host, Func<Task> schedule)
{
    private readonly Lock _gate = new();
    private List<string> _queue = [];

    public int Scripts { get; private set; }

    /// <summary>Completes when the commands queued so far have been handed to the host.</summary>
    public Task Flushed { get; private set; } = Task.CompletedTask;

    public void Add(string command)
    {
        lock (_gate)
        {
            _queue.Add(command);
            if (_queue.Count == 1) Flushed = FlushAsync();
        }
    }

    private async Task FlushAsync()
    {
        await schedule().ConfigureAwait(false);

        // Sending under the lock keeps two flushes from overtaking each other.
        lock (_gate)
        {
            var commands = _queue;
            _queue = [];
            Scripts++;
            host.ExecuteScriptAsync($"[{string.Join(',', commands)}].forEach(dendron.apply)");
        }
    }
}
