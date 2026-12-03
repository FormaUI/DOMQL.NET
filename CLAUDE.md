# Working on DOMQL.NET

DOMQL.NET is DOMQL from a .NET application: a C# library over [DOMQL's connection](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/connections.md), and the browser module that opens it. It ships as the NuGet package `formaui-net.DOMQL.NET`.

DOMQL.NET follows [FormaUI Versioning `v1.0.0-preview.1`](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/README.md) for its [stages](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/versions.md#stages), [branches](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/branches.md), [commits](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/commits.md), [releases](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/releases.md) and [packages](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/packages.md).

## Before making a change

Read the documents that govern the affected contract:

| Document | Authority |
| --- | --- |
| [DOMQL's specification](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/README.md) | What a query means, and the connection DOMQL.NET speaks, at the DOMQL release DOMQL.NET builds against |
| [Specification](spec/README.md) | DOMQL.NET's API |
| [Design](docs/design.md) | How DOMQL.NET is built |
| [Status](docs/features-status.md) | What is implemented, and what remains |
| [Decisions](docs/decisions.md) | Each decision taken without stopping to ask, with why and what was declined |
| [Changelog](CHANGELOG.md) | Each release of the package |
| `.editorconfig` | Code style; read it before writing C# |

Update the specification before changing the API, and the design before changing how DOMQL.NET is built. A rule of the connection, the change sets or the language is DOMQL's or Nexo's: state it there, and link to it here. List a change a caller can notice in the [changelog](CHANGELOG.md). Record a gap between the design and the code in the status until it closes.

## Repository structure

| Path | Responsibility |
| --- | --- |
| `src/Forma.DOMQL.NET/` | The library, and the browser module it serves at `_content/domql.net/` |
| `tests/Forma.DOMQL.NET.Tests/` | The library's tests, through a fake browser that answers as DOMQL's connection does |
| `tests/scripts/` | The browser module's tests, in Node, against DOMQL's sources |
| `tests/Forma.DOMQL.NET.Browser.Host/` | A server-hosted application whose page carries out DOMQL.NET's operations and lists what .NET heard |
| `tests/Forma.DOMQL.NET.Browser.Tests/` | The browser checks: the host started, and its page driven in Chromium through Playwright |
| `scripts/packages/` | The package's file list, which the full gate checks |
| `spec/`, `docs/` | The specification, the design, the status and the decisions |
| `.sandbox/` | Work that stays out of the repository; ignored by Git |

DOMQL.NET builds and tests against a DOMQL checkout: the one `DOMQL_SOURCE` names, or `formaui-net.DOMQL` beside this repository. Its tests read DOMQL's change-set conformance corpus there, and the browser module's tests DOMQL's sources. Link DOMQL's documents at the release DOMQL.NET builds against.

## Implementation conventions

- Express one concept per type. Supply collaborators through its constructor, and keep implementation details private.
- Run every handler, and every failure a handler hears, on the synchronization context the connection's operations were started on.
- Report failures at their origin as a `DomqlException` with its code; never swallow one.
- Keep DOMQL.NET independent of its consumers: its sources and documents describe it as serving .NET applications, never one framework.

## Tests and verification

Add or update a test for every type changed, asserting exact requests, answers and failures.

| Command | Run from | Purpose |
| --- | --- | --- |
| `dotnet test --solution Forma.DOMQL.NET.slnx` | Repository root | The library's tests |
| `npm test --prefix tests/scripts` | Repository root | The browser module's tests |
| `./build.ps1` | Repository root | The gate: both test suites, the build with no warnings, and the format check |
| `./build.ps1 -Full` | Repository root | The full gate: the gate, then the package packed and checked against its file list |
| `./build.ps1 -Browser` | Repository root | The gate and the browser checks, which CI runs on every push; with `-Full`, the full gate and the browser checks |

## Review and Git

Keep changes focused on the requested work. Leave finished changes unstaged, and report what changed, the gate's result and any check you could not run. Ask for permission before each state-changing Git command.

## Commit messages

Write each commit as [FormaUI Versioning's commits](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/commits.md) set out, its scope `domql-net`.
