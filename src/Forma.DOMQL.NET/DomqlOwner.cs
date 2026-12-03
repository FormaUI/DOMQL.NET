namespace Domql;

using System.Text.Json;

/// <summary>
/// Who carries operations out, as a component that starts them: the browser gives each implementation an operation reaches its name, as <c>env.owner</c>, and a command reaches the behavior running for it.
/// Disposing it ends every operation it started, in one request.
/// </summary>
public sealed class DomqlOwner : IAsyncDisposable
{
    private bool _isDisposed;

    internal DomqlOwner(DomqlConnection connection, string name)
    {
        Connection = connection;
        Name = name;
    }

    /// <summary>Its name in the browser.</summary>
    public string Name { get; }

    internal DomqlConnection Connection { get; }

    /// <summary>
    /// Watches a query: its first snapshot arrives with its request's answer, as <see cref="DomqlWatch{T}.ReadyAsync"/> waits for, and each change after it is applied to the watch's copy, the next one sent,
    /// unless <see cref="DomqlWatchOptions.WaitForAcknowledgment"/> is false, only once the browser has heard the batch it crossed in answered. <paramref name="changed"/> is called with each result once it is
    /// applied, one call at a time, with the latest where several arrived meanwhile.
    /// </summary>
    public DomqlWatch<T> Watch<T>(DomqlQuery<T> query, IReadOnlyDictionary<string, object?>? bindings = null, Func<T, Task>? changed = null, DomqlWatchOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return new DomqlWatch<T>(this, query, bindings, changed, options ?? new DomqlWatchOptions());
    }

    /// <summary>Subscribes to a subscription: each event is mapped onto <typeparamref name="T"/> and handed to <paramref name="handler"/> as it arrives, in the order the browser heard them.</summary>
    public DomqlSubscription<T> Subscribe<T>(DomqlQuery<T> query, IReadOnlyDictionary<string, object?>? bindings, Func<T, Task> handler, DomqlSubscribeOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(handler);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return new DomqlSubscription<T>(this, query, bindings, async value =>
        {
            await handler(value).ConfigureAwait(true);

            return null;
        }, options ?? new DomqlSubscribeOptions());
    }

    /// <summary>
    /// Subscribes to a subscription whose event source declares <c>answers</c>: each event is handed to <paramref name="handler"/>, and what it answers answers the event in the browser, as the source's
    /// declared type captures it.
    /// </summary>
    public DomqlSubscription<T> Subscribe<T, TAnswer>(DomqlQuery<T> query, IReadOnlyDictionary<string, object?>? bindings, Func<T, Task<TAnswer>> handler, DomqlSubscribeOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(handler);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return new DomqlSubscription<T>(this, query, bindings, async value => await handler(value).ConfigureAwait(true), options ?? new DomqlSubscribeOptions());
    }

    /// <summary>Runs the continuous execution a query ends in, until its handle, or this owner, is disposed.</summary>
    public DomqlExecution Run(DomqlQuery query, IReadOnlyDictionary<string, object?>? bindings = null, DomqlExecutionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return new DomqlExecution(this, query, bindings, options ?? new DomqlExecutionOptions());
    }

    /// <summary>Carries out the once execution a query ends in, answering its result, mapped onto <typeparamref name="T"/>. Cancelling stops the wait alone: the execution has started in the browser.</summary>
    public Task<T> ExecuteAsync<T>(DomqlQuery<T> query, IReadOnlyDictionary<string, object?>? bindings = null, CancellationToken cancellationToken = default) =>
        StartResult("execute", query, bindings, cancellationToken);

    /// <summary>Evaluates a query once, waiting for its maintained members, answering its result, mapped onto <typeparamref name="T"/>.</summary>
    public Task<T> EvaluateAsync<T>(DomqlQuery<T> query, IReadOnlyDictionary<string, object?>? bindings = null, CancellationToken cancellationToken = default) =>
        StartResult("evaluate", query, bindings, cancellationToken);

    /// <summary>
    /// Loads the modules named through the loaders the browser registered for them, completing once each is loaded, after which a query that imports one is carried out. Cancelling stops the wait alone.
    /// </summary>
    public Task LoadModulesAsync(IEnumerable<string> modules, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(modules);

        List<string> names = [.. modules];

        foreach (var name in names)
        {
            ArgumentException.ThrowIfNullOrEmpty(name, nameof(modules));
        }

        return StartLoad(names, cancellationToken);
    }

