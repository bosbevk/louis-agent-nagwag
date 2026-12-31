using Nagwag.Bench.Cli.Awake.Placing;

namespace Nagwag.Bench.Cli.Tests.Awake.Placing;

/// <summary>
/// Nobody reads "person 1". Whoever has no better word is somebody, and a man or a woman keeps their name.
/// </summary>
public sealed class SomebodyWordsTests
{
    /// <summary>What a model or the program wrote, and what the person reads of it.</summary>
    [TestCase("Person 1 walks to the gate.", "Somebody walks to the gate.")]
    [TestCase("I see person 1's bag.", "I see somebody's bag.")]
    [TestCase("Person 1 waves, and person 2 waits. Person 1 leaves.",
        "Somebody waves, and somebody else waits. Somebody leaves.")]
    [TestCase("It looks like person 2 again.", "It looks like somebody from before.")]
    [TestCase("Man 1 talks to woman 2.", "Man 1 talks to woman 2.")]
    [TestCase("I see 1 person, maybe 2.", "I see 1 person, maybe 2.")]
    [TestCase("The person 1st in line, 10 persons in all.", "The person 1st in line, 10 persons in all.")]
    public void NobodyIsCalledByANumberAlone(string written, string read) =>
        Assert.That(SomebodyWords.Tell(written), Is.EqualTo(read));
}
