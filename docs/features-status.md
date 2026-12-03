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
| A test that drives DOMQL.NET through a real browser and a .NET host, as DOMQL's full gate drives its packages | — |
| A reaction's result reaching the subscription's handler beside its event, each mapped onto a type the host names | DOMQL's connection, which delivers a subscription's event alone, leaving each reaction's result in the browser |
| A watch's `reportOn`, the parts of its result whose change alone has a snapshot reported, which DOMQL's connection takes among a watch's options | A type for a path into a result, its field names and list indices |
