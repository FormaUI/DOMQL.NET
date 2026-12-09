# Status

**DOMQL.NET is in its first preview, `1.0.0-preview.1`, released.** It implements [its specification](../spec/README.md) on DOMQL's connection, which DOMQL `1.0.0-preview.4` introduced. Its package depends on DOMQL's, `formaui-net.DOMQL`, from `1.0.0-preview.5`, whose connection carries a watch that waits for no acknowledgment, and CI runs its gate against a DOMQL checkout at that release's tag.

| Feature | Contract | State |
| --- | --- | --- |
| One connection for each browser runtime, `AddDomql`, each turn's requests in one call | [The connection](../spec/README.md#dotnet-connection) | Implemented |
| Queries mapped onto types: source-generated, by reflection, or as JSON | [Queries and their results](../spec/README.md#dotnet-queries) | Implemented |
| Owners, whose disposal ends every operation they started in one request | [Owners and operations](../spec/README.md#dotnet-operations) | Implemented |
| Watches keeping a copy by change sets, one delivery in flight unless they wait for no acknowledgment | [Watches](../spec/README.md#dotnet-watches) | Implemented |
| Watches that wait for no acknowledgment, each change crossing in order with the events after it | [Watches](../spec/README.md#dotnet-watches) | Implemented |
| A watch's refresh, taking new samples first where its options say so | [Watches](../spec/README.md#dotnet-watches) | Implemented |
| Deliveries taken in the order they crossed, a streamed batch among them, none waiting for a handler | [Subscriptions and executions](../spec/README.md#dotnet-subscriptions) | Implemented |
| Subscriptions whose handlers answer their events, and executions | [Subscriptions and executions](../spec/README.md#dotnet-subscriptions) | Implemented |
| Modules loaded on request, by their names or the imports of a query | [Owners and operations](../spec/README.md#dotnet-operations) | Implemented |
| A subscription's reactions, carried out inside each event's delivery | [Subscriptions and executions](../spec/README.md#dotnet-subscriptions) | Implemented; their results stay in the browser |
| Failures with their code, kind and location | [Failures](../spec/README.md#dotnet-failures) | Implemented |
| Answers and deliveries beyond the budget crossing as a stream, read up to the size the connection accepts | [The connection](../spec/README.md#dotnet-connection) | Implemented |

<a id="remaining"></a>

## Remaining

| Work | Waits for |
| --- | --- |
| A reaction's result reaching the subscription's handler beside its event, each mapped onto a type the host names | DOMQL's connection, which delivers a subscription's event alone, leaving each reaction's result in the browser |
| A watch's `reportOn`, the parts of its result whose change alone has a snapshot reported, which DOMQL's connection takes among a watch's options | A type for a path into a result, its field names and list indices |
| A Linux tier on the development machine, so a failure only Linux shows is found before CI, as [platforms](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/docs/verification.md#platforms) sets out | A container image holding the .NET SDK `global.json` pins, Node 24, PowerShell and Chromium's system libraries, and a command that runs `./build.ps1 -Browser` in it on the working tree |
| The runs' budgets: each gate's disk and memory, stated in [contributing](../CONTRIBUTING.md#versions-and-releases) and a run checked against them, so a run that outgrows CI's runner fails on the development machine first, as [resources](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/docs/verification.md#resources) sets out | Each gate measured on CI's runner |
| The monthly release and, once a year, a long-term release on a branch of its own, `release/X.Y`, whose push runs the full gate and keeps the package, as Dev Workflows' [kinds of release](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/docs/versions.md#kinds-of-release) set out | DOMQL.NET's `1.0.0` |
| The nightly run. GitHub runs a schedule from the default branch's workflow alone, and `main`'s `ci.yml`, at `1.0.0-preview.1`, has no schedule. Until then, a run dispatched on `dev` checks it | The next release, which brings `dev`'s `ci.yml` to `main` |
| Taking the .NET SDK's patches through Dev Workflows' [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/README.md#the-sdk-taker), as [D14](decisions.md#d14) and [D16](decisions.md#d16) record, with the rulesets, the organization's among them as [D17](decisions.md#d17) records, applied with the taker's App as a bypass on Pull requests, and Dev Workflows' `sdk-locks` in the full workflow. Until then, DOMQL.NET takes each patch by hand, with the lock it moves, in a commit of its own | The taker's App, installed on DOMQL.NET's repository, and `sdk-locks` reading a repository checked out in a folder of the workspace, [R1](#r1) |

<a id="requests"></a>

## Requests

The requests DOMQL.NET files with another project, and those it answers for one, as [Dev Workflows' requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/docs/requests.md) set out: each under DOMQL.NET's number, from `R1`, with the other side's number for it, what it needs, and the release that answers it.

| Request | Filed with | Their number | What it needs | Answered by |
| --- | --- | --- | --- | --- |
| <a id="r1"></a>`R1` | Dev Workflows | 7 | The [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/README.md#the-sdk-taker)'s commit for a patch carries every lock file the patch moves, beside `global.json`. The web SDK references `Microsoft.AspNetCore.App.Internal.Assets` at the runtime patch the SDK carries, so the SDK 11.0.101 moved the browser host's `packages.lock.json` from 11.0.0 to 11.0.1, and CI restores in locked mode: a commit of `global.json` alone fails its integration run, as [D15](decisions.md#d15) records. It blocks taking DOMQL.NET's SDK patches through the taker, and until then DOMQL.NET takes each by hand, with its lock. Dev Workflows' `1.0.0-preview.15` added the action `sdk-locks` for it, which reads a repository checked out at the workspace's root alone, while DOMQL.NET's full workflow checks it out into `formaui-net.DOMQL.NET`, beside DOMQL; Dev Workflows is adding an input naming the checkout. It's done once the taker's commit for a patch carries the locks the patch moves and its integration run passes. | Open |
