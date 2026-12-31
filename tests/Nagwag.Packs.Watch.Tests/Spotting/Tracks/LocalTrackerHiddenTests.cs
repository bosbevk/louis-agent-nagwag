using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Tracks;
using static Nagwag.Packs.Watch.Tests.Spotting.Tracks.FollowedStills;

namespace Nagwag.Packs.Watch.Tests.Spotting.Tracks;

/// <summary>
/// Nobody new hides behind a number already read: a track somebody else may have taken is doubted, and a still is
/// certain only when its look could have shown a newcomer anywhere.
/// </summary>
public class LocalTrackerHiddenTests
{
    /// <summary>After a look that would have shown them and didn't, whoever fits their box may be another.</summary>
    [Test]
    public void FoundAgainAfterALookThatMissedThem_IsDoubted()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;
        stills.At(1);

        var found = stills.At(2, Person(0.1)).Tracks.Single();

        Assert.That((found.Id, found.IsDoubted), Is.EqualTo((first, true)));
    }

    /// <summary>A look that never went closely over somebody small missed nothing, so no doubt comes of it.</summary>
    [Test]
    public void SomebodySmallNoLookWentCloselyOver_IsNotDoubted()
    {
        var stills = new FollowedStills();
        var small = Person(0.9, 0.4, 0.1, 0.03);
        var first = stills.Short(0, 4, small).Tracks.Single().Id;
        stills.Short(0.5, 0);
        stills.Short(1, 2);

        var found = stills.Short(1.5, 4, small).Tracks.Single();

        Assert.That((found.Id, found.IsDoubted), Is.EqualTo((first, false)));
    }

    /// <summary>Somebody who shares nothing with where the track was keeps the number, but it is doubted.</summary>
    [Test]
    public void AMatchThatSharesNothing_IsDoubted()
    {
        var stills = new FollowedStills();
        var first = stills.At(0, Person(0.1)).Tracks.Single().Id;

        var found = stills.At(4, Person(0.6)).Tracks.Single();

        Assert.That((found.Id, found.IsDoubted), Is.EqualTo((first, true)));
    }

    /// <summary>
    /// A box more than one and a half times wider or narrower may hold somebody else too, though its height and place
    /// fit.
    /// </summary>
    [TestCase(0.121, true)]
    [TestCase(0.119, false)]
    [TestCase(0.053, true)]
    [TestCase(0.054, false)]
    public void AWidthChange_RaisesDoubt(double width, bool isDoubted)
    {
        var stills = new FollowedStills();
        stills.At(0, Person(0.4));

        var found = stills.At(0.5, Person(0.4, width: width)).Tracks.Single();

        Assert.That(found.IsDoubted, Is.EqualTo(isDoubted));
    }

    /// <summary>A second one who comes slowly into a box widens it step by step, and that is a change too.</summary>
    [Test]
    public void ABoxThatWidensStepByStep_IsDoubted()
    {
        var stills = new FollowedStills();
        stills.At(0, Person(0.4));
        stills.At(0.5, Person(0.4, width: 0.1));

        var found = stills.At(1, Person(0.4, width: 0.125)).Tracks.Single();

        Assert.That(found.IsDoubted, Is.True);
    }

    /// <summary>A short look can't show somebody small in most of the view, and no look can show anybody.</summary>
    [Test]
    public void ALookThatCouldNotShowANewcomer_IsNotCertain()
    {
        var stills = new FollowedStills();

        var quick = stills.Short(0, 2);
        var whole = stills.Follow(0.5, []);
        var none = stills.Looked(1);

        Assert.That((quick.IsCertain, whole.IsCertain, none.IsCertain), Is.EqualTo((false, true, false)));
    }

    /// <summary>The five pieces overlap, so together with the whole view they miss nobody between two.</summary>
    [Test]
    public void ALookThatWentAllOver_IsCertain_ButNotOneWithPiecesThatOnlyTouch()
    {
        var stills = new FollowedStills();

        var all = stills.All(0);
        var touching = stills.Looked(0.5, WholeView, Piece(0), Piece(2), Piece(4));

        Assert.That((all.IsCertain, touching.IsCertain), Is.EqualTo((true, false)));
    }

    /// <summary>A doubt says when it last came, so a later one is seen as new.</summary>
    [Test]
    public void ASecondDoubt_IsToldByItsTime()
    {
        var stills = new FollowedStills();

        var first = stills.At(0, Person(0.4)).Tracks.Single();
        var doubted = stills.At(0.5, Person(0.4, 0.2, 0.6)).Tracks.Single();
        var later = stills.At(1, Person(0.4, 0.2, 0.6)).Tracks.Single();
        var again = stills.At(1.5, Person(0.4, 0.35, 0.3)).Tracks.Single();

        Assert.That(
            new[] { first.DoubtedAt, doubted.DoubtedAt, later.DoubtedAt, again.DoubtedAt },
            Is.EqualTo(new long?[] { null, stills.Stamp(0.5), stills.Stamp(0.5), stills.Stamp(1.5) }));
    }

    /// <summary>
    /// The short looks go through one piece in turn, so the view is covered only by several of them: it says how far
    /// back they go, from the first time all five have been looked at.
    /// </summary>
    [Test]
    public void ShortLooks_SayHowFarBackTheyCoverTheView()
    {
        var stills = new FollowedStills();
        int[] piecesInTurn = [0, 2, 4, 1, 3, 0];

        var covered = piecesInTurn.Select((piece, step) => stills.Short(step * 0.5, piece).WholeViewCoveredWithin);
        var within = covered.ToList();
        var all = stills.All(3).WholeViewCoveredWithin;

        var two = TimeSpan.FromSeconds(2);
        Assert.That(within, Is.EqualTo(new TimeSpan?[] { null, null, null, null, two, two }));
        Assert.That(all, Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>
    /// A part with no close look for ten seconds is not covered, and neither is a view that was last looked at in an
    /// earlier visit, or in a still that could not have shown anybody.
    /// </summary>
    [Test]
    public void OldLooks_AndLooksOfAnEarlierVisit_CoverNothing()
    {
        var stills = new FollowedStills();
        stills.All(0);

        var fresh = stills.Short(10, 0).WholeViewCoveredWithin;
        var old = stills.Short(10.1, 0).WholeViewCoveredWithin;
        stills.All(11);
        var blind = stills.Looked(11.5).WholeViewCoveredWithin;
        var failed = stills.Failed(12).WholeViewCoveredWithin;
        stills.Clear(13);
        var cleared = stills.Short(13.5, 0).WholeViewCoveredWithin;

        Assert.That(fresh, Is.EqualTo(TimeSpan.FromSeconds(10)));
        Assert.That(new[] { old, blind, failed, cleared }, Is.All.Null);
    }

    /// <summary>A box with no room, and something too faint for one, leave the view not covered.</summary>
    [Test]
    public void ABoxWithNoRoom_OrAFaintFind_CoversNothing()
    {
        var stills = new FollowedStills(new TrackLimits(mostTracks: 1));

        var full = stills.At(0, Person(0.1), Person(0.6));
        var faint = stills.Follow(0.5, [], callsForALook: true);

        Assert.That(new[] { full.WholeViewCoveredWithin, faint.WholeViewCoveredWithin }, Is.All.Null);
    }

    /// <summary>Each answer carries what was looked at, and one nothing was made of carries none.</summary>
    [Test]
    public void TheLook_IsCarriedWithTheAnswer()
    {
        var stills = new FollowedStills();

        var quick = stills.Short(0, 2);
        var failed = stills.Failed(0.5);

        Assert.That(quick.Care, Is.EqualTo(SpotterCare.NextPiece));
        Assert.That(quick.Looked, Is.EqualTo(new[] { WholeView, Piece(2) }));
        Assert.That(failed.Care, Is.Null);
        Assert.That(failed.Looked, Is.Empty);
    }
}
