using System.Reflection;

namespace Dendron;

/// <summary>
/// The files of an application's page. The host answers the page's requests from them, so
/// nothing is written to disk and all relative links share one origin.
/// </summary>
/// <remarks>
/// Embed the files with their relative path as the name:
/// <code>&lt;EmbeddedResource Include="ui/**" LogicalName="ui/%(RecursiveDir)%(Filename)%(Extension)" WithCulture="false" /&gt;</code>
/// </remarks>
public sealed class PageContent
{
    private readonly Func<string, byte[]?> _read;

    private PageContent(Func<string, byte[]?> read, string page)
    {
        _read = read;
        Page = page;
    }

    /// <summary>The URL scheme the hosts serve the page under, the same on every platform.</summary>
    public const string Scheme = "dendron";

    /// <summary>The host part of the page's URLs: <c>dendron://app/index.html</c>.</summary>
    public const string Authority = "app";

    /// <summary>The URL of the page, or of another file when <paramref name="path"/> is given.</summary>
    public string Url(string? path = null) => $"{Scheme}://{Authority}/{path ?? Page}";

    /// <summary>The page to show first, relative to the root, such as <c>index.html</c>.</summary>
    public string Page { get; }

    /// <summary>Reads the files embedded under <paramref name="folder"/>.</summary>
    /// <exception cref="FileNotFoundException">The page is not among the embedded files.</exception>
    public static PageContent FromEmbedded(Assembly assembly, string folder = "ui", string page = "index.html")
    {
        var files = new Dictionary<string, byte[]>();
        foreach (var name in assembly.GetManifestResourceNames())
        {
            var path = name.Replace('\\', '/'); // MSBuild on Windows names them with backslashes
            if (!path.StartsWith(folder + "/", StringComparison.Ordinal)) continue;

            using var source = assembly.GetManifestResourceStream(name)!;
            var content = new MemoryStream();
            source.CopyTo(content);
            files[path[(folder.Length + 1)..]] = content.ToArray();
        }

        if (!files.ContainsKey(page))
            throw new FileNotFoundException($"'{folder}/{page}' is not embedded in {assembly.GetName().Name}.");
        return new PageContent(path => files.GetValueOrDefault(path), page);
    }

    /// <summary>
    /// Reads the files from a folder on every request, so a change shows after the next load
    /// without a rebuild. For development.
    /// </summary>
    /// <exception cref="FileNotFoundException">The page is not in the folder.</exception>
    public static PageContent FromFolder(string folder, string page = "index.html")
    {
        var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        if (!File.Exists(Path.Combine(root, page))) throw new FileNotFoundException($"'{page}' is not in {folder}.");

        return new PageContent(path =>
        {
            var file = Path.GetFullPath(Path.Combine(root, path));
            return file.StartsWith(root, StringComparison.Ordinal) && File.Exists(file) ? File.ReadAllBytes(file) : null;
        }, page);
    }

    /// <summary>Finds a file by the path of a request, with or without a leading slash.</summary>
    public bool TryGet(string path, out byte[] content, out string contentType)
    {
        path = Uri.UnescapeDataString(path).TrimStart('/');
        if (path.Length == 0) path = Page;
        contentType = ContentType(path);
        content = _read(path)!;
        return content is not null;
    }

    public static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" or ".htm" => "text/html",
        ".css" => "text/css",
        ".js" or ".mjs" => "text/javascript",
        ".json" => "application/json",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".woff2" => "font/woff2",
        ".woff" => "font/woff",
        ".txt" => "text/plain",
        _ => "application/octet-stream",
    };

    /// <summary>True for types a browser reads as text, which are sent as UTF-8.</summary>
    public static bool IsText(string contentType) =>
        contentType.StartsWith("text/", StringComparison.Ordinal) || contentType is "application/json" or "image/svg+xml";
}
