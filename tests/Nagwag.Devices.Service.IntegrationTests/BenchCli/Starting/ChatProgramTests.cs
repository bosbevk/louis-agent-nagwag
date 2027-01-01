using System.Diagnostics;
using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Testing;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;

/// <summary>A program a test starts keeps its photos in the test's folder, never in the person's own.</summary>
[Category("Integration")]
[NonParallelizable]
public class ChatProgramTests
{
    private ChatProgram _program = null!;

    [SetUp]
    public void MakeTheProgram() => _program = new ChatProgram();

    [TearDown]
    public void RemoveIt() => _program.Dispose();

    /// <summary>It holds whatever this machine says of kept photos, in either form of a setting's name.</summary>
    [TestCase("KeptPhotos__Folder")]
    [TestCase("KeptPhotos:Folder")]
    public void EveryWayToStartIt_KeepsPhotosInTheTestsFolder(string theirs)
    {
        Environment.SetEnvironmentVariable(theirs, "the-persons-own");
        try
        {
            using var settings = new PersonsSettings([]);
            ProcessStartInfo[] ways =
            [
                _program.Prepare(), _program.PrepareForTheEye(), _program.FromACopyWithNoList(_program.Prepare()),
                TypedProgram.Prepare(new Uri("http://127.0.0.1:1/mcp"), _program.Folder),
                // As the checks are started, on the variables of this process.
                new("dotnet")
            ];

            foreach (var start in ways)
                Assert.DoesNotThrow(() => BenchProgram.RefuseStrayPhotos(start));
        }
        finally
        {
            Environment.SetEnvironmentVariable(theirs, null);
        }
    }

    /// <summary>A start with no folder, another folder, or the person's own beside it never runs.</summary>
    [TestCase("KeptPhotos__Folder", null)]
    [TestCase("KeptPhotos__Folder", "elsewhere")]
    [TestCase("keptphotos:folder", "elsewhere")]
    [TestCase("LOCALAPPDATA", null)]
    public void AStartThatWouldKeepThemElsewhere_IsRefused(string name, string? value)
    {
        var start = _program.Prepare();
        start.FileName = "no-such-program";
        start.Environment.Remove(name);
        if (value is not null) start.Environment[name] = value;

        Assert.Throws<InvalidOperationException>(() => BenchProgram.Start(start));
    }
}
