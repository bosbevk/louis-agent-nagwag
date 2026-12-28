using System.Net;
using System.Net.Sockets;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Limits;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;

/// <summary>
/// Which prices say whether the chosen model has one: those of the address the settings give, and the program's own
/// file when nothing answers there in time. The address is a stand-in on this computer.
/// </summary>
[Category("Integration")]
public class ModelPricesTests
{
    /// <summary>A model the program's own file has a price for.</summary>
    private const string InTheFile = "claude-haiku-5-5";

    /// <summary>A model that has a price at the address alone.</summary>
    private const string AtTheAddress = "a-model";

    /// <summary>A table that answers is the only one asked.</summary>
    [Test]
    public async Task TheAddressThatAnswers_SaysWhichModelsHaveAPrice()
    {
        using var server = new ModelStandIn { Prices = ModelStandIn.TableOf(AtTheAddress) };

        var prices = await ChosenModel.FindPricesAsync(Agent($"{server.Address}/prices.json"), new HostLimits());

        Assert.Multiple(() =>
        {
            Assert.That(prices?.Find(AtTheAddress), Is.Not.Null);
            Assert.That(prices?.Find(InTheFile), Is.Null);
        });
    }

    /// <summary>With no table there, the file is asked.</summary>
    [Test]
    public async Task AnAddressWithNoTable_LeavesItToTheFile()
    {
        using var server = new ModelStandIn();

        var prices = await ChosenModel.FindPricesAsync(Agent($"{server.Address}/prices.json"), new HostLimits());

        Assert.That(prices?.Find(InTheFile), Is.Not.Null);
    }

    /// <summary>
    /// An address that keeps silent is waited for as long as the settings say, and then the file is asked.
    /// </summary>
    [Test]
    [CancelAfter(20_000)]
    public async Task AnAddressThatKeepsSilent_IsWaitedForNoLongerThanSet(CancellationToken over)
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var address = $"http://127.0.0.1:{((IPEndPoint)silent.LocalEndpoint).Port}/prices.json";
        var limits = new HostLimits { PricesUrlTimeout = TimeSpan.FromMilliseconds(300) };

        var prices = await ChosenModel.FindPricesAsync(Agent(address), limits).WaitAsync(over);

        Assert.That(prices?.Find(InTheFile), Is.Not.Null);
    }

    /// <summary>Settings with this address for the prices, and the program's own file.</summary>
    private static AgentOptions Agent(string address) =>
        new() { PricesUrl = address, PricesFile = BenchProgram.PathOf("prices.json") };
}
