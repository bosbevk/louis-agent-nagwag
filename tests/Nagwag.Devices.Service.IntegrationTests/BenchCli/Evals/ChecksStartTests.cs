using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

/// <summary>
/// The evals' program as a real process, started from a folder that has nothing to do with it. Whatever is missing, it
/// ends by itself with the exit code of a run that proved nothing and says why in plain words. No model is asked and no
/// key of anyone's is used.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ChecksStartTests
{
    /// <summary>What a person adds to have the evals run.</summary>
    private const string Evals = "evals";

    /// <summary>The exit code of a run that is no pass and no fail.</summary>
    private const int Unfinished = 2;

    /// <summary>How long the program may take to start an Eye, find the model gone and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(90);

    /// <summary>Started with nothing after its name, it says what to type and that it costs money.</summary>
    [Test]
    public async Task WithNothingAsked_ItSaysHowToRunIt()
    {
        using var settings = new PersonsSettings([]);

        var written = await RunToItsEndAsync(settings);

        Assert.That(written, Does.Contain("dotnet run --project tests/Nagwag.Bench.Checks -- evals"));
    }

    /// <summary>With no key it names the setting that should hold one, and starts no Eye.</summary>
    [Test]
    public async Task WithNoKey_ItNamesTheSetting()
    {
        using var settings = Kept((PersonsSettings.KeySetting, " "));

        var written = await RunToItsEndAsync(settings, Evals);

        Assert.That(written, Does.Contain($"the setting {PersonsSettings.KeySetting} is missing or blank."));
        Assert.That(written, Does.Not.Contain("About to ask"));
    }

    /// <summary>
    /// When something else has the Eye's port, such as a tunnel to the bench, it says so, and never says a word to
    /// whatever is there.
    /// </summary>
    [Test]
    public async Task WithThePortTaken_ItStops_AndOrdersNothing()
    {
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey));
        using var taken = new TcpListener(IPAddress.Loopback, 5100);
        taken.Start();

        var written = await RunToItsEndAsync(settings, Evals);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Port 5100 is taken: close your service or tunnel."));
            Assert.That(written, Does.Contain("no pass and no fail"));
            Assert.That(taken.Pending(), Is.False, "Something was sent to what has the port.");
        });
    }

    /// <summary>
    /// With the real provider and nothing at the model's address it says the model couldn't be reached. The key it had
    /// is on no line of it, and in none of its files.
    /// </summary>
    [Test]
    public async Task WithNoModelToReach_ItSaysSo_AndNeverShowsTheKey()
    {
        string hash;
        await using (var eye = await PretendEye.StartAsync())
            hash = await PersonsSettings.HashOfAsync(eye);
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            (PersonsSettings.HashSetting, hash));

        var written = await RunToItsEndAsync(settings, Evals);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("About to ask claude-haiku-5-5"));
            Assert.That(written, Does.Contain("The model couldn't be reached"));
            Assert.That(written, Does.Contain("Measured: 0 of 10 plays."));
            Assert.That(settings.FindRecords(), Has.Length.EqualTo(1));
            Assert.That(written, Does.Not.Contain(PersonsSettings.StandInKey));
        });
        foreach (var file in Directory.GetFiles(settings.Logs, "*", SearchOption.AllDirectories))
            Assert.That(await File.ReadAllTextAsync(file), Does.Not.Contain(PersonsSettings.StandInKey), file);
    }

    /// <summary>
    /// A model that answers but refuses the key was reached, so the person is told to look at the key. The key it was
    /// sent is the one in the command line's user secrets, and it is asked only once.
    /// </summary>
    [Test]
    public async Task WithAKeyTheModelRefuses_ItSaysToCheckTheKey()
    {
        var keys = new ConcurrentQueue<string>();
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var model = builder.Build();
        model.MapFallback(request =>
        {
            keys.Enqueue(request.Request.Headers["x-api-key"].ToString());
            request.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return request.Response.WriteAsync(
                """{"type":"error","error":{"type":"authentication_error","message":"invalid x-api-key"}}""");
        });
        await model.StartAsync();
        string hash;
        await using (var eye = await PretendEye.StartAsync())
            hash = await PersonsSettings.HashOfAsync(eye);
        using var settings = Kept((PersonsSettings.KeySetting, PersonsSettings.StandInKey),
            (PersonsSettings.HashSetting, hash), ("Llm:Profiles:anthropic:Endpoint", model.Urls.Single()));

        var written = await RunToItsEndAsync(settings, Evals);

        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.EqualTo(new[] { PersonsSettings.StandInKey }));
            Assert.That(written, Does.Contain("A play broke off before it could be measured."));
            Assert.That(written, Does.Contain("If the model refused, check the key and the account."));
            Assert.That(written, Does.Contain("Measured: 0 of 10 plays."));
            Assert.That(written, Does.Not.Contain("couldn't be reached"));
            Assert.That(written, Does.Not.Contain(PersonsSettings.StandInKey));
        });
    }

    /// <summary>
    /// The person's settings with the real provider, whose address nothing listens at, and these over it.
    /// </summary>
    private static PersonsSettings Kept(params (string Name, string Value)[] more)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Llm:Profiles:anthropic:Provider"] = "anthropic",
            ["Llm:Profiles:anthropic:Endpoint"] = $"http://127.0.0.1:{FreePort()}"
        };
        foreach (var (name, value) in more)
            settings[name] = value;
        return new PersonsSettings(settings);
    }

    /// <summary>
    /// Starts the program with these words after its name, in the settings' own folder, and gives back all it wrote. It
    /// fails when the program doesn't end, ends as a pass or a fail, or shows a stack trace.
    /// </summary>
    private static async Task<string> RunToItsEndAsync(PersonsSettings settings, params string[] args)
    {
        // The child is started with this process's variables, which the settings already cleaned.
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = settings.Root
        };
        start.ArgumentList.Add(typeof(LiveBench).Assembly.Location);
        foreach (var arg in args)
            start.ArgumentList.Add(arg);

        using var program = Process.Start(start)!;
        var errors = program.StandardError.ReadToEndAsync();
        var output = program.StandardOutput.ReadToEndAsync();

        using var patience = new CancellationTokenSource(Patience);
        try
        {
            await program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            program.Kill(entireProcessTree: true);
            Assert.Fail($"The program was still running after {Patience}.");
        }

        var written = $"{await output}{await errors}";
        Assert.That(program.ExitCode, Is.EqualTo(Unfinished), written);
        Assert.That(written, Does.Not.Contain("   at "), "a stack trace");
        return written;
    }

    /// <summary>A port on this machine that nothing listens on: one the system handed out and got back.</summary>
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
