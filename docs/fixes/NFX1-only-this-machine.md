# NFX1: only this machine, and only once it is checked

A fix record: what the boundary review of N2.1 found, why, and what fixes it. Open; its steps are in
[its plan](../plans/NFX1-only-this-machine.md).

![NFX1 at a glance](../plans/diagrams/NFX1-only-this-machine.svg)

## Symptom

Until N2.4 brings the device's token check, the device service is meant to answer only this machine. The boundary
review of N2.1 found four ways that promise held less than it said. A `Kestrel:Endpoints` entry written into
`appsettings.json` while the service ran was bound and accepted connections, on a host set up the same way: the
probe printed `after the edit: http://127.0.0.1:5191, http://127.0.0.2:5192` and `connect to 127.0.0.2:5192: True`.
A request with a foreign `Host` and `Origin` was answered 200, and the pretend pan was set. A request that arrives
between Kestrel binding and the check of its addresses is served. And the check on GitHub pins its actions by tag,
keeps checkout's credentials, and gives the feed's token to every step.

## Cause

`WebApplication.CreateBuilder` hands Kestrel its `Kestrel` settings with `reloadOnChange: true`, and Kestrel's
`RebindAsync` binds a new endpoint on a reload; the service checked its addresses once, at start. No `AllowedHosts`
is set, so the host filter allows every host, and the MCP SDK 2.4.1 checks neither header, though MCP's transport
page says a server must check `Origin`. `DeviceService.StartAsync` checks the addresses after Kestrel has started
serving. The workflow was written with the common defaults. Found by `/review-a-boundary`, run on `main` at
`2acd443` on 6 December 2026, with Kestrel's source and probes as its evidence.

## Fix

The plan holds the four fixes Louis picked: Kestrel reads no endpoints from settings; a host filter and an `Origin`
check, both lists in code; a startup gate that answers 503 until the bound addresses are checked; and the workflow
pinned by commit, without stored credentials, the token on the restore alone.

The first is built. `DeviceServiceBuilder.Build` hands Kestrel an empty settings section with no reload,
`kestrel.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false)`, before its two `Listen` calls. That
replaces the loader `WebApplication.CreateBuilder` gave it, which the plan hadn't confirmed: with it, Kestrel no
longer logs `Config changed. Starting the following endpoints` when the file changes. `LoopbackGuard` and its tests
moved to `Guards/`.

## Tests

One set per step, each seen failing first, as the plan lists them. Step 1's is `ReloadTests`: the service on
Kestrel, an endpoint for `127.0.0.2:5102` written into its settings file while it runs. Before the fix, Kestrel bound
it, the service listed `http://127.0.0.2:5102` beside the two loopback addresses, and the address accepted a
connection. After it, the two alone, and the connection is refused.

## Confirmed

Not yet.

---
[The fixes](README.md) · Related: [The plan](../plans/NFX1-only-this-machine.md) · [The work log](../work-log.md)
