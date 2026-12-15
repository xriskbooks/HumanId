# HumanId

A .NET 11 / C# 15 library (NuGet package `HumanId`) that turns numeric IDs into short, human-readable letter codes and back, with a Verhoeff check letter. See [README.md](README.md), [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) and [docs/API_REFERENCE.md](docs/API_REFERENCE.md).

This repository is **public** (github.com/xriskbooks/HumanId): keep emails, account details and anything private out of this file and the rest of the repo.

## Working here

- Push as `louis-xriskbooks` (the repo belongs to the `xriskbooks` organization), never as `squideyes`.
- Build and test at low priority, one thread:
  ```bash
  nice -n 10 dotnet build HumanId.slnx -m:1
  nice -n 10 dotnet test tests/HumanId.Tests -m:1 -- xUnit.MaxParallelThreads=1
  ```
  The tests are on xUnit v2 and VSTest; the exhaustive check-letter test takes about 8 seconds.
- Every change to what the package does gets a line under `## Unreleased` in [CHANGELOG.md](CHANGELOG.md).

## Releasing

Releases go out only through GitHub Actions, never from a PC:

1. In CHANGELOG.md, turn `## Unreleased` into `## X.Y.Z - YYYY-MM-DD` (keep an empty `## Unreleased` above it). The release workflow refuses to publish without that heading.
2. Commit, push `main`, then push the tag `vX.Y.Z`. [release.yml](.github/workflows/release.yml) builds, tests, packs with the tag's version and publishes.

The package currently goes to **GitHub Packages**, as a private package of the `xriskbooks` organization (`https://nuget.pkg.github.com/xriskbooks/index.json`). Installing it on a PC needs a classic personal access token with only `read:packages`, added once per PC with `dotnet nuget add source https://nuget.pkg.github.com/xriskbooks/index.json --name xriskbooks --username louis-xriskbooks --password <token>`.

## Hand-off

Written on **DESKTOP-NLMIRI5**, 2026-12-15 10:13 EST.

**Done**
- Renamed SeededIdEncoder to HumanId (folder, solution, projects, namespace), added decoding (`DecodeNN`/`TryDecodeNN`) and the check letter (on by default), versioned 1.0.0.
- Created github.com/xriskbooks/HumanId (public), with CI ([ci.yml](.github/workflows/ci.yml)) and the release workflow.
- Released **1.0.0** to GitHub Packages from tag `v1.0.0`; installing it from the feed into a fresh console app works.
- DESKTOP-NLMIRI5 has the `xriskbooks` package source and its token set up.

**Reproduce**
```bash
nice -n 10 dotnet test tests/HumanId.Tests -m:1 -- xUnit.MaxParallelThreads=1
```
49 tests pass. `dotnet run --project samples/HumanId.Sample` shows encoding, decoding and typo rejection.

**Unmerged branches:** none; everything is on `main`.

**Outstanding**
- **nuget.org (on hold).** Publishing publicly to nuget.org waits on an X-Risk Books Microsoft sign-in, which can't be created until the xriskbooks.com domain leaves Microsoft 365 (its email is moving). Then: create the nuget.org user `louis-xriskbooks` and organization `XRiskBooks` with that sign-in, add a Trusted Publishing policy (owner XRiskBooks, repository `xriskbooks/HumanId`, workflow `release.yml`), and switch release.yml back as its header comment describes. The `NUGET_USER` repository secret is already set for that.
- Other PCs need their own `read:packages` token and the `dotnet nuget add source` command above before they can install HumanId.
- A project whose GitHub Actions build uses HumanId needs read access in the package's **Manage Actions access** settings and `permissions: packages: read` in its workflow.
