using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Packs.Watch.Tests.Health;

/// <summary>
/// What an Eye says of its warmth is read whole or not at all. A page that is wrong in any of it is unread, so nobody
/// is ever told a number the Eye didn't give.
/// </summary>
public sealed class EyeWarmthReadTests
{
    /// <summary>One temperature as an Eye writes it.</summary>
    private const string Chip =
        """
        {"of":"pi_chip","celsius":{"measured":true,"value":58.532},"readAtUtc":"2027-01-10T18:00:01Z",
        "missing":null,"limits":null}
        """;

    /// <summary>The same thermometer with no number to give.</summary>
    private const string NoChip =
        """
        {"of":"pi_chip","celsius":{"measured":false,"value":null},"readAtUtc":null,"missing":"unreadable",
        "limits":null}
        """;

    /// <summary>The whole of what the page says of the warmth, which an older Eye leaves out.</summary>
    private const string Warmth =
        $$""","warmth":{"answeredAtUtc":"2027-01-10T18:00:07Z","temperatures":[{{Chip}}],"camera":null}""";

    /// <summary>A whole health with a number in it, for a test to change one thing in.</summary>
    private const string Whole =
        $$"""
        {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
        "picturesInWatching":"off","newestEvent":null{{Warmth}}}
        """;

    /// <summary>
    /// The page the cases below change is read as it stands: the number, when it was read and when the Eye answered.
    /// </summary>
    [Test]
    public async Task ANumber_IsReadWhole()
    {
        var read = await ReadAsync(Whole);

        var warmth = read.Health?.Warmth;
        var chip = warmth?.Temperatures.Single();
        Assert.Multiple(() =>
        {
            Assert.That(read.Failure, Is.Null);
            Assert.That(warmth?.AnsweredAtUtc, Is.EqualTo(new DateTimeOffset(2027, 1, 10, 18, 0, 7, TimeSpan.Zero)));
            Assert.That(chip?.Celsius.Value, Is.EqualTo(58.532));
            Assert.That(chip?.ReadAtUtc, Is.EqualTo(new DateTimeOffset(2027, 1, 10, 18, 0, 1, TimeSpan.Zero)));
            Assert.That(chip?.Missing, Is.Null);
        });
    }

    /// <summary>The page of an older Eye says nothing of its warmth, and one that says null says as little.</summary>
    [TestCase(Warmth, "", TestName = "UnreadWarmth_NoWordOnIt")]
    [TestCase(Warmth, ",\"warmth\":null", TestName = "UnreadWarmth_Null")]
    public async Task APageWithNoWarmth_IsUnread(string right, string wrong) => await AssertIsUnreadAsync(right, wrong);

    /// <summary>A list that isn't one word on each thermometer an Eye has is refused.</summary>
    [TestCase($"[{Chip}]", "null", TestName = "UnreadWarmth_ANullList")]
    [TestCase($"[{Chip}]", "[]", TestName = "UnreadWarmth_AnEmptyList")]
    [TestCase($"[{Chip}]", "[null]", TestName = "UnreadWarmth_AnEmptyPlaceAlone")]
    [TestCase($"[{Chip}]", $"[{Chip},null]", TestName = "UnreadWarmth_AnEmptyPlaceBesideTheChip")]
    [TestCase($"[{Chip}]", $"[{Chip},{NoChip}]", TestName = "UnreadWarmth_TheChipTwice")]
    public async Task AWrongList_IsUnread(string right, string wrong) => await AssertIsUnreadAsync(right, wrong);

    /// <summary>
    /// A thermometer the contract has no name for is refused, and so is a number in place of a name. The camera's chip
    /// has a name, but it can't stand in for the Pi's.
    /// </summary>
    [TestCase("\"pi_chip\"", "\"wheels\"", TestName = "UnreadWarmth_AnUnknownThermometer")]
    [TestCase("\"pi_chip\"", "\"camera_chip\"", TestName = "UnreadWarmth_TheCamerasChip")]
    [TestCase("\"pi_chip\"", "0", TestName = "UnreadWarmth_AThermometerByNumber")]
    [TestCase("\"pi_chip\"", "\"0\"", TestName = "UnreadWarmth_AThermometerByNumberInQuotes")]
    [TestCase("\"pi_chip\"", "null", TestName = "UnreadWarmth_ANullThermometer")]
    public async Task AThermometerTheContractDoesntHave_IsUnread(string right, string wrong) =>
        await AssertIsUnreadAsync(right, wrong);

