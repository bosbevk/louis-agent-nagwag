using Nagwag.Packs.Watch.Movements.Story.Room.Maybe.Late;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Late;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Faint;

/// <summary>
/// The finder often has a faint second box beside somebody. Nobody is told of it unless the model counts them too, and
/// what is told of somebody new is never where the person they know of stands.
/// </summary>
public sealed class FaintTellingTests
{
    private const string Else = "Maybe somebody else, in the middle. I'm still looking.";

    /// <summary>
    /// A look with somebody at the left and a second box in the middle. Only a faint one the model doesn't count is
    /// left out.
    /// </summary>
    [TestCase(0.88, 0.41, 1, 1, null)]
    [TestCase(0.88, 0.5, 1, 2, Else)]
    [TestCase(0.88, 0.41, 2, 2, null)]
    [TestCase(0.45, 0.32, 0, 1, "Maybe a person, on the left. I'm still looking.")]
    public async Task AFaintSecondBox_IsToldOfOnlyWhenTheModelCountsIt(double first, double second, int counted,
        int people, string? told)
    {
        await using var rig = await LateRig.OpenAsync();

        var judged = await rig.LookAsync(rig.Photo(1), [first, second], counted);

        Assert.That(judged.Look.Found, Has.Count.EqualTo(people));
        Assert.That(rig.Judge.Maybes.TakeWaiting()?.Words, Is.EqualTo(told));
    }

    /// <summary>Somebody alone is told of, however faint.</summary>
    [Test]
    public async Task SomebodyFaintAlone_IsToldOf()
    {
        await using var rig = await LateRig.OpenAsync();

        await rig.LookAsync(rig.Photo(1), [0.36], counted: 0);

        Assert.That(rig.Judge.Maybes.TakeWaiting()?.Words, Does.StartWith("Maybe a person, on the left."));
    }

    /// <summary>
    /// Whoever was told of alone isn't called gone because a surer person is there now, since their box still is.
    /// </summary>
    [Test]
    public async Task SomebodyToldOf_IsNotGone_WhenTheyAreTheFaintOne()
    {
        await using var rig = await LateRig.OpenAsync();
        await rig.LookAsync(rig.Photo(1), [0.4], counted: 0);
        rig.Judge.Maybes.TakeWaiting();

        for (var photo = 2; photo < 5; photo++) await rig.LookAsync(rig.Photo(photo), [0.4, 0.9], counted: 1);

        Assert.That(rig.Judge.Maybes.TakeWaiting()?.Words, Is.Null);
    }

    /// <summary>
    /// They know of the one at the left. A late photo has that one and another in the middle, who is news when they
    /// aren't faint, and the line is about them whoever of the two the finder is surer of.
    /// </summary>
    [TestCase(0.9, 0.41, null)]
    [TestCase(0.9, 0.6, "in the middle")]
    [TestCase(0.6, 0.9, "in the middle")]
    public async Task InALatePhoto_OnlyTheNewOneIsNamed(double known, double other, string? place)
    {
        await using var rig = await LateRig.OpenAsync();
        await rig.LookAsync(rig.Photo(5), 1);

        await rig.LookInTheRowAsync(rig.Photo(1), [known, other]);

        var words = rig.TakeAll().Select(late => LateWords.Tell(late, rig.Rig.Follow.Rig.Clock)).SingleOrDefault();
        Assert.That(words, place is null ? Is.Null : Does.EndWith($"a person, {place}."));
    }

    /// <summary>Somebody faint who is alone in a late photo is news, as ever.</summary>
    [Test]
    public async Task SomebodyFaintAlone_InALatePhoto_IsNews()
    {
        await using var rig = await LateRig.OpenAsync();
        await rig.LookAsync(rig.Photo(5), 0);

        await rig.LookInTheRowAsync(rig.Photo(1), [0.36]);

        Assert.That(rig.TakeAll(), Has.Count.EqualTo(1));
    }
}
