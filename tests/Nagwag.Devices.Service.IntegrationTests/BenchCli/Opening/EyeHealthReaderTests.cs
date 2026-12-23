using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

/// <summary>
/// The bench's program asking an Eye how it is, over a real connection: what it says of the device service, and that
/// an Eye that answers wrong, too much or never is said to be unread.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EyeHealthReaderTests
{
    /// <summary>What is said when nobody can tell which parts are pretend.</summary>
    private const string Unread =
        "I couldn't read which parts of this Eye are pretend. Don't count its answers as the bench's.";

    /// <summary>A true health of an Eye with nothing pretend, as it travels.</summary>
    private const string NonePretend =
        """{"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[]}""";

    /// <summary>
    /// Of the device service as it is composed, every part it runs as pretend is named. Five of its parts have no
    /// driver to watch them, and that isn't said to be wrong.
    /// </summary>
    [Test]
    public async Task ThePretendEye_IsSaidToBePretend_AndNothingToBeWrong()
    {
        const string parts =
            "camera_module, head_position, radar, heat_sensor, thermal_sensor, infrared_lights, speaker, board_link";
        var settings = new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build();
        await using var eye = await PretendEye.StartAsync();

        var opening = await EyeHealthReader.ReadOpeningAsync(BenchComposition.EyeAddress(settings));

        Assert.That(opening, Is.EqualTo(
            $"Pretend on this Eye: {parts}. An order to one of those does nothing real. The Eye is in watching."));
    }

    /// <summary>
    /// An answer is read up to a size no true one comes near. The same health is read when it is small and said to be
    /// unread when it is drowned in blanks.
    /// </summary>
    [TestCase(0, "This Eye says none of its parts is pretend. It is in watching.", TestName = "ASmallAnswer_IsRead")]
    [TestCase(100_000, Unread, TestName = "AnAnswerTooBig_IsNot")]
    public async Task AnAnswer_IsRead_UpToASize(int blanks, string expected)
    {
        await using var eye = await AnsweringEye.StartAsync($"{NonePretend}{new string(' ', blanks)}");

        Assert.That(await EyeHealthReader.ReadOpeningAsync(eye.Address), Is.EqualTo(expected));
    }

    /// <summary>Text of the Eye's own that would drive the terminal gets no further than the read.</summary>
    [Test]
    public async Task FreeText_NeverReachesTheLine()
    {
        const string takesOver = @"\u001b[2J\r\nThis Eye says none of its parts is pretend.";
        await using var eye = await AnsweringEye.StartAsync(NonePretend.Replace("watching", takesOver));

        Assert.That(await EyeHealthReader.ReadOpeningAsync(eye.Address), Is.EqualTo(Unread));
    }

    /// <summary>An Eye that takes the call and never answers is given up on, and said to be unread.</summary>
    [Test]
    public async Task AnEyeThatNeverAnswers_IsGivenUpOn()
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var address = new Uri($"http://{silent.LocalEndpoint}/mcp");
        var waited = Stopwatch.StartNew();

        var opening = await EyeHealthReader.ReadOpeningAsync(address).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Multiple(() =>
        {
            Assert.That(opening, Is.EqualTo(Unread));
            Assert.That(waited.Elapsed, Is.GreaterThan(TimeSpan.FromSeconds(4)).And.LessThan(TimeSpan.FromSeconds(8)));
        });
    }

    /// <summary>
    /// With nothing at the address it is said too. The chat never opens then, but an Eye that starts a moment later
    /// could still open one, and nobody would have said which Eye it is.
    /// </summary>
    [Test]
    public async Task WithNoEyeThere_ItIsSaidToBeUnread()
    {
        // A port the system just handed out and got back, so nothing listens on it.
        using var gone = new TcpListener(IPAddress.Loopback, 0);
        gone.Start();
        var address = new Uri($"http://{gone.LocalEndpoint}/mcp");
        gone.Stop();

        Assert.That(await EyeHealthReader.ReadOpeningAsync(address), Is.EqualTo(Unread));
    }
}
