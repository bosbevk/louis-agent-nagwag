using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Testing.Spotting;
using static Nagwag.Packs.Watch.Testing.Spotting.SpotterPhotos;

namespace Nagwag.Packs.Watch.Tests.Spotting;

/// <summary>The pretend spotter keeps the contract, finds what a test gave it and keeps what it was asked.</summary>
public class PretendSpotterTests
{
    /// <summary>What every spotter does, the pretend one too.</summary>
    [TestCaseSource(typeof(SpotterContract), nameof(SpotterContract.Cases))]
    public Task ItKeepsTheContract(Func<ISpotter, PictureToRead, Task> check) =>
        check(new PretendSpotter(new FakeTimeProvider()), Unread);

    /// <summary>It finds nothing until a test gives it boxes, and then exactly those.</summary>
    [Test]
    public async Task ItsBoxes_ComeBackAsGiven()
    {
        var spotter = new PretendSpotter(new FakeTimeProvider());
        var box = new SpottedBox(SpottedKind.Animal, new ViewArea(0.1, 0.2, 0.3, 0.4), 0.8);

        var before = await spotter.LookAsync(Photo(1), CancellationToken.None).WaitAsync(Patience);
        spotter.Boxes = [box];
        var after = await spotter.LookAsync(Photo(2), CancellationToken.None).WaitAsync(Patience);

        Assert.That(((Spotted)before).Boxes, Is.Empty);
        Assert.That(((Spotted)after).Boxes, Is.EqualTo(new[] { box }));
    }

    /// <summary>Something faint calls for a look only when a test says so, and that adds no box.</summary>
    [Test]
    public async Task ItCallsForALook_OnlyWhenATestSaysSo()
    {
        var spotter = new PretendSpotter(new FakeTimeProvider());

        var before = await spotter.LookAsync(Photo(1), CancellationToken.None).WaitAsync(Patience);
        spotter.CallsForALook = true;
        var after = await spotter.LookAsync(Photo(2), CancellationToken.None).WaitAsync(Patience);

        Assert.That(((Spotted)before).CallsForALook, Is.False);
        Assert.That(((Spotted)after).CallsForALook, Is.True);
        Assert.That(((Spotted)after).Boxes, Is.Empty);
    }

    /// <summary>It keeps the numbers of the latest hundred photos, and no picture.</summary>
    [Test]
    public async Task ItKeepsNumbers_AtMostAHundred()
    {
        var spotter = new PretendSpotter(new FakeTimeProvider());

        for (var number = 1; number <= 101; number++)
            await spotter.LookAsync(Photo(number), CancellationToken.None).WaitAsync(Patience);

        var asked = spotter.Asked;
        Assert.That(asked, Has.Count.EqualTo(100));
        Assert.That(asked[0], Is.EqualTo(2));
        Assert.That(asked[99], Is.EqualTo(101));
    }
}
