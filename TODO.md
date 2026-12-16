# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

## Investigate an interpolated string handler for HTML

**When:** next. Priority raised by the project owner on 2026-12-16: it has value of its own, by
making `FormattableString.Invariant` and hand-written encoding unnecessary, whatever becomes of
typed APIs ([Phase 8](docs/phase-8.md)).

Markup is built from C# strings, where the application has to remember to encode text
(`WebUtility.HtmlEncode`) and to format numbers independently of the culture
(`FormattableString.Invariant`). Would an
[interpolated string handler](https://learn.microsoft.com/dotnet/csharp/advanced-topics/performance/interpolated-string-handler)
of our own benefit developers?

- Nested fragments: a fragment type, rather than `string`, so that they are not escaped twice.
  Would `DomElement.Html` take that type?
- Scope: no guessing where a value lands. One promise: every value is escaped so that it is safe
  as element text or inside a quoted attribute, with `Raw(...)` for markup that is already safe.
  The documentation says where the promise does not hold: `<script>`, `<style>`, `style="..."`,
  `href` and other URLs, event attributes such as `onclick`, and unquoted attributes. Parsing
  the literal parts to detect these is left out: it would be fragile, and hard to work out when
  it missed. If checking them proves worthwhile, that is an analyzer's job, which warns at build
  time and can never catch every case.
- Invariant formatting of numbers and dates by default, format specifiers still working.
- Indentation: raw string literals already trim their own; is re-indenting multi-line values
  worth anything beyond readable output in the developer tools?
- SVG fragments, loops and conditionals: try it on `Render.cs` in the chess and diagram demos
  and compare.
- Cost in time and allocations against plain interpolation.

It stays a way to write strings: no virtual DOM, templates or components. The result is a
recommendation, which may be to do nothing.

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

## Reject unknown command line options in the samples

**When:** not decided.

The samples test for each option with `args.Contains`, so a mistyped one such as `--devtool` is
ignored without a word. The options are `--devtools`, `--selftest` and, in the
diagram editor, `--measure`.

- [`System.CommandLine`](https://learn.microsoft.com/dotnet/standard/commandline/) rejects
  unknown options, suggests the intended one and provides `--help`. It adds a package to every
  sample.
- A shared check of `args` against the known options, next to `SampleWindow`, is a few lines
  and no dependency.
- Suggested: the shared check while all options are plain switches; `System.CommandLine` once
  one takes a value.

## Remember window size and position

**When:** not decided.

Windows store their size and position and load them again, so both survive an application
restart. This is for every `ArborWindow` (WKWebView and WebView2).

- Keep it in the application's local data folder, next to where `PageFiles` writes.
- A plain text file (for example one line, `x y width height`) is likely enough and avoids
  serialization. If it grows into JSON, use source-generated `System.Text.Json`.
- The constructor's width and height become the first-run defaults.
- A missing or unreadable file, or a position off every screen (a monitor was unplugged), falls
  back to the defaults.
- Save the restored bounds of a maximized or minimized window, not the bounds it has then.
- Open: whether it is on by default, and what names the file if an application has more than
  one window.
- Self-tests and `--measure` should neither read nor write it.

## Linux support

**When:** after testing on Windows is better automated, which would let WSL2 there serve for
Linux.

Removing `Arbor.Photino` (2026-12-16) left no Linux host. Two ways back:

- A native `Arbor.WebKitGtk` in the style of the other two hosts: P/Invoke, no third-party
  package.
- Restore `Arbor.Photino` from git history. Less to write, but its differences (no `Run` return
  on close, the runtime inlined into a copy of the page) come with it.

Not checked: how well either runs under WSL2.
