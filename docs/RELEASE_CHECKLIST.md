# Release Checklist

Use this checklist before publishing a new package version.

## Pre-release

1. Update package version and changelog/release notes.
2. Run `dotnet build` and `dotnet test` locally.
3. Run `dotnet format --verify-no-changes`.
4. Confirm `src/Net.Code.Graph.UnitTests/Contracts/PublicApi.approved.txt` matches intended API changes.
5. Verify `docs/QUICKSTART.md` examples still match tested behavior.

## CI

1. Ensure GitHub Actions CI is green on the target commit.
2. Confirm analyzer and formatting checks pass.
3. Confirm documentation example tests pass.

## Package

1. Run `dotnet pack src/Net.Code.Graph/Net.Code.Graph.csproj -c Release`.
2. Run `dotnet pack src/Net.Code.Graph.Tool/Net.Code.Graph.Tool.csproj -c Release` and validate tool package.
3. Validate package metadata (ID, description, repo URL, license).
4. Inspect package contents for XML docs and symbols.
5. Publish package(s) and symbols.

## Post-release

1. Tag release in source control.
2. Publish release notes.
3. Track follow-up tasks for deferred improvements.
