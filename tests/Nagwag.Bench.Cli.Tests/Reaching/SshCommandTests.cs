using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Bench.Cli.Tests.Reaching;

/// <summary>What ssh is started with: its own path, each argument by itself, no shell and no window.</summary>
public sealed class SshCommandTests
{
    private const string Ssh = "C:/Windows/System32/OpenSSH/ssh.exe";

    [Test]
    public void TheArguments_AreThese()
    {
        var start = SshCommand.Prepare(Ssh, new EyeLineOptions(), 5200);

        Assert.That(start.ArgumentList, Is.EqualTo(new[]
        {
            "-N",
            "-o", "ExitOnForwardFailure=yes",
            "-o", "BatchMode=yes",
            "-o", "StrictHostKeyChecking=yes",
            "-o", "ConnectTimeout=10",
            "-o", "ServerAliveInterval=10",
            "-o", "ServerAliveCountMax=3",
            "-o", "Compression=yes",
            "-L", "127.0.0.1:5200:127.0.0.1:5100",
            "nagwag-eye@nagwag-eye.local"
        }));
    }

    [Test]
    public void ItRunsWithNoShell_AndNoWindow_WithItsPipesOurs()
    {
        var start = SshCommand.Prepare(Ssh, new EyeLineOptions(), 5100);

        Assert.Multiple(() =>
        {
            Assert.That(start.FileName, Is.EqualTo(Ssh));
            Assert.That(start.Arguments, Is.Empty);
            Assert.That(start.UseShellExecute, Is.False);
            Assert.That(start.CreateNoWindow, Is.True);
            Assert.That(start.RedirectStandardInput, Is.True);
            Assert.That(start.RedirectStandardOutput, Is.True);
            Assert.That(start.RedirectStandardError, Is.True);
        });
    }

    [Test]
    [Platform("Win")]
    public void Windows_EndsIt_WhenTheProgramEnds()
    {
        var start = SshCommand.Prepare(Ssh, new EyeLineOptions(), 5100);

        Assert.That(OperatingSystem.IsWindows() && start.KillOnParentExit, Is.True);
    }

    [TestCase("-oProxyCommand=x", "nagwag-eye")]
    [TestCase("nagwag-eye.local", "-oProxyCommand=x")]
    public void ANameThatReadsAsAnOption_IsNeverHandedToSsh(string host, string account)
    {
        var eye = new EyeLineOptions { Host = host, Account = account };

        Assert.That(() => SshCommand.Prepare(Ssh, eye, 5100), Throws.ArgumentException);
    }
}
