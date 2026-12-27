using System.Reflection;
using System.Xml.Linq;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Tests.Control.Events.Flow.CaughtCases;
using Nagwag.Devices.Service.Tests.Scanning;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Control.Events.Flow;

/// <summary>
/// Only a test may send on the pretend event flow, so nothing we ship can say yes to an event. A method reached by its
/// name in a string, through GetMethod, CreateDelegate or UnsafeAccessor, is out of the scan's reach.
/// </summary>
public sealed class OnlyATestSendsTests
{
    /// <summary>The pretend flow's send, the one way to say on it what the board decided.</summary>
    private static readonly MethodBase Send = typeof(PretendEventFlow).GetMethod(nameof(PretendEventFlow.Send))!;

    /// <summary>The service and the pretend devices, the assemblies of src that can reach the flow.</summary>
    private static readonly Assembly[] Shipped =
        [typeof(CameraComposition).Assembly, typeof(PretendEventFlow).Assembly];

    /// <summary>Nothing in the service or in the pretend devices sends.</summary>
    [TestCaseSource(nameof(Shipped))]
    public void NothingShipped_Sends(Assembly assembly) =>
        Assert.That(CallerScan.CallersOf(assembly, Send), Is.Empty);

    /// <summary>The same scan finds a send from inside a lambda, and one from inside an async method.</summary>
    [Test]
    public void TheScan_CatchesASend()
    {
        var callers = CallerScan.CallersOf(typeof(OnlyATestSendsTests).Assembly, Send);

        Assert.Multiple(() =>
        {
            Assert.That(callers, Does.Contain(typeof(SendsInALambda)));
            Assert.That(callers, Does.Contain(typeof(SendsInAnAsyncMethod)));
        });
    }

    /// <summary>
    /// No other project of src builds on the pretend devices or on the service, so the ones scanned are all that can
    /// send.
    /// </summary>
    [Test]
    public void NoOtherProject_CanReachTheFlow()
    {
        var source = RepositoryFolder.PathFromSource("src");
        var reaching = Directory.GetFiles(source, "*.csproj", SearchOption.AllDirectories)
            .Where(ReferencesAScannedProject)
            .Select(Path.GetFileNameWithoutExtension)
            .ToList();

        Assert.That(reaching, Is.EqualTo(new[] { typeof(CameraComposition).Assembly.GetName().Name }));
    }

    /// <summary>Whether a project file references one of the scanned assemblies' projects.</summary>
    private static bool ReferencesAScannedProject(string projectFile)
    {
        var scanned = Shipped.Select(assembly => $"{assembly.GetName().Name}.csproj").ToList();
        return XDocument.Load(projectFile)
            .Descendants("ProjectReference")
            .Select(reference => ((string)reference.Attribute("Include")!).Replace('\\', '/'))
            .Any(path => scanned.Contains(Path.GetFileName(path)));
    }
}
