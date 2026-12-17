using System.Collections.Concurrent;

namespace Dendron.WebView2;

/// <summary>
/// Runs actions on the window's thread, in the order posted. Also the synchronization
/// context there, so that awaits on WebView2 resume on the thread that owns it.
/// </summary>
internal sealed class UiThread(nint window) : SynchronizationContext
{
    private readonly ConcurrentQueue<Action> _queue = new();

    public void Post(Action action)
    {
        _queue.Enqueue(action);
        Win32.PostMessageW(window, Win32.WM_APP, 0, 0); // fails harmlessly once the window is gone
    }

    public override void Post(SendOrPostCallback callback, object? state) => Post(() => callback(state));

    public override SynchronizationContext CreateCopy() => this;

    /// <summary>Called for each WM_APP message.</summary>
    public void RunNext()
    {
        if (_queue.TryDequeue(out var action)) action();
    }
}
