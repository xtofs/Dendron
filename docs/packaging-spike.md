# Packaging spike (Phase 9.5, step 1)

Status 2026-12-17: macOS and Windows done (Windows run of 3a77059, `test-results/windows.txt`). Layout A chosen.

The question: one NuGet package that an application references once, with no `.csproj`
conditions, and that brings the host for the operating system it runs on. The spike code was in
`experiments/packaging/` (removed once layout A was built for real; see the history before
the commit that added `packaging/`): `pack.ps1` built two packages into `feed/`,
`ConsumerA` and `ConsumerB` were small applications written as an outside developer would, with one
`PackageReference` and `DendronWindow.Create(...)`, sharing `Consumer/Program.cs`.

## The two layouts

| | A: one assembly per OS | B: core plus host assemblies |
| --- | --- | --- |
| Package | `ref/net10.0/Dendron.dll`, `runtimes/osx/lib/net10.0/Dendron.dll`, `runtimes/win/lib/net10.0/Dendron.dll` | `ref/` and `runtimes/{osx,win}/lib/` each holding `Dendron.Core.dll` and a facade, plus the host (`Dendron.WkWebView.dll` or `Dendron.WebView2.dll`) |
| Source | `LayoutA/{osx,win}/Dendron.csproj` compile `Dendron.Core`, the shared files and one host's files into one assembly named `Dendron`; `Create.Osx.cs` and `Create.Win.cs` define `DendronWindow.Create` | the existing projects, plus a facade that loads the host by name with `Activator` |
| `DendronWindow.Create` | a direct call | reflection |

## Results on macOS

- **Plain `dotnet build`, no runtime identifier** (both layouts): the output holds
  `runtimes/osx/lib/net10.0/...` and `runtimes/win/lib/net10.0/...`, and `dotnet ConsumerX.dll
  --selftest` picks the macOS one at run time (`deps.json` `runtimeTargets`). A: PASS, B: PASS.
  So the answer to the open question is yes, a plain build copies every OS's implementation, and
  it is harmless.
- **`dotnet publish -r osx-arm64` and `-r win-x64`, framework-dependent:** each leaves exactly one
  host. A: `Dendron.dll`. B: `Dendron.App.dll`, `Dendron.Core.dll` and the one host.
- **No hand-built `ref/` folder needed.** The reference assembly is `obj/Release/net10.0/ref/Dendron.dll`
  of any build. Not tried: IntelliSense documentation (an XML file next to it).
- **A local feed behaved like nuget.org** for restore (a `nuget.config` with the feed and nuget.org).

## Findings that change the design

1. **A package's `lib/` assets disappear when it has matching `runtimes/` ones.** B's first
   version put `Dendron.Core.dll` and the facade in `lib/net10.0` and only the hosts in `runtimes/`;
   the app then failed with `Could not load file or assembly 'Dendron.Core'`, although the file was
   in the output. The host logs `Filtering RID assets` and keeps only the RID-specific ones of that
   package. B works only with Core and the facade repeated under every `runtimes/<rid>/lib`, or with
   Core in its own package that the main one depends on. A has no such problem: everything it ships
   is RID-specific, and it needs no facade.
2. **The WebView2 package dependency reaches every platform.** A package dependency cannot depend on
   the runtime identifier, so a macOS application also restores `Microsoft.Web.WebView2`, and its
   publish contains `Microsoft.Web.WebView2.Core.dll` and a stray `runtimes/win-arm64/native/WebView2Loader.dll`.
   Options: put the WebView2 assemblies in our own `runtimes/win` folder (check the redistribution
   license first), or add a `buildTransitive` targets file that references the package only on Windows
   (that is the `.csproj` condition, but written once, inside the package), or accept it.
3. **The host classes are public today**, so a reference assembly built from the macOS version
   exposes `Dendron.WkWebView.DendronWindow`, which does not exist in the Windows build. In layout A
   the host classes must become `internal`, and `DendronWindow.Create` is the only public entry.
4. **Layout B needs a trimming story** (a type loaded by name); A has none to write.
5. `dotnet pack` warns NU5131 for A's `ref/` folder and NU5128/NU5100 for a package with no `lib/`
   (the last two suppressed in the spike). Not understood yet; harmless so far.

## Windows result

Both consumers build with a plain `dotnet build` and pass `--selftest` on WebView2 (`host
Dendron.WebView2.DendronWindow; text=hello`), with no conditions in the consumer project. A plain
build copies both `runtimes/osx` and `runtimes/win` (A: one `Dendron.dll` each; B: three DLLs
each) and the right one loads. `publish -r win-x64` leaves one `Dendron.dll` for A, and for B
`Dendron.App/Core/WebView2.dll`; the macOS assembly is gone in both. WebView2 loader files arrive
in all cases, as expected. So the results match macOS and nothing separates A from B at run time:
the choice rests on simplicity.

## Decision

Layout A. It is the design the plan named first, gives one assembly identity, needs no reflection
or duplicated files, and a publish holds one file. Its cost is that the source builds once per OS
from per-OS project files (three with Linux), and that `DendronWindow.Create` moves into the one
assembly. B is viable but only with duplicated assemblies or a second package.

Open: the WebView2 dependency choice (finding 2), whether the hosts' source
stays in separate folders and is compiled in by property (as the spike does) or moves, and the
package id (Phase 9.5 step 4).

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
