# Requests

[Roadmap](docs/roadmap.md) · [Changelog](CHANGELOG.md) · [Decisions](DECISIONS.md)

Each request DOMQL.NET files with another project, or answers for one, under DOMQL.NET's own number, from `R1`, with the other side's number for it, as [Dev-Workflows' requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/requests.md) set out. Until a release answers it, a request DOMQL.NET answers names the release the owner plans to answer it in. None is open.

<a id="r1"></a>

## R1. The SDK taker's commit carries the lock files a patch moves

*Answered · Dev-Workflows `1.0.0-preview.16`*

- **Need** — The [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-sdk-taker)'s commit for a patch carries every lock file the patch moves, beside `global.json`. The web SDK references `Microsoft.AspNetCore.App.Internal.Assets` at the runtime patch the SDK carries, so the SDK 11.0.101 moved the browser host's `packages.lock.json` from 11.0.0 to 11.0.1. CI restores in locked mode, so a commit of `global.json` alone fails its integration run.
- **Current workaround** — None since the answer. Until it, the pin and the lock files moved together in one commit by hand, as [D15](DECISIONS.md#d15) records.
- **Related record** — Dev-Workflows' request 7, and [D15](DECISIONS.md#d15) and [D18](DECISIONS.md#d18).
- **Acceptance** — Dev-Workflows' action `sdk-locks` keeps the lock files a patch moves for the taker's next commit, on DOMQL.NET's checkout in `formaui-net.DOMQL.NET`, beside DOMQL.
- **Answered in** — [Dev-Workflows' `1.0.0-preview.16`](https://github.com/AlonSoft-net/Dev-Workflows/releases/tag/v1.0.0-preview.16), whose `sdk-locks` takes the repository's checkout as `path`, as [D18](DECISIONS.md#d18) records.
