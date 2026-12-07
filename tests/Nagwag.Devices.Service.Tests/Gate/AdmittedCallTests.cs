using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// What the gate rests on, proved through a real MCP client and server joined in memory: a call filter can refuse a
/// call before its tool runs, the ticket it admits a call under reaches that call's tool through the request's own
/// context, and a read of a resource passes a filter of its own.
/// </summary>
public class AdmittedCallTests
{
    private const string ProbeTool = "probe";
    private const string ProbeAddress = "test://probe";
    private const string Refusal = "Refused: the camera's state doesn't allow this tool.";

    private CancellationTokenSource _lease = null!;
    private StateTicket _ticket = null!;
    private bool _reached;
    private StateTicket? _found;

    /// <summary>A ticket for generation 7, with a lease the test can end.</summary>
    [SetUp]
    public void SetUp()
    {
        _lease = new CancellationTokenSource();
        _ticket = new StateTicket(7, OperatingState.Detection, DateTimeOffset.UnixEpoch, _lease.Token);
        _reached = false;
        _found = null;
    }

    /// <summary>The lease's source goes with the test.</summary>
    [TearDown]
    public void TearDown() => _lease.Dispose();

    /// <summary>A call the filter refuses comes back as an error with its reason, and its tool never runs.</summary>
    [Test]
    public async Task ARefusedCall_NeverReachesTheTool()
    {
        await using var mcp = await ServedAsync(next => (_, _) => ValueTask.FromResult(Refused()));

        var result = await mcp.Client.CallToolAsync(ProbeTool);

        Assert.That(result.IsError, Is.True);
        Assert.That(((TextContentBlock)result.Content[0]).Text, Is.EqualTo(Refusal));
        Assert.That(_reached, Is.False);
    }

    /// <summary>
    /// A call the filter admits reaches its tool with the exact ticket it was admitted under, and the ticket's lease
    /// is the one its state holds, so ending the state ends it for the tool too.
    /// </summary>
    [Test]
    public async Task AnAdmittedCall_ReceivesTheExactTicket()
    {
        await using var mcp = await ServedAsync(next => (call, token) =>
        {
            AdmittedCall.Admit(call, _ticket);
            return next(call, token);
        });

        var result = await mcp.Client.CallToolAsync(ProbeTool);
        await _lease.CancelAsync();

        Assert.That(result.IsError, Is.Not.True);
        Assert.That(_reached, Is.True);
        Assert.That(_found, Is.EqualTo(_ticket));
        Assert.That(_found!.Lease.IsCancellationRequested, Is.True);
    }

    /// <summary>A call let through with no ticket finds none, so its tool can refuse it.</summary>
    [Test]
    public async Task ACallWithNoTicket_FindsNone()
    {
        await using var mcp = await ServedAsync(next => next);

        var result = await mcp.Client.CallToolAsync(ProbeTool);

        Assert.That(result.IsError, Is.Not.True);
        Assert.That(_reached, Is.True);
        Assert.That(_found, Is.Null);
    }

    /// <summary>Anything but a ticket under the ticket's key is no ticket at all.</summary>
    [Test]
    public async Task AValueOfAnotherKind_IsNoTicket()
    {
        await using var mcp = await ServedAsync(next => (call, token) =>
        {
            // Admit the call, then put something else under the key the ticket went in.
            AdmittedCall.Admit(call, _ticket);
            var key = call.Items.Single(item => item.Value is StateTicket).Key;
            call.Items[key] = "not a ticket";
            return next(call, token);
        });

        var result = await mcp.Client.CallToolAsync(ProbeTool);

        Assert.That(result.IsError, Is.Not.True);
        Assert.That(_reached, Is.True);
        Assert.That(_found, Is.Null);
    }

    /// <summary>A resource's read passes the read filter, with the read's own context and the address sent.</summary>
    [Test]
    public async Task AResourceRead_PassesTheReadFilter()
    {
        List<string> seen = [];
        var resource = McpServerResource.Create(
            (RequestContext<ReadResourceRequestParams> _) => "ok",
            new McpServerResourceCreateOptions
            {
                UriTemplate = ProbeAddress,
                Name = ProbeTool
            });
        await using var mcp = await InMemoryMcp.StartAsync([], [resource], filters: filters =>
            filters.ReadResourceFilters.Add(next => (read, token) =>
            {
                seen.Add(read.Params!.Uri);
                return next(read, token);
            }));

        await mcp.Client.ReadResourceAsync(ProbeAddress);

        Assert.That(seen, Is.EqualTo([ProbeAddress]));
    }

    /// <summary>A server with the probe tool behind this call filter.</summary>
    private Task<InMemoryMcp> ServedAsync(McpRequestFilter<CallToolRequestParams, CallToolResult> filter) =>
        InMemoryMcp.StartAsync([ProbeToolOf()], [], filters: filters => filters.CallToolFilters.Add(filter));

    /// <summary>A tool that notes it ran, and the ticket its call carries.</summary>
    private McpServerTool ProbeToolOf()
    {
        var options = new McpServerToolCreateOptions { Name = ProbeTool };
        return McpServerTool.Create(
            (RequestContext<CallToolRequestParams> call) =>
            {
                _reached = true;
                _found = AdmittedCall.TicketOf(call);
                return "ran";
            },
            options);
    }

    /// <summary>The filter's refusal, as the gate gives one.</summary>
    private static CallToolResult Refused()
    {
        TextContentBlock reason = new() { Text = Refusal };
        return new CallToolResult
        {
            IsError = true,
            Content = [reason]
        };
    }
}
