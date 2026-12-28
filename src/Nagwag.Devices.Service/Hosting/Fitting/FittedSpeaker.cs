using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Service.Speech;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Hosting.Fitting;

/// <summary>What the speaker brings once fitted: its settings, its turn and its tool.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0137-a-host-composes-through-one-builder.md">the framework's ADR 0137: the shape of a builder</seealso>
internal static class FittedSpeaker
{
    /// <summary>Serves the speaker with one set of limits shared by its tool and its turn.</summary>
    public static void Register(IServiceCollection services, ISpeaker speaker)
    {
        services.AddSingleton(speaker);
        services.AddSingleton<IValidateOptions<SpeechOptions>, SpeechOptionsValidator>();
        SpeechOptions.AddTo(services).ValidateOnStart();
        services.AddSingleton(CreateLimits);
        services.AddSingleton<SpeechTurn>();
        services.AddSingleton<SpeechTools>();
        services.AddOptions<McpServerOptions>()
            .Configure<SpeechTools>((server, speechTools) => FittedParts.AddTools(server, speechTools.ServerTools));
    }

    /// <summary>The speaker's limits, from its checked settings.</summary>
    private static SpeechLimits CreateLimits(IServiceProvider services) =>
        services.GetRequiredService<IOptions<SpeechOptions>>().Value.ToLimits();
}
