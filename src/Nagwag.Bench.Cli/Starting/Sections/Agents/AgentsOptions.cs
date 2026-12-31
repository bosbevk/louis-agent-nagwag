using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Config.Settings;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Starting.Sections.Agents;

/// <summary>
/// The Eye's two agents as a person's settings give them. The Looking agent reads every photo, and the Manager agent
/// talks to the person and is woken; an agent with no profile of its own runs on the one <c>Llm:Profile</c> names.
/// </summary>
/// <param name="Looking">The one that reads the photos.</param>
/// <param name="Manager">The one that talks, which gets no photo.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record AgentsOptions(AgentChoice Looking, AgentChoice Manager)
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Agents";

    private const string LookingAgent = "LookingAgent";
    private const string ManagerAgent = "ManagerAgent";

    /// <summary>The setting that names the Looking agent's model.</summary>
    public const string LookingProfile = $"{Section}:{LookingAgent}:{nameof(AgentChoice.Profile)}";

    /// <summary>Each setting of one agent. Both may be blank.</summary>
    private static IReadOnlyList<SettingRule<AgentChoice>> Rules =>
    [
        SettingRule<AgentChoice>.ForName(nameof(AgentChoice.Profile)),
        SettingRule<AgentChoice>.ForOptionalChoice<ThinkingEffort>(nameof(AgentChoice.Effort))
    ];

    /// <summary>Both agents, each with the profile it runs on.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static AgentsOptions ReadFrom(IConfiguration settings)
    {
        SettingsSection.RequireGroups(settings, Section, LookingAgent, ManagerAgent);
        var models = CoreSettingsBinding.From(settings).Llm;
        return new AgentsOptions(Read(settings, LookingAgent, models), Read(settings, ManagerAgent, models));
    }

    /// <summary>The profiles asked anything, each once; the Looking agent's only when it gets photos.</summary>
    public IReadOnlyList<string> FindProfiles(bool looks) =>
        looks ? [.. new[] { Manager.Profile, Looking.Profile }.Distinct()] : [Manager.Profile];

    /// <summary>One agent, on a profile there is.</summary>
    private static AgentChoice Read(IConfiguration settings, string agent, LlmSettings models)
    {
        var name = ConfigurationPath.Combine(Section, agent);
        var choice = SettingsSection.Read(settings, name, Rules);
        if (string.IsNullOrWhiteSpace(choice.Profile)) return choice with { Profile = models.Profile };

        var profile = models.Profiles.Keys.FirstOrDefault(one =>
            one.Equals(choice.Profile.Trim(), StringComparison.OrdinalIgnoreCase));
        if (profile is not null) return choice with { Profile = profile };

        // What stands there isn't said, since it may be a key that was pasted in the wrong place.
        var unknown = new UnknownProfileHoles(ConfigurationPath.Combine(name, nameof(AgentChoice.Profile)),
            string.Join(", ", models.Profiles.Keys.Order(StringComparer.Ordinal)));
        throw new DamagedSettingsException(unknown);
    }
}
