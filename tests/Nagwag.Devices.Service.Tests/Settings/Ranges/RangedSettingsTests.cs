using System.Text;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.NullSettings;
using Nagwag.Devices.Service.Messages.NullSettings.Holes;
using Nagwag.Devices.Service.Messages.UnknownSettings;
using Nagwag.Devices.Service.Messages.UnknownSettings.Holes;
using Nagwag.Devices.Service.Settings.Ranges;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Settings.Ranges;

/// <summary>
/// Every setting with a range starts at both its ends and is refused, by name, past them, or when it holds nothing or
/// no value at all. A section with such a setting is refused when it is null, empty or holds a key nothing takes.
/// </summary>
public sealed class RangedSettingsTests
{
    /// <summary>Each setting with its ends and the nearest value past each, written as a person writes them.</summary>
    private static readonly Ranged[] Settings =
    [
        new("Connection:Port", "1024", "65535", "1023", "65536"),
        new("Photos:MaxAge", "00:01:00", "01:00:00", "00:00:59.9999999", "01:00:00.0000001"),
        new("Photos:MaxFrames", "2", "100", "1", "101"),
        new("Photos:MaxBytes", "16777216", "33554432", "16777215", "33554433"),
        new("Speech:MaxCharacters", "20", "200", "19", "201"),
        new("Speech:Deadline", "00:00:05", "00:00:15", "00:00:04.9999999", "00:00:15.0000001"),
        new("Speech:Cooldown", "00:00:01", "00:01:00", "00:00:00.9999999", "00:01:00.0000001"),
        new("Speech:VolumePercent", "10", "70", "9", "71"),
        new("Controller:NewVisitAfter", "00:00:10", "00:02:00", "00:00:09.9999999", "00:02:00.0000001"),
        new("Controller:FailedReadsToTell", "1", "3", "0", "4"),
        new("Controller:PresenceSamplePeriod",
            "00:00:00.5000000", "00:00:00.5000000", "00:00:00.4999999", "00:00:00.5000001"),
        new("Controller:ClearPeriod", "00:00:05", "00:00:30", "00:00:04.9999999", "00:00:30.0000001"),
        new("Controller:RecoveryObserveTime", "00:00:01", "00:00:03", "00:00:00.9999999", "00:00:03.0000001"),
        new("Controller:CorroborationWindow", "00:00:10", "00:00:10", "00:00:09.9999999", "00:00:10.0000001"),
        new("Health:RefreshPeriod", "00:00:05", "00:00:30", "00:00:04.9999999", "00:00:30.0000001"),
        new("Health:CheckDeadline", "00:00:05", "00:00:05", "00:00:04.9999999", "00:00:05.0000001"),
        new("Presence:ReadDeadline", "00:00:01", "00:00:01", "00:00:00.9999999", "00:00:01.0000001"),
        new("PresenceSensors:LinesPeriod",
            "00:00:00.1000000", "00:00:00.1000000", "00:00:00.0999999", "00:00:00.1000001"),
        new("PresenceSensors:LinkSilenceBound", "00:00:06", "00:00:06", "00:00:05.9999999", "00:00:06.0000001"),
        new("PresenceSensors:FaultsToLatch", "3", "3", "2", "4"),
        new("PresenceSensors:FaultWindow", "1.00:00:00", "1.00:00:00", "23:59:59.9999999", "1.00:00:00.0000001"),
        new("PresenceSensors:ReopenFirstDelay",
            "00:00:00.5000000", "00:00:00.5000000", "00:00:00.4999999", "00:00:00.5000001"),
        new("PresenceSensors:ReopenMaxDelay", "00:00:10", "00:00:10", "00:00:09.9999999", "00:00:10.0000001"),
        new("PresenceSensors:UnreadableNoteGap", "00:00:10", "01:00:00", "00:00:09.9999999", "01:00:00.0000001"),
        new("Retries:BoardFirstWait", "00:00:00.5000000", "00:00:01", "00:00:00.4999999", "00:00:01.0000001"),
        new("Retries:BoardLongestWait", "00:00:01", "00:00:04", "00:00:00.9999999", "00:00:04.0000001"),
        new("Retries:WorkTriesAgain", "3", "6", "2", "7"),
        new("Retries:CameraLookPeriod", "00:00:00.2500000", "00:00:01", "00:00:00.2499999", "00:00:01.0000001"),
        new("Retries:LongestPinRelease", "00:00:02", "00:00:05", "00:00:01.9999999", "00:00:05.0000001")
    ];

    /// <summary>
    /// Each setting at each end of its range, the others left at their defaults. One value alone is both ends.
    /// </summary>
    private static IEnumerable<TestCaseData> Ends() =>
        Settings.SelectMany(setting => new[] { setting.Least, setting.Most }.Distinct().Select(
            value => new TestCaseData(setting.Key, value)));

