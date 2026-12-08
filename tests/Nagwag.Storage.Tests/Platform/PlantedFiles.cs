using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Nagwag.Storage.Tests.Platform;

/// <summary>
/// Plants what someone who can write in the folder could leave at the temporary name: a named pipe or a hard link,
/// which .NET has no call of its own to make.
/// </summary>
internal static class PlantedFiles
{
    private const uint ReadAndWriteForAll = 0x1B6;

    /// <summary>Makes a named pipe, whose open to write waits until a reader comes.</summary>
    public static void NamedPipe(string path) => Check(MakeFifo(path, ReadAndWriteForAll));

    /// <summary>Gives an existing file a second name.</summary>
    public static void HardLink(string existing, string path) => Check(Link(existing, path));

    /// <summary>Throws the kernel's errno when a call failed.</summary>
    private static void Check(int result)
    {
        if (result != 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    // DllImport rather than LibraryImport, whose generated code for a string would need unsafe code in the tests.

    /// <summary>Linux's mkfifo.</summary>
    [DllImport("libc", EntryPoint = "mkfifo", SetLastError = true)]
    private static extern int MakeFifo(string path, uint mode);

    /// <summary>Linux's link.</summary>
    [DllImport("libc", EntryPoint = "link", SetLastError = true)]
    private static extern int Link(string existing, string path);
}
