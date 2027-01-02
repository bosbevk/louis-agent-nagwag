using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config.Settings;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Servers;
using Nagwag.Bench.Cli.Messages.Servers;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Devices.Contract.Ranges;
using SettingsSection = Nagwag.Bench.Cli.Starting.Sections.SettingsSection;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>
/// The models whose server a person starts on this computer themselves, and the command that does it, by the profile's
/// name. The program only shows that command, and never runs it.
/// </summary>
internal static class ModelServers
{
    /// <summary>The section that holds it.</summary>
    public const string Section = "ModelServers";

    /// <summary>The most letters of a running model's name that are shown.</summary>
    private const int MostLetters = 80;

    /// <summary>The most bytes a server may answer.</summary>
    private const int MostBytes = 1024 * 1024;

    /// <summary>How many questions a server may be said to answer at once.</summary>
    private static readonly AllowedRange<int> AtOnceRange = new(1, 8);

    /// <summary>How long a server on this computer has to say what it runs.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    /// <summary>Refuses a setting nobody has, for every profile named there.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static void RequireReadable(IConfiguration settings)
    {
        foreach (var profile in settings.GetSection(Section).GetChildren())
            ReadOf(settings, profile.Key);
    }

    /// <summary>
    /// How many questions of the Manager agent the server of its model answers at once. Looking keeps one place for
    /// itself where the same model looks too, and the Manager agent always has one.
    /// </summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static int FindManagerPlaces(IConfiguration settings, AgentsOptions agents, bool looks)
    {
        // Only what stands there is asked for, since a model elsewhere has no such section.
        var written = settings.GetSection(Section).GetChildren().Select(one => one.Key);
        if (!written.Contains(agents.Manager.Profile, StringComparer.OrdinalIgnoreCase)) return 1;

        var places = ReadOf(settings, agents.Manager.Profile).AnswersAtOnce;
        var isShared = looks && agents.Looking.Profile == agents.Manager.Profile;
        return Math.Max(1, isShared ? places - 1 : places);
    }

    /// <summary>What the settings say of the server of this profile's model.</summary>
    private static Server ReadOf(IConfiguration settings, string profile) =>
        SettingsSection.Read(settings, ConfigurationPath.Combine(Section, profile),
        [
            SettingRule<Server>.ForName(nameof(Server.StartWith)),
            SettingRule<Server>.For(nameof(Server.AnswersAtOnce), server => server.AnswersAtOnce, AtOnceRange)
        ]);

    /// <summary>
    /// What to tell the person when the server of a model in use isn't running or runs another model, with how to
    /// start the right one; none when each is as it should be. A model with no command here is not asked after.
    /// </summary>
    public static async Task<string?> FindWrongAsync(IConfiguration settings)
    {
        var models = CoreSettingsBinding.From(settings).Llm;
        foreach (var profile in AgentModels.FindProfiles(settings))
        {
            var command = ReadOf(settings, profile).StartWith;
            var model = ChosenModel.OptionsOf(models, profile);
            if (string.IsNullOrWhiteSpace(command) ||
                !Uri.TryCreate(model.Endpoint, UriKind.Absolute, out var address) ||
                !BenchComposition.IsThisComputer(address)) continue;

            var running = await ListRunningAsync(address);
            if (running?.Any(one => one.IsCalled(model.Model)) != true)
                return Tell(model.Model, running, address.Authority, command);
        }

        return null;
    }

    /// <summary>The words for a server that doesn't run this model.</summary>
    private static string Tell(string model, IReadOnlyList<Running>? running, string address, string command)
    {
        var silent = new ModelServerSilentHoles(model, address, command);
        if (running is null) return MessageText.Format(ServerUserText.ModelServerSilent, silent);
        if (running.Count == 0) return MessageText.Format(ServerUserText.ModelServerUnread, silent);

        // The name comes from outside, so only plain letters of it reach the screen.
        var name = string.Concat(running[0].Id!.Where(letter => letter is >= ' ' and <= '~').Take(MostLetters));
        var another = new ModelServerRunsAnotherHoles(model, name, address, command);
        return MessageText.Format(ServerUserText.ModelServerRunsAnother, another);
    }

    /// <summary>
    /// What the server there runs, each with the name it gives; none of them when it doesn't say, and nothing at all
    /// when no server answers in time.
    /// </summary>
    /// <seealso href="https://github.com/ggml-org/llama.cpp/tree/master/tools/server">llama.cpp's server: GET /v1/models</seealso>
    private static async Task<IReadOnlyList<Running>?> ListRunningAsync(Uri address)
    {
        // It is asked on this computer, so it may not send the question on to another.
        using var straight = new HttpClientHandler { AllowAutoRedirect = false };
        using var http = new HttpClient(straight)
        {
            Timeout = Patience,
            MaxResponseContentBufferSize = MostBytes
        };
        try
        {
            var said = await http.GetByteArrayAsync(new Uri(address, "/v1/models"));
            var listing = JsonSerializer.Deserialize<Listing>(said, JsonSerializerOptions.Web);
            return [.. (listing?.Data ?? []).OfType<Running>().Where(one => one.Id is not null)];
        }
        catch (Exception silent) when (silent is TaskCanceledException or
                                           HttpRequestException { HttpRequestError: HttpRequestError.ConnectionError })
        {
            return null;
        }
        catch (Exception unread) when (unread is HttpRequestException or JsonException)
        {
            return [];
        }
    }

    /// <summary>What the settings say of one model's server.</summary>
    private sealed record Server
    {
        /// <summary>The command a person starts it with.</summary>
        public string StartWith { get; init; } = "";

        /// <summary>How many questions it answers at once, as that command has it.</summary>
        public int AnswersAtOnce { get; init; } = 1;
    }

    /// <summary>The models a server says it runs.</summary>
    private sealed record Listing(IReadOnlyList<Running?>? Data);

    /// <summary>One of them, by its own name and the others its requests may give it.</summary>
    /// <param name="Id">Its own name, which a newer server makes of where the model is from.</param>
    /// <param name="Aliases">Its other names, left as they came, since an odd one may not hide the name above.</param>
    private sealed record Running(string? Id, JsonElement Aliases)
    {
        /// <summary>Whether this is one of its names, to the letter.</summary>
        public bool IsCalled(string name) => Id == name ||
            Aliases.ValueKind is JsonValueKind.Array && Aliases.EnumerateArray().Any(alias =>
                alias.ValueKind is JsonValueKind.String && alias.ValueEquals(name));
    }
}
