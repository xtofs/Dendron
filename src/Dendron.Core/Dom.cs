using System.Text.Json;
using System.Threading.Channels;

namespace Dendron;

/// <summary>
/// Turns DomElement calls into commands for the page, and page messages into handler calls.
/// </summary>
/// <remarks>
/// Handlers (and <see cref="Ready"/>) run one at a time, in arrival order, off the UI thread.
/// Commands may be sent from any thread.
/// </remarks>
public sealed class Dom : IDom
{
    private readonly IWebViewHost _host;
    private readonly Channel<string> _inbox = Channel.CreateUnbounded<string>();
    private readonly Lock _gate = new();
    private readonly Dictionary<(string Type, string Selector), List<(Delegate Key, Func<DomEvent, Task> Run)>> _handlers = [];
    private List<Command[]>? _beforeReady = []; // null once the page is ready; one array per script
    private readonly AsyncLocal<PendingBatch?> _batch = new();

    public Dom(IWebViewHost host)
    {
        _host = host;
        host.MessageReceived += (_, e) => _inbox.Writer.TryWrite(e.Message);
        _ = Task.Run(PumpAsync);
    }

    /// <summary>The page has loaded. Render the initial UI here.</summary>
    public event Action? Ready;

    /// <summary>A command failed, or a handler threw. Defaults to stderr.</summary>
    public event Action<DomError>? Error;

    public DomElement this[string selector] => new(this, selector);

    public DomElement Query(string selector) => this[selector];

    /// <inheritdoc/>
    public IDisposable Batch()
    {
        // Not async, so that the value is seen by the caller. A disposed batch may still be
        // seen by tasks that were started inside it.
        if (_batch.Value is { Open: true }) return new Nested();
        return _batch.Value = new PendingBatch(this);
    }

    internal void Send(Command command)
    {
        lock (_gate)
        {
            if (_batch.Value is { Open: true } batch)
                batch.Commands.Add(command);
            else
                Dispatch([command]);
        }
    }

    // Under _gate. Sends what the batch holds and leaves it empty.
    private void Flush(PendingBatch batch)
    {
        if (batch.Commands.Count == 0) return;
        Dispatch([.. batch.Commands]);
        batch.Commands.Clear();
    }

    // Under _gate.
    private void Dispatch(Command[] commands)
    {
        if (_beforeReady is null)
            Execute(commands);
        else
            _beforeReady.Add(commands);
    }

    internal async Task<string?> GetAttributeAsync(string selector, string name)
    {
        lock (_gate)
        {
            if (_beforeReady is not null)
                throw new InvalidOperationException("The page cannot be read before Ready.");

            // A read sees the commands sent before it.
            if (_batch.Value is { Open: true } batch) Flush(batch);
        }

        var result = await _host.EvaluateScriptAsync<ReadResult>(Protocol.ReadAttribute(selector, name))
            ?? throw new DomException(new(DomErrorCode.Protocol, "The read returned nothing.", "getAttribute", selector));

        return result.Error is { } error
            ? throw new DomException(new(error.Code, error.Message, "getAttribute", selector))
            : result.Value;
    }

    internal void AddHandler(string type, string selector, Delegate key, Func<DomEvent, Task> run)
    {
        lock (_gate)
        {
            if (!_handlers.TryGetValue((type, selector), out var list))
            {
                _handlers[(type, selector)] = list = [];
                if (_beforeReady is null) Execute([new Listen(selector, type)]); // never batched: nothing to see
            }
            list.Add((key, run));
        }
    }

    internal void RemoveHandler(string type, string selector, Delegate key)
    {
        lock (_gate)
        {
            if (!_handlers.TryGetValue((type, selector), out var list)) return;

            var index = list.FindLastIndex(h => h.Key.Equals(key));
            if (index >= 0) list.RemoveAt(index);
            if (list.Count > 0) return;

            _handlers.Remove((type, selector));
            if (_beforeReady is null) Execute([new Unlisten(selector, type)]);
        }
    }

    // Fire and forget: property setters cannot await. Page-side failures come back as messages.
    private void Execute(Command[] commands)
    {
        void Failed(Exception ex) =>
            Report(commands is [var only]
                ? new(DomErrorCode.Host, ex.Message, only.Op, only.Selector, ex)
                : new(DomErrorCode.Host, ex.Message, "batch", Exception: ex));

        try
        {
            _host.ExecuteScriptAsync(Protocol.Apply(commands)).ContinueWith(
                t => Failed(t.Exception!.GetBaseException()),
                TaskContinuationOptions.OnlyOnFaulted);
        }
        catch (Exception ex)
        {
            Failed(ex);
        }
    }

    // Must not throw: an exception here would end the dispatch loop.
    private void Report(DomError error)
    {
        try
        {
            if (Error is null)
                Console.Error.WriteLine($"Dendron: {error}");
            else
                Error(error);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Dendron: {error}{Environment.NewLine}The Error handler threw: {ex}");
        }
    }

    private async Task PumpAsync()
    {
        await foreach (var message in _inbox.Reader.ReadAllAsync())
        {
            try
            {
                await DispatchAsync(JsonSerializer.Deserialize<PageMessage>(message, Protocol.Json)!);
            }
            catch (Exception ex)
            {
                Report(new(DomErrorCode.Protocol, $"Unreadable message from the page: {message}", Exception: ex));
            }
        }
    }

    private async Task DispatchAsync(PageMessage message)
    {
        switch (message)
        {
            case ReadyMessage ready when ready.Version != Protocol.Version:
                Report(new(DomErrorCode.Protocol,
                    $"The page runtime speaks protocol {ready.Version}, this library {Protocol.Version}."));
                break;

            case ReadyMessage:
                OnPageReady();
                break;

            case ErrorMessage error:
                Report(new(error.Code, error.Message, error.Op, error.Selector));
                break;

            case EventMessage { Event: var e }:
                (Delegate, Func<DomEvent, Task> Run)[] handlers;
                lock (_gate)
                    handlers = _handlers.TryGetValue((e.Type, e.Selector), out var list) ? [.. list] : [];

                // One failing handler must not stop the others.
                foreach (var handler in handlers)
                {
                    try
                    {
                        await handler.Run(e);
                    }
                    catch (Exception ex)
                    {
                        Report(new(DomErrorCode.HandlerFailed, ex.Message, e.Type, e.Selector, ex));
                    }
                }
                break;
        }
    }

    private void OnPageReady()
    {
        lock (_gate)
        {
            var held = _beforeReady ?? [];
            _beforeReady = null;

            // Also covers a reloaded page, which has lost its listeners.
            foreach (var (type, selector) in _handlers.Keys)
                Execute([new Listen(selector, type)]);

            foreach (var commands in held)
                Execute(commands);
        }

        foreach (var handler in Ready?.GetInvocationList() ?? [])
        {
            try
            {
                ((Action)handler)();
            }
            catch (Exception ex)
            {
                Report(new(DomErrorCode.HandlerFailed, ex.Message, "ready", Exception: ex));
            }
        }
    }

    private sealed class PendingBatch(Dom dom) : IDisposable
    {
        public List<Command> Commands { get; } = [];
        public bool Open { get; private set; } = true;

        public void Dispose()
        {
            lock (dom._gate)
            {
                if (!Open) return;
                Open = false;
                dom.Flush(this);
            }
        }
    }

    // The outermost batch sends.
    private sealed class Nested : IDisposable
    {
        public void Dispose() { }
    }
}
