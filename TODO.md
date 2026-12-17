# TODO

Work noted for later that is not a phase in [PLAN.md](PLAN.md).

## Linux support

**Status:** after the origin item above; Linux is not a priority (2026-12-16). Investigated 2026-12-16. A probe in a Linux container shows a native host is feasible;
see [docs/linux-investigation.md](docs/linux-investigation.md). Next: write `Dendron.WebKitGtk`, as step 2 of
[Phase 9.5](PLAN.md).

Removing `Arbor.Photino` (2026-12-16) left no Linux host. Two ways back:

- A native `Dendron.WebKitGtk` in the style of the other two hosts: P/Invoke, no third-party
  package.
- Restore `Arbor.Photino` from git history. Less to write, but its differences (no `Run` return
  on close, the runtime inlined into a copy of the page) come with it.
