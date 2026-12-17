namespace Dendron;

/// <summary>Whether the page can be inspected (Inspect Element on macOS, F12 on Windows).</summary>
public enum DeveloperTools
{
    /// <summary>No inspector, whatever the environment says.</summary>
    Never,

    /// <summary>The inspector only when the environment variable DENDRON_DEVTOOLS is 1 or true. The default.</summary>
    WhenRequested,

    /// <summary>The inspector always, for a debug build or an application that wants it.</summary>
    Always,
}

internal static class DeveloperToolsExtensions
{
    public const string Variable = "DENDRON_DEVTOOLS";

    public static bool IsOn(this DeveloperTools tools) => tools switch
    {
        DeveloperTools.Always => true,
        DeveloperTools.WhenRequested => Environment.GetEnvironmentVariable(Variable) is "1" or "true" or "True" or "TRUE",
        _ => false,
    };
}
