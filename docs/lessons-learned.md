# Lessons learned

## Host (macOS, Photino.NET 4.0.16)

The Photino host was removed on 2026-12-16; these are kept for a possible return on Linux.

- No script evaluation API; see host-investigation.md.
- Closing the window ends the process with exit code 0 inside `WaitForClose()`. Code after
  `Run()` does not run. A native host should not inherit this; if Photino stays, applications
  may need a `Closing` event.
- Each launch logs an `NSMapGet ... map table argument is NULL` warning from native code.
  Nothing visibly fails.

## Host (macOS, WKWebView)

- Both demos passed unchanged on the native host, apart from how the window is created.
- Closing returns from `Run()`, pending reads are cancelled and exit codes work.

## SVG

- No SVG-specific API was needed, as hoped. `innerHTML` on a node inside `<svg>` parses as SVG.
- The `hidden` attribute does nothing on SVG elements by default. The runtime adds a CSS rule.
- `dominant-baseline: central` misplaces fallback-font glyphs in WebKit; position by baseline.
- Text drawn over a target swallows clicks unless it has `pointer-events: none`.

## Protocol (found in Phase 4)

Phases 1–3 passed their tests and still had these faults, all now covered by the counter self-test:

- A click on an `<li>` was lost: its `value` is a number and the message did not deserialize.
- One invalid selector silently stopped every handler of that event type.
- A throwing handler skipped the handlers after it.
- Read errors carried whatever exception the host produced.

Happy-path demos do not exercise the protocol. Phase 7 should be expected to find more.

## Command model (early evidence for Phase 9)

- The chess demo needs no synchronization: a move is two or three commands, a new game is one
  `Html` replacement.
- The awkward part is transient UI state. Selection had to remember which elements it had
  marked in order to unmark them. Re-rendering the board instead would be simpler but would
  lose the piece's CSS move transition.
- Both demos are far too small to say where the model stops scaling. That is Phase 7's job.

## Windows (reported by the project owner, 2026-12-15)

- Both self-tests pass, and real mouse clicks work in the chess demo.
- First impression: the initial render feels slower than on macOS. Not measured, cause unknown.
  That was on Photino.
- 2026-12-16: both self-tests pass on `Dendron.WebView2`.
- Photino prints a `SetLogVerbosity` line at startup, which showed that an earlier run had used
  the old host. The self-tests now print the host's name first.

## Phase 7

- A self-test in a real window also gets the real mouse and keyboard. A mouse resting over the
  window moved shapes by fractions of a pixel mid-test. The diagram tests now drop trusted
  input.
- `:focus` in a selector does not match while the window is unfocused.

## Not verified

- Diagram editor: a real drag, the Delete key and the colour picker by hand.
- Developer tools: opening the inspector itself on macOS, and everything about them on Windows.
- Page reload: not supported. The native hosts remove it from the menu; `location.reload()` from
  script is not guarded.
- Physical keyboard input, and physical mouse input on macOS: the self-tests dispatch synthetic DOM events (the chess
  test also hit-tests one square).
- WebView2 host: sharpness on a scaled display, minimizing and restoring, and closing.
- WKWebView: keyboard shortcuts and the menu, typing by hand, and Intel Macs.

## Serving the page (2026-12-17)

- A page loaded from `file://` can link a stylesheet but cannot `<use href="pieces.svg#id">`: an
  external `<use>` must be same-origin and `file://` pages are not. The chess demo first worked
  around it by injecting the sprite sheet into the page; a custom scheme made the plain reference
  work, as a web developer would write it first.
- One custom scheme on both hosts is better than a virtual host name on one and a scheme on the
  other: pages with absolute URLs would differ per system.
- `getBBox()` of a `<use>` tells whether its reference resolved: 73 by 88 when it did, 0 by 0 when
  not. The self-test uses it, since a script cannot see pixels.
- Serving from memory removed the extract-and-clean-up code and its questions, and the dev loop
  moved to `PageContent.FromFolder`.

## Window position on a second display (2026-12-17)

- A frame saved on the second display came back on the main one. The string AppKit saved named the
  right screen, but `setFrameFromString:` before the window is shown ignores it. The first four
  numbers are global coordinates, so `setFrame:display:` with them restores it.
- To get a real string without moving a window by hand, a throwaway hook moved the window with
  `setFrame:display:` and closed it. A hand-made seed was a guess: the screen rectangle in the
  string is the screen minus the menu bar (801 high on the second display, not its 828).
- Only a Mac with two displays shows this. The Windows restore has the same shape of risk (work-area
  coordinates, different scaling per monitor) and is still unchecked on a second monitor.


## Packaging (2026-12-17)

- A package with `runtimes/<rid>/lib` assets loses its `lib/` assets for that runtime, so
  "Core in `lib/` and hosts in `runtimes/`" does not work; one assembly per system does.
- A NuGet dependency cannot be conditional on the operating system. A `buildTransitive` targets
  file that removes the files (`ReferenceCopyLocalPaths`, `RuntimeTargetsCopyLocalItems`,
  `_ResolvedCopyLocalBuildAssets`, `Content`) keeps macOS builds free of WebView2.
- When an MSBuild change seems to have no effect, shut the build server down before debugging
  the change: it kept an old copy of an imported targets file.
