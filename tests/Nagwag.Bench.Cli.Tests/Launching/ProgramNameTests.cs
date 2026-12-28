using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Launching;

/// <summary>What a person sees of the program is named louis-agent Eye: its file and its words.</summary>
[TestFixture]
public sealed class ProgramNameTests
{
    [Test]
    public void TheProgramsFile_IsTheEyes() =>
        Assert.That(typeof(BenchComposition).Assembly.GetName().Name, Is.EqualTo("louis-agent Eye"));

    [Test]
    public void ThePublishedProgram_IsOneFile() =>
        Assert.That(File.ReadAllText(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/Nagwag.Bench.Cli.csproj")),
            Does.Contain("<PublishSingleFile>true</PublishSingleFile>"));

    [Test]
    public void NoTextOfTheProgram_SaysTheProjectsName()
    {
        var messages = typeof(BenchUserText).Namespace!;
        var texts = typeof(BenchComposition).Assembly.GetTypes()
            .Where(type => type.IsEnum && type.Namespace?.StartsWith(messages, StringComparison.Ordinal) == true)
            .SelectMany(type => Enum.GetValues(type).Cast<Enum>());

        var naming = texts.Where(text =>
            MessageText.Template(text).Contains("Nagwag", StringComparison.Ordinal));

        Assert.That(naming, Is.Empty);
    }
}
