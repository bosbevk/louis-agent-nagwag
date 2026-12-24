using System.ComponentModel;
using System.Diagnostics;

namespace Nagwag.Bench.Cli.Photos.Viewing;

/// <summary>The viewer Windows opens a picture with for this person. On any other system it opens nothing.</summary>
public sealed class WindowsPhotoViewer : IPhotoViewer
{
    /// <inheritdoc />
    public bool CanOpen => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public bool TryOpen(string photo)
    {
        if (!CanOpen) return false;

        try
        {
            // There may be no process to hold: a viewer that is open already takes the photo itself.
            using var viewer = Process.Start(Prepare(photo));
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// How the viewer is started: Windows is given the file itself and picks the program, so no command is built.
    /// </summary>
    internal static ProcessStartInfo Prepare(string photo) => new()
    {
        FileName = photo,
        UseShellExecute = true
    };
}
