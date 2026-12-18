using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dendron;

// The wire format, in one place. Specified in docs/protocol.md.
internal static class Protocol
{
    /// <summary>Must match PROTOCOL in dendron.js.</summary>
    public const int Version = 5;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>One command as an object, several as an array applied without a frame between.</summary>
    public static string Apply(Command[] commands) =>
        commands is [var only]
            ? $"dendron.apply({JsonSerializer.Serialize(only, Json)})"
            : $"dendron.apply({JsonSerializer.Serialize(commands, Json)})";

    public static string ReadAttribute(string selector, string name) =>
        $"dendron.getAttribute({JsonSerializer.Serialize(selector, Json)}, {JsonSerializer.Serialize(name, Json)})";
}

// C# -> page

[JsonPolymorphic(TypeDiscriminatorPropertyName = "op")]
[JsonDerivedType(typeof(SetText), "text")]
[JsonDerivedType(typeof(SetHtml), "html")]
[JsonDerivedType(typeof(AppendHtml), "appendHtml")]
[JsonDerivedType(typeof(PrependHtml), "prependHtml")]
[JsonDerivedType(typeof(SetValue), "value")]
[JsonDerivedType(typeof(AddClass), "addClass")]
[JsonDerivedType(typeof(RemoveClass), "removeClass")]
[JsonDerivedType(typeof(ToggleClass), "toggleClass")]
[JsonDerivedType(typeof(SetAttribute), "setAttr")]
[JsonDerivedType(typeof(ToggleAttribute), "toggleAttr")]
[JsonDerivedType(typeof(Listen), "listen")]
[JsonDerivedType(typeof(Unlisten), "unlisten")]
internal abstract record Command(string Selector)
{
    /// <summary>The wire name, for error reports.</summary>
    [JsonIgnore]
    public string Op => JsonSerializer.SerializeToElement(this, Protocol.Json).GetProperty("op").GetString()!;
}

internal sealed record SetText(string Selector, string Value) : Command(Selector);
internal sealed record SetHtml(string Selector, string Value) : Command(Selector);
internal sealed record AppendHtml(string Selector, string Value) : Command(Selector);
internal sealed record PrependHtml(string Selector, string Value) : Command(Selector);
internal sealed record SetValue(string Selector, string Value) : Command(Selector);
internal sealed record AddClass(string Selector, string Name) : Command(Selector);
internal sealed record RemoveClass(string Selector, string Name) : Command(Selector);
internal sealed record ToggleClass(string Selector, string Name) : Command(Selector);
internal sealed record SetAttribute(string Selector, string Name, string Value) : Command(Selector);
internal sealed record ToggleAttribute(string Selector, string Name, bool Value) : Command(Selector);
internal sealed record Listen(string Selector, string Event) : Command(Selector);
internal sealed record Unlisten(string Selector, string Event) : Command(Selector);

// page -> C#

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ReadyMessage), "ready")]
[JsonDerivedType(typeof(ErrorMessage), "error")]
[JsonDerivedType(typeof(EventMessage), "event")]
internal abstract record PageMessage;

internal sealed record ReadyMessage(int Version) : PageMessage;
internal sealed record ErrorMessage(DomErrorCode Code, string Message, string? Op, string? Selector) : PageMessage;
internal sealed record EventMessage(DomEvent Event) : PageMessage;

/// <summary>The result of a read: a value, or why there is none.</summary>
internal sealed record ReadResult(string? Value, ReadError? Error);
internal sealed record ReadError(DomErrorCode Code, string Message);
