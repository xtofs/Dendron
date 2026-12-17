namespace Dendron;

/// <summary>A browser event forwarded to C#.</summary>
public sealed record DomEvent
{
    /// <summary>The DOM event type, such as click, input or pointerdown.</summary>
    public required string Type { get; init; }

    /// <summary>The selector the handler was registered with.</summary>
    public required string Selector { get; init; }

    /// <summary>The id of the element that matched the selector.</summary>
    public string? Id { get; init; }

    /// <summary>The value of the event target, for form controls.</summary>
    public string? Value { get; init; }

    /// <summary>The checked state of the event target, for inputs.</summary>
    public bool? Checked { get; init; }

    /// <summary>The key, for keydown and keyup.</summary>
    public string? Key { get; init; }

    /// <summary>The data-* attributes of the element that matched the selector.</summary>
    public IReadOnlyDictionary<string, string> Data { get; init; } = new Dictionary<string, string>();

    /// <summary>The pointer's position in the viewport, for mouse and pointer events.</summary>
    public double? ClientX { get; init; }

    /// <inheritdoc cref="ClientX"/>
    public double? ClientY { get; init; }

    public bool CtrlKey { get; init; }
    public bool ShiftKey { get; init; }
    public bool AltKey { get; init; }
    public bool MetaKey { get; init; }
}
