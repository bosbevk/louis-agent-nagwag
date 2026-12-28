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

    /// <summary>An answer with nothing beside its words has no note.</summary>
    [Test]
    public void NothingBesideTheWords_IsNoNote() => Assert.That(RefusalNote.FindIn(null), Is.Null);

    /// <summary>The refusal in this <c>_meta</c>, read as it came over the wire.</summary>
    private static ToolRefusal? Read(string meta) => RefusalNote.FindIn(JsonNode.Parse(meta)!.AsObject());
}
