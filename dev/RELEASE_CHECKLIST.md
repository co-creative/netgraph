# Release Checklist

Use this checklist before publishing a new package version. Versions follow semantic versioning: from 1.0.0 on, a breaking change to the public API needs a new major version ([ADR 0008](decisions/0008-conventions-for-1.0.md)), and every release gets a section in `docs/RELEASE_NOTES.md`.

## Pre-release

1. Update `<Version>` in `Directory.Build.props` and add the release to `docs/RELEASE_NOTES.md`.
2. Run `dotnet build` and `dotnet test` locally.
3. Run `dotnet format --verify-no-changes`.
4. Confirm `src/Net.Code.Graph.UnitTests/Contracts/PublicApi.approved.txt` matches intended API changes.
5. Verify `docs/QUICKSTART.md` examples still match tested behavior.

## CI

1. Ensure GitHub Actions CI is green on the target commit.
2. Confirm analyzer and formatting checks pass.
3. Confirm documentation example tests pass.

## Package

1. Run `dotnet pack -c Release` for each published library package: `src/Net.Code.Graph/Net.Code.Graph.csproj`, `src/Net.Code.Graph.Visualization/Net.Code.Graph.Visualization.csproj` and `src/Net.Code.Graph.Msagl/Net.Code.Graph.Msagl.csproj`. Check that the `Net.Code.Graph.Msagl` package depends on `AutomaticGraphLayout` at the version the project references. The version is set once, in `Directory.Build.props`.
2. Run `dotnet pack src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -c Release` and validate tool package.
3. Validate package metadata (ID, description, repo URL, license). Every package packs `src/PACKAGE_README.md` as its README; keep its links and image URLs absolute, because nuget.org renders neither relative links nor images outside its allowed domains.
4. Inspect package contents for XML docs and symbols.
5. Publish by pushing the version tag (for example `git tag v0.1.0-alpha.1 && git push origin v0.1.0-alpha.1`). `.github/workflows/release.yml` checks that the tag matches `<Version>`, builds, tests, packs and pushes the packages and symbols with nuget.org trusted publishing; nobody handles an API key. It needs a trusted publishing policy on nuget.org (owner `jhgbrt`, repository `graph`, workflow file `release.yml`, environment `release`), a `release` environment in the GitHub repository, and a `NUGET_USER` secret holding the nuget.org profile name.

## Post-release

1. Publish release notes.
2. Track follow-up tasks for deferred improvements.
