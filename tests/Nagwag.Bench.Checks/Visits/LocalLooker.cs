using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Llm;
using LouisAgent.Core.OpenAi;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Launching;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Bench.Cli.Thinking;

namespace Nagwag.Bench.Checks.Visits;

/// <summary>The Looking agent's model, where that runs on this computer. Private photos go nowhere else.</summary>
internal static class LocalLooker
{
    /// <summary>The model of these settings; none when any other computer would be asked.</summary>
    public static IChatClient? TryCreate(IConfiguration settings)
    {
        var looking = new LlmSettings
        {
            Profile = AgentsOptions.ReadFrom(settings).Looking.Profile,
            Profiles = CoreSettingsBinding.From(settings).Llm.Profiles
        };
        var options = looking.HostProfile();
        var provider = OpenAiCompatibleProvider.Instance;
        if (!options.Provider.Equals(provider.Name, StringComparison.OrdinalIgnoreCase) ||
            !Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var address) || !address.IsLoopback) return null;

        // Before the first client is made: a proxy would be another computer that sees the photos.
        LoopbackBypassProxy.Use();
        return new LlmClientFactory([new UnshownThinkingProvider(provider) { HasOwnServer = true }]).Create(options);
    }
}
