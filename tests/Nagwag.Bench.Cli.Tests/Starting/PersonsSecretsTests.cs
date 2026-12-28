using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Starting;

namespace Nagwag.Bench.Cli.Tests.Starting;

/// <summary>
/// A person's user secrets count however the program is run, so a no of theirs keeps photos home in a published
/// program too.
/// </summary>
[NonParallelizable]
public sealed class PersonsSecretsTests
{
    private string _folder = string.Empty;
    private string? _theirs;

    /// <summary>A folder of the test's own stands in for the person's own, where their secrets are.</summary>
    [SetUp]
    public void SayNoInTheSecrets()
    {
        _folder = Directory.CreateTempSubdirectory("bench-secrets-").FullName;
        _theirs = Environment.GetEnvironmentVariable("APPDATA");
        Environment.SetEnvironmentVariable("APPDATA", _folder);
        var secrets = Directory.CreateDirectory(Path.Combine(_folder, "Microsoft", "UserSecrets", "nagwag-bench-cli"));
        File.WriteAllText(Path.Combine(secrets.FullName, "secrets.json"), """{ "Pictures:GoToTheAi": "false" }""");
        File.WriteAllText(Path.Combine(_folder, "appsettings.json"), """{ "Pictures": { "GoToTheAi": true } }""");
    }

    [TearDown]
    public void PutTheirsBack()
    {
        Environment.SetEnvironmentVariable("APPDATA", _theirs);
        Directory.Delete(_folder, recursive: true);
    }

    [TestCase("Production")]
    [TestCase("Development")]
    public void ANoThere_KeepsPhotosHome_AndTheyAreReadOnce_BeforeTheVariables(string environment)
    {
        var builder = BenchHost.CreateBuilder(out _, new HostApplicationBuilderSettings
        {
            ApplicationName = typeof(BenchHost).Assembly.GetName().Name,
            ContentRootPath = _folder,
            EnvironmentName = environment
        });

        var sources = builder.Configuration.Sources.ToList();
        var secrets = sources.FindIndex(source => source is JsonConfigurationSource { Path: "secrets.json" });
        var variables = sources.FindLastIndex(source => source is EnvironmentVariablesConfigurationSource);
        Assert.Multiple(() =>
        {
            Assert.That(PictureConsent.IsGiven(builder.Configuration), Is.False);
            Assert.That(sources.Count(source => source is JsonConfigurationSource { Path: "secrets.json" }),
                Is.EqualTo(1));
            Assert.That(secrets, Is.LessThan(variables));
        });
    }
}
