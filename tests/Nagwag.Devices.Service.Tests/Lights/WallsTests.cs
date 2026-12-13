using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Control.Lights;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Lights.CaughtCases;
using Nagwag.Devices.Service.Tests.Scanning;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Lights;

/// <summary>
/// The walls around the lights: the service and the pretend devices make the lights' driver and hold it as the lights
/// and a qualification, but never reach its recommissioning, a person's job; the lights' <c>on</c> is called in the
/// service by its lights turn alone, and never by the pretend devices; and of the turn, the controller's on is asked by
/// the controller's lights alone, a switch by the lights' tool and the controller's lights alone. Each is read from the
/// compiled assembly, the callers from every method's own instructions, a lambda's or an async method's counted as the
/// type they are written in, and each scan is seen catching a call and an expression tree. A method reached by a name
/// in a string, through GetMethod, CreateDelegate or UnsafeAccessor, is out of any instruction scan's reach.
/// </summary>
public sealed class WallsTests
{
    private const string LightsOn = nameof(IInfraredLights.TurnOnAsync);

    /// <summary>The types whose on is walled, by namespace and name.</summary>
    private static readonly (string Namespace, string Name)[] LightsTypes =
    [
        (typeof(IInfraredLights).Namespace!, nameof(IInfraredLights)),
        (typeof(InfraredLightsDriver).Namespace!, nameof(InfraredLightsDriver))
    ];

    /// <summary>
    /// The instructions that name a method to call, to take the address of, or to build an expression tree from.
    /// </summary>
    private static readonly OpCode[] Calls =
        [OpCodes.Call, OpCodes.Callvirt, OpCodes.Ldftn, OpCodes.Ldvirtftn, OpCodes.Ldtoken];

    /// <summary>The turn's on for the controller, which checks a caller's switch first.</summary>
    private static readonly MethodBase TryTurnOn = typeof(LightsTurn).GetMethod(nameof(LightsTurn.TryTurnOnAsync))!;

    /// <summary>The turn's switch, for a caller's on or off and the controller's off.</summary>
    private static readonly MethodBase Switch = typeof(LightsTurn).GetMethod(nameof(LightsTurn.SwitchAsync))!;

    /// <summary>The service, which may call the on through its turn alone.</summary>
    private static readonly Assembly Service = typeof(CameraComposition).Assembly;

    /// <summary>The pretend devices, which fill the driver's port and never call the on.</summary>
    private static readonly Assembly Pretend = typeof(PretendLightsHardware).Assembly;

    /// <summary>The two assemblies that ship beside the driver and make or fill it.</summary>
    private static readonly Assembly[] Walled = [Service, Pretend];

    /// <summary>Neither the service nor the pretend devices names the recommissioning at all.</summary>
    [TestCaseSource(nameof(Walled))]
    public void Recommissioning_IsNeverReferenced(Assembly assembly) =>
        Assert.That(TypeReferencesIn(assembly), Does.Not.Contain(nameof(IRecommissions)));

    /// <summary>In the service, the lights' on is called by the lights turn and nothing else.</summary>
    [Test]
    public void TheLightsOn_IsCalledInTheService_ByTheTurnAlone() =>
        Assert.That(LightsOnCallersIn(Service), Is.EqualTo(new[] { typeof(LightsTurn).FullName }));

    /// <summary>The pretend devices never call the lights' on.</summary>
    [Test]
    public void TheLightsOn_IsNeverCalled_ByThePretendDevices() =>
        Assert.That(LightsOnCallersIn(Pretend), Is.Empty);

    /// <summary>In the service, the turn's on for the controller is asked by the controller's lights alone.</summary>
    [Test]
    public void TheControllersOn_IsAskedOfTheTurn_ByTheControllersLightsAlone() =>
        Assert.That(CallerScan.CallersOf(Service, TryTurnOn), Is.EquivalentTo(new[] { typeof(ControllerLights) }));

    /// <summary>
    /// In the service, a switch is asked of the turn by the lights' tool and the controller's lights alone.
    /// </summary>
    [Test]
    public void ASwitch_IsAskedOfTheTurn_ByTheToolAndTheControllersLightsAlone() =>
        Assert.That(CallerScan.CallersOf(Service, Switch),
            Is.EquivalentTo(new[] { typeof(LightsTools), typeof(ControllerLights) }));

