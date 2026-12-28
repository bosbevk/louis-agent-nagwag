using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos.Cutting;

namespace Nagwag.Packs.Watch.Tests.Photos.Cutting;

/// <summary>
/// The part of a photo that is cut for a place: half the place's size round it on each side, or a tenth for a close
/// one, never less than 0.12 across and 0.20 down, and always inside the photo.
/// </summary>
public sealed class CloserAreaTests
{
    /// <summary>A place's left, top, width and height, and those of its cut, written out.</summary>
    [TestCase(Closeness.WithRoom, 0.4, 0.4, 0.2, 0.2, 0.3, 0.3, 0.4, 0.4, TestName = "InTheMiddle_WithRoom")]
    [TestCase(Closeness.Close, 0.4, 0.4, 0.2, 0.2, 0.38, 0.38, 0.24, 0.24, TestName = "InTheMiddle_Close")]
    [TestCase(Closeness.WithRoom, 0, 0.4, 0.2, 0.2, 0, 0.3, 0.4, 0.4, TestName = "AtTheLeft_WithRoom")]
    [TestCase(Closeness.Close, 0, 0.4, 0.2, 0.2, 0, 0.38, 0.24, 0.24, TestName = "AtTheLeft_Close")]
    [TestCase(Closeness.WithRoom, 0.8, 0.4, 0.2, 0.2, 0.6, 0.3, 0.4, 0.4, TestName = "AtTheRight_WithRoom")]
    [TestCase(Closeness.Close, 0.8, 0.4, 0.2, 0.2, 0.76, 0.38, 0.24, 0.24, TestName = "AtTheRight_Close")]
    [TestCase(Closeness.WithRoom, 0.4, 0, 0.2, 0.2, 0.3, 0, 0.4, 0.4, TestName = "AtTheTop_WithRoom")]
    [TestCase(Closeness.WithRoom, 0.4, 0.8, 0.2, 0.2, 0.3, 0.6, 0.4, 0.4, TestName = "AtTheBottom_WithRoom")]
    [TestCase(Closeness.WithRoom, 0.5, 0.5, 0.02, 0.02, 0.45, 0.41, 0.12, 0.2, TestName = "Tiny_WithRoom")]
    [TestCase(Closeness.Close, 0.5, 0.5, 0.02, 0.02, 0.45, 0.41, 0.12, 0.2, TestName = "Tiny_Close")]
    [TestCase(Closeness.WithRoom, 0.98, 0.98, 0.02, 0.02, 0.88, 0.8, 0.12, 0.2, TestName = "TinyInTheCorner")]
    [TestCase(Closeness.WithRoom, 0.1, 0.1, 0.8, 0.8, 0, 0, 1, 1, TestName = "Large_WithRoom")]
    [TestCase(Closeness.Close, 0.1, 0.1, 0.8, 0.8, 0.02, 0.02, 0.96, 0.96, TestName = "Large_Close")]
    public void APlace_IsCutWithItsRoom(Closeness how, double left, double top, double width, double height,
        double cutLeft, double cutTop, double cutWidth, double cutHeight)
    {
        var cut = CloserArea.GrowAround(new ViewArea(left, top, width, height), how);

        Assert.That((cut.Left, cut.Top, cut.Width, cut.Height),
            Is.EqualTo((cutLeft, cutTop, cutWidth, cutHeight)).Within(1e-9));
    }
}
