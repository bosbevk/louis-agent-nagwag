using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Spotting;
using Nagwag.Bench.Cli.Tests.Spotting;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Spotting;

/// <summary>
/// The spotter opens and ends with the chat: with it off nothing of it is made, and at the end no look starts any more
/// before what is under it is let go.
/// </summary>
public sealed class SpotterStartTests
{
    /// <summary>
    /// Off, or on where no photo could go to it, nothing is opened, loaded or said. Photos that may not go to the AI
    /// count above its own switch.
    /// </summary>
    [TestCase(false, true, TestName = "SwitchedOff_NoFileIsOpened")]
    [TestCase(true, false, TestName = "PhotosOff_NoneGoesToTheSpotter")]
    public async Task NotWanted_NothingOfItIsMade(bool isOn, bool isWanted)
    {
        var made = 0;

        await using var start = await SpotterStart.MakeAsync(Settings(isOn), isWanted, _ =>
        {
            made++;
            return Task.FromResult<ISpotter>(new PretendSpotter(TimeProvider.System));
        });

        Assert.That((made, start.Said, start.Setup), Is.EqualTo((0, (string?)null, (object?)null)));
        Assert.That(start.Open(() => throw new InvalidOperationException()), Is.Null);
    }

    /// <summary>A version that has no model for it says so once, and the chat goes on without it.</summary>
    [Test]
    public async Task OnWithNoModelInThisVersion_ItIsSaid_AndNothingIsMade()
    {
        await using var start = await SpotterStart.MakeAsync(Settings(isOn: true), isWanted: true, make: null);

        Assert.That(start.Setup, Is.Null);
        Assert.That(start.Said, Is.EqualTo(
            "The spotter is on, but its model isn't in this version yet. I look at your photos without it."));
    }

    /// <summary>On, it is made on its model's settings, told in one line, and asked through the agent.</summary>
    [Test]
    public async Task SwitchedOn_ItOpensWithTheChat_AndEndsWithIt()
    {
        ModelSpottingOptions? given = null;
        var spotter = new LetGoSpotter();
        var start = await SpotterStart.MakeAsync(Settings(isOn: true), isWanted: true, options =>
        {
            given = options;
            return Task.FromResult<ISpotter>(spotter);
        });
        using var rig = new SpotterRig(start.Setup);
        var opened = start.Open(() => rig.Engines)!;

        var found = await opened.LookAsync(Photo, CancellationToken.None);
        await start.DisposeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(given?.Folder, Is.EqualTo("a-folder"));
            Assert.That(start.Said, Is.EqualTo(
                "Spotter: RF-DETR, on this computer, free. It checks each photo for people and animals."));
            Assert.That(found, Is.TypeOf<Spotted>());
            Assert.That(spotter.IsLetGo, Is.True);
            Assert.ThrowsAsync<ObjectDisposedException>(() => opened.LookAsync(Photo, CancellationToken.None));
        });
    }

    /// <summary>A look past its profile's own time is given up, so a model that hangs holds nobody.</summary>
    [Test]
    public async Task ALook_HasTheTimeOfItsProfile()
    {
        var spotter = new PretendSpotter(TimeProvider.System) { TakesToLook = Timeout.InfiniteTimeSpan };
        await using var start = await SpotterStart.MakeAsync(Settings(isOn: true, "00:00:01"), isWanted: true,
            _ => Task.FromResult<ISpotter>(spotter));
        using var rig = new SpotterRig(start.Setup);

        var answer = await start.Open(() => rig.Engines)!.LookAsync(Photo, CancellationToken.None);

        Assert.That((answer as NotSpotted)?.Why, Is.EqualTo(SpotterFailure.TooSlow));
    }

    /// <summary>A whole photo.</summary>
    private static PhotoToSpot Photo { get; } =
        new(17, new PictureToRead(new byte[] { 1 }, Strip: null), DateTimeOffset.UnixEpoch, SpotterCare.AllPieces);

    /// <summary>The committed settings with the spotter on or off, and a folder and a time of its own.</summary>
    private static IConfiguration Settings(bool isOn, string time = "00:00:10") => new ConfigurationBuilder()
        .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Spotter:On"] = isOn ? "true" : "false",
            ["ModelSpotting:spotter:Folder"] = "a-folder",
            ["Llm:Profiles:spotter:Timeout"] = time
        })
        .Build();

    /// <summary>A spotter that knows whether it was let go.</summary>
    private sealed class LetGoSpotter : ISpotter, IAsyncDisposable
    {
        /// <summary>Whether it was.</summary>
        public bool IsLetGo { get; private set; }

        /// <inheritdoc />
        public Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken) =>
            Task.FromResult<SpotterAnswer>(
                new Spotted(photo.Number, photo.TakenAt, [], CallsForALook: false, photo.Care));

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            IsLetGo = true;
            return ValueTask.CompletedTask;
        }
    }
}
