# Releasing to nuget.org

## With GitHub Actions (`.github/workflows`)

- `ci.yml` runs on every push to `main` and every pull request: build and unit tests on macOS and
  Windows, and the package check on Linux (`check-package.ps1 -NoRun`, since a runner has no window
  system). The window self-tests stay with `scripts/test-windows.ps1` and a Mac.
- `release.yml` runs when a tag `vX.Y.Z` is pushed: it runs the tests, packs version `X.Y.Z`, shows the
  package contents, and then waits for you to approve the `nuget` environment before it pushes.
- One-time setup (nuget.org requires trusted publishing, so there is no API key to store):
  1. On nuget.org: your name, **Trusted Publishing**, add a policy with Repository Owner `xtofs`,
     Repository `Dendron`, Workflow File `release.yml` (the file name only), Environment `nuget`.
     Limit its scope to the package id `Dendron`, and allow new packages for the first release.
  2. On GitHub: Settings, Environments, New environment `nuget` (add yourself as a required reviewer
     if your plan allows it for a private repository), and in Settings, Secrets and variables,
     Actions, add the secret `NUGET_USER`: your nuget.org username (profile name), not your email.
  3. For a private repository the policy starts as "pending full activation" and stays active for 7
     days; the first successful publish makes it permanent. If the week passes first, restart the
     window on the Trusted Publishing page.
- To release: read `test-results/windows.txt` for the commit, then `git tag v0.1.3 && git push origin v0.1.3`. The version in the tag becomes the package version, so the
  defaults in `pack.ps1`, `check-package.ps1`, `Dendron.Package.csproj` and `tests/Packaging/Consumer` only matter for
  local runs: set them to the version being released. Versions so far: 0.1.1 and 0.1.2 were published (a tag `v0.1.0` exists but its
  run failed before the first publish). A version, once published, is gone for good, so the next one is always a new number.

## By hand

The package is `Dendron` (`packaging/Dendron.Package.csproj`), MIT licensed. It is built from the
current checkout by `scripts/pack.ps1` and published by hand, because the API key stays with its owner.

1. On a clean `main` that passed `scripts/test-windows.ps1` (read `test-results/windows.txt`):
   `pwsh scripts/check-package.ps1` packs `artifacts/feed/Dendron.<version>.nupkg` and runs an app against it.
   For another version, `pwsh scripts/check-package.ps1 -Version <version>`.
2. Look inside: `unzip -l artifacts/feed/Dendron.<version>.nupkg` should show `ref/`, `runtimes/osx`,
   `runtimes/win`, `buildTransitive`, `README.md` and `LICENSE`.
3. Push, with an API key from nuget.org limited to this package id (by hand an API key still works; the workflow uses trusted publishing instead):

   ```bash
   dotnet nuget push artifacts/feed/Dendron.<version>.nupkg --source https://api.nuget.org/v3/index.json --api-key <key>
   ```

   A pushed version cannot be changed, only unlisted.
4. Tag the commit (`git tag v<version> && git push origin v<version>`).
5. Check it from outside, on every supported system: a new console project, `dotnet add package Dendron`,
   the README's example, a run, and a `dotnet publish -r <rid>`.

Notes: the repository is private, so the package's project and repository links lead nowhere for
other people until it is public. The package depends on `Microsoft.Web.WebView2`; its files are removed from
builds that are not for Windows (see [packaging.md](packaging.md)).
