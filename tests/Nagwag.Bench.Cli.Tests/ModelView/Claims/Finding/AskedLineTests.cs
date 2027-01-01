using Nagwag.Bench.Cli.Listening;
using Nagwag.Bench.Cli.ModelView.Claims.Finding;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Finding;

/// <summary>What a line of the person's asks for that only a tool can tell.</summary>
public sealed class AskedLineTests
{
    [TestCase("anybody there now?", nameof(ClaimKind.Now))]
    [TestCase("Is anybody outside?", nameof(ClaimKind.Now))]
    [TestCase("who is there?", nameof(ClaimKind.Now))]
    [TestCase("how are you", nameof(ClaimKind.Health))]
    [TestCase("How is the Eye?", nameof(ClaimKind.Health))]
    [TestCase("is the camera hot?", nameof(ClaimKind.Health))]
    [TestCase("what happened today", nameof(ClaimKind.Record))]
    [TestCase("who was here this morning?", nameof(ClaimKind.Record))]
    [TestCase("did anybody come by last night?", nameof(ClaimKind.Record))]
    [TestCase("show me all pics with the guy with the blue shirt", nameof(ClaimKind.Record))]
    [TestCase("look closer at their hands", nameof(ClaimKind.Photo))]
    [TestCase("Look again, please", nameof(ClaimKind.Photo))]
    [TestCase("take a closer look at the gate", nameof(ClaimKind.Photo))]
    [TestCase("what's in his hands?", nameof(ClaimKind.Photo))]
    [TestCase("what are they holding?", nameof(ClaimKind.Photo))]
    [TestCase("what was in his hands last night?", null)]
    [TestCase("do you see anybody?", null)]
    [TestCase("take a picture of the gate", null)]
    [TestCase("show me all photos", null)]
    [TestCase("is there a dog in the photo?", null)]
    [TestCase("what was she holding?", null)]
    [TestCase("turn 7 degrees left", null)]
    [TestCase("who are you?", null)]
    [TestCase("thanks", null)]
    public void ALine_WantsOneKindOfTool(string line, string? wanted) =>
        Assert.That(new AskedLine(line).Wants?.ToString(), Is.EqualTo(wanted));

    /// <summary>The words looked for are the person's own, without those that say nothing of what was seen.</summary>
    [TestCase("show me all pics with the guy with the blue shirt", "guy blue shirt", "")]
    [TestCase("All photos of the woman in the red dress from last night, please", "woman red dress", "last night")]
    [TestCase("show me the pictures you took yesterday", "", "yesterday")]
    public void WordsAndDay_AreTakenFromTheLine(string line, string words, string day)
    {
        var asked = new AskedLine(line);

        Assert.That((asked.Words, asked.Day), Is.EqualTo((words, day)));
    }

    /// <summary>Only a line that asks for a whole day and nothing more is answered without the model.</summary>
    [TestCase("What happened today?", true)]
    [TestCase("ok, what has all happened here last night", true)]
    [TestCase("Today, what happened?", true)]
    [TestCase("what happened", false)]
    [TestCase("what happened today at 14:31?", false)]
    [TestCase("what happened today and yesterday", false)]
    [TestCase("what happened to the man today", false)]
    [TestCase("who was here today?", false)]
    public void AWholeDay_IsKnown(string line, bool isIt) =>
        Assert.That(new AskedLine(line).IsOfAWholeDay, Is.EqualTo(isIt));

    /// <summary>What the watch told stands before the line, and none of it is taken for what they ask.</summary>
    [Test]
    public void TheNotesBeforeIt_AreNoPartOfTheLine()
    {
        var note = new ToldNote(1, "07:29", NoticingSensors.Radar, "What happened: a man in a green coat.",
            HasPhoto: true, InFull: null);
        var message = ToldNotesWords.PutBefore(new NewNotes([note], 0, null), "thanks");

        Assert.That(AskedLine.In(message), Is.EqualTo(new AskedLine("thanks")));
    }

    /// <summary>The question for the model that looks: the person's own, or one made of what to look at.</summary>
    [TestCase("look closer at their hands", "What do you see of their hands?")]
    [TestCase("please look again at the gate.", "What do you see of the gate?")]
    [TestCase("look closer", "What do you see of whoever or whatever stands out?")]
    [TestCase("look closer, is that a knife?", "is that a knife?")]
    [TestCase("what is in their hands", "what is in their hands")]
    public void TheQuestionOfThePhoto_IsInTheirOwnWords(string line, string question) =>
        Assert.That(new AskedLine(line).PhotoQuestion, Is.EqualTo(question));
}
