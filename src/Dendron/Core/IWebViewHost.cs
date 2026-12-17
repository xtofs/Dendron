namespace Dendron;

/// <summary>
/// Everything Dendron needs from a WebView. Window creation and page loading
/// deliberately stay outside this interface; they belong to the host package.
/// </summary>
/// <remarks>
/// Implementations must run scripts in the order ExecuteScriptAsync is called,
/// and must allow calls from any thread. The page must define
/// <c>window.dendronHost.post(string)</c>, which raises <see cref="MessageReceived"/>,
/// before <see cref="DendronRuntime.Script"/> runs.
/// </remarks>
public interface IWebViewHost
{
    Task ExecuteScriptAsync(string script);

    Task<T?> EvaluateScriptAsync<T>(string script);

    event EventHandler<MessageReceivedEventArgs> MessageReceived;
}

public sealed class MessageReceivedEventArgs(string message) : EventArgs
{
    public string Message { get; } = message;
}
