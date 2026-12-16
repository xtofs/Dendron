using System.Collections.Concurrent;
using System.Text.Json;
using Photino.NET;

namespace Arbor.Photino;

/// <summary>
/// IWebViewHost over Photino, which only offers string messages in each direction.
/// C# to page: {"id":n,"script":"..."}. Page to C#: "m" + an application message,
/// or "r" + {"id":n,"result":...|"error":"..."} for an evaluation.
/// </summary>
internal sealed class PhotinoHost : IWebViewHost
{
    public const string Shim = """
        (() => {
          const send = (kind, text) => window.external.sendMessage(kind + text);
          window.arborHost = { post: message => send('m', message) };
          window.external.receiveMessage(async message => {
            const { id, script } = JSON.parse(message);
            try {
              const result = await (0, eval)(script);
              if (id) send('r', JSON.stringify({ id, result: result ?? null }));
            } catch (error) {
              if (id) send('r', JSON.stringify({ id, error: String(error) }));
              else window.arborHost.post(JSON.stringify({ type: 'error', code: 'commandFailed', message: String(error) }));
            }
          });
        })();
        """;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly PhotinoWindow _window;
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> _pending = new();
    private int _lastId;
    private volatile bool _closed;

    public PhotinoHost(PhotinoWindow window)
    {
        _window = window;
        window.RegisterWebMessageReceivedHandler((_, message) => Receive(message));
    }

    public event EventHandler<MessageReceivedEventArgs>? MessageReceived;

    public Task ExecuteScriptAsync(string script)
    {
        Post(0, script);
        return Task.CompletedTask;
    }

    public async Task<T?> EvaluateScriptAsync<T>(string script)
    {
        var id = Interlocked.Increment(ref _lastId);
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = completion;
        if (_closed) Cancel();
        else Post(id, script);
        return (await completion.Task).Deserialize<T>(Json);
    }

    /// <summary>The window is going away; touching it afterwards is not safe.</summary>
    public void Close()
    {
        _closed = true;
        Cancel();
    }

    private void Cancel()
    {
        foreach (var id in _pending.Keys)
            if (_pending.TryRemove(id, out var completion))
                completion.TrySetCanceled();
    }

    private void Post(int id, string script)
    {
        if (!_closed)
            _window.SendWebMessage(JsonSerializer.Serialize(new { id, script }, Json));
    }

    // Runs on the UI thread, so it must not block.
    private void Receive(string message)
    {
        if (message.StartsWith('m'))
        {
            MessageReceived?.Invoke(this, new MessageReceivedEventArgs(message[1..]));
            return;
        }

        using var document = JsonDocument.Parse(message[1..]);
        var root = document.RootElement;
        if (!_pending.TryRemove(root.GetProperty("id").GetInt32(), out var completion)) return;

        if (root.TryGetProperty("error", out var error))
            completion.SetException(new InvalidOperationException($"Script failed: {error.GetString()}"));
        else
            completion.SetResult(root.GetProperty("result").Clone());
    }
}
