namespace Domql.Tests;

using System.Text.Json;
using System.Text.Json.Nodes;

using Xunit;

public sealed class DomqlConnectionTests : IAsyncDisposable
{
    private readonly TestDispatcher _dispatcher = new();
    private readonly FakeBrowser _browser = new();
    private readonly DomqlConnection _connection;
    private readonly DomqlOwner _owner;

    public DomqlConnectionTests()
    {
        _connection = new DomqlConnection(_browser);
        _owner = _connection.CreateOwner("panel");
    }

    public sealed record Counted(int Count);

    private static readonly DomqlQuery<Counted> CountQuery = DomqlQuery.Create<Counted>("{ count = panel.children.count }");

    public async ValueTask DisposeAsync()
    {
        // The connection first, so the owner's release has no request left to wait on.
        await _connection.DisposeAsync();
        await _owner.DisposeAsync();
        _dispatcher.Dispose();
    }

    [Fact]
    public Task Should_carry_the_requests_of_one_turn_as_one_call_its_query_text_crossing_once() => _dispatcher.RunAsync(async () =>
    {
        _ = _owner.Watch(CountQuery, Bindings("first"));
        _ = _owner.Watch(CountQuery, Bindings("second"));
        _ = _owner.Watch(DomqlQuery.Create<Counted>("panel { count = it.children.count }"), Bindings("third"));

        var batch = await _browser.NextBatchAsync();

        Assert.Equal(["./_content/domql.net/domql.dotnet.js"], _browser.Imports);
        Assert.Equal(3, batch.Requests.Count);
        Assert.Equal("""{"key":1,"text":"{ count = panel.children.count }"}""", batch.Requests[0]!["query"]!.ToJsonString());
        Assert.Equal("1", batch.Requests[1]!["query"]!.ToJsonString());
        Assert.Equal("""{"key":2,"text":"panel { count = it.children.count }"}""", batch.Requests[2]!["query"]!.ToJsonString());
        Assert.Equal(["watch", "watch", "watch"], batch.Requests.Select(request => (string)request!["request"]!));
        Assert.Equal(["panel", "panel", "panel"], batch.Requests.Select(request => (string)request!["owner"]!));
        Assert.Equal(["first", "second", "third"], batch.Requests.Select(request => (string)request!["bindings"]!["panel"]!));
        Assert.False(_browser.HasBatch);
    });

    [Fact]
    public Task Should_name_a_query_by_its_key_once_the_browser_made_it_and_by_its_text_again_once_it_refused_it() => _dispatcher.RunAsync(async () =>
    {
        var refused = DomqlQuery.Create<int>("panel {");

        var made = _owner.Watch(CountQuery);
        _ = _owner.Watch(refused);
        (await _browser.NextBatchAsync()).Answer("""{"snapshot":{"count":0}}""", """{"error":{"code":"NEXO1051","kind":"syntax","message":"unclosed"}}""");

        // A request made before the answer arrives crosses with the text again, which the browser reads as the query it made; one made after names it by its key.
        await made.ReadyAsync(Token);
        _ = _owner.Watch(CountQuery);
        _ = _owner.Watch(refused);

        var later = await _browser.NextBatchAsync();

        Assert.Equal("1", later.Requests[0]!["query"]!.ToJsonString());
        Assert.Equal("""{"key":2,"text":"panel {"}""", later.Requests[1]!["query"]!.ToJsonString());
    });

