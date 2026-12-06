# NFX1: only this machine, and only once it is checked

6 December 2026. A plan for a fix of four steps and its close, from the boundary review of N2.1. Approved by Louis on 6 December 2026: "last fixes and merge". Nothing is built from it yet.
It holds the four findings of that review as one fix, as Louis named it, and is built in Rider before N2.2.1's
first step.

![NFX1 at a glance](diagrams/NFX1-only-this-machine.svg)

## Context

N2.1 merged on 6 December as pull request 24. Its boundary review had never run, so on Louis's merge review it ran
afterwards, on `main` at `2acd443`, on Opus 5.5 at high effort. It found nothing Critical or High, and four things
to fix. Louis put the four together as NFX1 and picked how each is fixed, on four cards the same evening.

Until N2.4 brings the device's token check, the device service is kept safe by one rule: only this machine can
reach it, and it serves only pretend drivers. The review found three ways round that rule and one loose end in the
check on GitHub.

1. **A settings edit can open the service while it runs** (Medium). `WebApplication.CreateBuilder` watches
   `appsettings.json` and hands Kestrel its `Kestrel` section with `reloadOnChange: true`. Kestrel binds a new
   endpoint from that section while it runs, and nothing checks again. Kestrel's own line about it is logged at
   Information, under the `Microsoft.AspNetCore` category the program sets to Warning, so it is silent.
2. **Nothing checks where a request comes from** (Medium). No `AllowedHosts` is set, so ASP.NET Core's host filter
   lets every host through, and the MCP SDK 2.4.1 checks neither `Origin` nor `Host`. MCP's transport page says a
   server "MUST validate the Origin header on all incoming connections to prevent DNS rebinding attacks", and answers
   403 when it is present and invalid. A probe with a foreign `Host` and `Origin` was answered 200, and the pretend
   pan was set.
3. **The after-start check runs once the server already serves** (Low). `DeviceService.StartAsync` reads the bound
   addresses after `StartAsync` has started Kestrel, so a request that arrives in between is carried out.
4. **The check on GitHub could hold less** (Low). Its actions are pinned by tag, not by commit; checkout keeps its
   credentials on disk; and the feed's token is given to every step, not only the restore.

### What was looked up

The review's report, `/mnt/project-files/reviews/N2.1-boundary-review.md`, with its evidence: Kestrel's
`KestrelServerImpl.RebindAsync` and `WebHost.ConfigureWebDefaults` on GitHub, and its throwaway probes on the same
host setup. MCP's transport page of 2025-11-25, its *Security Warning*. The code on `main` at `918c792`:
`DeviceServiceBuilder`, `DeviceService`, `LoopbackGuard`, `appsettings.json` and `.github/workflows/ci.yml`.

### Not confirmed

- **That handing Kestrel an empty settings section replaces the default loader.** By its source,
  `KestrelServerOptions.Configure(config, reloadOnChange)` sets the options' loader, and the program's own
  `ConfigureKestrel` runs after the defaults. Step 1's first test proves it by writing an endpoint after start; the
  plan stops there if it doesn't hold.
- **That the host filter keeps the code's list when `AllowedHosts` is set in a file.** ASP.NET Core reads the file
  only when the list is empty. Step 2 tests it with `AllowedHosts: "*"` in the settings.
- **That TestHost can send a request with no `Host` at all.** An empty one it can. If it always fills `Host` in,
  step 2's test of a missing `Host` sends its request over a real loopback socket instead, under the Integration
  category, as `ReloadTests` does.
- **That a real browser can reach 127.0.0.1 by DNS rebinding.** Chrome asks the user first. The fix doesn't rest on
  it: the spec's rule holds either way.

## Design

**One listener, written in code, and no setting can add another.** Two kinds of setting could name an address,
and each is closed its own way. Kestrel's own section, `Kestrel:Endpoints`, is the one the review found binding a
new endpoint while the service runs: the builder hands Kestrel an empty settings section with no reload, so no
file, environment variable or argument can add a Kestrel endpoint, at start or later. The host's address settings,
`urls`, `http_ports` and `https_ports`, are a separate path that Kestrel's section doesn't cover: the start guard
already refuses them, and `Kestrel:Endpoints` too, before the service starts, and it stays. The service keeps its
one listener in code, on loopback, on port 5100. Settings may change what the service
does; they may never give the camera a new way in.

**A request from the wrong place is turned away.** ASP.NET Core's host filter is given its list in code:
`localhost`, `127.0.0.1` and `[::1]`, never `*`, and `AllowEmptyHosts` set to false, since ASP.NET Core's own
default lets a request with no `Host` or an empty one through. A request with a foreign, missing or empty `Host` is
refused by it. Before `/mcp`, a
small middleware reads `Origin`. With none, the request goes on, since a native MCP client sends none. With one, it
is parsed and compared whole, scheme, host and port, with the service's own three, `http://127.0.0.1:5100`,
`http://[::1]:5100` and `http://localhost:5100`. Anything else, `null` and a value that doesn't parse are answered
403. Nothing is trusted because it contains `localhost`, and CORS is not used in its place. Both lists are in code,
for the reason the first finding gives. Neither is authentication: N2.4's token still guards every MCP request,
`resources/read` too.

