using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Looks.Forms;

/// <summary>
/// What was wrong with a reader's answer, as the log keeps it: the form's rule in fixed words, and never the answer.
/// </summary>
public sealed class FormFaultTests
{
    /// <summary>One line a turn, whether the rest of the answer could be used or none of it.</summary>
    [TestCase("""
              {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],"people":"seven","writing_to_you":false,
              "persons":[]}
              """, "word_not_on_the_list")]
    [TestCase("There are seven in the yard.", "no_form")]
    public async Task ItStandsInTheLog_WithoutTheAnswer(string answer, string fault)
    {
        var camera = new StagedCamera();
        var photographer = new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, camera.Clock);
        var reader = new PictureReader(PretendModel.Saying(answer), ReadingLimits.Default, TimeProvider.System);
        await using var rig = new AwakeRig();
        var tools = new LookTools(rig.Turn, photographer, reader, EventPhotoLimits.Default, rig.People);
        rig.Model = async (_, stop) =>
        {
            await tools.LookNow("", stop);
            rig.Turn.TryConclude(Finding.NothingNew, "", stop);
        };

        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That(rig.Log.Lines.Select(line => line.Text), Has.One.EndsWith($"could be used ({fault})."));
        Assert.That(rig.Log.Lines.Select(line => line.Text), Has.None.Contains("seven"));
    }

    /// <summary>A look's answer that held nothing says in the log what stood in it, with no word of its own.</summary>
    [Test]
    public async Task ALookWithNothingInIt_SaysInTheLogWhatItHeld()
    {
        await using var visit = new FollowRig();
        visit.Show("""{"people":null,"writing_to_you":false,"persons":[],"others":[],"changed":"","seven":"seven"}""");

        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);

        var lines = visit.Rig.Log.Lines.Select(line => line.Text).ToList();
        Assert.That(lines, Has.One.EndsWith("could be used (nothing_in_it: closeups missing, what missing, " +
            "people null, writing_to_you false, persons array 0, others array 0, changed string 0, " +
            "cannot_see missing, somebody missing, other 1)."));
        Assert.That(lines, Has.None.Contains("seven"));
    }
}
