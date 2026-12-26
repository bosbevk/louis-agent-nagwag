namespace Nagwag.Bench.Testing.Evals.Files;

/// <summary>An eval, as its file holds it: the conversations the bench's agent is measured by.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0134-an-eval-is-one-file-of-conversations.md">the framework's ADR 0134: an eval is one file of conversations</seealso>
public sealed record EvalFile(IReadOnlyList<EvalConversation> Conversations)
{
    /// <summary>What a person types for every conversation at once, so none of them has it as its id.</summary>
    public const string All = "all";

    /// <summary>What a person types for the judge's own trial, so no conversation has it as its id either.</summary>
    public const string Trial = "trial";

    /// <summary>The conversation with this id, or none.</summary>
    public EvalConversation? Find(string id) => Conversations.FirstOrDefault(conversation => conversation.Id == id);
}
