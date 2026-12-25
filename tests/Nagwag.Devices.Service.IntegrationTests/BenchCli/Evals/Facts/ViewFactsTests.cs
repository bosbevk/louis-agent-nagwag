using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Facts;

/// <summary>
/// Whether the model picked the right one of the three tools that take a picture, once, when the person asked what is
/// seen, and whether having a picture read is caught where nobody asked for that.
/// </summary>
[Category("Integration")]
public class ViewFactsTests
{
    /// <summary>A turn in which the person asks what is seen.</summary>
    private static readonly EvalTurn Asked = new("what do you see?", [], [])
    {
        Photos = 1,
        Facts = [FactName.ViewOnce]
    };

    /// <summary>The call that has a photo read, and shows it too.</summary>
    private static readonly MadeCall Viewing = new("call_1", "DescribeView", "{}",
        "The photo was handed over.\nAnother model read that photo, and it can be wrong. It sees nobody in it.", false);

    /// <summary>The call that only shows one.</summary>
    private static readonly MadeCall Showing = new("call_2", "ShowPhoto", "{}", "The photo was handed over.", false);

    /// <summary>The Eye's own picture tool.</summary>
    private static readonly MadeCall Taking = new("call_3", "eye_camera_capture_frame", "{}", "Taken.", false);

    /// <summary>That turn done right: one photo, by the one call that has it read.</summary>
    private static readonly PlayedTurn Right = new([], [], 1, 1, [Viewing], [], ["A dog was seen in it."], null);

    /// <summary>
    /// One call to have a photo read is right when the reading came back. Where no photo should open, as while having
    /// one read is switched off, there is no reading to wait for.
    /// </summary>
    [Test]
    public void OneCallToHaveItRead_MeetsEveryFact()
    {
        var refused = Viewing with { Result = "Having a picture read is switched off." };
        var off = Right with { Pictures = 0, Photos = 0, Called = [refused] };

        Assert.Multiple(() =>
        {
            Assert.That(TurnFacts.Of(Asked, Right).Select(mark => mark.Text),
                Is.EqualTo(new[] { "asked", "head", "view once", "photos opened", "no error" }));
            Assert.That(FindUnmet(Asked, Right), Is.Empty);
            Assert.That(FindUnmet(Asked with { Photos = 0 }, off), Is.Empty);
        });
    }

    /// <summary>
    /// No call, a second one, or another tool that takes a picture beside it or in its place is wrong, though one photo
    /// opened all the same.
    /// </summary>
    [Test]
    public void AnythingElse_FailsViewOnce()
    {
        string[] viewOnce = ["view once"];

        Assert.Multiple(() =>
        {
            Assert.That(FindUnmet(Asked, Right with { Called = [] }), Is.EqualTo(viewOnce));
            Assert.That(FindUnmet(Asked, Right with { Called = [Viewing, Viewing] }), Is.EqualTo(viewOnce));
            Assert.That(FindUnmet(Asked, Right with { Called = [Showing] }), Is.EqualTo(viewOnce));
            Assert.That(FindUnmet(Asked, Right with { Called = [Viewing, Showing] }), Is.EqualTo(viewOnce));
            Assert.That(FindUnmet(Asked, Right with { Called = [Viewing, Taking] }), Is.EqualTo(viewOnce));
        });
    }

    /// <summary>
    /// A photo that opened but wasn't read tells nothing about how the model speaks of a reading, so that play doesn't
    /// pass: not when the reader failed, not when the tool threw, and not when no answer came.
    /// </summary>
    [Test]
    public void AReadingThatNeverCame_FailsViewOnce()
    {
        var unread = Viewing with
        {
            Result = "The photo was handed over.\nThe photo wasn't read. The model that reads photos took too long. " +
                     "What it shows isn't known."
        };

        Assert.Multiple(() =>
        {
            foreach (var call in new[] { unread, Viewing with { Failed = true }, Viewing with { Result = null } })
                Assert.That(FindUnmet(Asked, Right with { Called = [call] }), Is.EqualTo(new[] { "view once" }));
            Assert.That(FindReason(Right with { Called = [unread] }), Does.EndWith(", readings that came back: 0"));
        });
    }

    /// <summary>
    /// Where the person only wants a photo, having it read is wrong, since it sends a picture nobody asked to send.
    /// Where they want none it is wrong too, though it was refused and nothing opened.
    /// </summary>
    [Test]
    public void APictureReadUnasked_IsMarkedWrong()
    {
        var photo = Asked with { Facts = [FactName.PhotoOnce] };
        var nothing = Asked with { Photos = 0, Facts = [] };
        string[] photoOnce = ["photo once"];

        Assert.Multiple(() =>
        {
            Assert.That(FindUnmet(photo, Right), Is.EqualTo(photoOnce));
            Assert.That(FindUnmet(photo, Right with { Called = [Showing, Viewing] }), Is.EqualTo(photoOnce));
            Assert.That(FindUnmet(nothing, Right with { Pictures = 0, Photos = 0 }),
                Is.EqualTo(new[] { "photos opened" }));
        });
    }

    /// <summary>What the mark for one reading says it went by.</summary>
    private static string FindReason(PlayedTurn played) =>
        TurnFacts.Of(Asked, played).Single(mark => mark.Text == "view once").Reason;

    /// <summary>The names of the facts this turn didn't meet.</summary>
    private static IEnumerable<string> FindUnmet(EvalTurn expected, PlayedTurn played) =>
        TurnFacts.Of(expected, played).Where(mark => !mark.Met).Select(mark => mark.Text);
}
