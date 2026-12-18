using Xunit;
using static Dendron.HtmlRendering;

namespace Dendron.Tests;

/// <summary>What the methods that take interpolated strings send to the page.</summary>
public class DomElementTests
{
    private sealed class FakeHost : IWebViewHost
    {
        public List<string> Scripts { get; } = [];
        public event EventHandler<MessageReceivedEventArgs>? MessageReceived;

        public Task ExecuteScriptAsync(string script)
        {
            Scripts.Add(script);
            return Task.CompletedTask;
        }

        public Task<T?> EvaluateScriptAsync<T>(string script) => Task.FromResult(default(T));

        public void PageIsReady() =>
            MessageReceived?.Invoke(this, new("""{"type":"ready","version":5}"""));
    }

    // The messages are handled on another thread, so wait for the commands to arrive.
    private static async Task<string> Sent(Action<DomElement> act)
    {
        var host = new FakeHost();
        var dom = new Dom(host);
        var ready = new TaskCompletionSource();
        dom.Ready += () => ready.TrySetResult();
        host.PageIsReady();
        await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
        act(dom["#x"]);
        return host.Scripts.Last(s => s.Contains("#x"));
    }

    // The command in the script, as JSON: its text is escaped (< as \u003C), so read it back.
    private static System.Text.Json.JsonElement Command(string script) =>
        System.Text.Json.JsonDocument.Parse(script["dendron.apply(".Length..^1]).RootElement;

    [Fact]
    public async Task SetHtml_AppendHtml_and_PrependHtml_escape_what_is_inserted()
    {
        var set = Command(await Sent(e => e.SetHtml($"<b>{"<>"}</b>")));
        Assert.Equal("html", set.GetProperty("op").GetString());
        Assert.Equal("<b>&lt;&gt;</b>", set.GetProperty("value").GetString());

        var append = Command(await Sent(e => e.AppendHtml($"<li>{1.5}</li>")));
        Assert.Equal("appendHtml", append.GetProperty("op").GetString());
        Assert.Equal("<li>1.5</li>", append.GetProperty("value").GetString());

        var prepend = Command(await Sent(e => e.PrependHtml(Html($"<li>{"a"}</li>"))));
        Assert.Equal("prependHtml", prepend.GetProperty("op").GetString());
    }

    [Fact]
    public async Task Markup_that_was_made_elsewhere_is_sent_as_it_is() =>
        Assert.Equal("<hr>", Command(await Sent(e => e.SetHtml(Html.Raw("<hr>")))).GetProperty("value").GetString());

    [Fact]
    public async Task SetAttribute_SetValue_and_SetText_format_numbers_without_the_culture_and_do_not_escape()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
        try
        {
            Assert.Contains("\"value\":\"translate(1.5 2)\"", await Sent(e => e.SetAttribute("transform", $"translate({1.5} {2})")));
            Assert.Contains("\"op\":\"value\"", await Sent(e => e.SetValue($"{0.25}")));
            Assert.Contains("\"value\":\"0.25\"", await Sent(e => e.SetValue($"{0.25}")));
            Assert.Contains("\"op\":\"text\"", await Sent(e => e.SetText($"{3} open")));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task A_plain_string_still_goes_to_the_string_overload() =>
        Assert.Contains("\"value\":\"a b\"", await Sent(e => e.SetAttribute("title", "a b")));
}
