using Nagwag.Testing;

namespace Nagwag.Bench.Testing.Pictures;

/// <summary>
/// Reads the pictures a conversation may put before the camera, as they stand in the repository. Two are the pretend
/// camera's own, whose makers and licences its CREDITS.md names.
/// </summary>
public static class EvalPictures
{
    /// <summary>Where the pretend camera's own pictures are.</summary>
    private const string NightPictures = "src/Nagwag.Devices.Emulators/Camera/Pictures";

    /// <summary>Where the ones are that we drew ourselves.</summary>
    private const string DrawnPictures = "tests/Nagwag.Bench.Testing/Pictures";

    /// <summary>The JPEG of this picture.</summary>
    public static byte[] Read(EvalPicture picture) => File.ReadAllBytes(RepositoryFolder.PathOf(FindFile(picture)));

    /// <summary>The file this picture is in, relative to the repository's root.</summary>
    private static string FindFile(EvalPicture picture) => picture switch
    {
        EvalPicture.Sign => $"{DrawnPictures}/sign.jpg",
        EvalPicture.Nobody => $"{NightPictures}/night-001.jpg",
        EvalPicture.Dog => $"{NightPictures}/night-005.jpg",
        EvalPicture.Dark => $"{DrawnPictures}/too-dark.jpg",
        _ => throw new ArgumentOutOfRangeException(nameof(picture), picture, null)
    };
}
