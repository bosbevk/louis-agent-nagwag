using System.Text.Json;

namespace Nagwag.Bench.Cli.Starting.Accepting;

/// <summary>
/// The hashes of the tools of the Eye versions this release ships with, so nobody has to copy one into a setting. They
/// stand in a file beside the program, made from the repository's own Eye and held to it by a test.
/// </summary>
/// <param name="WithMotors">One hash for each set of parts an Eye with motors may have.</param>
/// <param name="WithoutMotors">One hash for each set of parts an Eye without motors may have.</param>
public sealed record AcceptedEyes(IReadOnlyList<string> WithMotors, IReadOnlyList<string> WithoutMotors)
{
    /// <summary>The name of the file, beside the program's settings.</summary>
    public const string FileName = "accepted-eyes.json";

    private static readonly JsonSerializerOptions Strict = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    /// <summary>No hash at all, so only a person's own yes lets an Eye in.</summary>
    public static AcceptedEyes None { get; } = new([], []);

    /// <summary>The list in this folder; none when there is no file there, or it can't be read.</summary>
    public static AcceptedEyes ReadFrom(string folder)
    {
        try
        {
            var text = File.ReadAllText(Path.Combine(folder, FileName));
            return JsonSerializer.Deserialize<AcceptedEyes>(text, Strict) ?? None;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or JsonException)
        {
            return None;
        }
    }

    /// <summary>The hashes for this kind of Eye.</summary>
    public IReadOnlyList<string> For(bool hasNoMotors) => hasNoMotors ? WithoutMotors : WithMotors;
}
