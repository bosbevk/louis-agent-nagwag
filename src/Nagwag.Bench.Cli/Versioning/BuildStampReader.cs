using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.Versioning;

/// <summary>
/// Reads what the running program knows of its own build. No stamp is compiled in for it: the publish command passes
/// the number as the version, the SDK puts the commit behind it, and the program's file says when it was written.
/// </summary>
internal static partial class BuildStampReader
{
    private const int ShortCommit = 8;

    /// <summary>.NET's own program, whose file says nothing of when ours was built.</summary>
    private const string DotNetsOwn = "dotnet";

    /// <summary>The stamp of the program that is running.</summary>
    public static BuildStamp ReadOwn() => Read(
        typeof(BuildStampReader).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion,
        Environment.ProcessPath);

    /// <summary>The stamp these two say. Anything odd in them is left unknown.</summary>
    /// <param name="informationalVersion">The assembly's own word of its version.</param>
    /// <param name="programFile">The file that was started.</param>
    public static BuildStamp Read(string? informationalVersion, string? programFile)
    {
        var said = informationalVersion ?? "";
        var passed = PassedNumber().Match(said);
        var commit = SdksCommit().Match(said);
        var number = passed.Success
            ? int.Parse(passed.Groups["number"].Value, CultureInfo.InvariantCulture)
            : default(int?);

        return new BuildStamp(number,
            commit.Success ? commit.Groups["commit"].Value[..ShortCommit] : null,
            passed.Groups["changes"].Success,
            WhenWritten(programFile));
    }

    /// <summary>When this program file was last written; none when nobody can say.</summary>
    private static DateTimeOffset? WhenWritten(string? file)
    {
        if (file is null || Path.GetFileNameWithoutExtension(file) == DotNetsOwn || !File.Exists(file)) return null;

        try
        {
            return new DateTimeOffset(File.GetLastWriteTimeUtc(file), TimeSpan.Zero);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The number as the publish command passes it: nine figures at most, so it always fits.</summary>
    [GeneratedRegex(@"^0\.1\.(?<number>[0-9]{1,9})(?<changes>-changes)?(\+|$)")]
    private static partial Regex PassedNumber();

    /// <summary>The commit the SDK puts behind the version.</summary>
    [GeneratedRegex(@"\+(?<commit>[0-9a-f]{8,64})$")]
    private static partial Regex SdksCommit();
}
