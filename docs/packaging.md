# Packaging

Phase 9.5, step 1 (a spike, 2026-12-17, macOS and Windows) and what was built from it.

The question: one NuGet package that an application references once, with no `.csproj`
conditions, and that brings the host for the operating system it runs on. Two layouts were built
and run through a small consumer app on both systems:

- **A: one assembly per OS.** `ref/net10.0/Dendron.dll`, `runtimes/osx/lib/net10.0/Dendron.dll`
  and `runtimes/win/lib/net10.0/Dendron.dll`, the same assembly identity built once per system,
  with `DendronWindow.Create` a direct call.
- **B: core plus host assemblies.** A core assembly and a facade that loads the host by name
  (reflection), with the host assemblies under `runtimes/`.

## What the spike found

- A plain `dotnet build` with no runtime identifier copies every OS's implementation into
  `bin/runtimes/`, and the right one is chosen at run time through `deps.json`. Harmless.
- `dotnet publish -r osx-arm64` and `-r win-x64` leave exactly one host.
- No hand-built `ref/` folder is needed: any build's `obj/Release/net10.0/ref/Dendron.dll` is it.
  Not tried: IntelliSense documentation.
- A local feed behaves like nuget.org for restore (a `nuget.config` with the feed and nuget.org).
- **A package's `lib/` assets disappear when it has matching `runtimes/` ones.** B's first
  version failed with `Could not load file or assembly 'Dendron.Core'` for that reason (the host
  logs `Filtering RID assets`). B works only with the core repeated under every `runtimes/<rid>/lib`
  or in a second package. A has no such problem.
- **The WebView2 package dependency reaches every platform**, since a dependency cannot depend on
  the runtime identifier; see the targets file below.
- **The host classes were public**, so a reference assembly built on macOS exposed a type that
  does not exist on Windows. In A they are internal.
- `dotnet pack` warns NU5131, NU5128 and NU5100 for this shape (no `lib/`, a `ref/`); suppressed,
  not understood, harmless.
- On macOS and Windows both layouts built, passed the consumer's self-test and published one host;
  nothing separated them at run time.

## Decision: layout A

One assembly identity, no reflection, no duplicated files, one file in a publish. The cost is that
the source builds once per OS (three with Linux) and `DendronWindow.Create` is the one public place
that knows about hosts. B is viable only with duplicated assemblies or a second package.

## As built (2026-12-17)

- `src/Dendron/Dendron.csproj` is the one project. `Core/`, `Shared/`, `MacOS/` and `Windows/` are
  folders in it; `DendronHost` (`macos`, `windows`, or `none`; default: the system building)
  removes the other host's files, defines `DENDRON_MACOS` or `DENDRON_WINDOWS` and, for Windows,
  adds the WebView2 package reference. The old `Dendron.Core`, `Dendron.WkWebView` and
  `Dendron.WebView2` projects are gone.
- The host classes are internal. `Dendron.DendronWindow.Create(...)` (in `src/Dendron/DendronWindow.cs`) is the
  only public way to make a window, with an overload for a `PageContent` and one for a string.
- `scripts/pack.ps1` builds the project once per host (separate `obj` folders), takes the
  reference assembly from the macOS build (both hosts have the same public API) and packs
  `packaging/Dendron.Package.csproj`: `ref/`, `runtimes/osx/lib`, `runtimes/win/lib`, and
  `buildTransitive/Dendron.targets`. `scripts/check-package.ps1` then builds `tests/Packaging/Consumer`
  against it from `artifacts/feed`, runs its self-test, and lists the assemblies of a plain build and
  of `publish -r osx-arm64` and `-r win-x64`.
- **WebView2 dependency (finding 2):** the package depends on `Microsoft.Web.WebView2`, and
  `buildTransitive/Dendron.targets` removes its files (the managed assembly, and the `WebView2Loader.dll`
  copies, which the package adds as `Content`) unless the target is Windows. The target is the
  `RuntimeIdentifier` if set, otherwise the system building. On macOS a plain build and a publish
  now hold `Dendron.dll` only. Windows run of 77494a6: the consumer passes on WebView2 (`host Dendron.WebView2.DendronWindow`); a `publish -r win-x64` keeps `Dendron.dll`, WebView2 and its loader, and `-r osx-arm64` leaves `Dendron.dll` only. A plain build on Windows still lists the macOS `Dendron.dll` (harmless) and the WebView2 files.
- Pitfalls met: the long-lived MSBuild server kept using an earlier copy of the targets file, so
  changes seemed to do nothing (`dotnet build-server shutdown`, or `--disable-build-servers`); a `publish-*` folder
  inside a project folder is picked up as content unless excluded; a restored package is cached by
  id and version, so the check script deletes `~/.nuget/packages/dendron/<version>` first.
- Not done: the package id and metadata beyond a placeholder
  (`Dendron` 0.1.0, no licence yet), publishing, a README section for users, Linux.
