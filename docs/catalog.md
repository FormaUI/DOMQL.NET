# DOMQL.NET catalog

[Roadmap](roadmap.md) · [Specification](../spec/README.md) · [Design](accepted/domql-net-design.md)

What DOMQL.NET implements: each feature, the part of [its specification](../spec/README.md) that states it, and its state. DOMQL.NET implements its specification on DOMQL's connection, which DOMQL `1.0.0-preview.4` introduced. Its package depends on DOMQL's, `formaui-net.DOMQL`, from `1.0.0-preview.5`, whose connection carries a watch that waits for no acknowledgment, and CI runs its gate against a DOMQL checkout at that release's tag. What remains is in [the roadmap](roadmap.md#progress).

## The connection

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
