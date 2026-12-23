using LouisAgent.Core.Config;
using Microsoft.Extensions.AI;

namespace Nagwag.Bench.Testing.Model;

/// <summary>
/// Everything one model was sent, in order, with the settings its provider was handed, so two runs can be held against
/// each other.
/// </summary>
public sealed class KeptRequests
{
    private readonly List<KeptRequest> _requests = [];
    private readonly List<string> _settings = [];

    /// <summary>The requests, in the order they came.</summary>
    public IReadOnlyList<KeptRequest> All => _requests;

    /// <summary>Keeps what the provider was told to make a model with, never the key.</summary>
    public void KeepSettings(LlmOptions options) => _settings.Add(
        $"model {options.Model}, thinking {options.ResolveEffort()}, address {options.Endpoint ?? "none"}");

    /// <summary>Keeps one request, written out before the chat that sent it goes on.</summary>
    public void Keep(IReadOnlyList<ChatMessage> messages, ChatOptions? options) =>
        _requests.Add(KeptRequest.Of(messages, options));

    /// <summary>
    /// What the other run was sent that this one wasn't, the first difference first; empty only when both were sent
    /// the same and there was something to compare.
    /// </summary>
    public IReadOnlyList<string> FindDifferences(KeptRequests other)
    {
        if (_requests.Count == 0 || _settings.Count == 0) return ["nothing was kept, so nothing is compared"];

        List<string> found = [];
        if (!_settings.SequenceEqual(other._settings))
            found.Add($"the provider's settings: {Listed(_settings)}, against {Listed(other._settings)}");
        foreach (var (at, (one, another)) in _requests.Zip(other._requests).Index())
            found.AddRange(one.FindDifferences(another).Select(difference => $"request {at + 1}, {difference}"));
        if (_requests.Count != other._requests.Count)
            found.Add($"the number of requests: {_requests.Count}, against {other._requests.Count}");
        return found;
    }

    /// <summary>These settings, one after another.</summary>
    private static string Listed(IEnumerable<string> settings) => string.Join("; ", settings);
}
