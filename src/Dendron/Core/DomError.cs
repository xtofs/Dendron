using System.Text.Json.Serialization;

namespace Dendron;

[JsonConverter(typeof(JsonStringEnumConverter<DomErrorCode>))]
public enum DomErrorCode
{
    /// <summary>The selector matched no element.</summary>
    NoMatch,

    /// <summary>The selector is not valid CSS.</summary>
    InvalidSelector,

    /// <summary>The page could not carry out the command for another reason.</summary>
    CommandFailed,

    /// <summary>A Ready or event handler threw.</summary>
    HandlerFailed,

    /// <summary>The page sent something unreadable, or speaks another protocol version.</summary>
    Protocol,

    /// <summary>The host could not run a script.</summary>
    Host,
}

/// <param name="Op">The command (text, html, listen ...) or event type involved, if any.</param>
/// <param name="Selector">The selector involved, if any.</param>
public sealed record DomError(
    DomErrorCode Code,
    string Message,
    string? Op = null,
    string? Selector = null,
    Exception? Exception = null)
{
    public override string ToString()
    {
        var context = Op is null && Selector is null ? "" : $" [{Op} '{Selector}']";
        var detail = Exception is null ? "" : Environment.NewLine + Exception;
        return $"{Code}{context}: {Message}{detail}";
    }
}

/// <summary>Thrown by reads, which unlike commands have a caller waiting for them.</summary>
public sealed class DomException(DomError error) : InvalidOperationException(error.ToString())
{
    public DomError Error { get; } = error;
}
