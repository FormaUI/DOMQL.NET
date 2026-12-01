# DOMQL.NET

DOMQL.NET runs [DOMQL](https://github.com/FormaUI/DOMQL) queries from a .NET application. It watches the DOM, subscribes to its events and carries out executions in the browser, and keeps a typed copy of each result in .NET. It is published by FormaUI, beside DOMQL and Forma.

> **Preview, unreleased.** DOMQL.NET's first preview, `1.0.0-preview.1`, runs over the connection DOMQL's release `1.0.0-preview.4` brings, which its package depends on. See [the status](docs/features-status.md).

```csharp
builder.Services.AddDomql();
```

```csharp
public sealed record PanelState(double? Width, bool HasFocus);

static readonly DomqlQuery<PanelState> Panel = DomqlQuery.Create<PanelState>("panel { width = it.layoutSize?.inline, hasFocus = it.focusWithin }");

DomqlOwner owner = connection.CreateOwner();
DomqlWatch<PanelState> watch = owner.Watch(Panel, new Dictionary<string, object?> { ["panel"] = panelElement }, state => RenderAsync(state));

PanelState first = await watch.ReadyAsync(); // Arrives with the watch's own request.

await owner.DisposeAsync(); // Ends every operation the owner started, in one call.
```

- **One call for one turn.** Every operation your code starts before it yields crosses to the browser in one call, and its answer brings back each watch's first result.
- **A watch keeps a copy.** Each change arrives as a change set, applied to the watch's copy before the browser sends the next.
- **Events arrive as they happen,** and a subscription's handler can answer one.

## Documents

| Document | What it holds |
| --- | --- |
| [Specification](spec/README.md) | DOMQL.NET's API: its connection, queries and their types, owners, watches, subscriptions, executions, crossings and failures |
| [Design](docs/design.md) | How DOMQL.NET is built |
| [Status](docs/features-status.md) | What is implemented, and what remains |
| [Decisions](docs/decisions.md) | Each decision, with why and what was declined |
| [Changelog](CHANGELOG.md) | Each release of the package |
| [Contributing](CONTRIBUTING.md) | Building and testing DOMQL.NET |

## Build and try it

DOMQL.NET builds and tests against a DOMQL checkout beside it, as [contributing](CONTRIBUTING.md) sets out:

```powershell
git clone https://github.com/FormaUI/DOMQL.git formaui-net.DOMQL
git clone https://github.com/FormaUI/DOMQL.NET.git formaui-net.DOMQL.NET
cd formaui-net.DOMQL.NET
./build.ps1
```

## License

Apache License 2.0. See [LICENSE](LICENSE) and [NOTICE](NOTICE).
