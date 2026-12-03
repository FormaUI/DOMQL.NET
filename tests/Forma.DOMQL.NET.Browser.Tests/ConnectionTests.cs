namespace Domql.Browser.Tests;

using Microsoft.Playwright;

using Xunit;

using static Microsoft.Playwright.Assertions;

/// <summary>
/// DOMQL.NET through a real browser and a server's transport: each check opens the host's page, a circuit of its own, waits until the page has started every operation, then drives the browser as a
/// reader does and reads what .NET heard.
/// </summary>
public sealed class ConnectionTests(BrowserHost host) : IClassFixture<BrowserHost>
{
    /// <summary>What .NET hears, in order, as a press comes while a handler before it awaits a dialog.</summary>
    private static readonly string[] HeardWhileTheDialogWaits = ["panel 1 40000", "ready 1 40000", "evaluated 40000", "started", "press sees focus False", "dialog closed"];

    [Fact]
    public async Task Should_answer_a_first_snapshot_past_the_server_s_message_limit_and_deliver_a_change_past_it()
    {
        var page = await OpenAsync();

        await Expect(Heard(page, "ready 1 40000")).ToBeVisibleAsync();
        await Expect(Heard(page, "evaluated 40000")).ToBeVisibleAsync();

        await page.EvaluateAsync("""() => document.getElementById('panel').setAttribute('data-label', 'b'.repeat(50000))""");

        await Expect(Heard(page, "panel 1 50000")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Should_hand_a_press_the_focus_a_watch_that_waits_for_no_acknowledgment_saw_move_before_it()
    {
        var page = await OpenAsync();

        // Focused, then pressed at once: the press takes the focus from the field as the button goes down, before the click .NET hears.
        await page.FocusAsync("#field");
        await page.ClickAsync("#press");

        await Expect(Heard(page, "press sees focus False")).ToBeVisibleAsync();

        // A press that keeps the focus where it is finds it in the field.
        await page.FocusAsync("#field");
        await page.ClickAsync("#keep");

        await Expect(Heard(page, "keep sees focus True")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Should_hand_a_press_the_focus_it_moved_while_a_handler_before_it_awaits_a_dialog()
    {
        var page = await OpenAsync();

        // The dialog's press focuses the field as it is heard, and its handler holds the batch that focus change crossed in until the dialog closes.
        await page.ClickAsync("#dialog");
        await Expect(page.Locator("#field")).ToBeFocusedAsync();

        // Pressed meanwhile, the press takes the focus from the field as the button goes down; a watch that waited for the dialog's batch would hand it the focus still in the field.
        await page.ClickAsync("#press");

        await Expect(Heard(page, "press sees focus False")).ToBeVisibleAsync();

        await page.ClickAsync("#close");

        await Expect(page.Locator("#heard li")).ToHaveTextAsync(HeardWhileTheDialogWaits);
    }

    [Fact]
    public async Task Should_carry_out_a_reaction_inside_the_press_dotnet_hears()
    {
        var page = await OpenAsync();

        await page.ClickAsync("#react");

        await Expect(Heard(page, "react heard")).ToBeVisibleAsync();
        await Expect(page.Locator("#field")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Should_answer_the_event_source_of_a_module_loaded_on_request()
    {
        var page = await OpenAsync();

        await page.ClickAsync("#ask");
        await Expect(page.Locator("#ask")).ToHaveAttributeAsync("data-answer", "answered 1");

        await page.ClickAsync("#ask");
        await Expect(page.Locator("#ask")).ToHaveAttributeAsync("data-answer", "answered 2");
    }

    [Fact]
    public async Task Should_end_every_operation_of_an_owner_in_the_browser_as_it_is_disposed()
    {
        var page = await OpenAsync();

        await Expect(page.Locator("#panel")).ToHaveClassAsync("watched");

        await page.ClickAsync("#release");

        await Expect(Heard(page, "released")).ToBeVisibleAsync();
        await Expect(page.Locator("#panel")).Not.ToHaveClassAsync("watched");
    }

    /// <summary>A page of the host, once it has started every operation.</summary>
    private async Task<IPage> OpenAsync()
    {
        var page = await host.Browser.NewPageAsync();

        page.PageError += (_, error) => Console.Error.WriteLine($"page: {error}");
        await page.GotoAsync(host.Address.ToString());
        await Expect(Heard(page, "started")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

        return page;
    }

    /// <summary>The line of what .NET heard that reads exactly as given.</summary>
    private static ILocator Heard(IPage page, string line) => page.Locator("#heard li").GetByText(line, new LocatorGetByTextOptions { Exact = true });
}
