# Decisions

Each decision taken without stopping to ask, with why and what was declined, for review. DOMQL's own decisions, which DOMQL.NET builds on, are [DOMQL's](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.4/docs/decisions.md).

<a id="d1"></a>

## D1 — DOMQL.NET is DOMQL's own host of a connection

*December 1, 2026*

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

*December 1, 2026*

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
