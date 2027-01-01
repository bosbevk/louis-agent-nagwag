using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Tests.Numbers;
using Nagwag.Spotter.RfDetr.Tests.Running;
using Nagwag.Testing;

namespace Nagwag.Spotter.RfDetr.Tests.Spotting;

/// <summary>A spotter over an interface with no runtime, with the finds a test says every run gives.</summary>
internal sealed class SpotterRig : IDisposable
{
    public SpotterRig(RfDetrLimits? limits = null)
    {
        Finds(new Outputs());
        var kept = limits ?? new RfDetrLimits();
        var engine = new LookEngine(LoadedModel.Load(Calls, [1], 4), LookPieces.ForTheProcessor, kept);
        Spotter = new RfDetrSpotter(engine, kept, Clock);
    }

    public FakeOpenVino Calls { get; } = new();

    public FakeTimeProvider Clock { get; } = new();

    public RfDetrSpotter Spotter { get; }

    /// <summary>How many times the model has run.</summary>
    public int Runs => Calls.Log.Count(call => call == "Infer");

    /// <summary>A real night photo of the pretend camera's, which has no strip.</summary>
    public static PictureToRead Photo { get; } = new(
        File.ReadAllBytes(
            RepositoryFolder.PathFromSource("src/Nagwag.Devices.Emulators/Camera/Pictures/night-002.jpg")),
        Strip: null);

    /// <summary>Makes every run from now on find these.</summary>
    public void Finds(Outputs outputs)
    {
        Calls.Outputs["dets"] = (OpenVinoElement.F32, [1, 300, 4], outputs.Dets);
        Calls.Outputs["labels"] = (OpenVinoElement.F32, [1, 300, 91], outputs.Labels);
    }

    /// <summary>One look at the night photo.</summary>
    public async Task<Spotted> LookAsync(
        SpotterCare care = SpotterCare.AllPieces, CancellationToken cancellationToken = default) =>
        (Spotted)await Spotter.LookAsync(new PhotoToSpot(1, Photo, null, care), cancellationToken);

    public void Dispose() => Calls.Dispose();
}
