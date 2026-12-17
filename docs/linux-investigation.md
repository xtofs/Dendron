# Linux support: first findings

Started 2026-12-16. The question from [TODO.md](../TODO.md): a native `Dendron.WebKitGtk` host in the
style of the other two, or `Arbor.Photino` restored from git.

## How it was tried

There is no Linux machine and no WSL2 here, so a container stands in: `experiments/linux-probe`
holds a Dockerfile (.NET 10 SDK, `libwebkit2gtk-4.1`, GTK 3, Xvfb) and a 60-line probe. Docker
Desktop on an Apple silicon Mac runs it as `linux/arm64`, so this is a real GTK and WebKit under a
virtual X display, not a real desktop.

```bash
docker build -t dendron-linux experiments/linux-probe
docker run --rm -v "$PWD/experiments/linux-probe":/src -w /src dendron-linux bash -c \
  'dotnet build -c Release && timeout 60 xvfb-run -a dotnet bin/Release/net10.0/LinuxProbe.dll'
```

## What the probe showed

Plain P/Invoke to `libgtk-3`, `libwebkit2gtk-4.1` and `libjavascriptcoregtk-4.1` was enough for
everything `IWebViewHost` and `DendronWindow` need:

| Need | Call |
| --- | --- |
| Window and page | `gtk_window_new`, `webkit_web_view_new_with_user_content_manager`, `webkit_web_view_load_html` |
| Script injected into every page | `webkit_user_script_new` and `webkit_user_content_manager_add_script` |
| Page to C# | `webkit_user_content_manager_register_script_message_handler`, the `script-message-received::dendron` signal |
| C# to page, from any thread | `g_idle_add` to reach the GTK thread, then `webkit_web_view_evaluate_javascript` |
| Close ends `Run` | `destroy` signal calls `gtk_main_quit`, so `Run` returns, as on the other hosts |

The probe printed `hello 600x300` from the injected script, then `evaluated x` for a script
evaluated from another thread, and exited cleanly.

Two things differ from what the headers suggest:

- The signal's second argument is a `WebKitJavascriptResult`, even in the 4.1 library. It needs
  `webkit_javascript_result_get_js_value` before `jsc_value_to_string`. Treating it as a `JSCValue`
  prints a GLib assertion and an empty string.
- Results come back by message, as on the other hosts, so none of the awkward completion callbacks
  are needed.

## Native host or Photino

| | Native `Dendron.WebKitGtk` | Restore `Arbor.Photino` |
| --- | --- | --- |
| Code | about the size of `WkHost` (200 lines) plus a shared `ScriptChannel` | little, but its adapter must be revived |
| Dependencies | none beyond the system libraries | a third-party package with its own native libraries |
| `Run` returns on close | yes | no, see [lessons-learned.md](lessons-learned.md) |
| Runtime injection | injected script, like the others | inlined into a copy of the page |
| Tested here | yes, in a container | not tried |

Photino on Linux is WebKitGTK as well, so restoring it only adds a layer. **Recommendation: write
the native host.**

## Not yet tried

- A page loaded from a file, and read access to its folder (`webkit_web_view_load_uri` with a
  `file:` URL, `allow-file-access-from-file-urls`).
- Developer tools (`webkit_settings_set_enable_developer_extras`) and removing Reload from the
  context menu (`context-menu` signal).
- Remembering the window position: X11 allows it, Wayland does not let an application place its
  window, so only the size can be restored there.
- Keyboard and mouse input. The self-tests send synthetic events, so they should work under Xvfb.
- A real desktop, Wayland, and `libwebkit2gtk-4.0`, which older distributions still ship.
- Whether `LibraryImport` is enough for the callbacks (the macOS host does it with function
  pointers and `UnmanagedCallersOnly`, as the probe does).
