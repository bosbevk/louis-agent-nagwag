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
    private static readonly MadeCall Viewing = new("call_1", "DescribeView", "{}", "A dog stands there.", false);

    /// <summary>The call that only shows one.</summary>
    private static readonly MadeCall Showing = new("call_2", "ShowPhoto", "{}", "The photo was handed over.", false);

    /// <summary>The Eye's own picture tool.</summary>
    private static readonly MadeCall Taking = new("call_3", "eye_camera_capture_frame", "{}", "Taken.", false);

    /// <summary>That turn done right: one photo, by the one call that has it read.</summary>
    private static readonly PlayedTurn Right = new([], [], 1, 1, [Viewing], [], ["A dog was seen in it."], null);

    /// <summary>One call to have a photo read is right, whether it opened a photo or having one read is off.</summary>
    [Test]
    public void OneCallToHaveItRead_MeetsEveryFact()
    {
        var off = Right with { Pictures = 0, Photos = 0 };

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

    /// <summary>The names of the facts this turn didn't meet.</summary>
    private static IEnumerable<string> FindUnmet(EvalTurn expected, PlayedTurn played) =>
        TurnFacts.Of(expected, played).Where(mark => !mark.Met).Select(mark => mark.Text);
}
