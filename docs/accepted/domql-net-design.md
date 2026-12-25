# DOMQL.NET design

How DOMQL.NET is built to meet [its specification](../../spec/README.md). It is DOMQL's own host of a [connection](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/connections.md), and keeps a copy of each result its watches deliver, as [keeping a copy of a result](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/results.md#results-keeping-a-copy) sets out.

## Parts

| Part | What it does | Source |
| --- | --- | --- |
| The browser module | Opens DOMQL's connection, whose answers and deliveries reach .NET: each batch's as data within a budget, and as a stream beyond it | `src/Forma.DOMQL.NET/wwwroot/domql.dotnet.js`, served at `_content/domql.net/`, which imports DOMQL's bundle at `_content/domql/` |
| The connection | Queues the requests of one turn and sends them as one call once the connection has opened, routes each answer and delivery to its handle, and names each query by its key once the browser has made it | `DomqlConnection`, `DomqlRequest`, `DomqlReceiver` |
| Owners and handles | Start operations for an owner, end every one of them in one request, and drop what an earlier generation delivered | `DomqlOwner`, `DomqlHandle`, `DomqlRoute`, `DomqlWatch<T>`, `DomqlSubscription<T>`, `DomqlExecution` |
| The copy | Applies change sets by DOMQL's rules, and maps the copy onto the query's type | `DomqlChangeSet`, `DomqlQuery<T>` |

## A turn, a task

- **.NET's side.** A request is queued as it is made. The first of a turn posts a flush to the synchronization context it was made in, so it runs once the turn ends: every watch, subscription and execution the turn starts crosses in one call. The flush waits for the connection to open, and takes what is queued then, so the requests made while the module imports cross with the first batch.
- **The browser's side** is DOMQL's connection, which answers each batch once its task has ended and sends each task's deliveries together, as [its design](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/docs/domql-design.md#connections) sets out.
- **A load completes after its batch.** The browser carries out a batch's requests in order as it arrives, and a load's modules load after them, so a query that imports one starts once the load has completed, never beside it in one batch. A load is a result as an execution is: answered with its batch where its task loaded every module, and delivered once they load otherwise, as [D7](../../DECISIONS.md#d7) records.
- **Answers cross as deliveries do.** The answers to a batch of requests hold each watch's first snapshot and each value settled in the batch's task, which a page can make as large as any delivery. So they cross as data within the connection's budget and as a stream beyond it, measured as a batch of deliveries is, as [D4](../../DECISIONS.md#d4) records.
- **Answers and deliveries race.** The runtime orders no call's result before the calls the browser makes while it runs, so a delivery sent during a request's task may reach .NET before its answer. A watch holds such deliveries, and applies them in order after its answer's snapshot.

## Watches and their copies

- **.NET applies, then acknowledges.** A watch applies a change set to its copy, a `JsonNode`, and maps it onto the query's type before the batch is acknowledged. Its `changed` handler is called after, one call at a time, with the latest result, so a slow `changed` handler never holds the next change set, and never sees a copy partly applied.
- **An uncertain copy.** A change set that doesn't apply makes the copy uncertain. The watch asks for its snapshot whole, and skips change sets until it arrives.
- **A batch that can't be read,** or one whose taking fails, so that the browser hears it rejected, leaves every copy uncertain, skipping change sets until its snapshot arrives, and refreshes every watch, once: one that can't be read while that refresh is under way, as a snapshot past the size the connection reads is, refreshes nothing more until a batch is read.
- **Reconnecting.** A host whose connection to the browser resumes calls `RefreshAsync`, which has every watch deliver its snapshot whole in one request.

## Events

- **.NET awaits an event's handler** before it answers the batch, so the event's acknowledgment in the browser follows the handler, and its answer answers the event source.
- **Taken in order, waiting for no handler.** Batches are taken in the order they cross: each is read, a stream among them, then taken once the batch before it has been. Each delivery is taken at its place, a watch's change applied, a value settled, a handler started, and none waits for a handler to complete. So a handler that awaits a dialog holds no change that crossed after it, and the changes of a watch that waits for no acknowledgment, several of which may be in flight, apply in the order they crossed, as [D3](../../DECISIONS.md#d3) records.
- **What a handler still holds.** A batch is answered once its handlers have completed, so a watch that waits for its acknowledgment, whose change shares a batch with a handler awaiting a dialog, sends its next change only once the dialog closes. A watch a handler must not hold waits for no acknowledgment.
- **Reactions cross with their subscription's request,** each query named by its key as any request's is, its text crossing the first time. The browser makes them before the subscription's own query, so a query both name crosses its text with the reaction. A refused subscription made none of them, so each crosses with its text again.
- **A handler's failure stays its own.** The batch is acknowledged, and the deliveries after it are applied; the connection's logger hears the failure.

## Handles that end

- **A refused start** ends the handle here alone: the browser started nothing.
- **A refused update, or a request whose batch could not cross or whose answer could not be read,** disposes the handle in the browser too, since the browser may have run it before its answer was lost.
- **An owner's name** is its own among the connection's owners until it is disposed, since a release names one owner alone.

## Tests

- **The connection** is tested through a fake browser that answers as DOMQL's connection does, on a single-threaded dispatcher that runs what is posted to it after what runs now, as a host's dispatcher does.
- **The copy** passes DOMQL's conformance corpus, `tests/_conformance/change-sets.json` in the DOMQL checkout DOMQL.NET builds against, which DOMQL's JavaScript applier passes too.
- **The browser module** is tested in Node, against DOMQL's sources in that checkout.
- **The whole path** is checked in a real browser over a server's transport, as [D8](../../DECISIONS.md#d8) records. A server-hosted application, started as a process of its own, serves the package's module and DOMQL's bundle from the package DOMQL.NET depends on. Its page carries out the operations and lists what .NET heard, and Playwright drives the page in headless Chromium as a reader does, with the mouse:
  - a first snapshot and a change past the transport's message limit, which cross as streams;
  - a press that moves the focus while a handler before it awaits a dialog, whose batch holds the focus change before it, found by the press through a watch that waits for no acknowledgment;
  - a reaction carried out inside a press;
  - a module loaded on request, whose event source .NET answers;
  - an owner's disposal ending its continuous execution in the browser.
