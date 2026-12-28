using System.Text;

namespace Nagwag.Devices.Service.Hosting.Logging;

/// <summary>
/// Writes to another output and never fails: what that output can't take is lost, and whoever wrote it hears nothing.
/// </summary>
/// <remarks>
/// Decorator, round the console .NET's logger writes to. At the first failed write it hears of, that logger gives up
/// its queue for good, and from then on a log nobody reads holds whoever logs. Its queue can't be told otherwise, so it
/// is kept from ever hearing of one.
/// </remarks>
/// <seealso href="https://github.com/dotnet/runtime/blob/v11.0.0/src/libraries/Microsoft.Extensions.Logging.Console/src/ConsoleLoggerProcessor.cs">where .NET 11's logger gives up its queue</seealso>
internal sealed class UnfailingWriter : TextWriter
{
    private readonly TextWriter _output;

    /// <summary>One round this output, with its own form and line ending.</summary>
    public UnfailingWriter(TextWriter output) : base(output.FormatProvider)
    {
        _output = output;
        NewLine = output.NewLine;
    }

    /// <summary>The output's own encoding.</summary>
    public override Encoding Encoding => _output.Encoding;

    /// <summary>
    /// Puts one round the program's output and one round its errors. It counts only for a log made afterwards.
    /// </summary>
    public static void WrapTheConsole()
    {
        // Both, since .NET's logger has one queue for the two and writes its word of dropped lines to the errors.
        Console.SetOut(new UnfailingWriter(Console.Out));
        Console.SetError(new UnfailingWriter(Console.Error));
    }

    /// <summary>Writes one character.</summary>
    public override void Write(char value) => Write(new ReadOnlySpan<char>(in value));

    /// <summary>Writes this text in one piece.</summary>
    public override void Write(string? value) => Write(value.AsSpan());

    /// <summary>Writes this part of the characters in one piece.</summary>
    public override void Write(char[] buffer, int index, int count) => Write(buffer.AsSpan(index, count));

    /// <summary>Writes these characters in one piece.</summary>
    public override void Write(ReadOnlySpan<char> buffer)
    {
        // Every other way to write ends here.
        try
        {
            _output.Write(buffer);
        }
        catch (Exception)
        {
            // Any kind, since on Linux .NET picks the exception by the system's error number, and not all of them are
            // an IOException. The text is lost, and the next write is tried as if nothing happened.
        }
    }

    /// <summary>Has the output pass on what it still holds.</summary>
    public override void Flush()
    {
        try
        {
            _output.Flush();
        }
        catch (Exception)
        {
            // Lost too, as a failed write is.
        }
    }
}
