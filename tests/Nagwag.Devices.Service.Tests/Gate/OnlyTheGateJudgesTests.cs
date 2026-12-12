using System.Reflection;
using System.Reflection.Emit;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// The gate stays the only judge of a call: in the service's compiled assembly, the permissions' check and the
/// action's resolving are reached from the tool gate alone, so no tool or other part decides a call for itself. Each
/// method's instructions are read, a lambda's or an async method's counted as the type they are written in, and the
/// scan is seen catching one of each in this very file.
/// </summary>
public sealed class OnlyTheGateJudgesTests
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic |
                                          BindingFlags.Instance | BindingFlags.Static;

    /// <summary>The check of whether a state allows an action.</summary>
    private static readonly MethodBase Allows = typeof(CallPermissions).GetMethod(nameof(CallPermissions.Allows))!;

    /// <summary>The reading of a call as one action.</summary>
    private static readonly MethodBase TryResolve = typeof(ToolActions).GetMethod(nameof(ToolActions.TryResolve))!;

    /// <summary>The instructions of one byte, by their byte.</summary>
    private static readonly OpCode?[] OneByteCodes = new OpCode?[0x100];

    /// <summary>The instructions of two bytes, by their second byte.</summary>
    private static readonly OpCode?[] TwoByteCodes = new OpCode?[0x100];

    /// <summary>The service's compiled assembly, the one the scan reads.</summary>
    private static readonly Assembly Service = typeof(ToolGate).Assembly;

    /// <summary>Every instruction .NET names, filed by its bytes so a method's body can be read one by one.</summary>
    static OnlyTheGateJudgesTests()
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

    /// <summary>Whether a state allows an action is asked by the tool gate alone.</summary>
    [Test]
    public void ThePermissionsCheck_IsCalledFromTheGateAlone() =>
        Assert.That(CallersOf(Service, Allows), Is.EqualTo(new[] { typeof(ToolGate) }));

    /// <summary>What a call does is read by the tool gate alone.</summary>
    [Test]
    public void TheActionsResolving_IsCalledFromTheGateAlone() =>
        Assert.That(CallersOf(Service, TryResolve), Is.EqualTo(new[] { typeof(ToolGate) }));

    /// <summary>
    /// The scan finds each where it is: here, in this very file's caught case, a lambda and an async method counted
    /// as this class.
    /// </summary>
    [Test]
    public void TheScan_CatchesOneOfEach()
    {
        var tests = typeof(OnlyTheGateJudgesTests).Assembly;

        Assert.Multiple(() =>
        {
            Assert.That(CallersOf(tests, Allows), Does.Contain(typeof(OnlyTheGateJudgesTests)));
            Assert.That(CallersOf(tests, TryResolve), Does.Contain(typeof(OnlyTheGateJudgesTests)));
        });
    }

    /// <summary>
    /// The caught case, never run: a lambda asks the permissions, and an async method resolves a call, so the scan has
    /// one of each to find inside a type the compiler made.
    /// </summary>
    private static async Task<bool> CaughtCaseAsync()
    {
        var asks = () => CallPermissions.Camera.Allows(OperatingState.Boot, DeviceAction.AudioSpeak);
        await Task.Yield();
        return asks() && ToolActions.TryResolve(DeviceTool.AudioSpeak, null, out _, out _);
    }

    /// <summary>The outermost types of the assembly whose methods name this one, each once.</summary>
    private static IReadOnlyList<Type> CallersOf(Assembly assembly, MethodBase target) =>
        assembly.GetTypes()
            .SelectMany(type => type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared)))
            .Where(method => Names(method, target))
            .Select(method => OutermostOf(method.DeclaringType!))
            .Distinct()
            .ToList();

    /// <summary>
    /// Whether any instruction of the method's body names the target, as a call or as a method's address.
    /// </summary>
    private static bool Names(MethodBase method, MethodBase target)
    {
        var body = method.GetMethodBody()?.GetILAsByteArray();
        if (body is null)
            return false;

        var position = 0;
        while (position < body.Length)
        {
            var code = CodeAt(body, ref position);
            if (code.OperandType == OperandType.InlineMethod &&
                IsTarget(method, BitConverter.ToInt32(body, position), target))
                return true;

            position += OperandSize(code, body, position);
        }

        return false;
    }

    /// <summary>The instruction starting here, moving past its one or two bytes; one .NET doesn't name fails.</summary>
    private static OpCode CodeAt(byte[] body, ref int position)
    {
        var first = body[position++];
        var code = first == 0xFE ? TwoByteCodes[body[position++]] : OneByteCodes[first];
        if (code is null)
            Assert.Fail($"An instruction the scan doesn't know, {first:X2}, at {position}");

        return code!.Value;
    }

    /// <summary>
    /// How many bytes follow the instruction, by its operand's kind; a switch carries its count and a target each,
    /// and a kind the scan doesn't know fails.
    /// </summary>
    private static int OperandSize(OpCode code, byte[] body, int position)
    {
        switch (code.OperandType)
        {
            case OperandType.InlineNone:
                return 0;
            case OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar:
                return 1;
            case OperandType.InlineVar:
                return 2;
            case OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineI
                or OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineString
                or OperandType.InlineTok or OperandType.InlineType or OperandType.ShortInlineR:
                return 4;
            case OperandType.InlineI8 or OperandType.InlineR:
                return 8;
            case OperandType.InlineSwitch:
                return 4 + 4 * BitConverter.ToInt32(body, position);
            default:
                Assert.Fail($"An operand the scan doesn't know, {code.OperandType}, in {code.Name}");
                return 0;
        }
    }

    /// <summary>Whether this token, read in the method's own generic context, is the target method.</summary>
    private static bool IsTarget(MethodBase method, int token, MethodBase target)
    {
        var typeArguments = method.DeclaringType!.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
        var named = method.Module.ResolveMethod(token, typeArguments, methodArguments);
        return named is not null && named.Module == target.Module && named.MetadataToken == target.MetadataToken;
    }

    /// <summary>
    /// The type a nested one is written in, all the way out, so what the compiler made counts as its own.
    /// </summary>
    private static Type OutermostOf(Type type)
    {
        while (type.DeclaringType is not null)
            type = type.DeclaringType;

        return type;
    }
}