**Nothing reaches the service before it is checked.** A gate is the first middleware, before routing and `/mcp`.
It starts closed, before Kestrel starts, and while closed it answers every request 503. After start, the existing
check reads the addresses Kestrel really bound; only when it passes is the gate opened. When it fails, the gate
stays closed and the service stops. The gate doesn't stop Kestrel opening its socket for that moment: it stops a
request reaching anything the service does.

**The check on GitHub holds only what it needs.** Each action is pinned by its full commit, with its tag in a
comment; checkout keeps no credentials; and the feed's two variables are set on the restore step alone.

### The namespace map

| Type | Folder | Namespace | Step |
| --- | --- | --- | --- |
| `LoopbackGuard`, moved | `src/Nagwag.Devices.Service/Guards/` | `Nagwag.Devices.Service.Guards` | 1 |
| `OriginGuard` | `src/Nagwag.Devices.Service/Guards/` | `Nagwag.Devices.Service.Guards` | 2 |
| `StartupGate` | `src/Nagwag.Devices.Service/Guards/` | `Nagwag.Devices.Service.Guards` | 3 |
| `DeviceServiceBuilder`, changed | `src/Nagwag.Devices.Service/Hosting/` | `Nagwag.Devices.Service.Hosting` | 1, 2, 3 |
| `DeviceService`, changed | `src/Nagwag.Devices.Service/Hosting/` | `Nagwag.Devices.Service.Hosting` | 3 |
| `LoopbackGuardTests`, moved | `tests/Nagwag.Devices.Service.Tests/Guards/` | `Nagwag.Devices.Service.Tests.Guards` | 1 |
| `ReloadTests` | `tests/Nagwag.Devices.Service.Tests/Guards/` | `Nagwag.Devices.Service.Tests.Guards` | 1 |
| `OriginGuardTests` | `tests/Nagwag.Devices.Service.Tests/Guards/` | `Nagwag.Devices.Service.Tests.Guards` | 2 |
| `StartupGateTests` | `tests/Nagwag.Devices.Service.Tests/Guards/` | `Nagwag.Devices.Service.Tests.Guards` | 3 |

The three guards share one responsibility, who may reach the device service, so they get their own folder, and
N2.4's token check joins it later without making it a folder about HTTP hosting. The camera's options stay in
`Hosting/`, beside the hosting that reads them.

### What is reused

| Piece | Reused from |
| --- | --- |
| Refusing a foreign, missing or empty `Host` | ASP.NET Core's host filtering, given its list and `AllowEmptyHosts = false` in code |
| The settings Kestrel reads | `KestrelServerOptions.Configure`, given an empty section and no reload |
| The tests | NUnit and TestHost at the pins N2.1 uses; a test that needs a real socket carries the Integration category |

## Steps

Each step is one commit, `NFX1: what changed`, test first and seen failing for the expected reason.

1. **No setting can add a listener.** The builder hands Kestrel an empty section with no reload. `ReloadTests`
   starts the service on a real loopback socket, writes `Kestrel:Endpoints` for `127.0.0.2` into its settings file
   while it runs, waits for the reload, and holds that only 127.0.0.1 and [::1] are bound and `127.0.0.2` refuses a
   connection. The existing tests that `Kestrel:Endpoints`, `urls` and the port settings stop the start, and that the
   after-start check refuses an address that isn't loopback, still pass. `LoopbackGuard` and its tests move to
   `Guards/`.
2. **Host and Origin.** The host filter's list and `OriginGuard`, before `/mcp`. Its tests, through the service in
   memory: a loopback `Host` with no `Origin` is accepted; a loopback `Host` with an approved `Origin` is accepted; a
   foreign `Host` is refused; a request with no `Host` and one with an empty `Host` are refused; a foreign `Origin` is
   answered 403; `Origin: null` and a malformed `Origin` are answered
   403; a foreign `Host` with an approved `Origin` is refused; and `AllowedHosts: "*"` in the settings doesn't widen
   the list.
3. **The startup gate.** `StartupGate`, the first middleware, closed until the after-start check passes. Its tests:
   with the start held between binding and the check, a request is answered 503; once the check passes, the same
   request reaches its endpoint; when the check fails, the gate never opens; and the gate covers `/mcp` and every
   other path.
4. **The check on GitHub.** Each action pinned by its commit, `persist-credentials: false` on checkout, the feed's
   variables on the restore step alone. No test first: a configuration step, proved by the check's run on the pull
   request.
5. **Close.** The fix's record and its row, the device service's design doc and the review's report checked against
   the code, the write-up, with `/fix-a-bug`'s list.

