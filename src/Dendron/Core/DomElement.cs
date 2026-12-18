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

    /// <summary>Replaces the element's content, like <see cref="Html"/>, from an interpolated string:
    /// <c>ui["#x"].SetHtml($"&lt;b&gt;{name}&lt;/b&gt;")</c>. Values are escaped.</summary>
    public void SetHtml(HtmlInterpolationHandler markup) => _dom.Send(new SetHtml(Selector, markup.ToStringAndClear()));

    /// <inheritdoc cref="SetHtml(HtmlInterpolationHandler)"/>
    public void SetHtml(Html markup) => _dom.Send(new SetHtml(Selector, markup.ToString()));

    /// <summary>Adds markup after the element's existing content, which stays as it is, so a list
    /// can grow without being drawn again. Values are escaped.</summary>
    public void AppendHtml(HtmlInterpolationHandler markup) => _dom.Send(new Dendron.AppendHtml(Selector, markup.ToStringAndClear()));

    /// <inheritdoc cref="AppendHtml(HtmlInterpolationHandler)"/>
    public void AppendHtml(Html markup) => _dom.Send(new Dendron.AppendHtml(Selector, markup.ToString()));

    /// <summary>Adds markup before the element's existing content.</summary>
    public void PrependHtml(HtmlInterpolationHandler markup) => _dom.Send(new Dendron.PrependHtml(Selector, markup.ToStringAndClear()));

    /// <inheritdoc cref="PrependHtml(HtmlInterpolationHandler)"/>
    public void PrependHtml(Html markup) => _dom.Send(new Dendron.PrependHtml(Selector, markup.ToString()));

    /// <summary>Shows text, like <see cref="Text"/>, from an interpolated string whose numbers and
    /// dates are formatted independently of the culture: <c>ui["#n"].SetText($"{count} open")</c>.</summary>
    public void SetText(InvariantInterpolationHandler text) => _dom.Send(new SetText(Selector, text.ToStringAndClear()));

    /// <summary>As <see cref="Value"/>, from an interpolated string: <c>ui["#x"].SetValue($"{x}")</c>.</summary>
    public void SetValue(InvariantInterpolationHandler value) => _dom.Send(new SetValue(Selector, value.ToStringAndClear()));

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

    /// <summary>From an interpolated string, so numbers need no formatting by hand:
    /// <c>SetAttribute("transform", $"translate({x} {y})")</c> is the same in every culture.</summary>
    public void SetAttribute(string name, InvariantInterpolationHandler value) =>
        _dom.Send(new Dendron.SetAttribute(Selector, name, value.ToStringAndClear()));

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
