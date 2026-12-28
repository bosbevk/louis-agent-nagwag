using System.Globalization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Settings.Changed;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Settings.Changed;

/// <summary>
/// Every start says which settings aren't at their default, by name alone, so one that was misspelt is seen to be
/// missing.
/// </summary>
public sealed class ChangedSettingsTests
{
    private const string Said = "Not at their default:";

    /// <summary>A changed setting is named, beside the area every camera has to be given.</summary>
    [Test]
    public async Task Start_NamesEachSettingOffItsDefault()
    {
        var lines = await LinesOfAStartAsync("--Photos:MaxAge=00:05:00");

        Assert.That(lines, Is.EqualTo(new[] { $"Information: {Said} Device:Area, Photos:MaxAge." }));
    }

    /// <summary>Two changed settings are both named, by their keys in order, however they were given.</summary>
    [Test]
    public async Task TwoChangedSettings_AreBothNamed_InASteadyOrder()
    {
        var lines = await LinesOfAStartAsync("--Photos:MaxAge=00:05:00", "--Controller:ClearPeriod=00:00:20");

        Assert.That(lines,
            Is.EqualTo(new[] { $"Information: {Said} Controller:ClearPeriod, Device:Area, Photos:MaxAge." }));
    }

    /// <summary>
    /// A setting written as what it already is isn't named, however it is spelt: a time, a number, a choice in another
    /// case, a text and the bench's switch.
    /// </summary>
    [Test]
    public async Task ASettingWrittenAtItsDefault_IsNotNamed()
    {
        var lines = await LinesOfAStartAsync("--Photos:MaxAge=0:10", "--Photos:MaxFrames=020",
            "--Controller:InteractionDistanceMetres=3", "--Composition:Presence=pretend",
            "--CameraStill:Mounting=upright", "--Device:Id=camera", "--Bench:PicturesInWatching=true");

        Assert.That(lines, Is.EqualTo(new[] { $"Information: {Said} Device:Area." }));
    }

    /// <summary>
    /// A setting inside a group, a choice, a text and the bench's switch are named by their keys, and no value of any
    /// of them stands in the line.
    /// </summary>
    [Test]
    public async Task EachKindOfSetting_IsNamedWithNoValue()
    {
        var lines = await LinesOfAStartAsync("--Camera:Pan:MinDegrees=-20", "--CameraStill:Mounting=UpsideDown",
            "--Device:Id=north-gate", "--Bench:PicturesInWatching=False");

        var named = "Bench:PicturesInWatching, Camera:Pan:MinDegrees, CameraStill:Mounting, Device:Area, Device:Id";
        Assert.That(lines, Is.EqualTo(new[] { $"Information: {Said} {named}." }));
    }

    /// <summary>A misspelt section starts the service, and neither spelling of its setting is in the line.</summary>
    [Test]
    public async Task AMisspeltSection_Starts_AndIsMissingFromTheLine()
    {
        var lines = await LinesOfAStartAsync("--Controler:ClearPeriod=00:00:20");

        Assert.That(lines, Is.EqualTo(new[] { $"Information: {Said} Device:Area." }));
    }

    /// <summary>The same setting spelt right is named, as its options spell it whatever case it was typed in.</summary>
    [Test]
    public async Task TheRightSpelling_IsNamedAsTheOptionsSpellIt()
    {
        var lines = await LinesOfAStartAsync("--controller:clearperiod=00:00:20");

        Assert.That(lines, Is.EqualTo(new[] { $"Information: {Said} Controller:ClearPeriod, Device:Area." }));
    }

    /// <summary>With every setting left out there is still a line, so a missing line isn't taken for it.</summary>
    [Test]
    public void WithNothingChanged_TheLineSaysNone() =>
        Assert.That(Describe(), Is.EqualTo($"{Said} none."));

    /// <summary>
    /// Every setting the service has, changed alone, is named alone, so none of a kind the comparison can't read slips
    /// by.
    /// </summary>
    [TestCaseSource(nameof(EverySettingChanged))]
    public void ASettingChangedAlone_IsNamed(string key, string value) =>
        Assert.That(Describe((key, value)), Is.EqualTo($"{Said} {key}."));

    /// <summary>
    /// A value nothing can read, in a part this device doesn't have, is named and throws nothing, since a line in the
    /// log must never stop a start.
    /// </summary>
    [Test]
    public void AValueNothingCanRead_IsNamed_AndThrowsNothing() =>
        Assert.That(Describe(("CameraStill:Width", "wide")), Is.EqualTo($"{Said} CameraStill:Width."));

    /// <summary>The line for exactly these settings.</summary>
    private static string Describe(params (string Key, string Value)[] settings)
    {
        var written = settings.Select(setting => KeyValuePair.Create(setting.Key, (string?)setting.Value));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(written).Build();
        return ChangedSettings.DescribeFrom(configuration, OwnSettings.Sections);
    }

    /// <summary>
    /// The whole key of every setting of every options type, each with a value that isn't its default. They come from
    /// the types, so a new one is held by itself.
    /// </summary>
    private static IEnumerable<TestCaseData> EverySettingChanged() =>
        typeof(CompositionOptions).Assembly.GetTypes()
            .Select(type => (Type: type, Section: type.GetField("Section")?.GetRawConstantValue() as string))
            .Where(options => options.Section is not null)
            .SelectMany(options => ChangedUnder(options.Section!, Activator.CreateInstance(options.Type)!));

    /// <summary>The same for the settings under this key, a group's one by one.</summary>
    private static IEnumerable<TestCaseData> ChangedUnder(string key, object defaults) =>
        defaults.GetType().GetProperties()
            .Where(property => property.CanWrite)
            .SelectMany(property =>
            {
                var under = $"{key}:{property.Name}";
                var start = property.GetValue(defaults);
                return property.PropertyType.IsClass && property.PropertyType != typeof(string)
                    ? ChangedUnder(under, start!)
                    : [new TestCaseData(under, AnotherThan(start))];
            });

    /// <summary>A value of the same kind as this one, written as a person writes it, that isn't this one.</summary>
    private static string AnotherThan(object? start) => start switch
    {
        null => "1.5",
        bool isOn => (!isOn).ToString(),
        int number => (number + 1).ToString(CultureInfo.InvariantCulture),
        long number => (number + 1).ToString(CultureInfo.InvariantCulture),
        double number => (number + 1).ToString(CultureInfo.InvariantCulture),
        TimeSpan time => (time + TimeSpan.FromSeconds(1)).ToString(),
        string => "other",
        Enum choice => Enum.GetNames(choice.GetType()).First(name => name != choice.ToString()),
        _ => throw new NotSupportedException($"No other value is written for a {start.GetType().Name} yet.")
    };

    /// <summary>
    /// The lines about the defaults that a camera with these arguments logs as it starts, with the bench's picture
    /// switch back at its default, which every test's own arguments turn off.
    /// </summary>
    private static async Task<string[]> LinesOfAStartAsync(params string[] args)
    {
        using var logs = new RecordingLogs();
        await using var service = await InMemoryDeviceHost.StartAsync(
            parts => CompleteCamera.Give(parts, new PretendCamera())
                .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs))),
            ["--Bench:PicturesInWatching=True", .. args]);

        return
        [
            .. logs.Entries.Where(entry => entry.Text.StartsWith(Said, StringComparison.Ordinal))
                .Select(entry => $"{entry.Level}: {entry.Text}")
        ];
    }
}
