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
