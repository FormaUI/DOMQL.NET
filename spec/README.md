# DOMQL.NET specification

<a id="dotnet"></a>

DOMQL.NET is DOMQL from a .NET application. It ships in the NuGet package `formaui-net.DOMQL.NET`, which depends on DOMQL's own, `formaui-net.DOMQL`, for the bundle. A .NET application writes a query's text, names the type its result maps onto, and carries it out for an owner. DOMQL runs it in the browser, through a [connection](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/connections.md), and keeps the application's copy of each result.

```csharp
public sealed record PanelState(double? Width, bool HasFocus);

static readonly DomqlQuery<PanelState> Panel = DomqlQuery.Create(
    "panel { width = it.layoutSize?.inline, hasFocus = it.focusWithin }",
    AppJsonContext.Default.PanelState);

DomqlOwner owner = connection.CreateOwner();
DomqlWatch<PanelState> watch = owner.Watch(Panel, new Dictionary<string, object?> { ["panel"] = panelElement }, state => RenderAsync(state));
PanelState first = await watch.ReadyAsync();

await owner.DisposeAsync(); // Ends the watch, and everything else the owner started, in one request.
```

In this document:

1. [The connection](#dotnet-connection)
2. [Queries and their results](#dotnet-queries)
3. [Owners and operations](#dotnet-operations)
4. [Watches](#dotnet-watches)
5. [Subscriptions and executions](#dotnet-subscriptions)
6. [Crossings](#dotnet-crossings)
7. [Failures](#dotnet-failures)

<a id="dotnet-connection"></a>

## The connection

- **One for each browser runtime.** `services.AddDomql()` registers one `DomqlConnection` for each scope, through the scope's `IJSRuntime`: one for each browser a server-hosted application is connected to, one for an application that runs in the browser, and one for each web view. `new DomqlConnection(jsRuntime, options, logger)` makes one directly.
- **It opens as its first request crosses.** It imports `_content/domql.net/domql.dotnet.js`, which the package serves beside DOMQL's bundle at `_content/domql/`, and opens a connection there whose deliveries reach .NET. Requests made while it opens cross with the first batch.
- **One synchronization context.** A connection is used from the context its runtime's callbacks run on, as a server-hosted application's dispatcher or the browser's one thread runs them. Its handlers run there.
- **`RefreshAsync()`** has every watch deliver its snapshot whole, changed or not, as a host does once its connection to the browser resumes and a delivery may have been lost.
- **`DisposeAsync()`** closes the browser's side and ends every operation the connection started.
- **`DomqlConnectionOptions`:**
  - `ModulePath`, where the module is served.
  - `TextBudget`: the most the answers to a batch of requests, or a batch of deliveries, cross as data, 16 KB, in UTF-8 bytes as a server's transport writes them, their JSON escaped once more. Larger ones cross as a stream of their JSON's UTF-8 bytes, so neither a first result, nor a value, nor a delivery is refused for a transport's message size.
  - `MaximumDeliverySize`: the most bytes the connection reads of a stream, 16 MiB.

<a id="dotnet-queries"></a>

## Queries and their results

- **`DomqlQuery.Create<T>(text, typeInfo, types?)`** makes a query whose result maps onto `T` through source-generated type information, as a trimmed or native application needs. `DomqlQuery.Create<T>(text, options?, types?)` maps it by reflection, through the serializer's options, the web's defaults by default. `DomqlQuery.Create(text, types?)` keeps the result's JSON, as a `JsonElement`.
- **The text is checked in the browser.** It is read with `Domql` supplied, as `domql.query` reads it, by the first request that makes it there. A syntax or structure failure fails that request. .NET has no parser of its own.
- **`types`** declares the type of a top-level binding by its notation, as [declared types](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/queries.md#making-a-query-declared-types) do.
- **Mapping.** A result's fields map onto `T`'s properties and constructor parameters as the serializer maps JSON. A result `T` can't hold is a failure, `DOMQL5028`, and a watch's current result stands.
- **Records a field discriminates.** A result that is one of several shapes maps onto a type the serializer reads polymorphically, by a field the query names first, as `[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]` names one.
- **Bindings** are `IReadOnlyDictionary<string, object?>`. Each value crosses as the runtime serializes it, and an element reference the runtime serializes crosses as the element it refers to.

<a id="dotnet-operations"></a>

## Owners and operations

`connection.CreateOwner(name?)` makes a **`DomqlOwner`**, who carries operations out. Its name is its own among the connection's owners until it is disposed: one of its own where none is given, and a name in use is refused with an `ArgumentException`, since a release names one owner alone. Each implementation an operation reaches receives its name as `env.owner`, and a command reaches the behavior running for it, as [behaviors](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/behaviors.md#behaviors-the-owner) set out. A part of a page that starts operations of its own holds one.

| Operation | Answers | As in the browser |
| --- | --- | --- |
| `owner.Watch(query, bindings, changed, options)` | A `DomqlWatch<T>` | `query.watch` |
| `owner.Subscribe(query, bindings, handler, options)`, and `Subscribe<T, TAnswer>` for a source that declares `answers` | A `DomqlSubscription<T>` | `query.subscribe` |
| `owner.Run(query, bindings, options)` | A `DomqlExecution` | `query.run` |
| `owner.ExecuteAsync(query, bindings, cancellationToken)` | Its result | `query.executeAsync` |
| `owner.EvaluateAsync(query, bindings, cancellationToken)` | Its result | `query.evaluateAsync` |
| `owner.LoadModulesAsync(modules, cancellationToken)`, the modules' names or a query whose imports name them | Completes once each is loaded | `domql.loadModulesAsync` |
| `owner.DisposeAsync()` | — | Ends every operation the owner started, in one request |

- **Each starts at once.** An operation starts as its call returns. Its request crosses as the turn that made it ends, with every other request of that turn, in one call.
- **Cancelling** an `ExecuteAsync`, an `EvaluateAsync` or a `LoadModulesAsync` stops the wait alone. The operation has started in the browser.
- **Modules loaded on request.** A query that imports a module the browser loads on request, through a loader registered with `domql.registerModuleLoader`, is refused with `DOMQL3007` until the module is loaded, as [loading a module on request](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/vocabulary.md#extension-modules-loading) sets out. So the query starts once `LoadModulesAsync` has completed: the browser carries out a batch's requests in order as it arrives, and a load completes after them, so a query that crosses in the load's own batch is refused. A module that can't be loaded fails the load with `DOMQL5023`, and one with no loader with `DOMQL4015`.
- **A handle** is a watch, a subscription or an execution. `DisposeAsync()` ends it in the browser and here. A handle whose connection is gone has ended already.

<a id="dotnet-watches"></a>

## Watches

A **`DomqlWatch<T>`** keeps a copy of its query's result, which each delivery brings up to date.

- **Its query** gives an object or a list that is never null, since the browser keeps the result as [live state](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/results.md#live-state). Any other is refused with `DOMQL3001`, which `ReadyAsync()` throws: write `{ count = panel.children.count }` where the count alone is wanted.
- **Its first result** arrives with its request's answer, which `ReadyAsync()` waits for. Where the first evaluation waits for a maintained member, its snapshot is delivered whole once it has one.
- **Each change set** is applied to the copy as it arrives, by DOMQL's rules for [applying change sets](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/results.md#results-change-sets), and the copy is mapped onto `T`. A delivery that overtakes the request's answer waits for it.
- **The browser's next change set** crosses once the batch this one crossed in is answered, by default, after that batch's handlers have completed, so a watch has one delivery in flight. What arises meanwhile is joined, as [pacing](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/connections.md#connections-pacing) sets out. A handler that awaits a dialog holds the next change of a watch whose change shares its batch until it completes.
- **A watch that waits for no acknowledgment,** `WaitForAcknowledgment = false` in its options, has each change cross with the browser task it happened in, joined to none, whatever handler its batch is still running. So a handler that acts on an event by the watch's `Current`, as a press acts on where the focus went, finds every change the watch evaluated before the event, once the watch's request is answered, and under the `immediate` schedule the state as it was then. Each change costs a delivery, as [pacing](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/connections.md#connections-pacing) sets out.
- **`changed`** is called with each result once it is applied, one call at a time, with the latest where several arrived meanwhile. A handler that throws is reported to the connection's logger, and the copy stands.
- **`Current`**, **`HasCurrent`**, **`Status`** and **`Error`** read the copy: `Pending`, `Ready`, `Failed` or `Disposed`. A failed evaluation, or a result `T` can't hold, sets `Error` and `Failed`. The current result stands until the next result applied.
- **`UpdateAsync(bindings)`** watches with other bindings. Its next result is the first of the new ones, and a delivery made with the old ones is dropped by its generation.
- **`RefreshAsync(options)`** has the watch deliver its snapshot whole. Where its `DomqlRefreshOptions` set `Resample`, every maintained observation the watch's last evaluation read first takes a new sample, and the watch evaluates once each has arrived, as [a refresh that resamples](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/watches.md#watching-resampling) does: an intersection watched after a load reads where the load left its element.
- **An uncertain copy.** A change set that doesn't apply to the copy fails with `DOMQL5029`. The watch asks for its snapshot whole, and skips change sets until it arrives.

<a id="dotnet-subscriptions"></a>

## Subscriptions and executions

- **A `DomqlSubscription<T>`** hands each event to its handler as it is taken, mapped onto `T`, in the order the browser heard them. An event never waits for a watch's acknowledgment, nor for a handler; a batch that crossed before it as a stream is read first.
- **Deliveries are taken in the order they crossed,** across batches, a batch that crosses as a stream read before any batch after it is taken. Each is taken at its place: a watch's change applied, its `changed` called as [watches](#dotnet-watches) set out, an execution's or an evaluation's value settled, an event's handler started. None waits for a handler to complete, so a handler finds every delivery before its event applied, and none after it, until it first awaits. A watch whose request is still unanswered applies its deliveries once its answer arrives, as [its first result](#dotnet-watches) sets out, so its changes reach a handler once it has answered. A batch is acknowledged once its handlers have completed, and an event for a handle that ended before its place goes no further.
- **The event's acknowledgment** in the browser settles once the handler completes. A handler of `Subscribe<T, TAnswer>` answers the event, and its answer answers the event source, as [answers](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/behaviors.md#behaviors-answers) set out.
- **`UpdateAsync(bindings)`** subscribes with other bindings. An event of the old ones that arrives after it is dropped.
- **Reactions.** `DomqlSubscribeOptions.Reactions` lists `DomqlReaction`s, each a query ending in a once execution and its bindings. The browser carries them out in their order as it hears each event, inside the event's delivery and before .NET hears the event, each with the event's projected value bound as `event`, as [reactions](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/events.md#events-reactions) set out. So each has the user's activation, as writing the clipboard or sharing needs. Their results stay in the browser: DOMQL's connection delivers the event alone. A watch evaluates what a reaction changed after the event's delivery, so its change crosses after the event, and the handler finds the watch's state from before its reactions. A reaction that is no once execution refuses the subscription with `DOMQL2015`, and reactions given with a `Throttle` with `DOMQL2018`.
- **A `DomqlExecution`** runs until it, or its owner, is disposed. `UpdateAsync(bindings)` updates it in place, and a refusal fails the task and leaves it running as it was.
- **`Failed`**, in each handle's options, hears each failure an operation reports. The connection's logger hears those no `Failed` is given for.

<a id="dotnet-crossings"></a>

## Crossings

| What a .NET application does | Calls between .NET and the browser |
| --- | --- |
| Starts any number of operations in one turn | 1, its answers holding each watch's first result |
| A watch's change | 1, the deliveries of one browser task together |
| A change of a watch that waits for no acknowledgment | 1 for each browser task with a change, each change a delivery of its own, with the other deliveries of its task |
| A subscription's event | 1, with the other deliveries of its task |
| An execution that settles in its request's task | 1 |
| Ends every operation of an owner | 1 |
| Refreshes every watch, once the connection to the browser resumes | 1, and 1 for the snapshots |

<a id="dotnet-failures"></a>

## Failures

A **`DomqlException`** carries a failure's `Code`, its `Kind` and its `Location`, as DOMQL or Nexo reported it in the browser. `DomqlLocation` gives its `Node`, the JSON Pointer of the definition's node, its `Line`, `Column` and `Offset` in the text, the `Binding` it concerns, and the `Module`, `Type`, `Declaration` and `DeclarationKey` of a module's failure.

- **A refused request** fails its operation: a watch's `ReadyAsync`, an execution's task, a handle's `Failed`.
- **A batch that can't cross** fails each request it carried with `DOMQL5030`, the runtime's failure its inner exception. So do answers that can't be read, as answers past `MaximumDeliverySize` can't.
- **A batch of deliveries that can't be read** is logged, every watch's copy skips change sets until its snapshot whole arrives, and every watch delivers it, once: a batch that can't be read while that refresh is under way, as a snapshot past `MaximumDeliverySize` is, refreshes nothing more until a batch is read. A handler's failure stays its own: the batch is acknowledged, and the deliveries after it are applied.
- **A refused update** fails its handle, which ends in the browser too. So does a request whose batch could not cross, or whose answer could not be read, since the browser may have run it before its answer was lost.
- **DOMQL.NET's own codes:** `DOMQL5028`, a result its type can't hold; `DOMQL5029`, a change set that doesn't apply to the copy; and `DOMQL5030`, a batch that could not cross or be read. DOMQL's [errors](https://github.com/FormaUI/DOMQL/blob/v1.0.0-preview.5/spec/errors.md) reserve them for DOMQL.NET.