### Which model does which work

| Work | Model and effort | Why |
| --- | --- | --- |
| This plan | Opus 5.5, high | Louis's pick for plans |
| Steps 1, 2 and 3 | Opus 5.5, high | Each holds a safety rule (Louis's pick of 5 December) |
| Steps 4 and 5 | Opus 5.5, medium | Configuration and docs |
| The code review and the boundary review | Opus 5.5, high | Louis's picks |

## Verification

The tests of what each step touched, then the whole suite on GitHub before the pull request. By hand, once step 3
is in: run the service from Rider, and with a request tool send one call with `Origin: http://evil.example` and one
with `Host: evil.example`, and see 403 and 400.

**Done when:** no settings file, environment variable or argument, at start or while it runs, can make the service
listen past loopback; a request with a foreign, missing or empty `Host` is refused and one with an unapproved, `null` or malformed
`Origin` is answered 403, while a native client with no `Origin` is served; no request reaches `/mcp` or any other
path before the bound addresses are checked; the check on GitHub pins its actions by commit and gives the feed's
token to the restore alone; the fix's record and the write-up are written; and its boundary review has run beside
its code review.

## Concepts

Defence in depth and fail-safe defaults, in the goal's skill on safety and security: the address is held in code,
checked at start, checked again on what really bound, and nothing is served until it is. And the browser's trust
boundary: a page on the internet can reach a service on this machine unless the service checks where a request
comes from.

## Waiting for you

Nothing waits. You approved the plan on 6 December with "last fixes and merge".

## Your answers

- **The first Medium: "Kestrel reads no endpoints at all"** (6 December 2026), tightened in your words: Kestrel gets
  no mutable endpoints from settings; the service has one listener in code, on loopback, on its port; no settings
  file, environment variable or command-line argument can override it; the after-start check stays as the second
  wall. Your tests: a public listener tried through `Kestrel:Endpoints`, through the URL and port settings, and
  through a reload while the service runs, each leaving it on loopback; and the test that the start guard refuses an
  unexpected bound address kept.
- **The second Medium: "Both: Host filter and Origin check"** (6 December 2026), with your refinements: the host
  list is `localhost`, `127.0.0.1` and `[::1]`, never `*`; an absent `Origin` is allowed; a present one is parsed and
  compared with an explicit list, and `null`, malformed and unapproved ones get 403; nothing is trusted for looking
  like loopback; CORS is no substitute; and your six tests. These checks are not authentication, and N2.4's token
  guards every request, resource reads too.
- **The first Low: "A startup gate"** (6 December 2026), with your rules: closed before Kestrel starts, the first
  middleware, 503 while closed, opened only when the check of the real addresses passes, closed for good and the
  service stopped when it fails; and your four tests. It promises that no request reaches the service in the window,
  not that no socket opens.
- **Where the guards go: "A new Guards/ folder"** (6 December 2026): `LoopbackGuard`, `OriginGuard` and
  `StartupGate` under `Nagwag.Devices.Service.Guards`, where N2.4's token check joins them; the camera's options stay
  in `Hosting/`, which you put as "Organise by responsibility, not by an arbitrary file-count threshold."
- **Your review of PR 27** (6 December 2026, 8.2 of 10): the host filter sets `AllowEmptyHosts` to false, its
  default being true, with a test for a missing `Host`; and the design says which settings the empty Kestrel section
  closes and which the start guard refuses.
- **Where the lists are kept**, my reading, yours to overturn: in code, not `appsettings.json`, by your rule that
  settings may never grant the camera a new way in.

## Approved during the build

- 6 December 2026, your pick 'Run it in the check': a test that binds a real loopback socket carries no Integration
  category, like N2.1's OnKestrel_ tests, so the check on GitHub runs it; What is reused's line about the Integration
  category no longer holds.

## Sources

- The boundary review of N2.1, `/mnt/project-files/reviews/N2.1-boundary-review.md`, 6 December 2026
- MCP, [Transports](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports.md), version
  2025-11-25, *Security Warning*, read on 6 December 2026
- ASP.NET Core's source, [HostFilteringOptions.cs](https://github.com/dotnet/aspnetcore/blob/main/src/Middleware/HostFiltering/src/HostFilteringOptions.cs),
  `AllowEmptyHosts` defaulting to true, read on 6 December 2026
- ASP.NET Core's source, [KestrelServerImpl.cs](https://github.com/dotnet/aspnetcore/blob/main/src/Servers/Kestrel/Core/src/Internal/KestrelServerImpl.cs)
  and [WebHost.cs](https://github.com/dotnet/aspnetcore/blob/main/src/DefaultBuilder/src/WebHost.cs), as the review
  read them on 6 December 2026
- The code on `main` at `918c792`, read on 6 December 2026

---
[The work log](../work-log.md) · [The fixes](../fixes/README.md) · [The device service](../projects/Nagwag.Devices.Service.md)
