# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

## Replace `DllImport` with `LibraryImport` in the native hosts

**When:** not decided. Suggested: after the WebView2 host has passed its checks on Windows, so
that a failure there cannot come from two changes at once.

`LibraryImportAttribute` generates the marshalling code at compile time, which suits trimming and
AOT and lets the generated code be read and debugged.

- `src/Arbor.WkWebView/ObjC.cs` (18 declarations) and `src/Arbor.WebView2/Win32.cs` (19).
- Methods become `static partial` in `partial` classes. Both projects already allow unsafe code.
- Strings need `StringMarshalling` set on the declaration (`Utf8` for the Objective-C runtime,
  `Utf16` for Win32), and entry points must be spelled out exactly, including the `W` suffix.
- Recheck by running both self-tests on each OS: a wrong declaration fails at run time.

## Developer tools in the native hosts

**When:** not decided. Suggested: before Phase 7, where debugging the HTML and CSS of a real
application will matter.

An opt-in switch on each `ArborWindow`, off by default so that a shipped application does not
expose the inspector.

- `Arbor.WkWebView`: has no Inspect item today. Enable the developer extras preference and, on
  macOS 13.3 or later, `setInspectable:`.
- `Arbor.WebView2`: set `CoreWebView2Settings.AreDevToolsEnabled` from the switch (the WebView2
  default is on). F12 and Ctrl+Shift+I are off with the other browser accelerator keys, so check
  how the tools are opened: the context menu, or `OpenDevToolsWindow()`.
- On Windows no context menu appeared in the hand check, although only Reload is removed. Find
  out why first.
- `Arbor.Photino`: already offers Inspect; have the same switch control it.
- Reloading from the developer tools will still empty the page.
- Name the injected runtime with `//# sourceURL=arbor.js` so the tools can show it. Unchecked
  whether each WebView honours that for injected scripts.

## HTML and CSS of the samples in their own files

**When:** not decided. Suggested: before Phase 7, so that a real application starts this way.

The demos hold their pages as C# string constants (`samples/*/Page.cs`). Move them to `.html` and
`.css` files that editors can highlight, format and check. That needs a way for the running
application to get at them. Three options:

1. **Embed and inline.** The files are embedded resources, and C# puts the CSS into the HTML
   before passing it to `ArborWindow`. No host changes, and the application stays self-contained.
   An edit needs a restart (`dotnet run` rebuilds). Images and fonts are not covered.
2. **Extract to a folder and load from there.** The embedded files are written to a per-run
   temporary folder, and the host loads the page with what it already has:
   `loadFileURL:allowingReadAccessToURL:` (WKWebView), `SetVirtualHostNameToFolderMapping` or a
   `file:` URL (WebView2), `Load(path)` (Photino, after injecting the runtime into the HTML).
   Relative links to CSS, images and fonts work, and the 2 MB WebView2 string limit goes away.
3. **Serve the files from memory** through a custom URL scheme or request handler in each host.
   Nothing is written to disk, but it is the most host code.

Suggested: option 2. Untried. To settle when doing it:

- `file:` pages cannot use `fetch` or ES modules the way served pages can. The virtual host on
  WebView2 avoids this; WKWebView has no built-in equivalent.
- Extracted files can be changed by other programs of the same user. Use a new folder per run.
- Do not rely on deleting the folder at exit (Photino on macOS ends inside `Run()`); clear old
  ones at start.
- During development the host could load the source folder itself, without extracting.
