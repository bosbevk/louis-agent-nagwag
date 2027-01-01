using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Config.Limits;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Models;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>
/// The model the settings choose for one of the Eye's agents, as the person is told of it.
/// </summary>
/// <param name="Name">Its name as its maker calls it.</param>
/// <param name="Where">
/// Where it runs, told from its address: never a path, a user name or a key. It promises nothing about a photo
/// staying at home, since a tunnel on this computer can lead anywhere.
/// </param>
/// <param name="Sight">Whether it sees pictures.</param>
/// <param name="HasPrice">Whether the price table says what it costs. One that costs nothing has a price too.</param>
public sealed record ChosenModel(string Name, string Where, PictureSight Sight, bool HasPrice)
{
    private const string AnthropicsHost = "api.anthropic.com";

    /// <summary>Whether it can say where on a photo something is, which the marks need.</summary>
    public bool GivesPlaces { get; init; } = true;

    /// <summary>How hard the agent thinks on it; none when nobody set that.</summary>
    public ThinkingEffort? Effort { get; init; }

    /// <summary>How hard it thinks when it is woken; none if it never is, or when nobody set that.</summary>
    public ThinkingEffort? WokenEffort { get; init; }

    /// <summary>
    /// The model these settings give this agent, with what these prices say of it. Where nobody looked for them, it is
    /// taken to have a price.
    /// </summary>
    internal static ChosenModel From(IConfiguration settings, AgentChoice agent, PriceTable? prices)
    {
        var model = OptionsOf(CoreSettingsBinding.From(settings).Llm, agent.Profile);
        return new ChosenModel(model.Model, FindPlace(model), ModelPictures.SightOf(settings, agent.Profile),
            prices is null || prices.Find(model.Model) is not null)
        {
            GivesPlaces = ModelPictures.PlacesOf(settings, agent.Profile) is not null,
            Effort = agent.Effort
        };
    }

    /// <summary>What this profile says of its model; with no profile named, the framework's defaults.</summary>
    internal static LlmOptions OptionsOf(LlmSettings models, string profile) =>
        profile.Length == 0 ? new LlmOptions() : models.Profiles[profile];

    /// <summary>
    /// Whether this profile's model runs on this computer, by its address, and not in a cloud behind it. It can't see
    /// a server here that passes what it gets on, such as a tunnel.
    /// </summary>
    internal static bool IsHere(LlmSettings models, string profile)
    {
        var model = OptionsOf(models, profile);
        return Uri.TryCreate(model.Endpoint, UriKind.Absolute, out var address) &&
               BenchComposition.IsThisComputer(address) && !IsAnotherName(address) && !IsInTheCloud(model, address);
    }

    /// <summary>
    /// Whether an address of this computer is written with a name that isn't localhost. .NET turns the name loopback
    /// into localhost, so only the text as it was written still tells them apart.
    /// </summary>
    private static bool IsAnotherName(Uri address) => address.HostNameType is UriHostNameType.Dns &&
        !address.OriginalString.Contains("//localhost", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The prices the framework's host will use, read before it stands and without a word on the screen: those of the
    /// address the settings give, when it answers within the same wait, and the file's when it doesn't.
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// What answers there is no price table, which stops the framework's host too.
    /// </exception>
    // The framework's own loader writes a log line, and at this point it would land on the person's screen.
    public static async Task<PriceTable> FindPricesAsync(AgentOptions agent, HostLimits limits) =>
        await AskForPricesAsync(agent.PricesUrl, limits.PricesUrlTimeout)
        ?? (agent.PricesFile is { } file ? PriceTable.Load(file) : PriceTable.Empty);

    /// <summary>The prices at this address; none without one, or when it gives none in time.</summary>
    private static async Task<PriceTable?> AskForPricesAsync(string? given, TimeSpan patience)
    {
        // What is no web address is the framework's to refuse, in its own words.
        if (!Uri.TryCreate(given, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https"))
            return null;

        using var http = new HttpClient { Timeout = patience };
        try
        {
            return await PriceTable.LoadAsync(http, address);
        }
        catch (Exception silent) when (silent is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>Where a model at this profile's address runs, and whether the way there is protected.</summary>
    private static string FindPlace(LlmOptions model)
    {
        if (!Uri.TryCreate(model.Endpoint, UriKind.Absolute, out var address) || address.Host.Length == 0)
            return MessageText.Format(ModelUserText.AtUnknownAddress);

        var place = NamePlace(model, address);
        return ModelAddress.IsProtected(address)
            ? place
            : MessageText.Format(ModelUserText.WayNotProtected, new ModelPlaceHoles(place));
    }

    /// <summary>The words for where a model at this address runs.</summary>
    private static string NamePlace(LlmOptions model, Uri address)
    {
        if (address.Host == AnthropicsHost) return MessageText.Format(ModelUserText.AtAnthropic);
        // Before this computer's own, since a model here can be passed on to the cloud.
        if (IsInTheCloud(model, address)) return MessageText.Format(ModelUserText.InOllamasCloud);
        if (BenchComposition.IsThisComputer(address)) return MessageText.Format(ModelUserText.ThisComputer);

        return MessageText.Format(ModelUserText.AtHost, new ModelHostHoles(address.Host));
    }

    /// <summary>
    /// Whether this model runs in Ollama's cloud. Ollama marks such a model in its tag, the part after the colon, and
    /// takes requests in OpenAI's way too, so a tag that says so counts whoever's way is spoken.
    /// </summary>
    /// <seealso href="https://docs.ollama.com/api/openai-compatibility">Ollama: OpenAI's way, its cloud models too</seealso>
    private static bool IsInTheCloud(LlmOptions model, Uri address) =>
        address.Host == ChatProvider.OllamasCloud
        || model.Model.EndsWith("cloud", StringComparison.OrdinalIgnoreCase)
        && (model.Model.Contains(':') || ChatProvider.Of(model.Provider) is { PassesOnToItsCloud: true });
}
