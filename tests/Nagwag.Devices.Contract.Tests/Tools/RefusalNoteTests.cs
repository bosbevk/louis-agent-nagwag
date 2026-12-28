using System.Text.Json.Nodes;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Contract.Tests.Tools;

/// <summary>
/// The note beside a refusal's words, as it is written and as it is read back. What is read comes from outside, so
/// only the exact note counts, and anything else is no note.
/// </summary>
public class RefusalNoteTests
{
    /// <summary>
    /// A refusal by the state, and one by a change of it, are each written exactly so, and read back as the same.
    /// </summary>
    [TestCase(ToolRefusal.StateRefused, """{"nagwag/refusal":{"code":"state_refused"}}""")]
    [TestCase(ToolRefusal.StateChanged, """{"nagwag/refusal":{"code":"state_changed"}}""")]
    public void EachRefusal_IsWrittenAndReadBack(ToolRefusal why, string written)
    {
        var meta = RefusalNote.MetaOf(why);

        Assert.Multiple(() =>
        {
            Assert.That(meta.ToJsonString(), Is.EqualTo(written));
            Assert.That(RefusalNote.FindIn(meta), Is.EqualTo(why));
        });
    }

    /// <summary>What another library or server puts beside the note doesn't hide it.</summary>
    [Test]
    public void BesideAnotherNote_ItIsStillRead() =>
        Assert.That(Read("""{"another/note":[1],"nagwag/refusal":{"code":"state_changed"}}"""),
            Is.EqualTo(ToolRefusal.StateChanged));

    /// <summary>Anything but the exact note is none, and reading it never fails.</summary>
    [TestCase("""{}""")]
    [TestCase("""{"nagwag/refusal":null}""")]
    [TestCase("""{"nagwag/refusal":"state_changed"}""")]
    [TestCase("""{"nagwag/refusal":["state_changed"]}""")]
    [TestCase("""{"nagwag/refusal":0}""")]
    [TestCase("""{"nagwag/refusal":{}}""")]
    [TestCase("""{"nagwag/refusal":{"code":null}}""")]
    [TestCase("""{"nagwag/refusal":{"code":0}}""")]
    [TestCase("""{"nagwag/refusal":{"code":""}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"\ud800"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"state_lost"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"STATE_CHANGED"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"StateChanged"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"state_changed "}}""")]
    [TestCase("""{"nagwag/refusal":{"Code":"state_changed"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"state_changed","times":9}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"other","code":"state_changed"}}""")]
    [TestCase("""{"nagwag/refusal":{"code":"other"},"nagwag/refusal":{"code":"state_changed"}}""")]
    [TestCase("""{"Nagwag/Refusal":{"code":"state_changed"}}""")]
    public void AnythingElse_IsNoNote(string meta) => Assert.That(Read(meta), Is.Null);

    /// <summary>An answer with nothing beside its words has no note, and no seconds.</summary>
    [Test]
    public void NothingBesideTheWords_IsNoNote() =>
        Assert.That((RefusalNote.FindIn(null), RefusalNote.FindSecondsIn(null)),
            Is.EqualTo(((ToolRefusal?)null, (int?)null)));

    /// <summary>A photo asked for too soon carries its seconds beside the code, and a busy camera none.</summary>
    [TestCase(ToolRefusal.TooSoon, 7, """{"nagwag/refusal":{"code":"too_soon"},"nagwag/seconds-left":7}""")]
    [TestCase(ToolRefusal.CameraBusy, null, """{"nagwag/refusal":{"code":"camera_busy"}}""")]
    public void TheSecondsLeft_AreWrittenBesideTheCode_AndReadBack(ToolRefusal why, int? seconds, string written)
    {
        var meta = RefusalNote.MetaOf(why, seconds);

        Assert.Multiple(() =>
        {
            Assert.That(meta.ToJsonString(), Is.EqualTo(written));
            Assert.That((RefusalNote.FindIn(meta), RefusalNote.FindSecondsIn(meta)), Is.EqualTo((why, seconds)));
        });
    }

    /// <summary>Only a whole number from 1 to 60 is a wait, and reading anything else never fails.</summary>
    [TestCase("1", 1)]
    [TestCase("60", 60)]
    [TestCase("0", null)]
    [TestCase("-1", null)]
    [TestCase("61", null)]
    [TestCase("7.5", null)]
    [TestCase("99999999999", null)]
    [TestCase("\"7\"", null)]
    [TestCase("null", null)]
    [TestCase("[7]", null)]
    [TestCase("""7,"nagwag/seconds-left":8""", null)]
    public void TheSecondsLeft_AreAWholeNumberFrom1To60_OrNone(string written, int? seconds)
    {
        var meta = JsonNode.Parse($$"""{"nagwag/seconds-left":{{written}}}""")!.AsObject();

        Assert.That(RefusalNote.FindSecondsIn(meta), Is.EqualTo(seconds));
    }

    /// <summary>The refusal in this <c>_meta</c>, read as it came over the wire.</summary>
    private static ToolRefusal? Read(string meta) => RefusalNote.FindIn(JsonNode.Parse(meta)!.AsObject());
}
