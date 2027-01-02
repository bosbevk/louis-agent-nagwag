using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>
/// The words on the photos of a visit the program follows. The short form has words of the reader's own beside its
/// choices, and only the choices are ever drawn.
/// </summary>
public sealed class FollowedMarksTests
{
    /// <summary>
    /// What he wears and how he sits stands under his name, and what the reader says he does, nowhere.
    /// </summary>
    [Test]
    public async Task OnlyTheFormsChoices_StandOnThePhoto()
    {
        await using var visit = new FollowRig(wordsWithin: 6, givesPlaces: true);

        Assert.That(await SeeAsync(visit, FollowRig.AMan(does: "ALL CLEAR")),
            Is.EqualTo(new[] { ("man 1", "black hoodie, sitting") }));
    }

    /// <summary>
    /// A photo shows only what it was read as itself. The visit remembers that he sat when a later look can't tell,
    /// and that is never drawn on that later photo.
    /// </summary>
    [Test]
    public async Task APostureOfBefore_IsNeverOnALaterPhoto()
    {
        await using var visit = new FollowRig(wordsWithin: 6, givesPlaces: true);
        var before = await SeeAsync(visit, FollowRig.AMan());

        var now = await SeeAsync(visit, FollowRig.AMan("opens a drawer", "cannot_tell", like: 1),
            "Man 1 opens a drawer.");

        Assert.That((before.Single().Words, now.Single()),
            Is.EqualTo(("black hoodie, sitting", ("man 1", "black hoodie"))));
        Assert.That(visit.Rig.Calls[^1].Looked, Does.Contain("sitting"), "the visit still knows it");
    }

    /// <summary>Whoever bends down is told of in plain words, never in the form's own spelling.</summary>
    [Test]
    public async Task SomebodyBentDown_IsToldInPlainWords()
    {
        await using var visit = new FollowRig(wordsWithin: 6, givesPlaces: true);

        var marks = await SeeAsync(visit, FollowRig.AMan(posture: "bent_down"));

        Assert.That(marks.Single().Words, Is.EqualTo("black hoodie, bent down"));
        Assert.That(visit.Rig.Calls[^1].Looked, Does.Contain("on the left, bent down, types").And.Not.Contain("bent_"));
    }

    /// <summary>What stands on the photo offered after a look with this reading.</summary>
    private static async Task<IReadOnlyList<(string Title, string Words)>> SeeAsync(FollowRig visit, string reading,
        string says = "Man 1 is there.")
    {
        visit.Show(reading);
        visit.End(Finding.SomethingNew, says);
        await visit.LookAsync("it told the person");
        return [.. visit.Rig.Offered.LastOffer!.Marks!.All.Select(mark => (mark.Title, mark.Words))];
    }
}
