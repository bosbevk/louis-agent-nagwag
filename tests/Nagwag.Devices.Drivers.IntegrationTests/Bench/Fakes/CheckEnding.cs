using NUnit.Framework.Interfaces;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;

/// <summary>One way a check can end, and what NUnit makes of it when nothing else happens.</summary>
public sealed record CheckEnding(string Name, TestStatus Alone, Func<CancellationToken, Task> Check)
{
    /// <summary>What a check says of itself as it ends.</summary>
    public const string OwnWords = "the check's own words";

    /// <summary>Whether it says anything as it ends.</summary>
    public bool HasWords { get; init; } = true;

    /// <summary>Every way a check can end, NUnit's own words among them, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases()
    {
        CheckEnding[] endings =
        [
            new("it passes", TestStatus.Passed, _ => Task.CompletedTask) { HasWords = false },
            new("it throws", TestStatus.Failed, _ => throw new IOException(OwnWords)),
            new("it fails later", TestStatus.Failed, _ => FailLaterAsync()),
            new("it gives up", TestStatus.Failed, _ => throw new OperationCanceledException(OwnWords)),
            new("a call of its own timed out", TestStatus.Failed, _ => throw new TimeoutException(OwnWords)),
            new("an assert fails", TestStatus.Failed, _ => Do(() => Assert.Fail(OwnWords))),
            new("two asserts fail", TestStatus.Failed, _ => Do(FailTwice)),
            new("two asserts fail with a wait between them", TestStatus.Failed, _ => FailTwiceAsync()),
            new("a failed assert is caught", TestStatus.Failed, _ => Do(FailAndCatch)),
            new("a failed assert is caught before a pass", TestStatus.Failed, _ => Do(() =>
            {
                FailAndCatch();
                Assert.Pass();
            })),
            new("a failed assert is caught before an ignore", TestStatus.Failed, _ => Do(() =>
            {
                FailAndCatch();
                Assert.Ignore();
            })),
            new("it says to ignore it among several asserts", TestStatus.Failed,
                _ => Do(() => Assert.Multiple(() => Assert.Ignore(OwnWords)))) { HasWords = false },
            new("it says it passed", TestStatus.Passed, _ => Do(() => Assert.Pass(OwnWords))),
            new("it says to ignore it", TestStatus.Skipped, _ => Do(() => Assert.Ignore(OwnWords))),
            new("it says it can't tell", TestStatus.Inconclusive, _ => Do(() => Assert.Inconclusive(OwnWords)))
        ];

        return endings.Select(ending => new TestCaseData(ending).SetArgDisplayNames(ending.Name));
    }

    /// <summary>Fails on another thread than the one it was called on.</summary>
    private static async Task FailLaterAsync()
    {
        await Task.Yield();
        throw new IOException(OwnWords);
    }

    /// <summary>Has two asserts fail that NUnit only throws for once both are done.</summary>
    private static void FailTwice() => Assert.Multiple(() =>
    {
        Assert.Fail(OwnWords);
        Assert.Fail("and once more");
    });

    /// <summary>Does the same, and may go on after its wait on another thread than it began on.</summary>
    private static Task FailTwiceAsync() => Assert.MultipleAsync(async () =>
    {
        Assert.Fail(OwnWords);
        await Task.Delay(1).ConfigureAwait(false);
        Assert.Fail("and once more");
    });

    /// <summary>Has an assert fail and keeps that from its caller, so only NUnit's own record of it is left.</summary>
    private static void FailAndCatch()
    {
        try
        {
            Assert.Fail(OwnWords);
        }
        catch (AssertionException)
        {
            // Nothing is done with it, which is the point.
        }
    }

    /// <summary>Does something at once, as a check that waits for nothing.</summary>
    private static Task Do(Action act)
    {
        act();
        return Task.CompletedTask;
    }
}
