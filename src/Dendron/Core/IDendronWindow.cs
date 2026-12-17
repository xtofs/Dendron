namespace Dendron;

/// <summary>
/// What an application needs from a host package's window, so the host can be swapped.
/// Each package provides its own constructor.
/// </summary>
public interface IDendronWindow
{
    Dom Ui { get; }

    /// <summary>For the rare case that needs raw script access.</summary>
    IWebViewHost Host { get; }

    /// <summary>Shows the window and blocks while it is open.</summary>
    void Run();
}