    [Fact]
    public Task Should_answer_a_watch_with_its_first_snapshot_and_apply_each_change_set_its_handler_hearing_each_result() => _dispatcher.RunAsync(async () =>
    {
        var heard = new List<int>();
        var watch = _owner.Watch(CountQuery, Bindings("panel"), counted =>
        {
            heard.Add(counted.Count);

            return Task.CompletedTask;
        });
        var batch = await _browser.NextBatchAsync();

        batch.Answer("""{"snapshot":{"count":2}}""");

        Assert.Equal(new Counted(2), await watch.ReadyAsync(Token));

        var id = (long)batch.Requests[0]!["handle"]!;

        await _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"changes":[{"op":"replace","path":"/count","value":3}]}]""");

        Assert.Equal(new Counted(3), watch.Current);
        Assert.Equal(DomqlWatchStatus.Ready, watch.Status);
        await WaitUntilAsync(() => heard.Count == 2);
        Assert.Equal([2, 3], heard);
    });

    [Fact]
    public Task Should_hold_a_delivery_that_overtakes_its_request_s_answer_and_apply_it_after_the_answer() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        await _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"changes":[{"op":"replace","path":"/count","value":5}]}]""");

        Assert.False(watch.HasCurrent);

        batch.Answer("""{"snapshot":{"count":4}}""");
        await watch.ReadyAsync(Token);

        Assert.Equal(new Counted(5), watch.Current);
    });

    [Fact]
    public Task Should_watch_with_new_bindings_dropping_what_the_old_ones_delivered() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery, Bindings("old"));
        var first = await _browser.NextBatchAsync();
        var id = (long)first.Requests[0]!["handle"]!;

        first.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);

        var updated = watch.UpdateAsync(new Dictionary<string, object?> { ["panel"] = "new" });
        var update = await _browser.NextBatchAsync();

        Assert.Equal("""{"request":"update","handle":1,"owner":"panel","generation":1,"bindings":{"panel":"new"}}""".Replace("\"handle\":1", $"\"handle\":{id}", StringComparison.Ordinal), update.Requests[0]!.ToJsonString());

        update.Answer("""{"snapshot":{"count":7}}""");
        await updated;
        await _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"changes":[{"op":"replace","path":"/count","value":2}]}]""");

        Assert.Equal(new Counted(7), watch.Current);
    });

    [Fact]
    public Task Should_ask_for_the_snapshot_whole_where_a_change_set_does_not_apply_and_skip_change_sets_until_it_arrives() => _dispatcher.RunAsync(async () =>
    {
        var failures = new List<string>();
        var watch = _owner.Watch(CountQuery, options: new DomqlWatchOptions { Failed = error => { failures.Add(error.Code); return Task.CompletedTask; } });
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);
        await _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"changes":[{"op":"replace","path":"/missing","value":2}]}]""");

        var refresh = await _browser.NextBatchAsync();

        Assert.Equal("refresh", (string)refresh.Requests[0]!["request"]!);
        Assert.Equal(["DOMQL5029"], failures);
        Assert.Equal(DomqlWatchStatus.Failed, watch.Status);

        await _browser.DeliverAsync($$$"""[{"handle":{{{id}}},"generation":0,"changes":[{"op":"replace","path":"/count","value":9}]},{"handle":{{{id}}},"generation":0,"snapshot":{"count":3}}]""");

        Assert.Equal(new Counted(3), watch.Current);
        Assert.Equal(DomqlWatchStatus.Ready, watch.Status);
    });

    [Fact]
    public Task Should_refresh_a_watch_asking_for_new_samples_first_where_its_options_say_so() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);

        var plain = watch.RefreshAsync();
        var refresh = await _browser.NextBatchAsync();

        Assert.Equal($$"""[{"request":"refresh","handle":{{id}},"owner":"panel","generation":0}]""", refresh.Requests.ToJsonString());

        refresh.Answer("{}");
        await plain;

        var resampled = watch.RefreshAsync(new DomqlRefreshOptions { Resample = true });
        var resampling = await _browser.NextBatchAsync();

        Assert.Equal($$"""[{"request":"refresh","handle":{{id}},"owner":"panel","generation":0,"resample":true}]""", resampling.Requests.ToJsonString());

        resampling.Answer("{}");
        await resampled;
        await _browser.DeliverAsync($$$"""[{"handle":{{{id}}},"generation":0,"snapshot":{"count":4}}]""");

        Assert.Equal(new Counted(4), watch.Current);
    });

    [Fact]
    public Task Should_fail_a_refused_watch_with_the_browser_s_code_kind_and_location() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);

        (await _browser.NextBatchAsync()).Answer("""{"error":{"code":"DOMQL3003","kind":"validation","message":"partly observable","location":{"pointer":"/expression","line":1,"column":3,"offset":2,"binding":"panel"}}}""");

        var error = await Assert.ThrowsAsync<DomqlException>(() => watch.ReadyAsync(Token));

        Assert.Equal(("DOMQL3003", "validation", "partly observable"), (error.Code, error.Kind, error.Message));
        Assert.Equal(new DomqlLocation("/expression", 1, 3, 2, "panel", null, null, null, null), error.Location);
        Assert.True(watch.IsDisposed);
    });

    [Fact]
    public Task Should_answer_an_event_with_its_handler_s_answer_once_the_handler_completes() => _dispatcher.RunAsync(async () =>
    {
        var events = new List<string>();
        var subscription = _owner.Subscribe(DomqlQuery.Create<string>("import Culture\nDomql.document:destinations()"), null, async (string destination) =>
        {
            events.Add(destination);
            await Task.Yield();

            return $"/{destination}/";
        });
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("{}");

        var answers = await _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"event":"fr"},{"handle":{{id}},"generation":0,"event":"de"},{"handle":999,"event":"nobody"}]""");

        Assert.Equal(["fr", "de"], events);
        Assert.Equal("""["/fr/","/de/",null]""", answers.ToJsonString());
        Assert.False(subscription.IsDisposed);
    });

    [Fact]
    public Task Should_give_a_subscription_its_reactions_each_query_crossing_once_before_the_subscription_s_own() => _dispatcher.RunAsync(async () =>
    {
        var copy = DomqlQuery.Create("Domql.window.writeToClipboard(event.text)");
        var select = DomqlQuery.Create("field.select()");
        var presses = DomqlQuery.Create<string>("panel:presses()");
        var options = new DomqlSubscribeOptions { Reactions = [new DomqlReaction(copy), new DomqlReaction(select, new Dictionary<string, object?> { ["field"] = "title" })] };

        _ = _owner.Subscribe(presses, Bindings("panel"), (string _) => Task.CompletedTask, options);

        // An execution in the same batch, whose result settles once the batch's answers are taken.
        var answered = _owner.ExecuteAsync(DomqlQuery.Create<bool>("field.focus()"), cancellationToken: Token);
        var batch = await _browser.NextBatchAsync();

        Assert.Equal(
            """{"request":"subscribe","handle":1,"owner":"panel","generation":0,"bindings":{"panel":"panel","field":"panel"},"options":{"reactions":[{"query":{"key":2,"text":"Domql.window.writeToClipboard(event.text)"}},{"query":{"key":3,"text":"field.select()"},"bindings":{"field":"title"}}]},"query":{"key":1,"text":"panel:presses()"}}"""
                .Replace("\"handle\":1", $"\"handle\":{(long)batch.Requests[0]!["handle"]!}", StringComparison.Ordinal),
            batch.Requests[0]!.ToJsonString());

        batch.Answer("{}", """{"value":true}""");
        await answered;

        // Once the browser made them, a later subscription names each by its key, a throttle beside its reactions.
        _ = _owner.Subscribe(presses, Bindings("panel"), (string _) => Task.CompletedTask, options with { Throttle = TimeSpan.FromMilliseconds(100) });

        var later = await _browser.NextBatchAsync();

        Assert.Equal("""{"throttle":100,"reactions":[{"query":2},{"query":3,"bindings":{"field":"title"}}]}""", later.Requests[0]!["options"]!.ToJsonString());
        Assert.Equal("1", later.Requests[0]!["query"]!.ToJsonString());
    });

    [Fact]
    public Task Should_send_a_refused_subscription_s_reactions_with_their_text_again() => _dispatcher.RunAsync(async () =>
    {
        var options = new DomqlSubscribeOptions { Reactions = [new DomqlReaction(DomqlQuery.Create("Domql.window.writeToClipboard(event.text)"))] };

        _ = _owner.Subscribe(DomqlQuery.Create<string>("panel:presses()"), null, (string _) => Task.CompletedTask, options);

        var answered = _owner.ExecuteAsync(DomqlQuery.Create<bool>("field.focus()"), cancellationToken: Token);

        (await _browser.NextBatchAsync()).Answer("""{"error":{"code":"DOMQL2015","kind":"structure","message":"no once execution"}}""", """{"value":true}""");
        await answered;

        _ = _owner.Subscribe(DomqlQuery.Create<string>("panel:presses()"), null, (string _) => Task.CompletedTask, options);

        var again = await _browser.NextBatchAsync();

        Assert.Equal("""{"reactions":[{"query":{"key":2,"text":"Domql.window.writeToClipboard(event.text)"}}]}""", again.Requests[0]!["options"]!.ToJsonString());
    });

    [Fact]
    public Task Should_ask_for_a_watch_that_waits_for_no_acknowledgment_and_leave_one_that_waits_as_the_browser_paces_it() => _dispatcher.RunAsync(async () =>
    {
        _ = _owner.Watch(CountQuery, Bindings("focus"), options: new DomqlWatchOptions { Schedule = "immediate", WaitForAcknowledgment = false });
        _ = _owner.Watch(CountQuery, Bindings("panel"));

        var batch = await _browser.NextBatchAsync();

        Assert.False((bool)batch.Requests[0]!["waitForAcknowledgment"]!);
        Assert.Equal("""{"schedule":"immediate"}""", batch.Requests[0]!["options"]!.ToJsonString());
        Assert.Null(batch.Requests[1]!["waitForAcknowledgment"]);
    });

    [Fact]
    public Task Should_take_each_delivery_at_its_place_so_a_handler_finds_the_state_before_its_event_and_none_waits_for_another() => _dispatcher.RunAsync(async () =>
    {
        var slow = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var heard = new List<string>();
        var watch = _owner.Watch(CountQuery, Bindings("focus"), options: new DomqlWatchOptions { WaitForAcknowledgment = false });
        DomqlWatch<Counted>? watched = null;
        var subscription = _owner.Subscribe(DomqlQuery.Create<string>("panel:presses()"), null, async (string press) =>
        {
            heard.Add($"{press} sees {watched!.Current!.Count}");

            if (press == "first")
            {
                await slow.Task;
            }

            heard.Add($"{press} done");
        });
        var batch = await _browser.NextBatchAsync();
        var watchId = (long)batch.Requests[0]!["handle"]!;
        var subscriptionId = (long)batch.Requests[1]!["handle"]!;

        watched = watch;
        batch.Answer("""{"snapshot":{"count":1}}""", "{}");
        await watch.ReadyAsync(Token);

        // The first press's handler waits; the press after it starts at its place, before the change after it, and the change applies without waiting for either.
        var first = _browser.DeliverAsync($$"""[{"handle":{{subscriptionId}},"generation":0,"event":"first"},{"handle":{{subscriptionId}},"generation":0,"event":"between"},{"handle":{{watchId}},"generation":0,"changes":[{"op":"replace","path":"/count","value":2}]}]""");

        Assert.Equal(new Counted(2), watch.Current);
        Assert.Equal(["first sees 1", "between sees 1", "between done"], heard);

        var second = _browser.DeliverAsync($$"""[{"handle":{{watchId}},"generation":0,"changes":[{"op":"replace","path":"/count","value":3}]},{"handle":{{subscriptionId}},"generation":0,"event":"second"}]""");

        Assert.Equal("[null,null]", (await second).ToJsonString());
        Assert.Equal(new Counted(3), watch.Current);
        Assert.Equal(["first sees 1", "between sees 1", "between done", "second sees 3", "second done"], heard);
        Assert.False(first.IsCompleted);

        // The first batch is answered once its handlers have completed.
        slow.SetResult();

        Assert.Equal("[null,null,null]", (await first).ToJsonString());
        Assert.Equal("first done", heard[^1]);
        Assert.False(subscription.IsDisposed);
    });

    [Fact]
    public Task Should_take_a_batch_after_one_that_crossed_before_it_as_a_stream_still_being_read() => _dispatcher.RunAsync(async () =>
    {
        var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var watch = _owner.Watch(CountQuery, options: new DomqlWatchOptions { WaitForAcknowledgment = false });
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);

        var streamed = _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"changes":[{"op":"replace","path":"/count","value":2}]}]""", asStream: true, opened.Task);
        var inline = _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"changes":[{"op":"replace","path":"/count","value":3}]}]""");

        Assert.Equal(new Counted(1), watch.Current);
        Assert.False(inline.IsCompleted);

        opened.SetResult();
        await streamed;
        await inline;

        Assert.Equal(new Counted(3), watch.Current);
        Assert.Null(watch.Error);
    });

    [Fact]
    public Task Should_settle_a_result_and_hear_an_execution_s_failure_at_their_place_and_skip_a_handle_a_handler_before_it_ended() => _dispatcher.RunAsync(async () =>
    {
        var slow = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var heard = new List<string>();
        DomqlSubscription<string>? later = null;
        var first = _owner.Subscribe(DomqlQuery.Create<string>("panel:presses()"), null, async (string press) =>
        {
            heard.Add($"{press} starts");
            _ = later!.DisposeAsync().AsTask();
            await slow.Task;
            heard.Add($"{press} ends");
        });

        later = _owner.Subscribe(DomqlQuery.Create<string>("panel:presses()"), null, (string press) =>
        {
            heard.Add($"{press} starts");

            return Task.CompletedTask;
        });

        var execution = _owner.Run(DomqlQuery.Create("""panel.ownClass({ name = "dragging" })"""), Bindings("panel"), new DomqlExecutionOptions { Failed = error => { heard.Add(error.Code); return Task.CompletedTask; } });
        var scrolled = _owner.ExecuteAsync(DomqlQuery.Create<bool>("""panel.scrollTo({ block = 300, behavior = "smooth" })"""), Bindings("panel"), Token);
        var batch = await _browser.NextBatchAsync();
        var firstId = (long)batch.Requests[0]!["handle"]!;
        var laterId = (long)batch.Requests[1]!["handle"]!;
        var executionId = (long)batch.Requests[2]!["handle"]!;
        var scrollingId = (long)batch.Requests[3]!["handle"]!;

        batch.Answer("{}", "{}", "{}", """{"pending":true}""");

        var answered = _browser.DeliverAsync($$"""[{"handle":{{firstId}},"generation":0,"event":"one"},{"handle":{{laterId}},"generation":0,"event":"two"},{"handle":{{executionId}},"generation":0,"error":{"code":"DOMQL5016","kind":"evaluation","message":"gone"} },{"handle":{{scrollingId}},"value":true}]""");

        Assert.True(await scrolled);
        Assert.Equal(["one starts", "DOMQL5016"], heard);

        slow.SetResult();

        Assert.Equal("[null,null,null,null]", (await answered).ToJsonString());
        Assert.Equal(["one starts", "DOMQL5016", "one ends"], heard);
        Assert.True(later.IsDisposed);
        Assert.False(execution.IsDisposed);
    });

    [Fact]
    public Task Should_settle_an_execution_with_its_answer_or_with_its_delivery_where_it_was_pending() => _dispatcher.RunAsync(async () =>
    {
        var focused = _owner.ExecuteAsync(DomqlQuery.Create<bool>("field.focus()"), Bindings("field"), Token);
        var scrolled = _owner.ExecuteAsync(DomqlQuery.Create<bool>("""panel.scrollTo({ block = 300, behavior = "smooth" })"""), Bindings("panel"), Token);
        var batch = await _browser.NextBatchAsync();
        var scrolling = (long)batch.Requests[1]!["handle"]!;

        Assert.Equal(["execute", "execute"], batch.Requests.Select(request => (string)request!["request"]!));

        batch.Answer("""{"value":true}""", """{"pending":true}""");

        Assert.True(await focused);
        Assert.False(scrolled.IsCompleted);

        await _browser.DeliverAsync($$"""[{"handle":{{scrolling}},"value":true}]""");

        Assert.True(await scrolled);
    });

    [Fact]
    public Task Should_load_the_modules_a_list_names_or_a_query_imports_completing_once_each_is_loaded() => _dispatcher.RunAsync(async () =>
    {
        var named = _owner.LoadModulesAsync(["Unread", "Badges"], Token);
        var imported = _owner.LoadModulesAsync(DomqlQuery.Create<int>("import Unread\npanel:unread"), Token);
        var batch = await _browser.NextBatchAsync();
        var importing = (long)batch.Requests[1]!["handle"]!;

        Assert.Equal(
            $$"""[{"request":"load","handle":{{(long)batch.Requests[0]!["handle"]!}},"owner":"panel","generation":0,"modules":["Unread","Badges"]},{"request":"load","handle":{{importing}},"owner":"panel","generation":0,"modules":"import Unread\npanel:unread"}]""",
            batch.Requests.ToJsonString());

        batch.Answer("""{"value":null}""", """{"pending":true}""");
        await named;

        Assert.False(imported.IsCompleted);

        await _browser.DeliverAsync($$"""[{"handle":{{importing}},"value":null}]""");
        await imported;
    });

    [Fact]
    public Task Should_fail_a_load_with_the_browser_s_failure_and_refuse_a_name_that_is_empty() => _dispatcher.RunAsync(async () =>
    {
        Assert.Throws<ArgumentException>(() => { _ = _owner.LoadModulesAsync(["Unread", ""], Token); });

        var loading = _owner.LoadModulesAsync(["Unread"], Token);

        (await _browser.NextBatchAsync()).Answer("""{"error":{"code":"DOMQL5023","kind":"evaluation","message":"The module 'Unread' failed to load: offline","location":{"module":"Unread"}}}""");

        var failure = await Assert.ThrowsAsync<DomqlException>(() => loading);

        Assert.Equal(("DOMQL5023", "Unread"), (failure.Code, failure.Location.Module));
    });

    [Fact]
    public Task Should_end_every_operation_of_an_owner_in_one_request() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var execution = _owner.Run(DomqlQuery.Create("""panel.ownClass({ name = "dragging" })"""), Bindings("panel"));

        (await _browser.NextBatchAsync()).Answer("""{"snapshot":{"count":1}}""", "{}");
        await watch.ReadyAsync(Token);

        var released = _owner.DisposeAsync();
        var release = await _browser.NextBatchAsync();

        release.Answer("{}");
        await released;

        Assert.Equal("""[{"request":"release","owner":"panel"}]""", release.Requests.ToJsonString());
        Assert.True(watch.IsDisposed);
        Assert.True(execution.IsDisposed);
        Assert.Equal(DomqlWatchStatus.Disposed, watch.Status);
    });

    [Fact]
    public Task Should_read_a_batch_that_crossed_as_a_stream() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("""{"pending":true}""");
        await _browser.DeliverAsync($$$"""[{"handle":{{{id}}},"generation":0,"snapshot":{"count":11}}]""", asStream: true);

        Assert.Equal(new Counted(11), await watch.ReadyAsync(Token));
    });

    [Fact]
    public Task Should_read_answers_that_crossed_as_a_stream() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var executed = _owner.ExecuteAsync(DomqlQuery.Create<string>("panel.textContent"), cancellationToken: Token);
        var batch = await _browser.NextBatchAsync();

        batch.AnswerAsStream("""{"snapshot":{"count":11}}""", """{"value":"long"}""");

        Assert.Equal(new Counted(11), await watch.ReadyAsync(Token));
        Assert.Equal("long", await executed);

        // The query its text crossed with is made, so a later request names it by its key.
        _ = _owner.Watch(CountQuery);

        Assert.Equal("1", (await _browser.NextBatchAsync()).Requests[0]!["query"]!.ToJsonString());
    });

    [Fact]
    public Task Should_fail_each_request_whose_answers_crossed_as_more_than_the_connection_reads_ending_its_handle_in_the_browser_too() => _dispatcher.RunAsync(async () =>
    {
        var browser = new FakeBrowser();
        var connection = new DomqlConnection(browser, new DomqlConnectionOptions { MaximumDeliverySize = 16 });

        await using (connection)
        {
            var watch = connection.CreateOwner("panel").Watch(CountQuery);
            var batch = await browser.NextBatchAsync();
            var id = (long)batch.Requests[0]!["handle"]!;

            batch.AnswerAsStream("""{"snapshot":{"count":11}}""");

            var failure = await Assert.ThrowsAsync<DomqlException>(() => watch.ReadyAsync(Token));

            Assert.Equal("DOMQL5030", failure.Code);
            Assert.Equal("The answers to a batch of requests crossed as 27 bytes, more than the 16 the connection reads", failure.Message);
            Assert.Equal($$"""[{"request":"dispose","handle":{{id}}}]""", (await browser.NextBatchAsync()).Requests.ToJsonString());
        }
    });

    [Fact]
    public Task Should_fail_each_request_of_a_batch_that_could_not_cross() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var executed = _owner.ExecuteAsync(DomqlQuery.Create<bool>("field.focus()"), cancellationToken: Token);

        (await _browser.NextBatchAsync()).Fail(new InvalidOperationException("The circuit is gone"));

        Assert.Equal("DOMQL5030", (await Assert.ThrowsAsync<DomqlException>(() => watch.ReadyAsync(Token))).Code);
        Assert.Equal("DOMQL5030", (await Assert.ThrowsAsync<DomqlException>(() => executed)).Code);
    });

    [Fact]
    public Task Should_map_a_result_its_type_can_t_hold_as_a_failure_its_current_result_standing() => _dispatcher.RunAsync(async () =>
    {
        var failures = new List<DomqlException>();
        var watch = _owner.Watch(CountQuery, options: new DomqlWatchOptions { Failed = error => { failures.Add(error); return Task.CompletedTask; } });
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);
        await _browser.DeliverAsync($$"""[{"handle":{{id}},"generation":0,"changes":[{"op":"replace","path":"/count","value":"many"}]}]""");

        Assert.Equal("DOMQL5028", Assert.Single(failures).Code);
        Assert.Equal(new Counted(1), watch.Current);
    });

    [Fact]
    public Task Should_close_the_browser_side_and_end_every_operation_as_the_connection_is_disposed() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);

        (await _browser.NextBatchAsync()).Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);
        await _connection.DisposeAsync();

        Assert.True(_browser.IsClosed);
        Assert.True(watch.IsDisposed);
    });

    [Fact]
    public Task Should_keep_a_handler_s_failure_its_own_applying_the_deliveries_after_it() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var subscription = _owner.Subscribe(DomqlQuery.Create<int>("panel:presses()"), null, (int _) => throw new TaskCanceledException("The request timed out"));
        var batch = await _browser.NextBatchAsync();
        var watching = (long)batch.Requests[0]!["handle"]!;
        var subscribed = (long)batch.Requests[1]!["handle"]!;

        batch.Answer("""{"snapshot":{"count":1}}""", "{}");
        await watch.ReadyAsync(Token);

        var answers = await _browser.DeliverAsync($$"""[{"handle":{{subscribed}},"generation":0,"event":1},{"handle":{{watching}},"generation":0,"changes":[{"op":"replace","path":"/count","value":2}]}]""");

        Assert.Equal("[null,null]", answers.ToJsonString());
        Assert.Equal(new Counted(2), watch.Current);
        Assert.False(subscription.IsDisposed);
    });

    [Fact]
    public Task Should_refresh_every_watch_once_where_a_batch_can_t_be_read_answering_nothing_until_a_batch_reads_again() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);

        var answers = await _browser.DeliverAsync("[{\"handle\":", asStream: true);
        var refresh = await _browser.NextBatchAsync();

        Assert.Equal("[]", answers.ToJsonString());
        Assert.Equal("""[{"request":"refresh"}]""", refresh.Requests.ToJsonString());

        // A snapshot past what the connection reads fails again, and refreshes nothing more, until a batch reads.
        await _browser.DeliverAsync("[{\"handle\":", asStream: true);
        await Task.Delay(50, Token);

        Assert.False(_browser.HasBatch);

        await _browser.DeliverAsync($$$"""[{"handle":{{{id}}},"generation":0,"snapshot":{"count":2}}]""");
        await _browser.DeliverAsync("[{\"handle\":", asStream: true);

        Assert.Equal("""[{"request":"refresh"}]""", (await _browser.NextBatchAsync()).Requests.ToJsonString());

        // The copy missed what the batch held, so it skips change sets until its snapshot whole arrives.
        await _browser.DeliverAsync($$$"""[{"handle":{{{id}}},"generation":0,"changes":[{"op":"replace","path":"/count","value":9}]}]""");

        Assert.Equal(new Counted(2), watch.Current);

        await _browser.DeliverAsync($$$"""[{"handle":{{{id}}},"generation":0,"snapshot":{"count":4}},{"handle":{{{id}}},"generation":0,"changes":[{"op":"replace","path":"/count","value":5}]}]""");

        Assert.Equal(new Counted(5), watch.Current);
    });

    [Fact]
    public Task Should_answer_a_malformed_delivery_with_null_and_take_the_batches_after_it() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);
        var batch = await _browser.NextBatchAsync();
        var id = (long)batch.Requests[0]!["handle"]!;

        batch.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);

        var answers = await _browser.DeliverAsync($$$"""[null,1,{"handle":null},{"handle":"one"},{"handle":{{{id}}},"generation":0,"changes":[{"op":"replace","path":"/count","value":2}]}]""");

        Assert.Equal("[null,null,null,null,null]", answers.ToJsonString());
        Assert.Equal(new Counted(2), watch.Current);

        await _browser.DeliverAsync($$$"""[{"handle":{{{id}}},"generation":0,"changes":[{"op":"replace","path":"/count","value":3}]}]""");

        Assert.Equal(new Counted(3), watch.Current);
        Assert.False(_browser.HasBatch);
    });

    [Fact]
    public Task Should_refuse_an_owner_named_as_one_in_use_until_it_is_disposed() => _dispatcher.RunAsync(async () =>
    {
        var error = Assert.Throws<ArgumentException>(() => _connection.CreateOwner("panel"));
        var generated = _connection.CreateOwner();
        var released = _owner.DisposeAsync();

        (await _browser.NextBatchAsync()).Answer("{}");
        await released;

        Assert.Contains("An owner named 'panel' is in use", error.Message, StringComparison.Ordinal);
        Assert.StartsWith("owner-", generated.Name, StringComparison.Ordinal);
        Assert.Equal("panel", _connection.CreateOwner("panel").Name);
    });

    [Fact]
    public Task Should_dispose_in_the_browser_a_watch_whose_update_was_refused() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery, Bindings("panel"));
        var first = await _browser.NextBatchAsync();
        var id = (long)first.Requests[0]!["handle"]!;

        first.Answer("""{"snapshot":{"count":1}}""");
        await watch.ReadyAsync(Token);

        _ = watch.UpdateAsync(new Dictionary<string, object?> { ["panel"] = null });
        (await _browser.NextBatchAsync()).Answer("""{"error":{"code":"NEXO2045","kind":"structure","message":"refused"}}""");

        var disposal = await _browser.NextBatchAsync();

        Assert.Equal($$"""[{"request":"dispose","handle":{{id}}}]""", disposal.Requests.ToJsonString());
        Assert.True(watch.IsDisposed);
        Assert.Equal("NEXO2045", watch.Error?.Code);
    });

    [Fact]
    public Task Should_open_nothing_for_a_connection_disposed_before_its_first_request_crossed() => _dispatcher.RunAsync(async () =>
    {
        var watch = _owner.Watch(CountQuery);

        await _connection.DisposeAsync();
        await Assert.ThrowsAsync<TaskCanceledException>(() => watch.ReadyAsync(Token));
        await Task.Yield();

        Assert.Empty(_browser.Imports);
        Assert.False(_browser.HasBatch);
    });

    [Fact]
    public Task Should_tell_a_handle_s_failure_on_the_context_its_operation_was_started_in() => _dispatcher.RunAsync(async () =>
    {
        SynchronizationContext? heardOn = null;
        var watch = _owner.Watch(CountQuery, options: new DomqlWatchOptions { Failed = _ => { heardOn = SynchronizationContext.Current; return Task.CompletedTask; } });

        (await _browser.NextBatchAsync()).Fail(new InvalidOperationException("The runtime is gone"));
        await Assert.ThrowsAsync<DomqlException>(() => watch.ReadyAsync(Token));

        Assert.Same(_dispatcher, heardOn);
    });

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Dictionary<string, object?> Bindings(string panel) => new() { ["panel"] = panel, ["field"] = panel };

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; !condition() && attempt < 200; attempt++)
        {
            await Task.Delay(10, Token);
        }
    }
}
