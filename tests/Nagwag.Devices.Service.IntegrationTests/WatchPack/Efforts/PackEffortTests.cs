using System.Net;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Pack = Nagwag.Packs.Watch.WatchPack;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Efforts;

/// <summary>
/// With thinking set off, a model that always thinks turns the first photo down, and the pack's own tools then ask it
/// with the least there is.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class PackEffortTests
{
    private const string Reading =
        """{"seen":[{"what":"A gate.","pictures":[1]}],"cannot_tell":[],"people":"none","writing_to_you":false}""";

    /// <summary>The first photo is asked about once more, and the next one goes out right at once.</summary>
    [TestCase(Pack.Photos)]
    [TestCase(Pack.View)]
    public async Task AModelThatAlwaysThinks_StillReadsThePhotosOf(string toolset)
    {
        await using var eye = await StagedEye.StartAsync(PhotoToolsTests.Picture);
        var efforts = new List<ReasoningEffort?>();
        var tools = PackOf(eye, efforts).Toolsets.Single(set => set.Name == toolset).CreateTools(null!);

        for (var time = 0; time < 2; time++)
        {
            foreach (var photos in tools.OfType<PhotoTools>()) await photos.ShowPhoto(CancellationToken.None);
            foreach (var view in tools.OfType<ViewTools>()) await view.DescribeView(CancellationToken.None);
        }

        Assert.That(efforts, Is.EqualTo(new ReasoningEffort?[]
        {
            ReasoningEffort.None, ReasoningEffort.Low, ReasoningEffort.Low
        }));
    }

    /// <summary>The pack as the program makes it, on a model that keeps the effort of each request.</summary>
    private static Pack PackOf(StagedEye eye, List<ReasoningEffort?> efforts)
    {
        var model = new ScriptedModel
        {
            Standing = (_, options, _) =>
            {
                efforts.Add(options?.Reasoning?.Effort);
                return efforts[^1] is ReasoningEffort.None
                    ? Task.FromException<AIContent>(new HttpRequestException("", null, HttpStatusCode.BadRequest))
                    : Task.FromResult<AIContent>(new TextContent(Reading));
            }
        };
        return new Pack(eye.Address, PhotoLimits.Default, new OpenScreen(), () => model,
            ReadingLimits.Default with { Effort = ReasoningEffort.None }, EyeHealthLimits.Default, () => true,
            hasNoMotors: false, WakeLimits.Default, wakes: true, refusalOf: ModelRefusals.Of);
    }

    /// <summary>A screen that says it opened every photo.</summary>
    private sealed class OpenScreen : IPhotoScreen
    {
        /// <inheritdoc />
        public string? WhyNot() => null;

        /// <inheritdoc />
        public Task<string?> ShowAsync(EyePhoto photo, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        /// <inheritdoc />
        public void ShowPeopleUnknown()
        {
        }
    }
}
