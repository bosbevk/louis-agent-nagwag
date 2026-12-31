using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Pictures.Leaks;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Privacy;

/// <summary>What the proofs that only the Looking agent gets a photo have in common.</summary>
internal static class PrivacyStage
{
    /// <summary>All one model was sent, the requests for a first sight among them.</summary>
    public static IReadOnlyList<KeptRequest> SentTo(ScriptedModel model) =>
        [.. model.Requests.All, .. model.FirstSightRequests.All];

    /// <summary>
    /// Holds that no part of what the Manager agent was sent holds anything of the photo, and that the same search
    /// finds the photo in every request the Looking agent got, or its silence would say nothing.
    /// </summary>
    public static void AssertOnlyLookingGotIt(LeakSearch search, ScriptedModel manager, ScriptedModel looking) =>
        Assert.Multiple(() =>
        {
            Assert.That(SentTo(manager), Is.Not.Empty);
            Assert.That(SentTo(manager).SelectMany(search.FindIn).Distinct(), Is.Empty);
            Assert.That(SentTo(looking), Is.Not.Empty);
            foreach (var request in SentTo(looking))
                Assert.That(search.FindIn(request).Select(found => found.Leak), Does.Contain(PhotoLeak.PictureBytes));
        });
}
