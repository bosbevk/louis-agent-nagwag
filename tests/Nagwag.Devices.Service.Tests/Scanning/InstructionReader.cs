using System.Reflection;
using System.Reflection.Emit;

namespace Nagwag.Devices.Service.Tests.Scanning;

/// <summary>
/// Reads a method's body one instruction at a time, so a scan can see what the method calls. An instruction or an
/// operand .NET doesn't name fails the scan, never passes it quietly.
/// </summary>
internal static class InstructionReader
{
    /// <summary>The instructions of one byte, by their byte.</summary>
    private static readonly OpCode?[] OneByteCodes = new OpCode?[0x100];

    /// <summary>The instructions of two bytes, by their second byte.</summary>
    private static readonly OpCode?[] TwoByteCodes = new OpCode?[0x100];

    /// <summary>Every instruction .NET names, filed by its bytes so a method's body can be read one by one.</summary>
    static InstructionReader()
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

    /// <summary>The instruction starting here, moving past its one or two bytes; one .NET doesn't name fails.</summary>
    public static OpCode CodeAt(byte[] body, ref int position)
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
    public static int OperandSize(OpCode code, byte[] body, int position) =>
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
}
