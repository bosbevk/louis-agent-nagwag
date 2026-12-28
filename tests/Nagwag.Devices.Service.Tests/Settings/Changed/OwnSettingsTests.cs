using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Settings.Bench;

namespace Nagwag.Devices.Service.Tests.Settings.Changed;

/// <summary>
/// The list of the service's own sections holds every options type, so a new one is refused when it is misspelt and
/// named when it is changed.
/// </summary>
public sealed class OwnSettingsTests
{
    /// <summary>The options types that aren't on the list, each with why.</summary>
    private static readonly Dictionary<Type, string> LeftOut = new()
    {
        [typeof(BenchOptions)] =
            "Decision record 0017: a switch nobody can read is off and stops nothing, so it is read by itself."
    };

    /// <summary>Every options type is on the list or left out for a reason, and none is both.</summary>
    [Test]
    public void EveryOptionsType_IsOneOfOwnSettings_OrLeftOutForAReason() =>
        Assert.That(OwnSettings.Sections.Values.Concat(LeftOut.Keys),
            Is.EquivalentTo(typeof(CompositionOptions).Assembly.GetTypes().Where(type => SectionOf(type) is not null)));

    /// <summary>Each section is listed under the name its options type gives it, which the start's line says.</summary>
    [Test]
    public void EachSection_IsListedUnderItsTypesOwnName() =>
        Assert.That(OwnSettings.Sections.Keys, Is.EqualTo(OwnSettings.Sections.Values.Select(SectionOf)));

    /// <summary>The section a type names, or none.</summary>
    private static string? SectionOf(Type type) => type.GetField("Section")?.GetRawConstantValue() as string;
}
