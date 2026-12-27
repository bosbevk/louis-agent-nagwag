using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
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

    /// <summary>The action a test admits the probe's call for.</summary>
    private const DeviceAction ProbeAction = DeviceAction.InfraredLightsOff;

    private CancellationTokenSource _lease = null!;
    private StateTicket _ticket = null!;
    private bool _reached;
    private StateTicket? _found;
    private DeviceAction? _foundAction;

    /// <summary>A ticket for generation 7, with a lease the test can end.</summary>
    [SetUp]
    public void SetUp()
    {
        _lease = new CancellationTokenSource();
        _ticket = new StateTicket(7, OperatingState.Detection, DateTimeOffset.UnixEpoch, _lease.Token, Look: 1);
        _reached = false;
        _found = null;
        _foundAction = null;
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
            AdmittedCall.Admit(call, _ticket, ProbeAction);
            return next(call, token);
        });

        var result = await mcp.Client.CallToolAsync(ProbeTool);
        await _lease.CancelAsync();

        Assert.That(result.IsError, Is.Not.True);
        Assert.That(_reached, Is.True);
        Assert.That(_found, Is.EqualTo(_ticket));
        Assert.That(_found!.Lease.IsCancellationRequested, Is.True);
    }

    /// <summary>
    /// A call the filter admits reaches its tool with the action it was admitted for, beside its ticket, so the tool
    /// can check it was given what was admitted.
    /// </summary>
    [Test]
    public async Task AnAdmittedCall_CarriesTheActionItWasAdmittedFor()
    {
        await using var mcp = await ServedAsync(next => (call, token) =>
        {
            AdmittedCall.Admit(call, _ticket, ProbeAction);
            return next(call, token);
        });

        var result = await mcp.Client.CallToolAsync(ProbeTool);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(_found, Is.EqualTo(_ticket));
            Assert.That(_foundAction, Is.EqualTo(ProbeAction));
        });
    }

    /// <summary>A call let through with no ticket finds none, and no action, so its tool can refuse it.</summary>
    [Test]
    public async Task ACallWithNoTicket_FindsNone()
    {
        await using var mcp = await ServedAsync(next => next);

        var result = await mcp.Client.CallToolAsync(ProbeTool);

        Assert.That(result.IsError, Is.Not.True);
        Assert.That(_reached, Is.True);
        Assert.That(_found, Is.Null);
        Assert.That(_foundAction, Is.Null);
    }

    /// <summary>Anything but a ticket under the ticket's key is no ticket at all.</summary>
    [Test]
    public async Task AValueOfAnotherKind_IsNoTicket()
    {
        await using var mcp = await ServedAsync(next => (call, token) =>
        {
            // Admit the call, then put something else under the key the ticket went in.
            AdmittedCall.Admit(call, _ticket, ProbeAction);
            var key = call.Items.Single(item => item.Value is StateTicket).Key;
            call.Items[key] = "not a ticket";
            return next(call, token);
        });

        var result = await mcp.Client.CallToolAsync(ProbeTool);

        Assert.That(result.IsError, Is.Not.True);
        Assert.That(_reached, Is.True);
        Assert.That(_found, Is.Null);
    }

    /// <summary>Anything but an action under the action's key is no action at all.</summary>
    [Test]
    public async Task AValueOfAnotherKind_IsNoAction()
    {
        await using var mcp = await ServedAsync(next => (call, token) =>
        {
            // Admit the call, then put something else under the key the action went in.
            AdmittedCall.Admit(call, _ticket, ProbeAction);
            var key = call.Items.Single(item => item.Value is DeviceAction).Key;
            call.Items[key] = "not an action";
            return next(call, token);
        });

        var result = await mcp.Client.CallToolAsync(ProbeTool);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.Not.True);
            Assert.That(_found, Is.EqualTo(_ticket));
            Assert.That(_foundAction, Is.Null);
        });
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

    /// <summary>A tool that notes it ran, and the ticket and the action its call carries.</summary>
    private McpServerTool ProbeToolOf()
    {
        var options = new McpServerToolCreateOptions { Name = ProbeTool };
        return McpServerTool.Create(
            (RequestContext<CallToolRequestParams> call) =>
            {
                _reached = true;
                _found = AdmittedCall.TicketOf(call);
                _foundAction = AdmittedCall.ActionOf(call);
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
