using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Lights;

namespace Nagwag.Devices.Service.Tests.Lights;

/// <summary>
/// The walls around the lights: the service and the pretend devices make the lights' driver and hold it as the lights
/// and a qualification, but never reach its recommissioning, a person's job; and the lights' <c>on</c> is called in the
/// service by its lights turn alone, and never by the pretend devices. Each is read from the compiled assembly: the
/// on's callers from every method's own instructions, a lambda's or an async method's counted as the type they are
/// written in, and every reference to the on must be one of the calls found. Each scan is seen catching one here.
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

    /// <summary>The instructions that name a method to call or to take the address of.</summary>
    private static readonly OpCode[] Calls = [OpCodes.Call, OpCodes.Callvirt, OpCodes.Ldftn, OpCodes.Ldvirtftn];

    /// <summary>The service, which may call the on through its turn alone.</summary>
    private static readonly Assembly Service = typeof(CameraComposition).Assembly;

    /// <summary>The pretend devices, which fill the driver's port and never call the on.</summary>
    private static readonly Assembly Pretend = typeof(PretendLightsHardware).Assembly;

    /// <summary>The two assemblies that ship beside the driver and make or fill it.</summary>
    private static readonly Assembly[] Walled = [Service, Pretend];

    /// <summary>The instructions of one byte, by their byte.</summary>
    private static readonly OpCode?[] OneByteCodes = new OpCode?[0x100];

    /// <summary>The instructions of two bytes, by their second byte.</summary>
    private static readonly OpCode?[] TwoByteCodes = new OpCode?[0x100];

    /// <summary>Every instruction .NET names, filed by its bytes so a method's body can be read one by one.</summary>
    static WallsTests()
    {
        foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var code = (OpCode)field.GetValue(null)!;
            var value = (ushort)code.Value;
            if (code.Size == 1)
                OneByteCodes[value] = code;
            else
                TwoByteCodes[value & 0xFF] = code;
        }
    }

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

    /// <summary>
    /// The scans find each where it is: here, in this very file's caught case, whose call of the on sits in an async
    /// method's state machine, counted as this class.
    /// </summary>
    [Test]
    public void EachScan_CatchesOne()
    {
        var tests = typeof(WallsTests).Assembly;

        Assert.Multiple(() =>
        {
            Assert.That(TypeReferencesIn(tests), Does.Contain(nameof(IRecommissions)));
            Assert.That(LightsOnCallersIn(tests), Does.Contain(typeof(WallsTests).FullName));
        });
    }

    /// <summary>
    /// The caught case, never run: it names the recommissioning and calls the lights' on from inside an async method,
    /// so the scans have one of each to find, the call in a type the compiler made.
    /// </summary>
    private static async Task CaughtCaseAsync(IInfraredLights lights, IRecommissions recommissions)
    {
        GC.KeepAlive(recommissions);
        await Task.Yield();
        await lights.TurnOnAsync(CancellationToken.None);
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
    /// The outermost types whose methods call the lights' on or take its address, each once, by full name. Every
    /// reference the assembly holds to the on must be one such call, so a use the walk can't see fails the scan.
    /// </summary>
    private static IReadOnlyList<string> LightsOnCallersIn(Assembly assembly)
    {
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var metadata = file.GetMetadataReader();
        var references = metadata.MemberReferences.Where(handle => IsLightsOn(metadata, handle)).ToHashSet();

        var reached = new HashSet<MemberReferenceHandle>();
        var callers = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var typeHandle in metadata.TypeDefinitions)
        {
            var outermost = OutermostNameOf(metadata, typeHandle);
            foreach (var methodHandle in metadata.GetTypeDefinition(typeHandle).GetMethods())
            {
                var address = metadata.GetMethodDefinition(methodHandle).RelativeVirtualAddress;
                if (address == 0)
                    continue;

                var called = CalledIn(file.GetMethodBody(address).GetILBytes()!).Where(references.Contains).ToList();
                reached.UnionWith(called);
                if (called.Count > 0)
                    callers.Add(outermost);
            }
        }

        var unreached = references.Except(reached).Count();
        Assert.That(unreached, Is.Zero, $"References to the lights' on no call in {assembly.GetName().Name} reaches");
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

    /// <summary>What a method body calls or takes the address of, read one instruction at a time.</summary>
    private static IEnumerable<MemberReferenceHandle> CalledIn(byte[] body)
    {
        var position = 0;
        while (position < body.Length)
        {
            var code = CodeAt(body, ref position);
            if (Calls.Contains(code) && MetadataTokens.EntityHandle(BitConverter.ToInt32(body, position)) is
                { Kind: HandleKind.MemberReference } member)
                yield return (MemberReferenceHandle)member;

            position += OperandSize(code, body, position);
        }
    }

    /// <summary>The instruction starting here, moving past its one or two bytes; one .NET doesn't name fails.</summary>
    private static OpCode CodeAt(byte[] body, ref int position)
    {
        var first = body[position++];
        var code = first == 0xFE ? TwoByteCodes[body[position++]] : OneByteCodes[first];
        if (code is null)
            throw new InvalidOperationException($"An instruction the scan doesn't know, {first:X2}, at {position}");

        return code.Value;
    }

    /// <summary>
    /// How many bytes follow the instruction, by its operand's kind; a switch carries its count and a target each,
    /// and a kind the scan doesn't know fails.
    /// </summary>
    private static int OperandSize(OpCode code, byte[] body, int position) =>
        code.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineI or OperandType.InlineMethod
                or OperandType.InlineSig or OperandType.InlineString or OperandType.InlineTok
                or OperandType.InlineType or OperandType.ShortInlineR => 4,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(body, position),
            _ => throw new InvalidOperationException($"An operand the scan doesn't know, {code.OperandType}")
        };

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
