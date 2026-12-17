# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

## Linux support

**When:** after testing on Windows is better automated, which would let WSL2 there serve for
Linux.

Removing `Arbor.Photino` (2026-12-16) left no Linux host. Two ways back:

- A native `Arbor.WebKitGtk` in the style of the other two hosts: P/Invoke, no third-party
  package.
- Restore `Arbor.Photino` from git history. Less to write, but its differences (no `Run` return
  on close, the runtime inlined into a copy of the page) come with it.

Not checked: how well either runs under WSL2.
