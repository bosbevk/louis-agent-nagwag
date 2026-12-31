using System.Text.Json;
using Nagwag.Devices.Contract.Kept;

namespace Nagwag.Devices.Contract.Tests.Kept;

/// <summary>
/// A photo's number is its own across every start of the Eye, has an order within one start only, and is read back
/// from nothing but a number the Eye could have given.
/// </summary>
public class KeptNumberTests
{
    /// <summary>However often the Eye is started, no two starts give the same first number.</summary>
    [Test]
    public void TwoStarts_NeverShareANumber()
    {
        var firsts = Enumerable.Range(0, 1000).Select(_ => new KeptNumber(StartName.New(), 1)).ToList();

        Assert.That(firsts.Distinct().Count(), Is.EqualTo(1000));
    }

    /// <summary>Within one start a later number is after an earlier one, never the other way or after itself.</summary>
    [Test]
    public void WithinOneStart_NumbersHaveAnOrder()
    {
        var start = StartName.New();
        var second = new KeptNumber(start, 2);
        var tenth = new KeptNumber(start, 10);

        Assert.Multiple(() =>
        {
            Assert.That(tenth.IsAfter(second), Is.True);
            Assert.That(second.IsAfter(tenth), Is.False);
            Assert.That(second.IsAfter(new KeptNumber(start, 2)), Is.False);
            Assert.That(tenth.IsFromSameStartAs(second), Is.True);
        });
    }

    /// <summary>
    /// Numbers of two starts are told apart, and asking which came later is refused, so a restart never looks like a
    /// loss.
    /// </summary>
    [Test]
    public void AcrossTwoStarts_ThereIsNoOrder()
    {
        var before = new KeptNumber(StartName.New(), 40);
        var after = new KeptNumber(StartName.New(), 41);

        Assert.Multiple(() =>
        {
            Assert.That(after.IsFromSameStartAs(before), Is.False);
            Assert.That(() => after.IsAfter(before), Throws.ArgumentException);
        });
    }

    /// <summary>A number travels as its start's text and its place, and comes back the same.</summary>
    [Test]
    public void ANumber_TravelsAndComesBackTheSame()
    {
        var number = new KeptNumber(StartName.New(), 41);

        var json = JsonSerializer.Serialize(number, KeptWire.Options);

        Assert.Multiple(() =>
        {
            Assert.That(json, Is.EqualTo($$"""{"start":"{{number.Start}}","place":41}"""));
            Assert.That(JsonSerializer.Deserialize<KeptNumber>(json, KeptWire.Options), Is.EqualTo(number));
        });
    }

    /// <summary>What names no photo is refused, never read as some number.</summary>
    [TestCase("""{"start":"3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34","place":0}""", TestName = "Refused_PlaceNought")]
    [TestCase("""{"start":"3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34","place":-1}""", TestName = "Refused_BelowNought")]
    [TestCase("""{"start":"3f2b8c1e-5d47-4a90-9e1b-6c0d2f7a8b34"}""", TestName = "Refused_NoPlace")]
    [TestCase("""{"place":3}""", TestName = "Refused_NoStart")]
    [TestCase("""{"start":"00000000-0000-0000-0000-000000000000","place":3}""", TestName = "Refused_EmptyStart")]
    [TestCase("""{"start":"the last one","place":3}""", TestName = "Refused_WordsForAStart")]
    [TestCase("""{"start":7,"place":3}""", TestName = "Refused_ANumberForAStart")]
    public void WhatIsNoNumber_IsRefused(string json) =>
        Assert.That(() => JsonSerializer.Deserialize<KeptNumber>(json, KeptWire.Options),
            Throws.InstanceOf<JsonException>().Or.InstanceOf<ArgumentException>());

    /// <summary>A default name, which C# can always make, is no start's, so it is never sent or numbered.</summary>
    [Test]
    public void ADefaultStart_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => new KeptNumber(default, 1), Throws.ArgumentException);
            Assert.That(() => JsonSerializer.Serialize(default(StartName), KeptWire.Options),
                Throws.InstanceOf<JsonException>());
        });
}
