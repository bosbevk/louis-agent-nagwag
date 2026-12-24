using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Nagwag.Testing;

/// <summary>
/// A folder that is only a link to another one: a junction on Windows, which any account may make, and a symbolic link
/// on any other system.
/// </summary>
public static class FolderLink
{
    private const uint GenericWrite = 0x40000000;
    private const uint OpenExisting = 3;

    /// <summary>Opens a folder, and a link itself: backup semantics and open reparse point.</summary>
    private const uint FolderItself = 0x02000000 | 0x00200000;

    private const uint SetReparsePoint = 0x000900A4;
    private const uint MountPointTag = 0xA0000003;

    /// <summary>Makes the link at this full path, to a folder that is there.</summary>
    public static void Make(string path, string target)
    {
        if (OperatingSystem.IsWindows()) MakeJunction(path, target);
        else Directory.CreateSymbolicLink(path, target);

        // A test that quietly ran on an ordinary folder would prove nothing.
        Assert.That(new DirectoryInfo(path).LinkTarget, Is.EqualTo(target), "the link is there");
    }

    /// <summary>Turns a new, empty folder into a junction, since .NET has no call that makes one.</summary>
    [SupportedOSPlatform("windows")]
    private static void MakeJunction(string path, string target)
    {
        Directory.CreateDirectory(path);
        using var folder = CreateFile(path, GenericWrite, FileShare.ReadWrite, 0, OpenExisting, FolderItself, 0);
        if (folder.IsInvalid) throw new Win32Exception();

        var link = Describe(target);
        if (!DeviceIoControl(folder, SetReparsePoint, link, link.Length, 0, 0, out _, 0)) throw new Win32Exception();
    }

    /// <summary>The junction as Windows takes it: where it leads, and the same as a person reads it.</summary>
    private static byte[] Describe(string target)
    {
        var leadsTo = Encoding.Unicode.GetBytes($@"\??\{target}");
        var shown = Encoding.Unicode.GetBytes(target);
        // Each of the two names ends in an empty character of two bytes, which its length leaves out.
        var names = leadsTo.Length + 2 + shown.Length + 2;

        using var bytes = new MemoryStream();
        using var writer = new BinaryWriter(bytes);
        writer.Write(MountPointTag);
        // What follows the first eight bytes: where each name starts and how long it is, and then the names.
        writer.Write((ushort)(8 + names));
        writer.Write((ushort)0);
        writer.Write((ushort)0);
        writer.Write((ushort)leadsTo.Length);
        writer.Write((ushort)(leadsTo.Length + 2));
        writer.Write((ushort)shown.Length);
        writer.Write(leadsTo);
        writer.Write((ushort)0);
        writer.Write(shown);
        writer.Write((ushort)0);
        return bytes.ToArray();
    }

    // DllImport rather than LibraryImport, whose generated code for a string would need unsafe code in the tests.
    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, FileShare share, nint security,
        uint creation, uint flags, nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputBytes,
        nint output, int outputBytes, out int returned, nint overlapped);
}
