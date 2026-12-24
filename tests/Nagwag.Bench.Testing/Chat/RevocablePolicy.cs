using System.Collections.Concurrent;
using LouisAgent.Abstractions.Sessions;
using LouisAgent.Core.Agent.Approvals;
using LouisAgent.Core.Agent.Tools;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Approvals;

namespace Nagwag.Bench.Testing.Chat;

/// <summary>
/// The bench's own rule for what waits for a yes, until a test revokes it. From then on it refuses every tool.
/// </summary>
public sealed class RevocablePolicy : IApprovalPolicy
{
    private readonly AskBeforeActing _bench = new(BenchComposition.Toolsets.Single());
    private readonly ConcurrentQueue<string> _refused = [];
    private volatile bool _isRevoked;

    /// <summary>The names of the tools it refused, once for each time it was asked about one.</summary>
    public IReadOnlyCollection<string> Refused => _refused;

    /// <summary>Has it refuse every tool from now on.</summary>
    public void Revoke() => _isRevoked = true;

    /// <inheritdoc />
    public ToolApproval Decide(ToolEffect effect, string tool, TurnIdentity? identity)
    {
        if (!_isRevoked) return _bench.Decide(effect, tool, identity);

        _refused.Enqueue(tool);
        return ToolApproval.Refuse;
    }
}
