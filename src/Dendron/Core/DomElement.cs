namespace Dendron;

/// <summary>
/// A selector, not a handle: it is resolved in the page each time a command runs,
/// against the first matching element. Creating one costs no round trip.
/// </summary>
/// <remarks>
/// Properties are write-only on purpose. A synchronous getter would have to block
/// on the WebView, which deadlocks on the UI thread.
/// </remarks>
public sealed class DomElement
{
    private readonly Dom _dom;

    internal DomElement(Dom dom, string selector)
    {
        _dom = dom;
        Selector = selector;
    }

    public string Selector { get; }

    public string? Text
    {
        set => _dom.Send(new SetText(Selector, value ?? ""));
    }

    /// <summary>
    /// Replaces the element's content. Write <c>$"..."</c> to have values escaped, or use
    /// <see cref="Dendron.Html.Raw"/> for markup that is already safe.
    /// </summary>
    public Html? Html
    {
        set => _dom.Send(new SetHtml(Selector, value?.ToString() ?? ""));
    }

    /// <summary>What a form control currently shows, which the value attribute no longer
    /// changes once the user has typed in it.</summary>
    public string? Value
    {
        set => _dom.Send(new SetValue(Selector, value ?? ""));
    }

    public bool Hidden
    {
        set => _dom.Send(new ToggleAttribute(Selector, "hidden", value));
    }

    public bool Enabled
    {
        set => _dom.Send(new ToggleAttribute(Selector, "disabled", !value));
    }

    public void AddClass(string name) =>
        _dom.Send(new Dendron.AddClass(Selector, name));

    public void RemoveClass(string name) =>
        _dom.Send(new Dendron.RemoveClass(Selector, name));

    public void ToggleClass(string name) =>
        _dom.Send(new Dendron.ToggleClass(Selector, name));

    public void SetAttribute(string name, string value) =>
        _dom.Send(new Dendron.SetAttribute(Selector, name, value));

    /// <summary>Returns null if the element has no such attribute.</summary>
    /// <exception cref="DomException">No element matches, or the selector is invalid.</exception>
    /// <exception cref="InvalidOperationException">The page is not ready yet.</exception>
    public Task<string?> GetAttributeAsync(string name) => _dom.GetAttributeAsync(Selector, name);

    // Events. Handlers are stored on the Dom, so ui["#x"].OnClick += h works even
    // though every indexer call returns a new DomElement.

    public event Action<DomEvent> OnClick { add => On("click", value); remove => Off("click", value); }
    public event Action<DomEvent> OnInput { add => On("input", value); remove => Off("input", value); }
    public event Action<DomEvent> OnChange { add => On("change", value); remove => Off("change", value); }
    public event Action<DomEvent> OnKeyDown { add => On("keydown", value); remove => Off("keydown", value); }
    public event Action<DomEvent> OnKeyUp { add => On("keyup", value); remove => Off("keyup", value); }

    public void On(string type, Action<DomEvent> handler) =>
        _dom.AddHandler(type, Selector, handler, e => { handler(e); return Task.CompletedTask; });

    public void On(string type, Func<DomEvent, Task> handler) =>
        _dom.AddHandler(type, Selector, handler, handler);

    public void Off(string type, Delegate handler) => _dom.RemoveHandler(type, Selector, handler);
}