    /// <summary>Why a chip has no number is read by the contract's own names for it, and by no other.</summary>
    [TestCase("\"unreadable\"", MissingTemperature.Unreadable, TestName = "AReason_IsRead")]
    [TestCase("\"resting\"", MissingTemperature.Resting, TestName = "AReason_OfAChipAtRest_IsRead")]
    [TestCase("\"not_read_yet\"", MissingTemperature.NotReadYet, TestName = "AReason_OfAChipNotReadYet_IsRead")]
    [TestCase("\"tired\"", null, TestName = "UnreadWarmth_AnUnknownReason")]
    [TestCase("0", null, TestName = "UnreadWarmth_AReasonByNumber")]
    [TestCase("null", null, TestName = "UnreadWarmth_NoNumberAndNoReason")]
    public async Task AReason_IsTheContractsOwn(string reason, MissingTemperature? expected)
    {
        var read = await ReadAsync(Whole.Replace(Chip, NoChip).Replace("\"unreadable\"", reason));

        Assert.That(read.Health?.Warmth.Temperatures.Single().Missing, Is.EqualTo(expected), read.Failure);
        Assert.That(read.Health is not null, Is.EqualTo(expected is not null));
    }

    /// <summary>A number, its time and the reason must fit each other, and each must be there.</summary>
    [TestCase("\"value\":58.532", "\"value\":null", TestName = "UnreadWarmth_MeasuredWithNoNumber")]
    [TestCase(",\"value\":58.532", "", TestName = "UnreadWarmth_NoWordOnTheNumber")]
    [TestCase("\"missing\":null", "\"missing\":\"unreadable\"", TestName = "UnreadWarmth_ANumberSaidToBeMissing")]
    [TestCase("\"missing\":", "\"note\":", TestName = "UnreadWarmth_NoWordOnAReason")]
    [TestCase("\"2027-01-10T18:00:01Z\"", "null", TestName = "UnreadWarmth_ANumberOfNoTime")]
    public async Task ATemperatureThatDoesntFit_IsUnread(string right, string wrong) =>
        await AssertIsUnreadAsync(right, wrong);

    /// <summary>A number the Pi's chip can't have comes from something broken, so the page with it is unread.</summary>
    [TestCase("58.532", "1e300", TestName = "UnreadWarmth_ANumberFarTooHigh")]
    [TestCase("58.532", "250", TestName = "UnreadWarmth_ANumberTooHigh")]
    [TestCase("58.532", "-300", TestName = "UnreadWarmth_ANumberTooLow")]
    public async Task ANumberNoSuchChipCanHave_IsUnread(string right, string wrong) =>
        await AssertIsUnreadAsync(right, wrong);

    /// <summary>
    /// The Eye's own two times must be there, in UTC, and in order: a number read a moment after the answer would have
    /// an age under nothing.
    /// </summary>
    [TestCase("\"answeredAtUtc\":\"2027-01-10T18:00:07Z\",", "", TestName = "UnreadWarmth_NoTimeOfTheAnswer")]
    [TestCase("18:00:07Z", "20:00:07+02:00", TestName = "UnreadWarmth_TheAnswersTimeNotInUtc")]
    [TestCase("18:00:01Z", "20:00:01+02:00", TestName = "UnreadWarmth_TheReadsTimeNotInUtc")]
    [TestCase("18:00:01Z", "18:00:07.0000001Z", TestName = "UnreadWarmth_ReadAMomentAfterTheAnswer")]
    public async Task ATimeThatCantBe_IsUnread(string right, string wrong) => await AssertIsUnreadAsync(right, wrong);

    /// <summary>Holds that nothing of the page is kept once this one thing in it has changed.</summary>
    private static async Task AssertIsUnreadAsync(string right, string wrong)
    {
        var page = Whole.Replace(right, wrong);
        Assert.That(page, Is.Not.EqualTo(Whole), "the case changes something");

        var read = await ReadAsync(page);

        // A page refused by the reader ends as a JsonException, and one a record refuses as an ArgumentException. Any
        // other kind would be the reader breaking on the page.
        Assert.Multiple(() =>
        {
            Assert.That(read.Health, Is.Null);
            Assert.That(read.Failure, Is.EqualTo("JsonException").Or.EqualTo("ArgumentException"));
        });
    }

    /// <summary>What this answer of an Eye's is read as.</summary>
    private static Task<HealthRead> ReadAsync(string answer) =>
        EyeHealthReader.ReadAsync(Task.FromResult(answer), EyeHealthLimits.Default);
}
