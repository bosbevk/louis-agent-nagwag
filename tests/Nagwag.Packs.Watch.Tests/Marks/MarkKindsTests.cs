using Nagwag.Packs.Watch.Marks;

namespace Nagwag.Packs.Watch.Tests.Marks;

/// <summary>A sentence of the reader's that names a person is told from one that only sounds like it.</summary>
public sealed class MarkKindsTests
{
    /// <summary>Whole words count, one or several, in any case and beside any mark.</summary>
    [TestCase("Somebody may be behind the curtain", true)]
    [TestCase("two FIGURES, by the gate", true)]
    [TestCase("the women's coats", true)]
    [TestCase("a person-shaped shadow", true)]
    [TestCase("no person", true)]
    [TestCase("a manhole and a surface", false)]
    [TestCase("the corner behind the car", false)]
    [TestCase("", false)]
    public void MayMeanAPerson_KnowsWholeWords(string words, bool may) =>
        Assert.That(MarkKinds.MayMeanAPerson(words), Is.EqualTo(may));
}
