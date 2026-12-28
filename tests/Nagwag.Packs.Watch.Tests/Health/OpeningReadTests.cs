using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Tests.Health;

/// <summary>
/// The read a program opens with: it waits the usual time, asks once more when that brought nothing, and then gives up.
/// </summary>
public sealed class OpeningReadTests
{
    /// <summary>A whole health as an Eye writes it.</summary>
    private const string Whole =
        """
        {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
        "picturesInWatching":"off","newestEvent":null,"warmth":{"answeredAtUtc":"2027-01-10T18:00:07Z",
        "temperatures":[{"of":"pi_chip","celsius":{"measured":false,"value":null},"readAtUtc":null,
        "missing":"unreadable","limits":null}],"camera":null}}
        """;

    /// <summary>An Eye that has just started may take seconds, and one ask is then enough.</summary>
    [Test]
    public async Task AFirstReadThatTakesThreeSeconds_IsRead()
    {
        var asks = 0;
        var read = await EyeHealthReader.ReadOpeningAsync(() =>
        {
            asks++;
            return EyeHealthReader.ReadAsync(AnswerAfterAsync(TimeSpan.FromSeconds(3)), EyeHealthLimits.Default);
        });

        Assert.That((read.Health is not null, asks), Is.EqualTo((true, 1)), read.Failure);
    }

    /// <summary>One that failed is asked again.</summary>
    [Test]
    public async Task AFirstReadThatFails_IsTriedOnceMore()
    {
        var asks = 0;
        var read = await EyeHealthReader.ReadOpeningAsync(() => EyeHealthReader.ReadAsync(
            ++asks == 1 ? Task.FromException<string>(new HttpRequestException()) : Task.FromResult(Whole),
            EyeHealthLimits.Default));

        Assert.That((read.Health is not null, asks), Is.EqualTo((true, 2)), read.Failure);
    }

    /// <summary>With no answer to either ask it is unread.</summary>
    [Test]
    public async Task AnAnswerThatNeverComes_IsGivenUpAfterTheSecondAsk()
    {
        var limits = EyeHealthLimits.Default with { Patience = TimeSpan.FromMilliseconds(50) };
        var never = new TaskCompletionSource<string>();
        var asks = 0;

        var read = await EyeHealthReader.ReadOpeningAsync(() =>
        {
            asks++;
            return EyeHealthReader.ReadAsync(never.Task, limits);
        });

        Assert.That((read.Failure, asks), Is.EqualTo(("TimeoutException", 2)));
    }

    /// <summary>A whole health, this long after it is asked for.</summary>
    private static async Task<string> AnswerAfterAsync(TimeSpan time)
    {
        await Task.Delay(time);
        return Whole;
    }
}
