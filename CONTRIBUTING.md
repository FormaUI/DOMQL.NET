# Contributing to DOMQL.NET

## Set up

DOMQL.NET builds and tests against a DOMQL checkout, so clone both side by side:

```powershell
git clone https://github.com/FormaUI/DOMQL.git formaui-net.DOMQL
git clone https://github.com/FormaUI/DOMQL.NET.git formaui-net.DOMQL.NET
```

To build against a checkout elsewhere, set `DOMQL_SOURCE` to its path.

You need:

- The .NET SDK `global.json` pins.
- Node.js 24, for the browser module's tests and for DOMQL's sources they read.
- PowerShell 7, for `build.ps1`.

## Layout

| Path | What it holds |
| --- | --- |
| `src/Forma.DOMQL.NET/` | The library, and its browser module in `wwwroot/` |
| `tests/Forma.DOMQL.NET.Tests/` | The library's tests |
| `tests/scripts/` | The browser module's tests |
| `tests/Forma.DOMQL.NET.Browser.Host/` | The application the browser checks drive |
| `tests/Forma.DOMQL.NET.Browser.Tests/` | The browser checks |
| `spec/`, `docs/` | The specification, the design, the status and the decisions |

## Before opening a pull request

Run `./build.ps1 -Browser` from the repository root. It runs the browser module's tests, builds the solution with no warnings, runs the library's tests, checks the formatting, and runs the browser checks, which start the host application and drive its page in headless Chromium, installed through Playwright the first time. Run `./build.ps1 -Full -Browser` where a change reaches the package: it also packs the package and checks it holds exactly the files `scripts/packages/nuget.files` lists.

In your pull request, explain the problem, the resulting behavior and how you verified the change.

## Commit messages

Commits follow [FormaUI Versioning's commits](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/commits.md), with the scope `domql-net`: a title under 50 characters, lowercase and imperative, one purpose per commit.

<a id="cut-a-release"></a>

## Cut a release

A release is a candidate that passed its full gate, promoted to `main` and tagged there, as [FormaUI Versioning's releases](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/releases.md) set out. Publishing its package is the step after it.

1. **Set the release on `dev`.** Pause merges unrelated to it, as [stabilizing a candidate](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/branches.md#stabilizing-a-candidate) sets out. Check that the package project declares the release's version, `<Version>`, and the DOMQL release it depends on, with DOMQL's documents linked at that release, and date the changelog's newest entry by the day of the release.
2. **Select the candidate.** Fast-forward `candidate` to `dev`'s tip, `git push origin dev:candidate`. `ci.yml` runs the full gate on it, against DOMQL checked out at the release the package depends on, and keeps the package. A fix lands on `dev`, and `candidate` moves to the corrected tip.
3. **Promote it.** Open a pull request from `candidate` into `main`, which `promotion.yml` checks. Once the check passes, a release signer fast-forwards `main` to it, `git push origin candidate:main`.
4. **Tag it.** A release signer tags `main`'s commit with an annotated, signed tag, `git tag -s v1.0.0-preview.1 -m "DOMQL.NET 1.0.0-preview.1"`, and pushes it, `git push origin v1.0.0-preview.1`. A pushed tag is never moved or deleted.
5. **Publish it.** The tag's push runs `release.yml`, which publishes the package and its symbols to nuget.org through trusted publishing. A run that fails runs again for the same tag, and publishes what the feed lacks.

After a release, the next change a caller can notice opens the changelog's next entry.
