namespace Domql;

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

using Microsoft.JSInterop;

/// <summary>What the browser delivers to: each batch of a connection's deliveries, as one call.</summary>
internal sealed class DomqlReceiver(DomqlConnection connection)
{
    /// <summary>Applies a batch of deliveries, answering one answer for each.</summary>
    [JSInvokable]
    public Task<object?[]> ReceiveAsync(DomqlTransfer transfer) => connection.ReceiveAsync(transfer);
}

/// <summary>A batch of deliveries as it crossed: the deliveries, or, beyond the browser's budget, a stream of their JSON.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "Microsoft.JSInterop creates it as it reads the argument of ReceiveAsync.")]
internal sealed class DomqlTransfer
{
    /// <summary>The deliveries, where they crossed as data.</summary>
    public JsonElement? Deliveries { get; set; }

    /// <summary>A stream of the batch's JSON, as UTF-8, where it crossed as one.</summary>
    public IJSStreamReference? Stream { get; set; }
}

/// <summary>The answers to a batch of requests as they crossed: the answers, or, beyond the browser's budget, a stream of their JSON.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "Microsoft.JSInterop creates it as it reads the result of requestAsync.")]
internal sealed class DomqlAnswers
{
    /// <summary>The answers, where they crossed as data.</summary>
    public JsonElement? Answers { get; set; }

    /// <summary>A stream of the answers' JSON, as UTF-8, where they crossed as one.</summary>
    public IJSStreamReference? Stream { get; set; }
}

/// <summary>Where a connection finds DOMQL in the browser, and how much it reads of what crosses back.</summary>
public sealed class DomqlConnectionOptions
{
    /// <summary>The module a connection imports and opens, as the package serves it.</summary>
    public string ModulePath { get; set; } = "./_content/domql.net/domql.dotnet.js";

    /// <summary>
    /// The most the answers to a batch of requests, or a batch of deliveries, cross as data, in UTF-8 bytes, measured as a server's transport writes them, their JSON escaped once more; larger ones cross as
    /// a stream.
    /// </summary>
    public int TextBudget { get; set; } = 16 * 1024;

    /// <summary>The most bytes a connection reads of answers or a batch of deliveries that crossed as a stream; larger ones fail with <c>DOMQL5030</c>.</summary>
    public long MaximumDeliverySize { get; set; } = 16 * 1024 * 1024;
}
