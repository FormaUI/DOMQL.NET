# Working on DOMQL.NET

DOMQL.NET is DOMQL from a .NET application: a C# library over [DOMQL's connection](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/connections.md), and the browser module that opens it. It ships as the NuGet package `formaui-net.DOMQL.NET`.

DOMQL.NET follows [Dev-Workflows `v1.0.0-rc.6`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md), whose documents at that tag are its rules: how it versions, branches, commits, verifies, releases and packages its work, and keeps its records. [Contributing](CONTRIBUTING.md#versions-and-releases) states what those rules leave to DOMQL.NET, and this file what is particular to working on it.

@.claude/dev-workflows/rules.md

## Before making a change

Read the documents that govern the affected contract:

| Document | Authority |
| --- | --- |
| [DOMQL's specification](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/README.md) | What a query means, and the connection DOMQL.NET speaks, at the DOMQL release DOMQL.NET builds against |
| [Specification](spec/README.md) | DOMQL.NET's API |
| [Design](docs/accepted/domql-net-design.md) | How DOMQL.NET is built |
| [Roadmap](docs/roadmap.md) | Where DOMQL.NET stands and what comes next: the work done and open, the decisions open, and the gaps |
| [Catalog](docs/catalog.md) | What is implemented: each feature and the part of the specification that states it |
| [Decisions](DECISIONS.md) | Each decision a later session must keep, the maintainer's or a session's own, with who took it, why and what was turned down |
| [Changelog](CHANGELOG.md) | Each release of the package |
| [Requests](REQUESTS.md) | The requests DOMQL.NET files with another project or answers for one |
| `.editorconfig` | Code style; read it before writing C# |

Update the specification before changing the API, and the design before changing how DOMQL.NET is built. A rule of the connection, the change sets or the language is DOMQL's or Nexo's: state it there, and link to it here.

## Repository structure

| Path | Responsibility |
| --- | --- |
| `src/Forma.DOMQL.NET/` | The library, and the browser module it serves at `_content/domql.net/` |
| `tests/Forma.DOMQL.NET.Tests/` | The library's tests, through a fake browser that answers as DOMQL's connection does |
| `tests/scripts/` | The browser module's tests, in Node, against DOMQL's sources |
| `tests/Forma.DOMQL.NET.Browser.Host/` | A server-hosted application whose page carries out DOMQL.NET's operations and lists what .NET heard |
| `tests/Forma.DOMQL.NET.Browser.Tests/` | The browser checks: the host started, and its page driven in Chromium through Playwright |
| `scripts/Test-Documents.ps1` | The documents' check, which the gate runs first |
| `scripts/packages/` | The package's file list, which the full gate checks |
| `spec/`, `docs/` | The specification, and the roadmap and the catalog, with the accepted design in `docs/accepted/` |
| `.sandbox/` | Work that stays out of the repository; ignored by Git |

DOMQL.NET builds and tests against a DOMQL checkout: the one `DOMQL_SOURCE` names, or `formaui-net.DOMQL` beside this repository. Its tests read DOMQL's change-set conformance corpus there, and the browser module's tests DOMQL's sources. Link DOMQL's documents at the release DOMQL.NET builds against, which the documents' check reads from that checkout's history.

## Implementation conventions

- Express one concept per type. Supply collaborators through its constructor, and keep implementation details private.
- Run every handler, and every failure a handler hears, on the synchronization context the connection's operations were started on.
- Report a failure as a `DomqlException` with its code.
- Keep DOMQL.NET independent of its consumers: its sources and documents describe it as serving .NET applications, never one framework.

## Tests and verification

Add or update a test for every type changed, asserting exact requests, answers and failures.

| Command | Run from | Purpose |
| --- | --- | --- |
| `dotnet test --solution Forma.DOMQL.NET.slnx` | Repository root | The library's tests |
| `npm test --prefix tests/scripts` | Repository root | The browser module's tests |
| `./scripts/Test-Documents.ps1` | Repository root | The documents' check: the documents held to Dev-Workflows' documentation standard; every link a document gives reaches its document and anchor, DOMQL.NET's at a commit or a released tag as its history holds them, and DOMQL's at the release DOMQL.NET builds against; the README, which the package ships, links into DOMQL.NET by address at the tag of the version the package project declares; every link into Dev-Workflows outside the decisions and the changelog names the release DOMQL.NET follows, and every action called from it the commit that release's tag names. A link in a decision or a changelog entry moves with each take where its sentence states what holds now, and keeps its release where it tells what happened or belongs to a superseded decision, which the take's review holds |
| `./build.ps1` | Repository root | The documents' check, both test suites, the build with no warnings, and the format check |
| `./build.ps1 -Browser` | Repository root | The fast gate: those, then the browser checks |
| `./build.ps1 -Full -Browser` | Repository root | The full gate: the fast gate, then the package packed and checked against its file list |

A change's affected set is worked out from the paths it changes, as [contributing](CONTRIBUTING.md#versions-and-releases) sets out.

## Commit messages

Write each commit as [contributing](CONTRIBUTING.md#commit-messages) sets out.
