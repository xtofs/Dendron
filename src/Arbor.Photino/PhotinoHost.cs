using Arbor.Hosting;
using Photino.NET;

namespace Arbor.Photino;

/// <summary>IWebViewHost over Photino, which only offers string messages in each direction.</summary>
internal sealed class PhotinoHost : IWebViewHost
{
    public static readonly string Shim = ScriptChannel.Shim(
        send: "text => window.external.sendMessage(text)",
        receive: "run => window.external.receiveMessage(message => run(JSON.parse(message)))");

    private readonly ScriptChannel _channel;

    public PhotinoHost(PhotinoWindow window)
    {
        _channel = new ScriptChannel(envelope => window.SendWebMessage(envelope));
        window.RegisterWebMessageReceivedHandler((_, message) =>
        {
            if (_channel.Receive(message) is { } received)
                MessageReceived?.Invoke(this, new MessageReceivedEventArgs(received));
        });
    }

    public event EventHandler<MessageReceivedEventArgs>? MessageReceived;

    public Task ExecuteScriptAsync(string script) => _channel.ExecuteAsync(script);

    public Task<T?> EvaluateScriptAsync<T>(string script) => _channel.EvaluateAsync<T>(script);

    public void Close() => _channel.Close();
}
