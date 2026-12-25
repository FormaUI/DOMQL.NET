# Decisions

[Roadmap](docs/roadmap.md) · [Rejected proposals](docs/roadmap.md#rejected-proposals) · [Index](#index)

Every decision a later session must keep, the maintainer's or a session's own, kept here so it can be reviewed. DOMQL's own decisions, which DOMQL.NET builds on, are [DOMQL's](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/docs/decisions.md).

- An entry says what was decided, who decided it and when, why, what was turned down, and the maintainer's review once there is one, as [Dev-Workflows' records](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/records.md#what-outlives-a-session) set out. The entries before [D23](#d23) keep the form they were written in.
- The line under an entry's heading gives its date and who took the decision, and ends with its force after ` · `: *In force*, *Superseded by* the entry that replaced it, or *Superseded in part by* each entry that replaced a part, naming the part, as in `*December 25, 2026, by the maintainer · In force*`.
- A decision that changes is superseded, never rewritten: its entry stays, and its line names each entry that replaces it. The replacement carries **Supersedes:** and links back.
- Questions not yet decided are in the roadmap's [Needs a decision](docs/roadmap.md#needs-a-decision).
- The [index](#index) gives the areas, and each area's entries in force are listed, newest first, at the record's end.

## Index

| Area | What it decides |
| --- | --- |
| [Contract](#contract) | DOMQL.NET's API, and how it speaks DOMQL's connection |
| [Process](#process) | How DOMQL.NET is checked, versioned, released and recorded |

<a id="d1"></a>

## D1 — DOMQL.NET is DOMQL's own host of a connection

*December 1, 2026 · In force*

- **Kind:** Contract, made in DOMQL as its D119 by the owner's direction that DOMQL's transport is the one its hosts use, and moved here by [D2](#d2).
- **Decision:**
  - `AddDomql` registers one `DomqlConnection` for each scope, through its `IJSRuntime`.
  - Each turn's requests cross in one call, as the turn ends on its synchronization context.
  - A watch keeps its copy as JSON, applies each change set by DOMQL's rules before it acknowledges the batch, and calls its handler after, one call at a time, with the latest result.
  - An event's handler completes before its batch is acknowledged, and its answer answers the event source.
  - A query maps its result onto a type through the serializer: source-generated type information, the serializer's options, or the JSON itself.
  - Beyond 16 KB, in UTF-8 bytes as a server's transport writes it, a batch of deliveries crosses as a stream. `RefreshAsync` refreshes every watch once a host's connection to the browser resumes.
- **Why:**
  - DOMQL's D46 left three questions to the owner's design:
    - **A host with a transport of its own.** The owner's direction answers it: DOMQL's is the transport.
    - **Records a field discriminates.** The serializer's polymorphism reads them, by the field the query names first.
    - **Text checked without a parser in .NET.** The browser checks it, as the first request makes it there. A host's build checks its queries ahead of time with `domql.prepare`.
  - Acknowledging once a change set is applied keeps a slow handler from holding the next one, and no handler sees a copy partly applied.
  - DOMQL's conformance corpus holds each case's previous result, its change set and the result they give. DOMQL's JavaScript applier and DOMQL.NET's pass all 19.
  - A delivery may reach .NET before its request's answer, so a watch holds its deliveries until its answer arrives.
- **Declined:**
  - `TryQuery`, checking text in .NET. A second parser would have to agree with Nexo's at every release.
  - Acknowledging a watch's change once its handler completes. A slow handler would hold every change after it.
  - A reconnection hook in the package. It would tie the package to one way of hosting .NET; `RefreshAsync` is the host's to call.

<a id="d2"></a>

## D2 — DOMQL.NET is a project of its own

*December 1, 2026 · In force*

- **Kind:** Process, by the owner's direction.
- **Decision:**
  - DOMQL.NET has a repository of its own, `FormaUI/DOMQL.NET`, with its own solution, workspace, gate, records and package, `formaui-net.DOMQL.NET`. Its types keep the namespace `Domql`.
  - DOMQL keeps the connection, `domql.connect`, which any host across a boundary speaks, and the change sets' conformance corpus, which is part of its contract.
  - DOMQL.NET builds and tests against a DOMQL checkout beside it, or the one `DOMQL_SOURCE` names, at the DOMQL release its package depends on, from the first with the connection, `1.0.0-preview.4`; CI checks DOMQL out at that release's tag.
- **Why:**
  - DOMQL is a JavaScript library. Its gate, its package and its records had grown a .NET project, a C# test step and a dependency on Microsoft.JSInterop, which a JavaScript host never uses.
  - The .NET half versions apart from DOMQL: a change to its API is no change to DOMQL's contract.
  - The connection is DOMQL's API for every host, of which DOMQL.NET is one.
- **Declined:** Moving the connection too. DOMQL would keep no API for a host across a boundary, and DOMQL.NET would reach into DOMQL's internals.

<a id="d3"></a>

## D3 — Deliveries are taken in order, none waiting for a handler, and a watch can wait for no acknowledgment

*December 3, 2026 · In force*

- **Kind:** Contract, beside DOMQL's [D121](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/docs/decisions.md#d121).
- **Decision:**
  - `DomqlWatchOptions.WaitForAcknowledgment`, true by default, asks DOMQL's connection for a watch that waits for none where it is false, as the request's field, `waitForAcknowledgment`, is named: each change crosses with its browser task, in order with the events after it.
  - Batches are taken in the order they cross. A batch is read, a stream among them, then taken once the batch before it has been.
  - Each delivery is taken at its place: a watch's change applied, a value settled, an event's handler started. None waits for a handler to complete. A batch is answered once its handlers have.
  - A delivery that is no object naming its handle by a number is answered with null. A batch that can't be read, or that the browser hears rejected, leaves every watch's copy uncertain until a refresh brings its snapshot, since a later change set may follow one it missed.
- **Why:**
  - A press or a key that acts on where the focus went needs the focus's every change before it. A watch's change could wait for its acknowledgment while an event crossed at once.
  - Taken at its place, a handler finds every delivery before its event applied, and none after it, until it first awaits; a watch whose request is still unanswered applies its deliveries once it is.
  - A watch that waits for no acknowledgment may have several deliveries in flight. Taken in the order they crossed, its changes apply in that order, a streamed batch's among them.
  - A .NET UI framework's own event handlers start the same way: each as its event arrives, whatever handler before it still awaits.
- **Declined:**
  - Each handler of a batch waiting for the one before it, as DOMQL.NET did before this decision. A watch's change after a handler awaiting a dialog waited for the dialog, and a handler that waited behind another read the state from after its own event. Handlers of different batches never waited for each other, so the rule held only within one browser task.
  - Applying a batch's state as it arrives while its handlers wait in turn. A handler that waited read state from after its event.
  - Holding each batch until the one before it is answered. A handler awaiting a dialog would hold the dialog's own events, a deadlock.
  - Answering a watch's change before the batch's handlers complete. DOMQL's connection settles a batch with one answer, so a watch that waits is answered with its batch's events; one a handler must not hold waits for no acknowledgment.

<a id="d4"></a>

## D4 — The answers to a batch of requests cross as a stream beyond the budget

*December 3, 2026 · In force*

- **Kind:** Contract, by the owner's direction, extending [D1](#d1)'s budget to answers.
- **Decision:**
  - The browser module answers `requestAsync` with `{ answers }` within the connection's `TextBudget`, and beyond it with `{ stream }`, a stream of the answers' JSON as UTF-8, measured as a batch of deliveries is.
  - .NET reads that stream up to `MaximumDeliverySize`. Answers it can't read fail every request of the batch with `DOMQL5030`, and each handle the batch started ends in the browser too, as one whose batch could not cross does.
- **Why:**
  - A batch's answers hold each watch's first snapshot and each value settled in its task, which a page can make as large as any delivery: a list's every item, a text a reader typed, a document composed for printing.
  - A server-hosted application's transport refuses a message past its limit, which is far below what a page can hold, and refusing the call fails every request it carried, though the browser has run them.
- **Declined:**
  - Raising the transport's message limit. It is the host's to set, and holds the whole value in one message.
  - A stream for each answer. One call's answers settle together, in the order of its requests, so they cross together.
  - A size limit of its own for answers. `MaximumDeliverySize` bounds what the connection reads of any stream, so one option names it.

<a id="d5"></a>

## D5 — A watch's refresh takes an options record

*December 3, 2026 · In force*

- **Kind:** Contract.
- **Decision:** `DomqlWatch<T>.RefreshAsync(DomqlRefreshOptions? options = null)`, whose `Resample` asks the connection's `refresh` request to `resample`. The connection's own `RefreshAsync()`, which a host calls as its connection to the browser resumes, takes none.
- **Why:**
  - DOMQL's `refreshAsync(options?)` takes its options as an object, and each of DOMQL.NET's operations takes its options as a record named for it, so a later option of the request joins the record without another overload.
  - A host refreshes every watch after its connection resumed to have each snapshot again; nothing it reads lags behind a change it made, so it has no sample to take anew.
- **Declined:**
  - `RefreshAsync(bool resample = false)`. A Boolean reads as nothing at a call that doesn't name it, and a second option would need another parameter.
  - `refreshAsync`'s `signal`. The request is answered as it is carried out, its snapshot delivered after, so it has no wait to cancel.

<a id="d6"></a>

## D6 — A subscription's reactions are given as queries with their bindings, and their results stay in the browser

*December 3, 2026 · In force*

- **Kind:** Contract.
- **Decision:**
  - `DomqlSubscribeOptions.Reactions` lists `DomqlReaction`s, each a `DomqlQuery` and its bindings, which cross in the connection's form, `{ query, bindings }`, each query named by its key as any request's is.
  - A reaction's result has no counterpart in .NET: DOMQL's connection delivers a subscription's event alone, so a reaction's result stays in the browser. Its reaching the handler is in the [remaining work](docs/roadmap.md#5-a-reactions-result-reaching-the-subscriptions-handler).
- **Why:**
  - A reaction's query is made as a request's is, so it reuses the query's key, crossing its text once, and the bindings a request takes.
  - A reaction's query maps onto no type, since nothing of it crosses back; `DomqlQuery`, the base of every query, names it whatever type it was made for.
  - A host that needs what a reaction did reads it from the page afterward, through a watch or an evaluation, until the connection delivers it.
- **Declined:**
  - A handler that receives each reaction's result. Nothing would fill it until DOMQL's connection carries the results.
  - Refusing reactions beside a throttle in .NET. The browser refuses it with `DOMQL2018` at the subscription, as it refuses every option it reads.

<a id="d7"></a>

## D7 — An owner loads modules, and a query that imports one waits for the load to complete

*December 3, 2026 · In force*

- **Kind:** Contract.
- **Decision:**
  - `owner.LoadModulesAsync(modules, cancellationToken)` takes the modules' names, and `owner.LoadModulesAsync(query, cancellationToken)` a query whose imports name them, sending its text as `modules`, which the browser's `loadModulesAsync` reads for its imports. Each sends the connection's `load` request, and completes once every module is loaded.
  - A query that imports a module loaded on request starts once its load has completed.
- **Why:**
  - The browser carries out a batch's requests in order as it arrives, and a load's modules load after them, so a query in the load's own batch is refused with `DOMQL3007`, as the browser module's tests show. Waiting for the load costs one crossing, once for each module in a document's life.
  - A load is the connection's request of an owner, as an execution is, so it is the owner's operation, and the owner's disposal ends its wait.
  - A query whose imports name its modules needs no list kept beside it in step with its text.
- **Declined:**
  - Holding a turn's requests after a load until it completes, so a load and the query after it start in one turn. It would order requests by what they import, which .NET doesn't read, and hold requests that import nothing.
  - A load on the connection. Every request the connection carries is an owner's, and a load reaches no module of its own.

<a id="d8"></a>

## D8 — DOMQL.NET is checked in a real browser, over a server's transport, on every push

*December 3, 2026 · Superseded in part by [D10](#d10): the pushes CI runs the browser checks on*

- **Kind:** Process.
- **Decision:**
  - A server-hosted application in `tests/Forma.DOMQL.NET.Browser.Host/` serves a page that carries out DOMQL.NET's operations and lists what .NET heard. `tests/Forma.DOMQL.NET.Browser.Tests/` starts it as a process of its own, in the development environment that serves the packages' static assets from where they were built, and drives its page in headless Chromium through Playwright for .NET, with the mouse, as a reader does.
  - The checks run as an executable, never through `dotnet test`, so the library's tests need no browser. `./build.ps1 -Browser` runs them after the gate, installing Chromium first where it is not, with its system libraries on a Linux CI machine.
  - CI runs `./build.ps1 -Browser` on every push, and `./build.ps1 -Full -Browser` on candidate, caching the browser for as long as the checks' Playwright stays the same.
- **Why:**
  - Only a server's transport refuses a message past its limit and carries a stream in pieces, and only a real browser dispatches input as a reader gives it, each event's microtasks run before the next: the fake browser and the Node tests reach neither.
  - A separate process serves the static assets as an application that references the package does, from the manifests its build writes.
  - Each check opens a page of its own, a circuit of its own, so no check depends on another's state.
  - A handler that awaits until the check closes its dialog keeps the order of what .NET hears independent of the machine's speed, so the checks hold under load.
- **Declined:**
  - Hosting the application inside the checks' process. Its static assets would be served from the checks' own manifests, which hold none of the host's.
  - Every browser engine. The connection depends on no engine's layout, so Chromium alone checks the transport, as the browser module's Node tests check its logic.
  - Script-dispatched input, a focus moved and a press clicked in one script. DOMQL evaluates a watch scheduled `immediate` in a microtask, which a script's synchronous dispatch runs only after the press, where a reader's input runs it before.

<a id="d9"></a>

## D9 — DOMQL.NET follows Dev Workflows

*December 5, 2026, its cancelling of a run in progress set by [D23](#d23), and its own publishing step replaced by [D25](#d25) · Superseded in part by [D10](#d10): the release DOMQL.NET follows, and the occasions CI runs on · Superseded in part by [D23](#d23): the cancelling of a run in progress · Superseded in part by [D25](#d25): its own publishing step · Superseded in part by [D27](#d27): its records*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.8`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.8/README.md), which FormaUI Versioning became, in place of Versioning's `v1.0.0-preview.1`. [Contributing](CONTRIBUTING.md#versions-and-releases) states what its rules leave to DOMQL.NET.
  - **Its rules** are Dev Workflows' documents at the release's tag, and DOMQL.NET's `CLAUDE.md` keeps what is particular to DOMQL.NET. A session commits an approved task's changes once their checks pass, and pushes `dev` once their affected set has, as its [permissions](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.8/docs/permissions.md) set out, where a session left each change for the maintainer to commit.
  - **Its actions** are called by the release's commit, with the tag beside it, and a document links into Dev Workflows at the release's tag.
  - **Its documents have a check of their own,** `scripts/Test-Documents.ps1`, which the gate runs first: every link a document gives reaches its document and anchor, DOMQL's read at the release DOMQL.NET builds against from the DOMQL checkout's history, and every link into Dev Workflows and action called from it names one release.
  - **CI runs what a change reaches.** A first job works out the parts a change reaches through Dev Workflows' `reach`, counted from the newest commit `ci.yml` passed on: the documents' check runs where a change reaches the documents alone, and the fast gate where it reaches the library, whose gate runs the documents' check first. A push to `candidate` and a dispatched run reach every part. A last job, `Gate`, gives the run's one status, which the rulesets require. A newer run on a ref cancels the one in progress, and a run dispatched by hand states its reason.
  - **It restores locked.** Each project keeps a lock file, `packages.lock.json`, which pins every package it takes, DOMQL's release among them, to one exact version, and CI restores in locked mode, as Dev Workflows' [taking a release](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/requests.md#taking-a-release) asks. The package still declares DOMQL's release as the lowest version it works with, as Dev Workflows' [dependencies](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/packages.md#dependencies) ask of a package.
  - **Its records** are the decisions, here, and the [status](https://github.com/FormaUI/DOMQL.NET/blob/3ed66159a980178efbd44dbff35246f0f7e21b2f/docs/features-status.md), which holds what remains and its [requests](https://github.com/FormaUI/DOMQL.NET/blob/3ed66159a980178efbd44dbff35246f0f7e21b2f/docs/features-status.md#requests).
  - **Planned:** the nightly run, a Linux tier on the development machine, and the runs' budgets, each in [what remains](docs/roadmap.md#the-work), the nightly run among the [outstanding work](docs/roadmap.md#outstanding-work), with what it needs.
- **Why:**
  - The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
  - Dev Workflows has a project with documents check them where a change reaches them alone, and DOMQL.NET's gate checked none of its links.
- **Declined:**
  - A check of the documents in C#, among the library's tests. A change to the documents alone would build the solution to run it.
  - Publishing through Dev Workflows' `publish-packages`. `release.yml` runs from the tag's commit, so a fault in a publishing step no release has run would wait for the next version to be fixed; DOMQL.NET's own step publishes the package and its symbols past what nuget.org holds, as `publish-packages` does.

<a id="d10"></a>

## D10 — DOMQL.NET follows Dev Workflows' preview.9, and CI runs on four occasions

*December 5, 2026, its nightly issues filed through Dev Workflows' action by [D11](#d11), and its links and the nightly run's reports set by [D23](#d23) · Superseded in part by [D11](#d11): the release DOMQL.NET follows, and how a nightly failure is filed · Superseded in part by [D23](#d23): its links, and how a nightly failure is reported*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.9`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.9/README.md) in place of its `v1.0.0-preview.8` ([D9](#d9)).
  - **CI runs on four occasions:** a push of `candidate` or of an integration branch, the nightly schedule where `dev` moved since the gate last passed on it, and a dispatch with its reason, each running the full gate; an outside contributor's pull request runs the fast gate. A push to `dev` or to a fix or feature branch runs nothing, its gate having run before the push, and meets `Gate` on `dev` through the admins' bypass.
  - **The nightly run** checks `dev`, counting its change through `reach` from the commit its last passing run checked, runs only the parts the change reaches, and files each part that fails as an issue labeled `nightly`, or joins the one open for it.
  - **Links.** A document links into Dev Workflows at the release DOMQL.NET follows, and a record of the past, a decision or a changelog entry, at the release it was made under, which the documents' check allows.
- **Why:** The owner's call, as in [D9](#d9), and a CI that runs only where nobody ran the gate, which a push's affected set does before it.
- **Declined:** Building the nightly run's issues from each failing test. A job's failure names its log, which names the tests, so one issue for each part that fails is enough to find them.
- **Supersedes:** in part, [D9](#d9): the release DOMQL.NET follows, and the occasions CI runs on; [D8](#d8): the pushes CI runs the browser checks on

<a id="d11"></a>

## D11 — DOMQL.NET takes Dev Workflows' preview.11

*December 8, 2026, its nightly issues and the schedule's concurrency group replaced by [D23](#d23) · Superseded in part by [D12](#d12): the release DOMQL.NET follows · Superseded in part by [D23](#d23): its nightly issues and the schedule's concurrency group · Superseded in part by [D25](#d25): its release run's concurrency*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.11`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.11/README.md) in place of its `v1.0.0-preview.9` ([D10](#d10)), and takes `v1.0.0-preview.10`'s changes with it.
  - **The nightly run** files its issues through Dev Workflows' `nightly-issues`, in place of DOMQL.NET's own step, which it generalizes. Its concurrency group is the schedule's own, so a run dispatched on `main` never cancels it. `reach` checks a commit a scheduled run failed on once, with one retry for a run that was cancelled or failed in the infrastructure.
  - **A release run in progress** is never cancelled: a newer run for the tag waits for it to end, so nuget.org never holds part of a release.
  - **A long-term line's branch,** `release/X.Y`, runs the full gate on its push, and its run keeps the package, as `candidate`'s does.
  - **The kinds of release:** DOMQL.NET takes up the monthly and the long-term releases at its `1.0.0`.
  - **`CLAUDE.md`** leaves out what the working rules now state: a failure never swallowed. It keeps DOMQL.NET's exception and its codes.
- **Why:** The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
- **Declined:**
  - Publishing daily builds before `1.0.0`, which the release allows. DOMQL.NET's consumers take its previews, released when a change is ready, and a daily build would add a feed nobody installs from.
  - Dev Workflows' `documents` check in place of DOMQL.NET's own. Its own check reads DOMQL's links at the release DOMQL.NET builds against, and holds every link into Dev Workflows and every pin to the one release DOMQL.NET follows, which the shared check doesn't.
- **Supersedes:** in part, [D10](#d10): the release DOMQL.NET follows, and how a nightly failure is filed

<a id="d12"></a>

## D12 — DOMQL.NET takes Dev Workflows' preview.12

*December 8, 2026 · Superseded in part by [D13](#d13): the release DOMQL.NET follows*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.12`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.12/README.md) in place of its `v1.0.0-preview.11` ([D11](#d11)). The release changes only the tooling's `Start-VisibleRun`, which writes the command's own exit code, so a failed run held in a run slot reads as failed. Nothing in DOMQL.NET migrates.
- **Why:** The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
- **Supersedes:** in part, [D11](#d11): the release DOMQL.NET follows

<a id="d13"></a>

## D13 — DOMQL.NET takes Dev Workflows' preview.13

*December 8, 2026 · Superseded in part by [D14](#d14): the release DOMQL.NET follows*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.13`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.13/README.md) in place of its `v1.0.0-preview.12` ([D12](#d12)). The release changes only the CI watcher, which runs from Dev Workflows' own repository, so nothing in DOMQL.NET changes or migrates.
- **Why:** The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
- **Supersedes:** in part, [D12](#d12): the release DOMQL.NET follows

<a id="d14"></a>

## D14 — DOMQL.NET takes Dev Workflows' preview.14

*December 9, 2026 · Superseded in part by [D16](#d16): the release DOMQL.NET follows*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.14`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.14/README.md) in place of its `v1.0.0-preview.13` ([D13](#d13)). The release adds the [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.14/README.md#the-sdk-taker), which takes each new patch of the .NET SDK a project pins into its `dev` through an integration run, and the rulesets command's `-TakerApp`, which lets the taker's App bypass the rule that asks `dev` for a pull request. No rule DOMQL.NET follows changes, so nothing migrates. DOMQL.NET takes its SDK patches through the taker once what [the status](https://github.com/FormaUI/DOMQL.NET/blob/3ed66159a980178efbd44dbff35246f0f7e21b2f/docs/features-status.md#remaining) names is in place.
- **Why:**
  - The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
  - CI then builds with the SDK patch a machine taking Microsoft's updates has, with no take by hand.
- **Supersedes:** in part, [D13](#d13): the release DOMQL.NET follows

<a id="d15"></a>

## D15 — DOMQL.NET rolls forward to the SDK's latest patch

*December 9, 2026 · In force*

- **Kind:** Process, approved.
- **Decision:** `global.json` pins the .NET SDK 11.0.101, the newest patch of the 11.0.1xx feature band, in place of 11.0.100, and sets `rollForward` to `latestPatch` in place of `disable`: a development machine builds with the pin or with a later patch of the band it holds. CI installs exactly the pin, alone in a folder of its own, so only a commit that moves the pin changes the SDK CI builds with. The browser host's lock moves with the pin, since the web SDK references `Microsoft.AspNetCore.App.Internal.Assets` at the runtime patch the SDK carries, 11.0.1 for 11.0.101, and CI restores in locked mode. A machine with a later patch rewrites that lock as it restores, a change that stays out of every commit until the pin moves.
- **Why:**
  - An update of the development machine replaced its .NET SDKs with 11.0.101 on December 9, 2026, and every build failed with "A compatible .NET SDK was not found" until the pin moved.
  - Dev Workflows asks a project that takes its patches through the [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.14/README.md#the-sdk-taker) to roll forward to the latest patch, as [D14](#d14) plans, and the taker's integration run tries a new patch only where CI builds with the pin.
- **Declined:**
  - Keeping `disable` with the pin moved: the next update that replaces a patch fails every build again.
  - CI installing the SDK from `global.json` itself: setup-dotnet installs the newest patch of the band for a pin that rolls forward, so a new patch would change a result with no commit.

<a id="d16"></a>

## D16 — DOMQL.NET takes Dev Workflows' preview.15

*December 9, 2026 · Superseded in part by [D18](#d18): the release DOMQL.NET follows*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.15`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/README.md) in place of its `v1.0.0-preview.14` ([D14](#d14)). The release changes only the [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.15/README.md#the-sdk-taker): it reads every `global.json` on `dev`, at any depth, and its new action `sdk-locks` keeps the lock files a patch moves, so the taker makes its commit again with them. No rule DOMQL.NET follows changes, so nothing migrates. DOMQL.NET adds `sdk-locks` once the action takes a repository checked out in a folder of the workspace, where DOMQL.NET's full workflow checks it out, as [R1](REQUESTS.md#r1) follows.
- **Why:** The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
- **Supersedes:** in part, [D14](#d14): the release DOMQL.NET follows

<a id="d17"></a>

## D17 — The SDK taker's App bypasses the organization's Pull requests ruleset

*December 9, 2026 · In force*

- **Kind:** Process, approved.
- **Decision:** Once the SDK taker's App exists, it bypasses the organization's Pull requests ruleset, which the rulesets command checks for it with `-TakerApp`. That's the one ruleset asking DOMQL.NET's `dev` for a pull request, since DOMQL.NET's own rulesets ask for none. The ruleset reaches every FormaUI repository, and its bypass acts only where the App is installed.
- **Why:** The owner's call. The organization's ruleset asks every repository's `dev` for a pull request, and the taker fast-forwards `dev` once its integration run passes, so without the bypass it takes no patch. The organization's Branch history ruleset needs no bypass: GitHub signs the taker's commits, and they reach `dev` by fast-forward.
- **Declined:** Leaving the organization's ruleset as it is: the taker couldn't fast-forward `dev` in any repository.

<a id="d18"></a>

## D18 — DOMQL.NET takes Dev Workflows' preview.16

*December 9, 2026, its `sdk-locks` on every other branch set by [D23](#d23) · Superseded in part by [D19](#d19): the release DOMQL.NET follows · Superseded in part by [D23](#d23): its `sdk-locks` on every branch but a taker's*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.16`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.16/README.md) in place of its `v1.0.0-preview.15` ([D16](#d16)). The release changes only the [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.16/README.md#the-sdk-taker): its action `sdk-locks` takes the repository's checkout as `path`, and its example reads the SDK pin into a variable of its own, as DOMQL.NET's full workflow already does. It answers [R1](REQUESTS.md#r1): DOMQL.NET's full workflow runs `sdk-locks` in its library job, once the SDK is installed and before the gate's locked restore, on its checkout, `formaui-net.DOMQL.NET`, and its solution, `Forma.DOMQL.NET.slnx`. On a taker's branch it keeps the lock files the patch moves, at their paths in the repository, and fails the run, so the taker makes its commit again with them; on any other branch it does nothing. Adding `sdk-locks` is the migration the SDK taker asks of a project that keeps lock files, so it lands in the take, which closes R1. Nothing else migrates.
- **Why:** The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
- **Supersedes:** in part, [D16](#d16): the release DOMQL.NET follows

<a id="d19"></a>

## D19 — DOMQL.NET takes Dev Workflows' preview.17

*December 9, 2026 · Superseded in part by [D20](#d20): where DOMQL.NET opts in to the SDK taker · Superseded in part by [D23](#d23): the release DOMQL.NET follows*

- **Kind:** Process, approved.
- **Decision:** DOMQL.NET follows [Dev Workflows `v1.0.0-preview.17`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.17/README.md) in place of its `v1.0.0-preview.16` ([D18](#d18)). The release's [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.17/README.md#the-sdk-taker) takes patches only into a repository that holds `.github/sdk-taker.json` on `dev`, so DOMQL.NET adds the file, holding `{}`, and its patches come through the taker, as [D14](#d14) planned: the taker's App is installed on DOMQL.NET's repository, and the rulesets hold with it as a bypass, as [D17](#d17) records. `sdk-locks` restores in the folder of the solution it restores, so `global.json` there chooses the SDK, the pin the full workflow installs alone. The release check finds the full gate's run as soon as it passes. A request DOMQL.NET answers names the release the owner plans to answer it in, as the release's [requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.17/docs/requests.md#filing-a-request) set out, and the status's [requests](https://github.com/FormaUI/DOMQL.NET/blob/3ed66159a980178efbd44dbff35246f0f7e21b2f/docs/features-status.md#requests) say so. A machine with a later patch than the pin moves the lock files it reaches as it restores, a change that stays out of every commit, which [D15](#d15) already records and contributing now states. DOMQL.NET keeps no container files, so nothing else migrates.
- **Why:** The owner's call: every project follows one release of Dev Workflows, and takes each preview in a change of its own.
- **Supersedes:** in part, [D18](#d18): the release DOMQL.NET follows

<a id="d20"></a>

## D20 — DOMQL.NET names its automation jobs in dev-workflows.json

*December 10, 2026 · In force*

- **Kind:** Process.
- **Decision:** DOMQL.NET keeps `dev-workflows.json` at its repository's root, which Dev Workflows' automation reads in place of `.github/sdk-taker.json`. The file turns on the SDK taker, and the CI watcher with `ci.yml`'s nightly schedule at a period of a day. It names no `rulesets`, so the automation's setup command leaves DOMQL.NET's rulesets as they are. `.github/sdk-taker.json` stays until Dev Workflows retires the taker that reads it, as [D21](#d21) records.
- **Why:** Dev Workflows moved the CI watcher and the SDK taker into the maintainer's automation, whose setup command takes a repository without the file out of the App's installation. That would end the taker DOMQL.NET takes, as [D19](#d19) records. The file names what DOMQL.NET already has: `ci.yml`'s nightly schedule on `dev`, and the taker.
- **Declined:** Leaving the schedule out until a release brings `ci.yml`'s schedule to `main`, which would take a change of its own then. With the schedule named, the watcher reports once that `ci.yml` has never run on its schedule, which is true until that release, and the first scheduled run ends the report. Naming `rulesets`: the setup command would then change DOMQL.NET's rulesets, which waits for the owner's word.
- **Supersedes:** in part, [D19](#d19): where DOMQL.NET opts in to the SDK taker

<a id="d21"></a>

## D21 — DOMQL.NET drops the old SDK taker's opt-in

*December 10, 2026 · In force*

- **Kind:** Process.
- **Decision:** DOMQL.NET drops `.github/sdk-taker.json`, which turned on the [SDK taker](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.17/README.md#the-sdk-taker) that ran in Dev Workflows' own repository. Dev Workflows turned that taker off on December 10, 2026, and the taker in its automation reads `dev-workflows.json` instead, as [D20](#d20) records, so DOMQL.NET's SDK patches still come through it.
- **Why:** D20 kept the file only until Dev Workflows turned off the taker that reads it. With that taker off, nothing reads the file.
- **Declined:** Keeping the file in case Dev Workflows turns the old taker back on. Dev Workflows moved the taker to its automation, which serves DOMQL.NET through `dev-workflows.json`.

<a id="d22"></a>

## D22 — A commit's scope names an area of DOMQL.NET

*December 11, 2026 · In force*

- **Kind:** Process, approved.
- **Decision:** a commit's scope names the area of DOMQL.NET the change belongs to, in DOMQL.NET's own vocabulary, as `connection`, and is left out where the change spans DOMQL.NET, as [Dev Workflows' commits](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/commits.md) set out. The commits Dev Workflows' commands make follow the same rule.
- **Why:** The owner's call: Dev Workflows changes only in ways that serve every project alike, so its commands write commits by its own rule. A scope that names the whole project departs from that rule in every commit, and tells a reader nothing the repository doesn't.
- **Declined:** Keeping the scope `domql-net` on every commit, with the commits Dev Workflows' commands make as exceptions.

<a id="d23"></a>

## D23 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.1

*December 15, 2026, by the maintainer, the release it follows replaced by [D25](#d25) · Superseded in part by [D25](#d25): the release DOMQL.NET follows*

- **Kind:** Process, approved: the maintainer had every project take the release whole.
- **Decision:** DOMQL.NET follows [Dev-Workflows `v1.0.0-rc.1`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.1/README.md) in place of its `v1.0.0-preview.17` ([D19](#d19)), migrating as each release between them says, and takes it whole, in one commit. It carries `v1.0.0-preview.27`'s rules, skills, tooling and rulesets, with its own version labels.
  - **Releases.** A release is the candidate's commit DOMQL.NET's known consumers tested, which the [release command](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-release-command) moves `main` to and tags, with no promotion pull request. The run of a push to `candidate` keeps a record of the commit, the version it declares and each file's digest, through `actions/gate-record` run in DOMQL.NET's checkout, `formaui-net.DOMQL.NET`, and the release command and the release check hold the release to it. `promotion.yml` is removed, and the ruleset named Promotion lets only the admins update `main`.
  - **The checks.** `ci.yml`'s documents and library jobs are `checks.yml`, which `ci.yml` calls with the commit and the parts that run: at its own commit, and on the nightly run at `dev`, so the nightly run takes `dev`'s checks as `dev` holds them when the run starts. `checks.yml` landed on `dev` in a commit of its own before the `ci.yml` that calls it, since GitHub loads a called workflow even where its job is skipped.
  - **CI's reports.** Dev-Workflows' [CI watcher](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md#the-ci-watcher), which `dev-workflows.json` turns on, reports a failed run once, naming its failed jobs, so the nightly run files no issue of its own, in place of [D11](#d11)'s `nightly-issues`.
  - **Concurrency.** A run cancels only the run in progress of the same event on the same ref, `${{ github.workflow }}-${{ github.event_name }}-${{ github.ref }}`, so a run dispatched on `candidate` leaves the push run the release needs to finish. It replaces [D9](#d9)'s rule that a newer run on a ref cancels the one in progress, and [D11](#d11)'s concurrency group of the schedule's own, since the event's name sets the schedule's runs apart.
  - **Lock files.** `sdk-locks` holds the lock files on every branch but an SDK taker's to a restore that evaluates every package afresh with the pin, so a commit that leaves them out of step fails where it's made. It replaces [D18](#d18)'s `sdk-locks`, which did nothing on any branch but a taker's.
  - **Links.** A link in a decision or a changelog entry moves with each take where its sentence states what holds now, and keeps its release where it tells what happened or belongs to a superseded decision, as [taking a release](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/requests.md#taking-a-release) sets out, in place of [D10](#d10)'s record of the past at the release it was made under. The documents' check holds every other link to the release DOMQL.NET follows, and the take's review holds those in the decisions and the changelog.
  - **The name** is written Dev-Workflows, with its hyphen, in the documents in force.
- **Why:** The maintainer's call: every project takes `1.0.0-rc.1` whole. Its releases hold a release to the commit its consumers tested and the package its gate built, by digest, and the releases between carry what it builds on: the checks taken from `dev`, the watcher's reports, and the concurrency that lets a release's push run finish.
- **Declined:**
  - Taking `v1.0.0-preview.18` to `v1.0.0-rc.1` one at a time: each would be a change of its own, and DOMQL.NET needed none of them before this one.
  - Keeping `nightly-issues` beside the watcher, which would report each nightly failure twice.
- **Supersedes:** in part, [D19](#d19): the release DOMQL.NET follows; [D9](#d9): the cancelling of a run in progress; [D10](#d10): its links, and how a nightly failure is reported; [D11](#d11): its nightly issues and the schedule's concurrency group; [D18](#d18): its `sdk-locks` on every branch but a taker's

<a id="d24"></a>

## D24 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.3, not 1.0.0-rc.2

*December 17, 2026, by the maintainer, and carried out by [D25](#d25) · In force*

- **Kind:** Process, approved: the maintainer chose the release Nexo, DOMQL and DOMQL.NET take next.
- **Decision:** DOMQL.NET stays on Dev-Workflows `1.0.0-rc.1`, which [D23](#d23) took, until `1.0.0-rc.3` is released, then takes `1.0.0-rc.3` whole, in one commit. A DOMQL.NET release cut before then takes `1.0.0-rc.2` first. DOMQL.NET leaves `1.0.0-rc.3`'s per-package versions off: it publishes one package, so they would change nothing.
- **Why:**
  - `1.0.0-rc.2` fixes a security flaw in what DOMQL.NET uses: on `1.0.0-rc.1`, the candidate and release commands run the git hooks the clone configures, its fsmonitor hook included. A project takes a release that fixes such a flaw, as [taking a release](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.3/docs/requests.md#taking-a-release) sets out. The flaw matters only while a release is cut, and none is pending.
  - `1.0.0-rc.3` carries the same fix, so one take serves both releases.
- **Declined:** taking `1.0.0-rc.2` now, and `1.0.0-rc.3` again soon after.

<a id="d25"></a>

## D25 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.3

*December 20, 2026, by the maintainer, as [D24](#d24) planned; its jobs' timeout and its one destination by a session; its `release` environment's rules replaced by [D26](#d26) · Superseded in part by [D26](#d26): its `release` environment's rules · Superseded in part by [D27](#d27): the release DOMQL.NET follows, and its jobs' timeout*

- **Kind:** Process, approved: the maintainer had DOMQL.NET take `1.0.0-rc.3` once it was released.
- **Decision:** DOMQL.NET follows [Dev-Workflows `1.0.0-rc.3`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.3/README.md) in place of `1.0.0-rc.1` ([D23](#d23)), taken whole, in one commit. Its rules and skills change only the release they name.
  - **The release workflow.** `release.yml` is the release's [release workflow](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.3/README.md#the-release-workflow) template, which the install command renders from the `release` that `dev-workflows.json` gives:
    - the full gate in `ci.yml`, and the version the package project declares;
    - the `packages` artifact, and the `release` environment;
    - `soyeyalon`, the nuget.org account whose trusted-publishing policy names the workflow, which the repository variable `NUGET_USER` gave before.

    The release check holds the file to the template, so it changes through the template alone. Dev-Workflows' `publish-packages` pushes the package and its symbols, in place of DOMQL.NET's own step, which [D9](#d9) kept.
  - **One destination:** `dev-workflows.json`'s `publishing` names nuget.org alone. Without it, the workflow names the npm registry too, where DOMQL.NET publishes nothing.
  - **Its jobs end at 60 minutes;** DOMQL.NET's release job had no timeout.
  - **One publication at a time:** each job runs in the concurrency group `dev-workflows-publish`, which queues every run and cancels none, in place of a group for each tag.
  - **The `release` environment admits `v*` tags alone,** which the release check accepts. The fill needs `main` admitted too, and this `release.yml` on `main`, which the next release brings. Admitting `main` is a repository setting, which waits for the maintainer, and so is removing `NUGET_USER`, which nothing reads now.
- **Why:**
  - The maintainer's call, which [D24](#d24) records. `1.0.0-rc.3` carries `1.0.0-rc.2`'s fix: the candidate and release commands run none of the clone's git hooks.
  - The release check of `1.0.0-rc.3` refuses a release workflow written by hand, so taking the release moves `release.yml` onto its template, and its publishing onto `publish-packages`.
  - [D9](#d9)'s reason still holds: a fault in `publish-packages` at the pinned commit is fixed only in DOMQL.NET's next version. A run that fails runs again for the same tag and publishes what nuget.org lacks, so such a fault delays a release.
  - `publish-packages` waits up to ten minutes for a registry's lookup, and a run looks up each feed more than once, so a timeout must leave room for several lookups.
- **Declined:**
  - Staying on `1.0.0-rc.1` to keep DOMQL.NET's own publishing step. DOMQL.NET would lose `1.0.0-rc.2`'s fix, and every release after it.
  - Leaving `publishing` out, so the workflow names the npm registry too, where DOMQL.NET publishes nothing.
  - Leaving the timeout out, which lets a run that stalls hold the release's concurrency group for GitHub's six hours.
- **Supersedes:** in part, [D23](#d23): the release DOMQL.NET follows; [D9](#d9): its own publishing step; [D11](#d11): its release run's concurrency

<a id="d26"></a>

## D26 — The `release` environment admits `main`

*December 22, 2026, by the maintainer · In force*

- **Kind:** Process, approved: the maintainer had the `release` environment admit `main`, and the `NUGET_USER` variable removed, in Nexo, DOMQL and DOMQL.NET.
- **Decision:** The `release` environment's deployment rules admit the branch `main` and the tags `v*`, and nothing else, in place of [D25](#d25)'s `v*` tags alone. The repository holds no `NUGET_USER` variable, which nothing has read since D25 moved the account into `dev-workflows.json`.
- **Why:**
  - The release workflow's fill runs from a dispatch on `main`, in the `release` environment, so it runs only where the environment admits `main`. It now waits only for the next release, which brings this `release.yml` to `main`.
  - The release check accepts an environment that admits the default branch, the `v*` tags or both, and nothing else.
  - Only an organization admin moves `main`, as the `Promotion` ruleset holds, so a run on `main` runs only what an admin put there.
- **Declined:** Keeping `v*` tags alone, which leaves the fill unable to run.
- **Supersedes:** in part, [D25](#d25): its `release` environment's rules

<a id="d27"></a>

## D27 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.6 and its documentation standard

*December 25, 2026, by the maintainer; how the documents' check runs the standard's, the README's links, the parts a push to `candidate` runs, and the jobs' time limits, by a session · In force*

- **Kind:** Process, approved: the maintainer had Nexo, DOMQL and DOMQL.NET take Dev-Workflows `1.0.0-rc.6` once their work ended, each adopting the documentation standard in the same commit.
- **Decision:** DOMQL.NET follows [Dev-Workflows `1.0.0-rc.6`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/README.md) in place of `1.0.0-rc.3` ([D25](#d25)), migrating as each release between them says, and holds its documents to its [documentation standard](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/records.md#the-documentation-standard).
  - **The records:** this record is `DECISIONS.md`, at the root, each entry's line ending with its force, with an [index](#index) by area. The requests are [`REQUESTS.md`](REQUESTS.md), and the design is [`docs/accepted/domql-net-design.md`](docs/accepted/domql-net-design.md), which the maintainer accepted as it stands on December 26, 2026, since the standard puts a design in `docs/accepted/` only once a decision records its acceptance.
  - **The roadmap and the catalog,** in place of the status, whose last copy is at [`3ed6615`](https://github.com/FormaUI/DOMQL.NET/blob/3ed66159a980178efbd44dbff35246f0f7e21b2f/docs/features-status.md). The [roadmap](docs/roadmap.md) holds where DOMQL.NET stands and what comes next, its released work measured between its tags. The [catalog](docs/catalog.md) holds the feature table, which the roadmap's header links.
  - **The check:** `scripts/Test-Documents.ps1` runs Dev-Workflows' `Test-DocumentStandard` from the checkout it already reads the release's commit from, and fails on each problem it names and on each document in `docs/accepted` or `docs/rejected` that no decision links. It prints the advisory findings.
  - **Links into DOMQL.NET:** a link at `main`, or at the tag of the version the package project declares before that tag is cut, reads the working tree. A link at any other ref, a commit or a cut tag, reads that ref's history, so a document links a removed document's last copy by its commit. CI checks out DOMQL.NET's history, `fetch-depth: 0`, for it.
  - **The README,** which the package ships, links into DOMQL.NET only by address, at `v<version>`, the version the package project declares, and relatively only to its own anchors, which the documents' check holds.
  - **CI:** a push to `candidate` runs every part, without `actions/reach`, which runs on the schedule alone.
  - **CI's jobs** end at 10 minutes, as `1.0.0-rc.5` has every CI job stop at a time limit of at least ten: the longest passing job, the library's, takes about two and a half.
  - **The release workflow's jobs** end at 120 minutes, Dev-Workflows' default where `dev-workflows.json` gives no `timeoutMinutes`, in place of 60.
- **Why:**
  - Dev-Workflows `1.0.0-rc.5` holds every repository to the standard, and `1.0.0-rc.6` fixes its documents action, which GitHub failed to load.
  - DOMQL.NET's own check reads DOMQL's links at the release DOMQL.NET builds against, and holds every link into Dev-Workflows to one release, which the documents action doesn't, as [D11](#d11) records. So it runs the standard's check beside its own, on the machine and in CI alike.
  - A package's README is read where it's installed, so a link at a branch breaks once its target moves.
  - `1.0.0-rc.5` has a push to `candidate` run the jobs its change reaches, but the jobs that pack the release's packages still run on every such push. DOMQL.NET's library job packs the package on `candidate`, and it's the one job that checks the library. The documents' job runs only where the library's doesn't. So a reach on a push to `candidate` could skip nothing.
  - A registry can take an hour to list a package it accepted, which `publish-packages` waits for, so a job of 60 minutes could end a release still pushing. Leaving the timeout out no longer means GitHub's six hours, which [D25](#d25) declined.
- **Declined:**
  - The documents action in CI in place of the standard's check in `scripts/Test-Documents.ps1`. A push to `dev` runs nothing in CI, so it would pass unchecked.
  - Calling `actions/reach` on a push to `candidate`, which would add a step and a full fetch to every candidate's run and skip nothing.
  - Links at a commit read from the working tree, which would hold a removed document's last copy to the current one.
- **Supersedes:** in part, [D25](#d25): the release DOMQL.NET follows, and its jobs' timeout; [D9](#d9): its records

<a id="d28"></a>

## D28 — The cleanup runs as a session starts

*December 25, 2026, by the maintainer · In force*

- **Kind:** Process, approved: the maintainer's word on the cleanup's first listing.
- **Decision:** A session runs Dev-Workflows' `Remove-Leftover` in DOMQL.NET as it starts, without `-WhatIf`, as [Leftovers](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/agents.md#leftovers) sets out.
  - **Its first listing,** with `-WhatIf`, found no leftover, since nothing had registered `.sandbox`'s items: each was new, its window counting from the first run that registers it. A week after that run, each item that neither a `.keep` file, the tooling's folders nor the worktree rule keeps is a leftover once nothing was written in it: the gates' logs, the scratch of past takes and the copies in `.sandbox/dev-workflows`, which nothing reads.
  - **What stays:** the gate's worktree slot, `.sandbox/worktrees/gate`, locked with its reason, and the tooling's own folders, such as `.sandbox/tools`, which the cleanup keeps whole. Nothing else in `.sandbox` needs a `.keep`.
- **Why:** What a later session needs is the gate's slot, which is locked, and the tooling's folders, which the cleanup never removes, so the rest is a past task's scratch.
- **Declined:** Running with `-WhatIf` at every start, which would leave each leftover to be removed by hand.

## Decisions by area

### Contract

- [D7 — An owner loads modules, and a query that imports one waits for the load to complete](#d7)
- [D6 — A subscription's reactions are given as queries with their bindings, and their results stay in the browser](#d6)
- [D5 — A watch's refresh takes an options record](#d5)
- [D4 — The answers to a batch of requests cross as a stream beyond the budget](#d4)
- [D3 — Deliveries are taken in order, none waiting for a handler, and a watch can wait for no acknowledgment](#d3)
- [D1 — DOMQL.NET is DOMQL's own host of a connection](#d1)

### Process

- [D28 — The cleanup runs as a session starts](#d28)
- [D27 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.6 and its documentation standard](#d27)
- [D26 — The `release` environment admits `main`](#d26)
- [D25 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.3](#d25)
- [D24 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.3, not 1.0.0-rc.2](#d24)
- [D23 — DOMQL.NET takes Dev-Workflows 1.0.0-rc.1](#d23)
- [D22 — A commit's scope names an area of DOMQL.NET](#d22)
- [D21 — DOMQL.NET drops the old SDK taker's opt-in](#d21)
- [D20 — DOMQL.NET names its automation jobs in dev-workflows.json](#d20)
- [D19 — DOMQL.NET takes Dev Workflows' preview.17](#d19)
- [D18 — DOMQL.NET takes Dev Workflows' preview.16](#d18)
- [D17 — The SDK taker's App bypasses the organization's Pull requests ruleset](#d17)
- [D16 — DOMQL.NET takes Dev Workflows' preview.15](#d16)
- [D15 — DOMQL.NET rolls forward to the SDK's latest patch](#d15)
- [D14 — DOMQL.NET takes Dev Workflows' preview.14](#d14)
- [D13 — DOMQL.NET takes Dev Workflows' preview.13](#d13)
- [D12 — DOMQL.NET takes Dev Workflows' preview.12](#d12)
- [D11 — DOMQL.NET takes Dev Workflows' preview.11](#d11)
- [D10 — DOMQL.NET follows Dev Workflows' preview.9, and CI runs on four occasions](#d10)
- [D9 — DOMQL.NET follows Dev Workflows](#d9)
- [D8 — DOMQL.NET is checked in a real browser, over a server's transport, on every push](#d8)
- [D2 — DOMQL.NET is a project of its own](#d2)
