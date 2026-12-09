using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests.Lights;

/// <summary>
/// The walls around the lights: the service and the pretend devices make the lights' driver and hold it as the lights
/// and a qualification, but never reach its recommissioning, a person's job, and never call its <c>on</c>, which no
/// tool asks for yet. Each is read from the compiled assembly's own references, and each scan is seen catching one.
/// </summary>
public sealed class WallsTests
{
    private const string LightsOn = nameof(IInfraredLights.TurnOnAsync);

    private static readonly string[] LightsTypes = [nameof(IInfraredLights), nameof(InfraredLightsDriver)];

    /// <summary>The two assemblies that ship beside the driver and make or fill it.</summary>
    private static readonly Assembly[] Walled =
        [typeof(CameraComposition).Assembly, typeof(PretendLightsHardware).Assembly];

    /// <summary>Neither the service nor the pretend devices names the recommissioning at all.</summary>
    [TestCaseSource(nameof(Walled))]
    public void Recommissioning_IsNeverReferenced(Assembly assembly) =>
        Assert.That(TypeReferencesIn(assembly), Does.Not.Contain(nameof(IRecommissions)));

    /// <summary>Neither the service nor the pretend devices calls the lights' on.</summary>
    [TestCaseSource(nameof(Walled))]
    public void TheLightsOn_IsNeverCalled(Assembly assembly) =>
        Assert.That(LightsOnCallsIn(assembly), Is.Empty);

    /// <summary>The scans find each where it is: here, in this very file's caught case.</summary>
    [Test]
    public void EachScan_CatchesOne()
    {
        var tests = typeof(WallsTests).Assembly;

        Assert.Multiple(() =>
        {
            Assert.That(TypeReferencesIn(tests), Does.Contain(nameof(IRecommissions)));
            Assert.That(LightsOnCallsIn(tests), Is.Not.Empty);
        });
    }

    /// <summary>
    /// The caught case, never run: it names the recommissioning and calls the lights' on, so the scans have one of
    /// each to find.
    /// </summary>
    private static Task CaughtCase(IInfraredLights lights, IRecommissions recommissions) =>
        recommissions is null ? Task.CompletedTask : lights.TurnOnAsync(CancellationToken.None);

    /// <summary>The names of every type the assembly references from another.</summary>
    private static IReadOnlyList<string> TypeReferencesIn(Assembly assembly)
    {
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var metadata = file.GetMetadataReader();
        return metadata.TypeReferences
            .Select(handle => metadata.GetString(metadata.GetTypeReference(handle).Name))
            .ToList();
    }

    /// <summary>Every call the assembly makes to the lights' on, on the contract or the driver.</summary>
    private static IReadOnlyList<string> LightsOnCallsIn(Assembly assembly)
    {
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var metadata = file.GetMetadataReader();
        return metadata.MemberReferences
            .Select(handle => metadata.GetMemberReference(handle))
            .Where(member => metadata.GetString(member.Name) == LightsOn &&
                             member.Parent.Kind == HandleKind.TypeReference &&
                             LightsTypes.Contains(ParentName(metadata, member)))
            .Select(member => metadata.GetString(member.Name))
            .ToList();
    }

    /// <summary>The name of the referenced type a member reference belongs to.</summary>
    private static string ParentName(MetadataReader metadata, MemberReference member) =>
        metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)member.Parent).Name);
}
