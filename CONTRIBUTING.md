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
| `spec/`, `docs/` | The specification, the design, the status and the decisions |

## Before opening a pull request

Run `./build.ps1` from the repository root. It runs the browser module's tests, builds the solution with no warnings, runs the library's tests and checks the formatting. Run `./build.ps1 -Full` where a change reaches the package: it packs the package and checks it holds exactly the files `scripts/packages/nuget.files` lists.

In your pull request, explain the problem, the resulting behavior and how you verified the change.

## Commit messages

Commits follow [FormaUI Versioning's commits](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/commits.md), with the scope `domql-net`: a title under 50 characters, lowercase and imperative, one purpose per commit.
