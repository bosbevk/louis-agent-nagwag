using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Hosting.Composition;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// The parts a composition runs as pretend: each kept once, in the enum's order, and only the contract's own parts.
/// </summary>
public class FittedCompositionTests
{
    /// <summary>
    /// A part named twice is kept once, and the parts come out in the enum's order, however they went in.
    /// </summary>
    [Test]
    public void ThePretendParts_AreKeptOnceEach_InTheEnumsOrder()
    {
        var composition = new FittedComposition(
            [DevicePart.BoardLink, DevicePart.Radar, DevicePart.CameraModule, DevicePart.Radar]);

        Assert.That(composition.PretendParts,
            Is.EqualTo(new[] { DevicePart.CameraModule, DevicePart.Radar, DevicePart.BoardLink }));
    }

    /// <summary>
    /// A part that isn't one of the contract's is refused, naming the list, while the same list without it is kept.
    /// </summary>
    [Test]
    public void AnUndefinedPart_IsRefused_NamingTheList()
    {
        const DevicePart undefined = (DevicePart)99;

        var refused = Assert.Throws<ArgumentException>(() => _ = new FittedComposition([DevicePart.Radar, undefined]));
        var kept = new FittedComposition([DevicePart.Radar]);

        Assert.Multiple(() =>
        {
            Assert.That(refused?.ParamName, Is.EqualTo("pretendParts"));
            Assert.That(kept.PretendParts, Is.EqualTo(new[] { DevicePart.Radar }));
        });
    }
}
