using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;

namespace Dendron.PageGenerator;

/// <summary>
/// Prototype: for each id in ui/index.html, a property on ui.Page() returning the element,
/// so that a misspelled or removed id does not compile.
/// </summary>
[Generator]
public sealed class Generator : IIncrementalGenerator
{
    // A regular expression is enough for a prototype; it also reads ids inside comments.
    private static readonly Regex Id = new("\\bid=\"([A-Za-z][A-Za-z0-9_-]*)\"");

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var pages = context.AdditionalTextsProvider
            .Where(file => file.Path.Replace('\\', '/').EndsWith("ui/index.html"))
            .Select((file, cancel) => file.GetText(cancel)?.ToString() ?? "");

        context.RegisterSourceOutput(pages, (output, html) => output.AddSource("Page.g.cs", Source(html)));
    }

    private static string Source(string html)
    {
        var code = new StringBuilder("""
            internal static class PageExtensions
            {
                public static PageElements Page(this global::Dendron.Dom dom) => new PageElements(dom);
            }

            internal readonly struct PageElements
            {
                private readonly global::Dendron.Dom _dom;

                public PageElements(global::Dendron.Dom dom) => _dom = dom;

            """);

        var names = new HashSet<string>();
        foreach (Match match in Id.Matches(html))
        {
            var id = match.Groups[1].Value;
            var name = string.Concat(id.Split('-', '_').Where(part => part.Length > 0)
                .Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));
            if (names.Add(name))
                code.AppendLine($"    public global::Dendron.DomElement {name} => _dom[\"#{id}\"];");
        }

        return code.AppendLine("}").ToString();
    }
}
