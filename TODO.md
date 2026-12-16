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
