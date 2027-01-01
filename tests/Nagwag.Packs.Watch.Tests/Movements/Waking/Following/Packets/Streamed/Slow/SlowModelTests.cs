namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Slow;

/// <summary>A model on a laptop keeps up with a photo every half second, and misses nobody for it.</summary>
public sealed class SlowModelTests
{
    /// <summary>A minute of people who walk past, go and come back, one digit for each photo.</summary>
    private const string PeopleWalkPast =
        "00000000000011111111111111111111110100000000000001110111111111111" +
        "11110100000000000000000111111111111111111111111110100100000000000";

    /// <summary>
    /// How late a set may be answered: far more than the model needs, and far less than a set that is passed over
    /// until the photos are over.
    /// </summary>
    private static readonly TimeSpan Late = TimeSpan.FromSeconds(25);

    /// <summary>
    /// No set is answered long after its newest photo, and whoever the person finder had on a photo is in a set.
    /// </summary>
    [Test]
    public async Task WhilePeopleWalkPast_NoSetIsAnsweredLate()
    {
        await using var evening = new SlowEvening();
        await evening.PlayAsync(PeopleWalkPast, movesEvery: 9);

        var ages = evening.Ages;
        TestContext.Out.WriteLine($"Sets: {ages.Count}, middle {ages[ages.Count / 2]}, worst {ages[^1]}. " +
            $"Looks: {evening.Looks}.");
        Assert.Multiple(() =>
        {
            Assert.That(ages[^1], Is.LessThan(Late));
            Assert.That(evening.Missed, Is.Empty);
        });
    }
}
