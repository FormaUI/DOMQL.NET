# Status

**DOMQL.NET is in its first preview, `1.0.0-preview.1`, unreleased.** It implements [its specification](../spec/README.md) on DOMQL's connection, which DOMQL `1.0.0-preview.4` introduces. Its package depends on DOMQL's, `formaui-net.DOMQL`, from that release, and CI runs its gate against a DOMQL checkout at that release's tag.

| Feature | Contract | State |
| --- | --- | --- |
| One connection for each browser runtime, `AddDomql`, each turn's requests in one call | [The connection](../spec/README.md#dotnet-connection) | Implemented |
| Queries mapped onto types: source-generated, by reflection, or as JSON | [Queries and their results](../spec/README.md#dotnet-queries) | Implemented |
| Owners, whose disposal ends every operation they started in one request | [Owners and operations](../spec/README.md#dotnet-operations) | Implemented |
| Watches keeping a copy by change sets, one delivery in flight unless they wait for no acknowledgment | [Watches](../spec/README.md#dotnet-watches) | Implemented |
| Watches that wait for no acknowledgment, each change crossing in order with the events after it | [Watches](../spec/README.md#dotnet-watches) | Implemented; DOMQL's connection carries it from DOMQL `1.0.0-preview.5`, unreleased |
| Deliveries taken in the order they crossed, a streamed batch among them, none waiting for a handler | [Subscriptions and executions](../spec/README.md#dotnet-subscriptions) | Implemented |
| Subscriptions whose handlers answer their events, and executions | [Subscriptions and executions](../spec/README.md#dotnet-subscriptions) | Implemented |
| Failures with their code, kind and location | [Failures](../spec/README.md#dotnet-failures) | Implemented |

<a id="remaining"></a>

## Remaining

| Work | Waits for |
| --- | --- |
| The release and promotion workflows, as DOMQL's, and the repository's rules for `main` | The owner's go, as they publish to nuget.org and change the repository's settings |
| A test that drives DOMQL.NET through a real browser and a .NET host, as DOMQL's full gate drives its packages | — |
| The package's dependency on DOMQL `1.0.0-preview.5`, whose connection carries a watch that waits for no acknowledgment, CI's DOMQL checkout at its tag, and the links to DOMQL's records at it | DOMQL's release of `1.0.0-preview.5` |
| The first release, `1.0.0-preview.1`, by [FormaUI Versioning](https://github.com/FormaUI/Versioning/blob/v1.0.0-preview.1/docs/releases.md) | The rest |