    /// <summary>
    /// Loads the modules a query imports through the loaders the browser registered for them, completing once each is loaded, after which the query is carried out. Cancelling stops the wait alone.
    /// </summary>
    public Task LoadModulesAsync(DomqlQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        return StartLoad(query.Text, cancellationToken);
    }

    /// <summary>Ends every operation the owner started, in the browser in one request and here; disposing again does nothing.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;

        foreach (var handle in Connection.HandlesOf(this))
        {
            handle.End();
        }

        var request = new DomqlRequest("release");

        request.Fields["owner"] = Name;

        var released = Connection.SendAsync(request);

        Connection.ReleaseOwnerName(Name);

        try
        {
            await released.ConfigureAwait(true);
        }
        catch (Exception error) when (error is DomqlException or ObjectDisposedException)
        {
            // A connection that can't carry the request has no operation left to end.
        }
    }

    private Task<T> StartResult<T>(string kind, DomqlQuery<T> query, IReadOnlyDictionary<string, object?>? bindings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return new DomqlResult<T>(this, kind, query, bindings).WaitAsync(cancellationToken);
    }

    /// <summary>A load of the modules a list names, or a query's text imports, as the browser's <c>loadModulesAsync</c> reads either.</summary>
    private Task<JsonElement> StartLoad(object modules, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return new DomqlResult<JsonElement>(this, static value => value, (route, settle) =>
        {
            var request = DomqlRouting.CreateRequest(route, 0, "load", null, null, settle);

            request.Fields["modules"] = modules;

            return request;
        }).WaitAsync(cancellationToken);
    }
}

/// <summary>How a watch evaluates, as <c>query.watch</c>'s options say, and how its changes cross.</summary>
public sealed record DomqlWatchOptions
{
    /// <summary>When it evaluates after a change: <c>frame</c>, the default, at the next animation frame; <c>immediate</c>, at once; or <c>delayed</c>, once <see cref="Delay"/> has passed without another.</summary>
    public string? Schedule { get; init; }

    /// <summary>The time a <c>delayed</c> schedule waits.</summary>
    public TimeSpan? Delay { get; init; }

    /// <summary>Whether it accepts members whose observations miss some changes.</summary>
    public bool AcceptPartialObservation { get; init; }

    /// <summary>
    /// Whether a change waits while the one before it is unacknowledged, joined to those that arise meanwhile, as it does by default. A watch that waits for no acknowledgment crosses each change with the browser
    /// task it happened in, in order with the events after it, as a handler that acts on an event by the watch's state needs; each change then costs a delivery.
    /// </summary>
    public bool WaitForAcknowledgment { get; init; } = true;

    /// <summary>Hears each failure of an evaluation, and of a result its type can't hold; the connection's logger hears them where none is given.</summary>
    public Func<DomqlException, Task>? Failed { get; init; }
}

/// <summary>How a watch's refresh evaluates, as <c>refreshAsync</c>'s options say.</summary>
public sealed record DomqlRefreshOptions
{
    /// <summary>
    /// Whether every maintained observation the watch's last evaluation read takes a new sample first, the evaluation waiting until each has arrived, as a member whose sample lags behind the page, an
    /// intersection among them, needs once the page has changed.
    /// </summary>
    public bool Resample { get; init; }
}

/// <summary>How a subscription hears its events.</summary>
public sealed record DomqlSubscribeOptions
{
    /// <summary>The least time between two events it hears, the latest heard after it; none where it hears every one.</summary>
    public TimeSpan? Throttle { get; init; }

    /// <summary>
    /// The once executions the browser carries out, in their order, as it hears each event, inside the event's delivery and before .NET hears the event, so each has the user's activation, as writing the
    /// clipboard or sharing needs.
    /// </summary>
    public IReadOnlyList<DomqlReaction>? Reactions { get; init; }

    /// <summary>Hears each failure of an event; the connection's logger hears them where none is given.</summary>
    public Func<DomqlException, Task>? Failed { get; init; }
}

/// <summary>How a continuous execution reports.</summary>
public sealed record DomqlExecutionOptions
{
    /// <summary>Hears each failure the execution reports while it runs; the connection's logger hears them where none is given.</summary>
    public Func<DomqlException, Task>? Failed { get; init; }
}
