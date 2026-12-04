# Publishing a release

Releases are built by GitHub Actions from version tags that point to commits on `main`. The workflow checks that the tag matches the project version and that its commit is reachable from `origin/main`.

## Before tagging

1. Update `<Version>` in `src/DeviceInspector/DeviceInspector.csproj`.
2. Add the same version and release date at the top of `CHANGELOG.md`. The heading format must be `## [0.1.0] - YYYY-MM-DD`; the release workflow uses this section as the GitHub release notes.
3. Commit and push the changes to `main`.
4. Confirm the commit is on `origin/main` before creating its tag.

## Publish

From an up-to-date `main`, create an annotated tag whose name is `v` followed by the project version, then push the tag:

```powershell
git switch main
git pull --ff-only origin main
git tag -a v0.1.0 -m "Input Device Inspector v0.1.0"
git push origin v0.1.0
```

For the initial release, push **`v0.1.0`**. For later releases, replace both occurrences of `0.1.0` with the version in the project file and changelog (for example, tag `v0.1.1` for version `0.1.1`).

The `Windows Release` workflow publishes one self-contained `win-x64` executable and creates a GitHub Release using the matching changelog entry. Download `Input-Device-Inspector-v<version>-win-x64.exe` and double-click it; users do not need to install the .NET runtime or extract supporting files. The offline device catalogs, images, and mappings are bundled into the executable. Native runtime libraries are extracted automatically to the user's temporary .NET bundle cache when the app starts.

## Workflow behavior

- `.github/workflows/ci.yml` builds the solution on pull requests and pushes to `main`; it does not run tests.
- `.github/workflows/release.yml` runs for pushed `v*` tags, rejects tags not reachable from `main`, and rejects tags that do not match the project version.
- The release workflow needs only the repository-provided `GITHUB_TOKEN` with `contents: write`; no personal access token or other secret is required. Repository or organization Actions settings must allow this workflow permission.
- The application itself remains offline. GitHub Actions uses network access to restore dependencies and publish the release artifact.