    /// <summary>Each setting just past each end of its range, with the words that refuse it.</summary>
    private static IEnumerable<TestCaseData> PastTheEnds() =>
        Settings.SelectMany(setting => new[] { setting.Below, setting.Above }.Select(value => new TestCaseData(
            setting.Key, value, $"{setting.Key} is outside its range: {setting.MayBe}.")));

    /// <summary>Each setting written blank, with a comma for a point, and with a unit after it.</summary>
    private static IEnumerable<TestCaseData> Unreadable() =>
        Settings.SelectMany(setting => new[] { "", "70,5", "10s" }.Select(value => new TestCaseData(
            setting.Key, value)));

    /// <summary>The keys, and the sections they sit in, each once.</summary>
    private static IEnumerable<string> KeysAndSections() =>
        Settings.Select(setting => setting.Key).Concat(Sections()).Distinct();

    /// <summary>The sections that hold a setting with a range.</summary>
    private static IEnumerable<string> Sections() =>
        Settings.Select(setting => setting.Key.Split(':')[0]).Distinct();

    /// <summary>Both ends of a range are values the service starts with.</summary>
    [TestCaseSource(nameof(Ends))]
    public async Task ASettingAtAnEndOfItsRange_Starts(string key, string value) =>
        Assert.That(await RefusalOfAStartAsync($"--{key}={value}"), Is.Empty);

    /// <summary>A value just past either end stops the start, saying the setting and what it may be.</summary>
    [TestCaseSource(nameof(PastTheEnds))]
    public async Task ASettingPastItsRange_IsRefused_NamingKeyAndRange(string key, string value, string words) =>
        Assert.That(await RefusalOfAStartAsync($"--{key}={value}"), Does.Contain(words));

    /// <summary>A blank or unreadable value stops the start, never standing in as the default or as zero.</summary>
    [TestCaseSource(nameof(Unreadable))]
    public async Task ASettingNothingCanRead_IsRefused_NamingItsKey(string key, string value) =>
        Assert.That(await RefusalOfAStartAsync($"--{key}={value}"),
            Does.Contain($"{key} can't be read, so the device service did not start."));

    /// <summary>A null or an empty object from a settings file is refused before .NET reads it as zero.</summary>
    [Test]
    public async Task ANullOrAnEmptyObject_IsRefused_NamingItsKey(
        [ValueSource(nameof(KeysAndSections))] string key, [Values("null", "{}")] string nothing)
    {
        var parts = key.Split(':');
        var file = parts.Length == 1
            ? $$"""{ "{{parts[0]}}": {{nothing}} }"""
            : $$"""{ "{{parts[0]}}": { "{{parts[1]}}": {{nothing}} } }""";
        var builder = CompleteCamera.Create(new PretendCamera());
        ((IConfigurationBuilder)builder.Configuration).AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(file)));

        var refusal = await InMemoryDeviceHost.RefusalOfAStartAsync(builder);

        var holes = new NullSettingHoles(key);
        Assert.That(refusal, Does.Contain(MessageText.Format(NullSettingsMessage.NullSetting, holes)));
    }

    /// <summary>A misspelt key in such a section stops the start, so it never leaves the default in force.</summary>
    [TestCaseSource(nameof(Sections))]
    public async Task AKeyNothingTakes_IsRefused_NamingIt(string section)
    {
        var refusal = await RefusalOfAStartAsync($"--{section}:Stray=1");

        var holes = new UnknownSettingHoles($"{section}:Stray");
        Assert.That(refusal, Does.Contain(MessageText.Format(UnknownSettingsMessage.UnknownSetting, holes)));
    }

    /// <summary>A range with both ends the same says that one value is all it may be, for now.</summary>
    [Test]
    public void ASettingWithOneValue_IsRefusedSayingOnlyIt() =>
        Assert.That(RangeRefusal.Find("Some:Key", 4, new AllowedRange<int>(3, 3)),
            Is.EqualTo("Some:Key is outside its range: for now it may only be 3."));

    /// <summary>All that was said as a camera with this setting started.</summary>
    private static Task<string> RefusalOfAStartAsync(string setting) =>
        InMemoryDeviceHost.RefusalOfAStartAsync(CompleteCamera.Create(new PretendCamera(), setting));

    /// <summary>One setting's key, the ends of its range and the nearest value past each.</summary>
    private sealed record Ranged(string Key, string Least, string Most, string Below, string Above)
    {
        /// <summary>What a refusal says the setting may be: its range, or its one value.</summary>
        public string MayBe =>
            Least == Most ? $"for now it may only be {Least}" : $"it may be from {Least} to {Most}";
    }
}
