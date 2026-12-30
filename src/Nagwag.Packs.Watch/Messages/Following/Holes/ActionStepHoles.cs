namespace Nagwag.Packs.Watch.Messages.Following.Holes;

/// <summary>The two frames, who acted, the action and the model's words for what it was about.</summary>
internal sealed record ActionStepHoles(long From, long To, string Who, string Kind, string What);
