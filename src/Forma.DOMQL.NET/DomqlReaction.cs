namespace Domql;

/// <summary>
/// A once execution a subscription carries out in the browser as it hears each event, inside the event's delivery: its query, read with its bindings and <c>event</c>, the event's projected value, bound
/// beside them, for the subscription's owner.
/// </summary>
public sealed class DomqlReaction
{
    /// <summary>A reaction carrying out the once execution its query ends in.</summary>
    /// <param name="query">The query, which ends in a once execution.</param>
    /// <param name="bindings">Its bindings, beside the event's projected value, bound as <c>event</c>.</param>
    public DomqlReaction(DomqlQuery query, IReadOnlyDictionary<string, object?>? bindings = null)
    {
        ArgumentNullException.ThrowIfNull(query);

        Query = query;
        Bindings = bindings;
    }

    /// <summary>The query, which ends in a once execution.</summary>
    public DomqlQuery Query { get; }

    /// <summary>Its bindings, beside the event's projected value, bound as <c>event</c>.</summary>
    public IReadOnlyDictionary<string, object?>? Bindings { get; }
}
