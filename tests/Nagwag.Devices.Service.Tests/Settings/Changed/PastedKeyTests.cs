using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Settings.Changed;

/// <summary>
/// A key pasted on the wrong line of the settings stops the start, and all that is said of it names the setting and
/// never the key.
/// </summary>
public sealed class PastedKeyTests
{
    /// <summary>A made-up key, which is no time, number, choice or plain name.</summary>
    private const string Pasted = "MADE-UP-KEY";

    /// <summary>
    /// Each setting of the service's own that holds more than free text, found through the options types so a new one
    /// is held by itself, and then the texts that are checked and the log's queue. A time zone nobody knows stops no
    /// start, so <c>FittedStripTests</c> holds what is said of one.
    /// </summary>
    private static IEnumerable<string> EverySettingThatIsChecked() =>
    [
        .. OwnSettings.Sections.SelectMany(section => ReadSettingsUnder(section.Key, section.Value)),
        "Device:Id", "Device:Area", "Logging:Console:MaxQueueLength"
    ];

    /// <summary>The refusal names the setting, and neither it nor a cause under it repeats what was pasted.</summary>
    [TestCaseSource(nameof(EverySettingThatIsChecked))]
    public async Task AKeyPastedInASetting_IsNeverRepeated(string setting)
    {
        var said = await RefusalOfAStartAsync($"--{setting}={Pasted}");

        Assert.Multiple(() =>
        {
            Assert.That(said, Does.Contain(setting));
            Assert.That(said, Does.Not.Contain(Pasted).IgnoreCase);
        });
    }

    /// <summary>Every setting of this type but its texts, a group's one by one.</summary>
    private static IEnumerable<string> ReadSettingsUnder(string key, Type type) =>
        type.GetProperties()
            .Where(property => property.CanWrite && property.PropertyType != typeof(string))
            .SelectMany(property => property.PropertyType.IsClass
                ? ReadSettingsUnder($"{key}:{property.Name}", property.PropertyType)
                : [$"{key}:{property.Name}"]);

    /// <summary>All the program would say as it was composed, built and started with this argument.</summary>
    private static async Task<string> RefusalOfAStartAsync(string argument)
    {
        DeviceHostBuilder builder;
        try
        {
            builder = CameraComposition.Compose(CompleteCamera.Arguments([argument]), new PretendEventFlow());
        }
        catch (InvalidOperationException refused)
        {
            return refused.ToString();
        }

        return await InMemoryDeviceHost.RefusalOfAStartAsync(builder);
    }
}
