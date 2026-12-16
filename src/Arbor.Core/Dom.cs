using System.Text.Json;
using System.Threading.Channels;

namespace Arbor;

/// <summary>
/// Turns DomElement calls into commands for the page, and page messages into handler calls.
/// </summary>
/// <remarks>
/// Handlers (and <see cref="Ready"/>) run one at a time, in arrival order, off the UI thread.
/// Commands may be sent from any thread.
/// </remarks>
public sealed class Dom : IDom
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IWebViewHost _host;
    private readonly Channel<string> _inbox = Channel.CreateUnbounded<string>();
    private readonly Lock _gate = new();
    private readonly Dictionary<(string Type, string Selector), List<(Delegate Key, Func<DomEvent, Task> Run)>> _handlers = [];
    private List<string>? _beforeReady = []; // null once the page is ready

    public Dom(IWebViewHost host)
    {
        _host = host;
        host.MessageReceived += (_, e) => _inbox.Writer.TryWrite(e.Message);
        _ = Task.Run(PumpAsync);
    }

    /// <summary>The page has loaded. Render the initial UI here.</summary>
    public event Action? Ready;

    /// <summary>A command failed in the page, or a handler threw. Defaults to stderr.</summary>
    public event Action<string>? Error;

    public DomElement this[string selector] => new(this, selector);

    public DomElement Query(string selector) => this[selector];

    internal void Send(object command)
    {
        var script = $"arbor.apply({JsonSerializer.Serialize(command, Json)})";
        lock (_gate)
        {
            if (_beforeReady is null)
                Execute(script);
            else
                _beforeReady.Add(script);
        }
    }

    internal Task<string?> GetAttributeAsync(string selector, string name) =>
        _host.EvaluateScriptAsync<string>(
            $"arbor.getAttribute({JsonSerializer.Serialize(selector)}, {JsonSerializer.Serialize(name)})");

    internal void AddHandler(string type, string selector, Delegate key, Func<DomEvent, Task> run)
    {
        lock (_gate)
        {
            if (!_handlers.TryGetValue((type, selector), out var list))
            {
                _handlers[(type, selector)] = list = [];
                if (_beforeReady is null) Execute(Listen("listen", type, selector));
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
            if (_beforeReady is null) Execute(Listen("unlisten", type, selector));
        }
    }

    private static string Listen(string op, string type, string selector) =>
        $"arbor.apply({JsonSerializer.Serialize(new { op, @event = type, selector }, Json)})";

    // Fire and forget: property setters cannot await. Page-side failures come back as messages.
    private void Execute(string script) =>
        _host.ExecuteScriptAsync(script).ContinueWith(
            t => Report(t.Exception!.GetBaseException().Message),
            TaskContinuationOptions.OnlyOnFaulted);

    private void Report(string message)
    {
        if (Error is null)
            Console.Error.WriteLine($"Arbor: {message}");
        else
            Error(message);
    }

    private async Task PumpAsync()
    {
        await foreach (var message in _inbox.Reader.ReadAllAsync())
        {
            try
            {
                await DispatchAsync(message);
            }
            catch (Exception ex)
            {
                Report(ex.ToString());
            }
        }
    }

    private async Task DispatchAsync(string message)
    {
        using var document = JsonDocument.Parse(message);
        var root = document.RootElement;

        switch (root.GetProperty("type").GetString())
        {
            case "ready":
                OnPageReady();
                break;

            case "error":
                Report(root.GetProperty("message").GetString()!);
                break;

            case "event":
                var type = root.GetProperty("event").GetString()!;
                var e = root.Deserialize<DomEvent>(Json)! with { Type = type };

                (Delegate, Func<DomEvent, Task> Run)[] handlers;
                lock (_gate)
                    handlers = _handlers.TryGetValue((type, e.Selector), out var list) ? [.. list] : [];

                foreach (var handler in handlers)
                    await handler.Run(e);
                break;
        }
    }

    private void OnPageReady()
    {
        lock (_gate)
        {
            // Also covers a reloaded page, which has lost its listeners.
            foreach (var (type, selector) in _handlers.Keys)
                Execute(Listen("listen", type, selector));

            foreach (var script in _beforeReady ?? [])
                Execute(script);
            _beforeReady = null;
        }
        Ready?.Invoke();
    }
}
