namespace Domql.Tests;

using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;

using Microsoft.JSInterop;

/// <summary>
/// A browser a connection reaches: it imports the connection's module, opens it, and keeps each batch of requests the connection sends, which a test answers as DOMQL's connection does; the test delivers
/// to the connection through the receiver it was opened with.
/// </summary>
internal sealed class FakeBrowser : IJSRuntime
{
    private readonly Channel<Batch> _batches = Channel.CreateUnbounded<Batch>();
    private DotNetObjectReference<DomqlReceiver>? _receiver;

    /// <summary>The module paths imported, in order.</summary>
    public List<string> Imports { get; } = [];

    /// <summary>Whether the connection closed its browser side.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>The next batch the connection sends, waiting for it where none has arrived.</summary>
    public async Task<Batch> NextBatchAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        return await _batches.Reader.ReadAsync(timeout.Token).ConfigureAwait(false);
    }

    /// <summary>Whether a batch arrived that no test has read.</summary>
    public bool HasBatch => _batches.Reader.TryPeek(out _);

    /// <summary>Delivers the deliveries given, as one batch of the browser's task, answering what the connection answers; one sent as a stream opens once <paramref name="opened"/> completes, where it is given.</summary>
    public async Task<JsonArray> DeliverAsync(string deliveries, bool asStream = false, Task? opened = null)
    {
        var receiver = _receiver ?? throw new InvalidOperationException("The connection has not opened");
        var transfer = asStream ? new DomqlTransfer { Stream = new FakeStream(Encoding.UTF8.GetBytes(deliveries), opened) } : new DomqlTransfer { Deliveries = JsonDocument.Parse(deliveries).RootElement.Clone() };
        var answers = await receiver.Value.ReceiveAsync(transfer).ConfigureAwait(false);

        return JsonSerializer.SerializeToNode(answers, JsonSerializerOptions.Web)!.AsArray();
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    [SuppressMessage("Reliability", "CA2000", Justification = "The connection disposes the references the browser gives it.")]
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        Imports.Add((string)args![0]!);

        return ValueTask.FromResult((TValue)(object)new Module(this));
    }

    /// <summary>A batch of requests, as the connection wrote them, which the test answers.</summary>
    internal sealed class Batch(JsonArray requests)
    {
        private readonly TaskCompletionSource<DomqlAnswers> _answers = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public JsonArray Requests { get; } = requests;

        public Task<DomqlAnswers> Answers => _answers.Task;

        /// <summary>Answers the batch as data, one answer for each request, in order.</summary>
        public void Answer(params string[] answers) => _answers.SetResult(new DomqlAnswers { Answers = JsonDocument.Parse($"[{string.Join(',', answers)}]").RootElement.Clone() });

        /// <summary>Answers the batch as a stream of the answers' JSON, one answer for each request, in order, as the browser answers past its budget.</summary>
        public void AnswerAsStream(params string[] answers) => _answers.SetResult(new DomqlAnswers { Stream = new FakeStream(Encoding.UTF8.GetBytes($"[{string.Join(',', answers)}]"), null) });

        /// <summary>Fails the batch, as a runtime that lost the browser does.</summary>
        public void Fail(Exception error) => _answers.SetException(error);
    }

    /// <summary>The module the connection imports.</summary>
    private sealed class Module(FakeBrowser browser) : IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        [SuppressMessage("Reliability", "CA2000", Justification = "The connection disposes the references the browser gives it.")]
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            browser._receiver = (DotNetObjectReference<DomqlReceiver>)args![0]!;

            return ValueTask.FromResult((TValue)(object)new Connection(browser));
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>The browser's side of the connection, which hands each batch to the test.</summary>
    private sealed class Connection(FakeBrowser browser) : IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (identifier == "close")
            {
                browser.IsClosed = true;

                return default!;
            }

            var batch = new Batch(JsonSerializer.SerializeToNode(args![0], JsonSerializerOptions.Web)!.AsArray());

            await browser._batches.Writer.WriteAsync(batch, cancellationToken).ConfigureAwait(false);

            return (TValue)(object)await batch.Answers.ConfigureAwait(false);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>A batch that crossed as a stream.</summary>
    private sealed class FakeStream(byte[] content, Task? opened) : IJSStreamReference
    {
        public long Length => content.Length;

        public bool IsDisposed { get; private set; }

        public ValueTask<Stream> OpenReadStreamAsync(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
            opened is null ? ValueTask.FromResult<Stream>(new MemoryStream(content)) : new ValueTask<Stream>(OpenLaterAsync());

        private async Task<Stream> OpenLaterAsync()
        {
            await opened!.ConfigureAwait(false);

            return new MemoryStream(content);
        }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;

            return ValueTask.CompletedTask;
        }
    }
}
