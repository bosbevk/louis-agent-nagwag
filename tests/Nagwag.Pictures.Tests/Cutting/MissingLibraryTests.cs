using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Tests.Cutting;

/// <summary>Which faults say that the drawing library itself can't be used.</summary>
public sealed class MissingLibraryTests
{
    /// <summary>
    /// A library that isn't there and one of another version both stop a drawing type as it is first used. The same
    /// fault from anywhere else is a fault of its own.
    /// </summary>
    [TestCase(true, true)]
    [TestCase(false, false)]
    public void ALibraryOfAnotherVersion_CountsAsMissing(bool isAtFirstUse, bool isMissing)
    {
        Exception fault = new InvalidOperationException("Another version.");
        if (isAtFirstUse) fault = new TypeInitializationException("SkiaSharp.SKObject", fault);

        Assert.That(OpenedPicture.IsMissingLibrary(fault), Is.EqualTo(isMissing));
    }
}
