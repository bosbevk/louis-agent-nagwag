using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Tests.Movements.Recording.Finds;

/// <summary>What is kept of an answer of the person finder.</summary>
public sealed class FoundInPhotoTests
{
    /// <summary>It says how many places of the photo were gone through.</summary>
    [Test]
    public void AnAnswer_SaysHowManyPlacesItLookedAt()
    {
        LookedPlace[] places = [new(new ViewArea(0, 0, 1, 1), 0.1), new(new ViewArea(0, 0, 0.55, 1), 0.05)];
        var answer = new Spotted(1, null, [], CallsForALook: false, SpotterCare.AllPieces, places);

        Assert.That(FoundInPhoto.Of(answer).PlacesLooked, Is.EqualTo(2));
    }
}
