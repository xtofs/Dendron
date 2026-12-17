# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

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
