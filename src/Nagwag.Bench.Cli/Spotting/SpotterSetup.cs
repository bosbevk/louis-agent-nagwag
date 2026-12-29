using LouisAgent.Core.Hosting;
using LouisAgent.Core.Hosting.Builder;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Bench.Cli.Spotting;

/// <summary>
/// The spotter's parts as the program puts them together: its provider and who it is go to the framework, and the
/// agent that asks it comes back.
/// </summary>
/// <param name="spotter">What looks at a photo. Whoever made it lets it go, once no agent asks it any more.</param>
/// <param name="profile">The profile whose model it runs on.</param>
public sealed class SpotterSetup(ISpotter spotter, string profile)
{
    /// <summary>One for the provider and the agent together, so what the one holds the other finds.</summary>
    private readonly PhotosAtHand _photos = new();

    /// <summary>The profile whose model it runs on.</summary>
    public string Profile => profile;

    /// <summary>
    /// Names its parts on the framework's builder. The chat's own identity has to be there before it, since the first
    /// one named is whom the person talks to.
    /// </summary>
    public void AddTo(LouisAgentBuilder agent) =>
        agent.Provider(new SpotterProvider(spotter, _photos, SpotterIdentity.IdentityName))
            .AddIdentity<SpotterIdentity>();

    /// <summary>The agent that asks it, on the host its parts were added to.</summary>
    internal SpotterAgent MakeAgent(Func<AgentEngineFactory> engines) => new(engines, _photos, profile);
}
