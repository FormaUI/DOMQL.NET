# Requests

[Roadmap](docs/roadmap.md) · [Changelog](CHANGELOG.md) · [Decisions](DECISIONS.md)

Each request DOMQL.NET files with another project, or answers for one, under DOMQL.NET's own number, from `R1`, with the other side's number for it, as [Dev-Workflows' requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/requests.md) set out. Until a release answers it, a request DOMQL.NET answers names the release the owner plans to answer it in. Two are planned for Dev-Workflows `1.0.0-rc.7`.

<a id="r1"></a>

## R1. The SDK taker's commit carries the lock files a patch moves

*Answered · Dev-Workflows `1.0.0-preview.16`*

- **Need** — The [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-sdk-taker)'s commit for a patch carries every lock file the patch moves, beside `global.json`. The web SDK references `Microsoft.AspNetCore.App.Internal.Assets` at the runtime patch the SDK carries, so the SDK 11.0.101 moved the browser host's `packages.lock.json` from 11.0.0 to 11.0.1. CI restores in locked mode, so a commit of `global.json` alone fails its integration run.
- **Current workaround** — None since the answer. Until it, the pin and the lock files moved together in one commit by hand, as [D15](DECISIONS.md#d15) records.
- **Related record** — Dev-Workflows' request 7, and [D15](DECISIONS.md#d15) and [D18](DECISIONS.md#d18).
- **Acceptance** — Dev-Workflows' action `sdk-locks` keeps the lock files a patch moves for the taker's next commit, on DOMQL.NET's checkout in `formaui-net.DOMQL.NET`, beside DOMQL.
- **Answered in** — [Dev-Workflows' `1.0.0-preview.16`](https://github.com/AlonSoft-net/Dev-Workflows/releases/tag/v1.0.0-preview.16), whose `sdk-locks` takes the repository's checkout as `path`, as [D18](DECISIONS.md#d18) records.

<a id="r2"></a>

## R2. `Measure-WorkTime` measures a take made in one commit

*Planned · Dev-Workflows `1.0.0-rc.7`*

- **Need** — `Measure-WorkTime` gives the model time a piece of work took where it lands as one commit, as a take of a release does. It reads the work's commits alone, so a one-commit take measures 0.3 h however long its work ran: DOMQL.NET's rc.6 take, `4584751`, and DOMQL's, `ffba7c4`, each measure 0.3 h, where each took hours of preparation, review and gating before its commit.
- **Current workaround** — The take's row in the [roadmap](docs/roadmap.md#progress) gives what `Measure-WorkTime` measures over the commits around the take, which understates it.
- **Related record** — Dev-Workflows' request 37, planned for its `1.0.0-rc.7`; [D27](DECISIONS.md#d27), the take.
- **Acceptance** — A take made on a branch of its own measures from where that branch started, as Dev-Workflows' request 37 scopes it: a branch made within the hour before its first commit counts from the commit it was made from.

<a id="r3"></a>

## R3. The tooling checks every link a project's documents give

*Planned · Dev-Workflows `1.0.0-rc.7`*

- **Need** — The tooling checks the links `Test-DocumentLink` leaves alone: a link into another repository, at the ref it names, read from a checkout of that repository, as DOMQL.NET links DOMQL at the release it builds against; and a link into Dev-Workflows, at the release the project follows, with each action a workflow calls pinned to that release's tag's commit. DOMQL.NET keeps a check of its own for them, `scripts/Test-Documents.ps1`, which checks its own links too, beside the tooling's. This take's review found gaps in it that `Test-DocumentLink` already handles: a link with no path, which stopped the check.
- **Current workaround** — `scripts/Test-Documents.ps1` checks them, and DOMQL.NET's own links with them.
- **Related record** — Dev-Workflows' request 38, planned for its `1.0.0-rc.7`; [D27](DECISIONS.md#d27), the take whose gate runs it.
- **Acceptance** — DOMQL.NET's gate checks every link its documents give through the tooling, and `scripts/Test-Documents.ps1` holds no link check of its own.
