using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>The pretend Eye is the same Eye wherever the program that holds it was started.</summary>
[Category("Integration")]
[NonParallelizable]
public class PretendEyeTests
{
    /// <summary>
    /// A settings file in the folder a person happens to be in is never read as the Eye's own. This one can't be read
    /// at all, so an Eye that looked at it wouldn't start.
    /// </summary>
    [Test]
    public async Task ItReadsItsOwnSettings_NeverThoseOfTheFolderItIsStartedIn()
    {
        var before = Environment.CurrentDirectory;
        var elsewhere = Directory.CreateTempSubdirectory("elsewhere-").FullName;
        await File.WriteAllTextAsync(Path.Combine(elsewhere, "appsettings.json"), "not settings");
        try
        {
            Environment.CurrentDirectory = elsewhere;

            Assert.That(async () => await (await PretendEye.StartAsync()).DisposeAsync(), Throws.Nothing);
        }
        finally
        {
            Environment.CurrentDirectory = before;
            Directory.Delete(elsewhere, recursive: true);
        }
    }
}
