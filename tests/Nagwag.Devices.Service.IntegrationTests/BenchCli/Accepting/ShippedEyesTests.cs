using System.Text.Json;
using Nagwag.Bench.Cli.Starting.Accepting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Accepting;

/// <summary>
/// The hashes the chat ships with are the ones of this repository's own Eye. A changed tool turns this red until
/// somebody renews the list on purpose, by running it with LOUIS_UPDATE_GOLDEN=1.
/// </summary>
[TestFixture]
[Category("Integration")]
[NonParallelizable]
public sealed class ShippedEyesTests
{
    private static readonly JsonSerializerOptions Readable = new() { WriteIndented = true };

    [Test]
    public async Task TheShippedList_IsThisRepositorysEye()
    {
        var made = new AcceptedEyes(await HashesAsync(hasNoMotors: false), await HashesAsync(hasNoMotors: true));

        Golden.Match($"src/Nagwag.Bench.Cli/{AcceptedEyes.FileName}", JsonSerializer.Serialize(made, Readable));
    }

    /// <summary>One hash for each set of parts such an Eye may have, since each set has its own tools.</summary>
    private static async Task<IReadOnlyList<string>> HashesAsync(bool hasNoMotors)
    {
        await using var eye = await PretendEye.StartAsync(hasNoMotors: hasNoMotors);
        // The two sensors that notice share one tool, so it goes only when both are missing.
        EyePart[][] groups = [[EyePart.MotionSensor, EyePart.Radar], [EyePart.HeatCamera], [EyePart.Speaker]];

        List<string> hashes = [];
        for (var missing = 0; missing < 1 << groups.Length; missing++)
        {
            var parts = new EyeParts([.. groups.Where((_, at) => (missing & (1 << at)) != 0).SelectMany(one => one)]);
            hashes.Add(await ChatProgram.HashOfAsync(hasNoMotors, parts));
        }

        return hashes;
    }
}
