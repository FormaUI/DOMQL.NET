# Status

**DOMQL.NET is in its first preview, `1.0.0-preview.1`, unreleased.** It implements [its specification](../spec/README.md) on DOMQL's connection, which DOMQL `1.0.0-preview.4` introduces.

| Feature | Contract | State |
| --- | --- | --- |
| One connection for each browser runtime, `AddDomql`, each turn's requests in one call | [The connection](../spec/README.md#dotnet-connection) | Implemented |
| Queries mapped onto types: source-generated, by reflection, or as JSON | [Queries and their results](../spec/README.md#dotnet-queries) | Implemented |
| Owners, whose disposal ends every operation they started in one request | [Owners and operations](../spec/README.md#dotnet-operations) | Implemented |
| Watches keeping a copy by change sets, one delivery in flight | [Watches](../spec/README.md#dotnet-watches) | Implemented |
| Subscriptions whose handlers answer their events, and executions | [Subscriptions and executions](../spec/README.md#dotnet-subscriptions) | Implemented |
| Failures with their code, kind and location | [Failures](../spec/README.md#dotnet-failures) | Implemented |

<a id="remaining"></a>

## Remaining

| Work | Waits for |
| --- | --- |
| The package's dependency on `formaui-net.DOMQL`, which serves the bundle the browser module imports; until then an application references both | DOMQL's release `1.0.0-preview.4` |
| CI, checking DOMQL out at the release the dependency names; and the release and promotion workflows, as DOMQL's | DOMQL's release `1.0.0-preview.4` |
| A test that drives DOMQL.NET through a real browser and a .NET host, as DOMQL's full gate drives its packages | — |
| The first release, `1.0.0-preview.1`, by [FormaUI Versioning](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/releases.md) | The rest |
