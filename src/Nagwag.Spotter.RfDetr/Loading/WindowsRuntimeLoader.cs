using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Nagwag.Spotter.RfDetr.Loading;

/// <summary>Loads the runtime's libraries on Windows. It is the one place that asks the system to load one.</summary>
internal sealed class WindowsRuntimeLoader : IRuntimeLoader
{
    /// <summary>A library's neighbours come from its own folder or from Windows' own, and from nowhere else.</summary>
    private const DllImportSearchPath Neighbours =
        DllImportSearchPath.UseDllDirectoryForDependencies | DllImportSearchPath.System32;

    /// <inheritdoc />
    public bool SuitsThisSystem =>
        OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64;

    /// <inheritdoc />
    public bool HasAnother(string path)
    {
        using var process = Process.GetCurrentProcess();
        return process.Modules.Cast<ProcessModule>().Any(module =>
            string.Equals(module.ModuleName, Path.GetFileName(path), StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(module.FileName, path, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public nint Load(string path) => NativeLibrary.Load(path, typeof(WindowsRuntimeLoader).Assembly, Neighbours);

    /// <inheritdoc />
    public string PathOf(nint library)
    {
        // On Windows a library's handle is the address it was loaded at, which the list of modules tells too.
        using var process = Process.GetCurrentProcess();
        return process.Modules.Cast<ProcessModule>().First(module => module.BaseAddress == library).FileName;
    }

    /// <inheritdoc />
    public void AnswerImports(Assembly importer, Func<string, nint> answer) =>
        NativeLibrary.SetDllImportResolver(importer, (name, _, _) => answer(name));
}