    /// <summary>
    /// The scans find each where it is: in this class's caught case, whose calls sit in an async method's state
    /// machine, counted as this class, and in <see cref="LightsOnInATree"/> and <see cref="TurnInTrees"/>, expression
    /// trees.
    /// </summary>
    [Test]
    public void EachScan_CatchesOne()
    {
        var tests = typeof(WallsTests).Assembly;

        Assert.Multiple(() =>
        {
            Assert.That(TypeReferencesIn(tests), Does.Contain(nameof(IRecommissions)));
            Assert.That(LightsOnCallersIn(tests), Does.Contain(typeof(WallsTests).FullName));
            Assert.That(LightsOnCallersIn(tests), Does.Contain(typeof(LightsOnInATree).FullName));
            Assert.That(CallerScan.CallersOf(tests, TryTurnOn), Does.Contain(typeof(WallsTests)));
            Assert.That(CallerScan.CallersOf(tests, TryTurnOn), Does.Contain(typeof(TurnInTrees)));
            Assert.That(CallerScan.CallersOf(tests, Switch), Does.Contain(typeof(WallsTests)));
            Assert.That(CallerScan.CallersOf(tests, Switch), Does.Contain(typeof(TurnInTrees)));
        });
    }

    /// <summary>
    /// The caught case, never run: it names the recommissioning, and calls the lights' on and both of the turn's ways
    /// from inside an async method, so the scans have one of each to find, the calls in a type the compiler made.
    /// </summary>
    private static async Task CaughtCaseAsync(
        IInfraredLights lights, IRecommissions recommissions, LightsTurn turn, StateTicket ticket)
    {
        GC.KeepAlive(recommissions);
        await Task.Yield();
        await lights.TurnOnAsync(CancellationToken.None);
        await turn.SwitchAsync(LightsRequester.Caller, LightsOutput.Off, ticket, CancellationToken.None);
        await turn.TryTurnOnAsync(ticket, CancellationToken.None);
    }

    /// <summary>The names of every type the assembly references from another.</summary>
    private static IReadOnlyList<string> TypeReferencesIn(Assembly assembly)
    {
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var metadata = file.GetMetadataReader();
        return metadata.TypeReferences
            .Select(handle => metadata.GetString(metadata.GetTypeReference(handle).Name))
            .ToList();
    }

    /// <summary>
    /// The outermost types whose methods call the lights' on, take its address or build an expression tree of it,
    /// each once, by full name.
    /// </summary>
    private static IReadOnlyList<string> LightsOnCallersIn(Assembly assembly)
    {
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var metadata = file.GetMetadataReader();

        var callers = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var typeHandle in metadata.TypeDefinitions)
        {
            var outermost = OutermostNameOf(metadata, typeHandle);
            foreach (var methodHandle in metadata.GetTypeDefinition(typeHandle).GetMethods())
            {
                var address = metadata.GetMethodDefinition(methodHandle).RelativeVirtualAddress;
                if (address == 0)
                    continue;

                var body = file.GetMethodBody(address).GetILBytes()!;
                if (CalledIn(body).Any(handle => IsLightsOn(metadata, handle)))
                    callers.Add(outermost);
            }
        }

        return [.. callers];
    }

    /// <summary>Whether a member reference is the on of one of the walled types.</summary>
    private static bool IsLightsOn(MetadataReader metadata, MemberReferenceHandle handle)
    {
        var member = metadata.GetMemberReference(handle);
        if (metadata.GetString(member.Name) != LightsOn || member.Parent.Kind != HandleKind.TypeReference)
            return false;

        var parent = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
        var named = (metadata.GetString(parent.Namespace), metadata.GetString(parent.Name));
        return LightsTypes.Contains(named);
    }

    /// <summary>
    /// What a method body calls, takes the address of or builds an expression tree from, read one instruction at a
    /// time.
    /// </summary>
    private static IEnumerable<MemberReferenceHandle> CalledIn(byte[] body)
    {
        var position = 0;
        while (position < body.Length)
        {
            var code = InstructionReader.CodeAt(body, ref position);
            if (Calls.Contains(code) && IsMemberReference(body, position, out var member))
                yield return member;

            position += InstructionReader.OperandSize(code, body, position);
        }
    }

    /// <summary>Whether the token at this position names a member of another assembly, and which.</summary>
    private static bool IsMemberReference(byte[] body, int position, out MemberReferenceHandle member)
    {
        var operand = MetadataTokens.EntityHandle(BitConverter.ToInt32(body, position));
        member = operand.Kind == HandleKind.MemberReference ? (MemberReferenceHandle)operand : default;
        return operand.Kind == HandleKind.MemberReference;
    }

    /// <summary>
    /// The full name of the type a nested one is written in, all the way out, so what the compiler made counts as its
    /// own.
    /// </summary>
    private static string OutermostNameOf(MetadataReader metadata, TypeDefinitionHandle handle)
    {
        var type = metadata.GetTypeDefinition(handle);
        while (!type.GetDeclaringType().IsNil)
            type = metadata.GetTypeDefinition(type.GetDeclaringType());

        return $"{metadata.GetString(type.Namespace)}.{metadata.GetString(type.Name)}";
    }
}
