using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Contract.Tests.Camera.Pictures;

/// <summary>
/// An area lies wholly inside the view and each of its sides is a hundredth of it or more, up to and including both
/// ends; anything else can't be made, and the refusal names the number that's wrong.
/// </summary>
public sealed class ViewAreaTests
{
    /// <summary>An area inside the view is kept as given, one that touches an edge or is all of it too.</summary>
    [TestCase(0.25, 0.375, 0.5, 0.125, TestName = "AnAreaInTheMiddle_IsKept")]
    [TestCase(0, 0.4, 0.1, 0.2, TestName = "AnAreaAtTheLeftEdge_IsKept")]
    [TestCase(0.4, 0, 0.1, 0.2, TestName = "AnAreaAtTheTopEdge_IsKept")]
    [TestCase(0.9, 0.4, 0.1, 0.2, TestName = "AnAreaAtTheRightEdge_IsKept")]
    [TestCase(0.4, 0.7, 0.1, 0.3, TestName = "AnAreaAtTheBottomEdge_IsKept")]
    [TestCase(0, 0, 1, 1, TestName = "TheWholeView_IsKept")]
    [TestCase(0.5, 0.5, 0.01, 0.01, TestName = "AnAreaOfAHundredthEachWay_IsKept")]
    [TestCase(0.99, 0.99, 0.01, 0.01, TestName = "AnAreaOfAHundredthInTheFarCorner_IsKept")]
    public void AnAreaInsideTheView_IsKept(double left, double top, double width, double height)
    {
        var area = new ViewArea(left, top, width, height);

        Assert.That((area.Left, area.Top, area.Width, area.Height), Is.EqualTo((left, top, width, height)));
    }

    /// <summary>An area past any of the four edges is refused, naming what takes it there.</summary>
    [TestCase(-0.01, 0.4, 0.2, 0.2, nameof(ViewArea.Left))]
    [TestCase(1.5, 0.4, 0.2, 0.2, nameof(ViewArea.Left))]
    [TestCase(0.4, -0.01, 0.2, 0.2, nameof(ViewArea.Top))]
    [TestCase(0.4, 1.5, 0.2, 0.2, nameof(ViewArea.Top))]
    [TestCase(0.9, 0.4, 0.11, 0.2, nameof(ViewArea.Width))]
    [TestCase(0.4, 0.9, 0.2, 0.11, nameof(ViewArea.Height))]
    public void AnAreaPastAnEdge_IsRefused(double left, double top, double width, double height, string wrong) =>
        AssertRefused(left, top, width, height, wrong);

    /// <summary>An area with a side under a hundredth of the view is refused, naming the side.</summary>
    [TestCase(0.009)]
    [TestCase(0)]
    [TestCase(-0.2)]
    public void AnAreaWithASideTooShort_IsRefused(double side)
    {
        AssertRefused(0.4, 0.4, side, 0.2, nameof(ViewArea.Width));
        AssertRefused(0.4, 0.4, 0.2, side, nameof(ViewArea.Height));
    }

    /// <summary>An area with a number that isn't finite anywhere is refused, naming it.</summary>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void AnAreaWithANumberThatIsntFinite_IsRefused(double number)
    {
        AssertRefused(number, 0.4, 0.2, 0.2, nameof(ViewArea.Left));
        AssertRefused(0.4, number, 0.2, 0.2, nameof(ViewArea.Top));
        AssertRefused(0.4, 0.4, number, 0.2, nameof(ViewArea.Width));
        AssertRefused(0.4, 0.4, 0.2, number, nameof(ViewArea.Height));
    }

    /// <summary>The area can't be made, and the refusal names this number.</summary>
    private static void AssertRefused(double left, double top, double width, double height, string wrong) =>
        Assert.That(() => new ViewArea(left, top, width, height),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo(wrong));
}
