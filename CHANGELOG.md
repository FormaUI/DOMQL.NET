# Changelog

Each release of DOMQL.NET's package, `formaui-net.DOMQL.NET`, newest first, with the DOMQL release it builds against and what changed.

- **An entry is dated when its release is cut,** and reads *Unreleased* until then.
- **A change a caller can notice** is listed in the newest entry while it is unreleased.

<a id="v1-0-0-preview-1"></a>

## `1.0.0-preview.1`

*Unreleased · DOMQL `1.0.0-preview.4`*

- The first preview: DOMQL from a .NET application, over DOMQL's connection. `services.AddDomql()` registers a `DomqlConnection` for each browser runtime. Owners end every operation they started in one call. Watches keep a copy of their result by change sets, mapped onto a type. Subscriptions hand each event to a handler that may answer it, and executions run once or continuously. The operations one turn starts cross in one call.
- A watch whose options set `WaitForAcknowledgment = false` has each change cross with the browser task it happened in, in order with the events after it, as DOMQL `1.0.0-preview.5`'s connection carries it.
- Deliveries are taken in the order they crossed, a batch that crosses as a stream read before any after it is taken. Each is taken at its place, a watch's change applied and an event's handler started, and none waits for a handler to complete, so a handler finds the state before its event, and a handler that awaits a dialog holds no change that crossed after it.
- The package serves its browser module at `_content/domql.net/domql.dotnet.js`, beside DOMQL's bundle, and depends on `formaui-net.DOMQL` `1.0.0-preview.4`, which serves that bundle, and on Microsoft.JSInterop.
