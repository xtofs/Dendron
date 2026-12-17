using System.Collections.Concurrent;
using System.Text.Json;

namespace Dendron.Hosting;

/// <summary>
/// Script execution and evaluation over plain string messages, compiled into each host.
/// C# to page: {"id":n,"script":"..."}. Page to C#: "m" + an application message,
/// or "r" + {"id":n,"result":...|"error":"..."} for an evaluation.
/// </summary>
/// <param name="post">Delivers one envelope to the page. Must preserve call order.</param>
internal sealed class ScriptChannel(Action<string> post)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonElement>> _pending = new();
    private int _lastId;
    private volatile bool _closed;

    /// <summary>The page side of the channel.</summary>
    /// <param name="send">A JavaScript function taking the string to send to C#.</param>
    /// <param name="receive">A JavaScript function taking the handler for envelopes from C#.</param>
    public static string Shim(string send, string receive) => $$"""
        (() => {
          const transmit = {{send}};
          const send = (kind, text) => transmit(kind + text);
          window.dendronHost = { post: message => send('m', message) };
          ({{receive}})(async ({ id, script }) => {
            try {
              const result = await (0, eval)(script);
              if (id) send('r', JSON.stringify({ id, result: result ?? null }));
            } catch (error) {
              if (id) send('r', JSON.stringify({ id, error: String(error) }));
              else window.dendronHost.post(JSON.stringify({ type: 'error', code: 'commandFailed', message: String(error) }));
            }
          });
        })();
        """;

    public Task ExecuteAsync(string script)
    {
        Send(0, script);
        return Task.CompletedTask;
    }

    public async Task<T?> EvaluateAsync<T>(string script)
    {
        var id = Interlocked.Increment(ref _lastId);
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = completion;
        if (_closed) Cancel();
        else Send(id, script);
        return (await completion.Task).Deserialize<T>(Json);
    }

    /// <summary>The window is going away; touching it afterwards is not safe.</summary>
    public void Close()
    {
        _closed = true;
        Cancel();
    }

    /// <summary>
    /// Handles a message from the page. Returns it if it is for the application.
    /// Runs on the UI thread, so it must not block.
    /// </summary>
    public string? Receive(string message)
    {
        if (message.StartsWith('m')) return message[1..];

        using var document = JsonDocument.Parse(message[1..]);
        var root = document.RootElement;
        if (!_pending.TryRemove(root.GetProperty("id").GetInt32(), out var completion)) return null;

        if (root.TryGetProperty("error", out var error))
            completion.SetException(new InvalidOperationException($"Script failed: {error.GetString()}"));
        else
            completion.SetResult(root.GetProperty("result").Clone());
        return null;
    }

    private void Cancel()
    {
        foreach (var id in _pending.Keys)
            if (_pending.TryRemove(id, out var completion))
                completion.TrySetCanceled();
    }

    private void Send(int id, string script)
    {
        if (!_closed)
            post(JsonSerializer.Serialize(new { id, script }, Json));
    }
}
