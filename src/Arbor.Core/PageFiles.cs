using System.Reflection;
using System.Text;

namespace Arbor;

/// <summary>
/// Puts an application's HTML, CSS and other assets on disk, so the WebView can load
/// the page with its relative links intact.
/// </summary>
/// <remarks>
/// Each application has one folder in the user's local application data, brought up to
/// date on every run.
/// </remarks>
public static class PageFiles
{
    /// <summary>
    /// Writes the files embedded under <paramref name="folder"/> to disk and returns the page.
    /// </summary>
    /// <remarks>
    /// Embed them with their relative path as the name:
    /// <code>&lt;EmbeddedResource Include="ui/**" LogicalName="ui/%(RecursiveDir)%(Filename)%(Extension)" WithCulture="false" /&gt;</code>
    /// </remarks>
    /// <exception cref="FileNotFoundException">The page is not among the embedded files.</exception>
    public static FileInfo Extract(Assembly assembly, string folder = "ui", string page = "index.html")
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

        var root = Mirror(files, assembly.GetName().Name!, folder);
        return new FileInfo(Path.Combine(root, page));
    }

    /// <summary>Copies the page's folder, for a host that has to change the page before loading it.</summary>
    internal static FileInfo Copy(FileInfo page, Func<string, string> change)
    {
        var source = page.Directory!.FullName;
        var files = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .ToDictionary(file => Path.GetRelativePath(source, file), File.ReadAllBytes);
        files[page.Name] = Encoding.UTF8.GetBytes(change(File.ReadAllText(page.FullName)));

        var app = Assembly.GetEntryAssembly()?.GetName().Name ?? "Arbor";
        return new FileInfo(Path.Combine(Mirror(files, app, "page-copy"), page.Name));
    }

    // Makes the folder hold exactly these files. Unchanged ones are left alone, so a
    // second instance of the application does not rewrite what the first is using.
    private static string Mirror(Dictionary<string, byte[]> files, string app, string folder)
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.Create),
            app, folder);
        Directory.CreateDirectory(root);

        var wanted = new HashSet<string>();
        foreach (var (name, content) in files)
        {
            var target = Path.GetFullPath(Path.Combine(root, name));
            wanted.Add(target);
            if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(content)) continue;

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, content);
        }

        // Left over from an earlier version: would hide that a file is now missing.
        foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            if (!wanted.Contains(Path.GetFullPath(file)))
                File.Delete(file);

        return root;
    }
}
