namespace Domql.Browser.Host.Components;

using Microsoft.AspNetCore.Components;

/// <summary>
/// The page the browser checks drive: it watches a panel whose label is past a server's message limit, and a field's focus without waiting for acknowledgments; hears presses, one that moves the focus,
/// one that keeps it, and one reacting by focusing the field; loads a module and answers its event source; evaluates; runs an owned class; and lists each thing .NET heard, in order.
/// </summary>
public sealed partial class Checks : ComponentBase, IAsyncDisposable
{
    /// <summary>A label past the 32 KB a server's transport reads of one message by default, so the watch's first snapshot crosses as a stream.</summary>
    private static readonly string InitialLabel = new('a', 40_000);

    private static readonly DomqlQuery<PanelState> PanelQuery = DomqlQuery.Create<PanelState>("""{ count = panel.children.count, label = panel["data-label"] }""");
    private static readonly DomqlQuery<FocusState> FocusQuery = DomqlQuery.Create<FocusState>("{ hasFocus = field.focusWithin }");
    private static readonly DomqlQuery<Press> PressQuery = DomqlQuery.Create<Press>("""button.on("click") { kind = "click" }""");
    private static readonly DomqlQuery<int> AskQuery = DomqlQuery.Create<int>("import Desk\nbutton:asks()");
    private static readonly DomqlQuery FocusFieldQuery = DomqlQuery.Create("field.focus()");
    private static readonly DomqlQuery OwnClassQuery = DomqlQuery.Create("""panel.ownClass({ name = "watched" })""");

    private readonly List<string> _heard = [];
    private readonly TaskCompletionSource _dialogClosed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private ElementReference _panel;
    private ElementReference _field;
    private ElementReference _press;
    private ElementReference _keep;
    private ElementReference _react;
    private ElementReference _dialog;
    private ElementReference _ask;
    private DomqlOwner? _owner;

    [Inject]
    private DomqlConnection Connection { get; set; } = default!;

    /// <summary>A panel's children and label.</summary>
    public sealed record PanelState(int Count, string Label);

    /// <summary>Whether a field holds the focus.</summary>
    public sealed record FocusState(bool HasFocus);

    /// <summary>A press of a button.</summary>
    public sealed record Press(string Kind);

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _owner?.DisposeAsync() ?? ValueTask.CompletedTask;

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        var owner = Connection.CreateOwner("checks");

        _owner = owner;

        var panel = owner.Watch(PanelQuery, Bind("panel", _panel), state => HearAsync($"panel {state.Count} {state.Label.Length}"));
        var first = await panel.ReadyAsync().ConfigureAwait(true);

        await HearAsync($"ready {first.Count} {first.Label.Length}").ConfigureAwait(true);

        var focus = owner.Watch(FocusQuery, Bind("field", _field), options: new DomqlWatchOptions { Schedule = "immediate", WaitForAcknowledgment = false });

        await focus.ReadyAsync().ConfigureAwait(true);

        owner.Subscribe(PressQuery, Bind("button", _press), (Press _) => HearAsync($"press sees focus {focus.Current?.HasFocus}"));
        owner.Subscribe(PressQuery, Bind("button", _keep), (Press _) => HearAsync($"keep sees focus {focus.Current?.HasFocus}"));
        owner.Subscribe(
            PressQuery,
            Bind("button", _react),
            (Press _) => HearAsync("react heard"),
            new DomqlSubscribeOptions { Reactions = [new DomqlReaction(FocusFieldQuery, Bind("field", _field))] });

        // A press whose handler awaits as a dialog does, holding its batch, which the focus its reaction moved shares, unanswered until the dialog closes.
        owner.Subscribe(
            PressQuery,
            Bind("button", _dialog),
            async (Press _) =>
            {
                await _dialogClosed.Task.ConfigureAwait(true);
                await HearAsync("dialog closed").ConfigureAwait(true);
            },
            new DomqlSubscribeOptions { Reactions = [new DomqlReaction(FocusFieldQuery, Bind("field", _field))] });

        await owner.LoadModulesAsync(AskQuery).ConfigureAwait(true);
        owner.Subscribe(AskQuery, Bind("button", _ask), asked => Task.FromResult($"answered {asked}"));

        var evaluated = await owner.EvaluateAsync(PanelQuery, Bind("panel", _panel)).ConfigureAwait(true);

        await HearAsync($"evaluated {evaluated.Label.Length}").ConfigureAwait(true);

        owner.Run(OwnClassQuery, Bind("panel", _panel));
        await HearAsync("started").ConfigureAwait(true);
    }

    private void CloseDialog() => _dialogClosed.TrySetResult();

    private async Task ReleaseAsync()
    {
        if (_owner is { } owner)
        {
            _owner = null;
            await owner.DisposeAsync().ConfigureAwait(true);
            await HearAsync("released").ConfigureAwait(true);
        }
    }

    /// <summary>Lists a line of what .NET heard, and renders it.</summary>
    private Task HearAsync(string line)
    {
        _heard.Add(line);
        StateHasChanged();

        return Task.CompletedTask;
    }

    private static Dictionary<string, object?> Bind(string name, ElementReference element) => new() { [name] = element };
}
