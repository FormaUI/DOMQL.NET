# DOMQL.NET

DOMQL.NET runs [DOMQL](https://github.com/FormaUI/DOMQL) queries from a .NET application. It watches the DOM, subscribes to its events and carries out executions in the browser, and keeps a typed copy of each result in .NET. It is published by FormaUI, beside DOMQL and Forma.

> **Preview.** DOMQL.NET `1.0.0-preview.2` is a preview, published to NuGet. It runs over DOMQL's connection, and its package depends on DOMQL's release `1.0.0-preview.5`. [The catalog](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/docs/catalog.md) says what is implemented, and [the roadmap](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/docs/roadmap.md) what remains.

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

## Install

```sh
dotnet add package formaui-net.DOMQL.NET --prerelease
```

It brings DOMQL's package, `formaui-net.DOMQL`, whose bundle it serves beside its own browser module. A page needs no script of its own: `AddDomql` registers the connection, and its first request imports the module.

## Documents

| Document | What it holds |
| --- | --- |
| [Specification](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/spec/README.md) | DOMQL.NET's API: its connection, queries and their types, owners, watches, subscriptions, executions, crossings and failures |
| [Design](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/docs/accepted/domql-net-design.md) | How DOMQL.NET is built |
| [Roadmap](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/docs/roadmap.md) | Where DOMQL.NET stands, and what comes next |
| [Catalog](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/docs/catalog.md) | What is implemented, each feature with the part of the specification that states it |
| [Changelog](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/CHANGELOG.md) | Each release of the package |
| [Decisions](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/DECISIONS.md) | Each decision, with who took it, why and what was declined |
| [Requests](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/REQUESTS.md) | The requests DOMQL.NET files with another project or answers for one |
| [Contributing](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/CONTRIBUTING.md) | Building and testing DOMQL.NET |

## Build and try it

DOMQL.NET builds and tests against a DOMQL checkout beside it, as [contributing](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/CONTRIBUTING.md) sets out:

```powershell
git clone https://github.com/FormaUI/DOMQL.git formaui-net.DOMQL
git clone https://github.com/FormaUI/DOMQL.NET.git formaui-net.DOMQL.NET
cd formaui-net.DOMQL.NET
./build.ps1
```

## License

Apache License 2.0. See [LICENSE](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/LICENSE) and [NOTICE](https://github.com/FormaUI/DOMQL.NET/blob/v1.0.0-preview.2/NOTICE).
