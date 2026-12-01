# Changelog

Each release of DOMQL.NET's package, `formaui-net.DOMQL.NET`, newest first, with the DOMQL release it builds against and what changed.

- **An entry is dated when its release is cut,** and reads *Unreleased* until then.
- **A change a caller can notice** is listed in the newest entry while it is unreleased.

<a id="v1-0-0-preview-1"></a>

## `1.0.0-preview.1`

*Unreleased · DOMQL `1.0.0-preview.4`*

- The first preview: DOMQL from a .NET application, over DOMQL's connection. `services.AddDomql()` registers a `DomqlConnection` for each browser runtime. Owners end every operation they started in one call. Watches keep a copy of their result by change sets, mapped onto a type. Subscriptions hand each event to a handler that may answer it, and executions run once or continuously. The operations one turn starts cross in one call.
- The package serves its browser module at `_content/domql.net/domql.dotnet.js`, beside DOMQL's bundle, and depends on `formaui-net.DOMQL` `1.0.0-preview.4`, which serves that bundle, and on Microsoft.JSInterop.
