using System.Net;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Azure;

/// <summary>
/// Stands where the internet would be: it keeps the request a voice sent and answers what the test gave it. Nothing
/// leaves the computer.
/// </summary>
public sealed class FakeAzure : HttpMessageHandler
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The status it answers.</summary>
    public int Status { get; init; } = 200;

    /// <summary>The body it answers with.</summary>
    public AnswerBody Body { get; init; } = new([]);

    /// <summary>What it throws instead of answering, or none.</summary>
    public Exception? Failure { get; init; }

    /// <summary>Whether it takes the request and never answers.</summary>
    public bool IsSilent { get; init; }

    /// <summary>Done once a request came in.</summary>
    public Task Reached => _reached.Task;

    /// <summary>The last request it got, or none.</summary>
    public AskedRequest? Asked { get; private set; }

    /// <summary>Whether the voice that held it has let it go.</summary>
    public bool IsEnded { get; private set; }

    /// <summary>Keeps the request as it would travel, and then answers, fails or stays silent.</summary>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // Read as they were written, since .NET's checked view leaves out a header it doesn't like.
        var headers = request.Headers.NonValidated.ToDictionary(header => header.Key, header => $"{header.Value}");
        var content = request.Content ?? new ByteArrayContent([]);
        var body = await content.ReadAsByteArrayAsync(cancellationToken);
        Asked = new AskedRequest(request.Method, request.RequestUri, headers, $"{content.Headers.ContentType}", body);
        _reached.TrySetResult();

        if (IsSilent)
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

        if (Failure is not null)
            throw Failure;

        return new HttpResponseMessage((HttpStatusCode)Status) { Content = new StreamContent(Body) };
    }

    /// <summary>Remembers that it was let go.</summary>
    protected override void Dispose(bool disposing)
    {
        IsEnded = true;
        base.Dispose(disposing);
    }

    /// <summary>One request: how, where to, its headers, what its body is, and the body's bytes.</summary>
    public sealed record AskedRequest(
        HttpMethod Method,
        Uri? Address,
        IReadOnlyDictionary<string, string> Headers,
        string ContentType,
        byte[] Body);
}
