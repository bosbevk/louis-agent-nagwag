namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>Where the drivers keep their adapters and the tests of them, and whether a file is inside.</summary>
internal static class AdapterFolders
{
    /// <summary>The drivers' folder, where each library's adapter lives.</summary>
    public const string DriversFolder = "src/Nagwag.Devices.Drivers";

    /// <summary>The drivers' unit tests' folder, which mirrors it.</summary>
    public const string DriversTestsFolder = "tests/Nagwag.Devices.Drivers.Tests";

    /// <summary>The drivers' integration tests' folder, which mirrors it too.</summary>
    public const string DriversIntegrationTestsFolder = "tests/Nagwag.Devices.Drivers.IntegrationTests";

    /// <summary>An adapter's folder in the drivers and its mirror in the drivers' unit tests.</summary>
    public static string[] Mirrored(string adapterFolder) =>
        [$"{DriversFolder}/{adapterFolder}", $"{DriversTestsFolder}/{adapterFolder}"];

    /// <summary>Whether the path is inside one of these folders, a subfolder counting as inside.</summary>
    public static bool IsInsideAny(string path, string[] folders) =>
        folders.Any(folder => path.StartsWith($"{folder}/", StringComparison.Ordinal));
}
