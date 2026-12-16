namespace Arbor;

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
        set => _dom.Send(new { op = "text", selector = Selector, value = value ?? "" });
    }

    /// <summary>Replaces the element's content. Not sanitized.</summary>
    public string? Html
    {
        set => _dom.Send(new { op = "html", selector = Selector, value = value ?? "" });
    }

    public bool Hidden
    {
        set => _dom.Send(new { op = "toggleAttr", selector = Selector, name = "hidden", value });
    }

    public bool Enabled
    {
        set => _dom.Send(new { op = "toggleAttr", selector = Selector, name = "disabled", value = !value });
    }

    public void AddClass(string name) =>
        _dom.Send(new { op = "addClass", selector = Selector, name });

    public void RemoveClass(string name) =>
        _dom.Send(new { op = "removeClass", selector = Selector, name });

    public void ToggleClass(string name) =>
        _dom.Send(new { op = "toggleClass", selector = Selector, name });

    public void SetAttribute(string name, string value) =>
        _dom.Send(new { op = "setAttr", selector = Selector, name, value });

    /// <summary>Returns null if the element has no such attribute.</summary>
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
