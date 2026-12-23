using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;

namespace Nagwag.Rules.Tests.Docs;

/// <summary>
/// Keeps the page that links the Eye's bought parts to their code whole: every part the device reports by name, and
/// every driver written for one, is on it. Whether a row says the right thing about its part is still read by a person.
/// </summary>
public sealed class EyesPartsPageTests
{
    private const string Page = "docs/projects/the-eyes-parts.md";

    /// <summary>The names in the device's health that need no row, each with the reason.</summary>
    private static readonly Dictionary<DevicePart, string> NoRow = new()
    {
        [DevicePart.FrameStore] = "the service's own memory for its pictures, not a part anyone buys",
        [DevicePart.ServoSupply] = "a supply, which has no driver; the page sends the reader to the parts list",
        [DevicePart.CoreSupply] = "a supply, which has no driver; the page sends the reader to the parts list",
        [DevicePart.Sonar] = "on no parts list: the Eye has none",
        [DevicePart.BoardLink] = "the link to the siren's board, not a part of the Eye"
    };

    /// <summary>
    /// Every part the device reports is on the page by its health name, but for those that need no row.
    /// </summary>
    [Test]
    public void EveryPartTheDeviceReports_IsOnThePage() =>
        Assert.That(PartsMissingFrom(ReadPage()).Except(NoRow.Keys), Is.Empty, $"add its row to {Page}");

    /// <summary>A part that got its row is no longer excused, so the list above can't grow stale.</summary>
    [Test]
    public void APartExcusedFromThePage_IsNotOnIt() =>
        Assert.That(NoRow.Keys.Except(PartsMissingFrom(ReadPage())), Is.Empty, "take it out of the parts with no row");

    /// <summary>Every driver in the drivers' project is on the page by its class.</summary>
    [Test]
    public void EveryDriver_IsOnThePage()
    {
        string page = ReadPage();

        Assert.That(DriverNames().Where(name => !Names(page, name)), Is.Empty, $"add it to its part's row in {Page}");
    }

    /// <summary>The scan finds the drivers, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_FindsTheDrivers() =>
        Assert.That(DriverNames(), Does.Contain(nameof(CameraDriver)));

    /// <summary>The parts whose health name this page doesn't hold.</summary>
    private static IEnumerable<DevicePart> PartsMissingFrom(string page) =>
        Enum.GetValues<DevicePart>().Where(part => !Names(page, part.Wire()));

    /// <summary>The classes of the drivers' project that are named as a driver.</summary>
    private static IEnumerable<string> DriverNames() =>
        typeof(CameraDriver).Assembly.GetTypes()
            .Where(type => type.IsClass && type.Name.EndsWith("Driver", StringComparison.Ordinal))
            .Select(type => type.Name);

    /// <summary>
    /// Whether the page holds this name as code, in its backticks, so a plain word such as "radar" doesn't count.
    /// </summary>
    private static bool Names(string page, string name) => page.Contains($"`{name}`", StringComparison.Ordinal);

    /// <summary>The page as it is in the repository.</summary>
    private static string ReadPage() => File.ReadAllText(Path.Combine(RepositoryFiles.FindRoot(), Page));
}
