# Nagwag.Devices.Service

> **Explanation.** How the device service offers a camera's tool over MCP, refuses what the camera mustn't do, and
> keeps to this machine, and where to look in it. **Elsewhere:** the names and the interface it serves are
> [Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), and the camera it serves today is
> [Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md).

![Nagwag.Devices.Service at a glance: it starts on loopback only, shut until its addresses are checked and refusing a foreign Host or Origin, offers camera_set_pan, takes one pan at a time, and turns the pretend camera](diagrams/Nagwag.Devices.Service.svg)

It's a program, one of the five that `hosts.md` names. It's an ASP.NET Core web program that serves MCP, the
Model Context Protocol, over Streamable HTTP at `/mcp`.

## Purpose

A model can't turn a camera by itself. It asks for a tool, and the device service is what answers. The service lists
the tools its device offers, and when one is called it does the job or says why not. Today it offers one tool,
`camera_set_pan`, which turns a camera to face an angle, and the camera behind it is the pretend one.

What matters most is what the service refuses. It turns down an angle past the camera's range, and a second pan
while the camera is still turning. Both are refused in its own code, before the camera is asked. So whatever a
model asks, and whatever its prompt says, the camera can't be told to do what it mustn't. That's
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md): a device's limits live in the device.

The service also keeps to this machine. A tool call to a device must carry a token the device checks, by
[decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), and that check isn't built yet. Until
it is, the service listens on the loopback address only, so nothing beyond this machine can reach it. And it
answers only a request addressed to this machine, from no web page but its own.

The story below follows one run. The service starts, a request is checked for where it came from, a client lists its
tools, a pan works, two are refused, and one is cancelled halfway. The types and the settings come after it, to look
things up.

## How it works

### 1. Starting on loopback, and shut until it's checked

![Where the device service runs today: a developer's machine, listening on 127.0.0.1 and [::1] at port 5100, with the pretend camera in the same process and no address another machine can reach](diagrams/Nagwag.Devices.Service-deployment.svg)

The program makes a pretend camera and hands it to `DeviceServiceBuilder`. You put the service together in three
moves: `Create` with the program's arguments, `WithCamera` with the camera, then `Build`. A builder given no camera
refuses to build, naming `WithCamera`. `Program.cs` is three lines: the camera, the build and the run.

A test has one more move, `WithWebHost`, to change the web host, such as to serve the service in memory. It's
`internal`, and only the tests' project can see it, through `InternalsVisibleTo` in the service's project file. So a
program using the builder can't change the web host at all, and can't add a listener of its own in code. That's
encapsulation, not a check Kestrel makes: inside the service's own project, a listener added in code would still bind,
and only the read-back below would catch it.

`Build` applies every web host change first, then the rules that keep the service safe, so no change can come after
them. That's the Builder pattern. Its reason is in the class's own summary: every caller takes the same steps, and only
`Build` writes the safe parts.

An address can reach Kestrel, ASP.NET Core's web server, in more ways than code. Microsoft's
[Configure endpoints for Kestrel](https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/endpoints) names
them. The host's `urls` key is set by `ASPNETCORE_URLS`, `--urls` or `UseUrls`. The `http_ports` and `https_ports`
keys stand for every address on a port. And Kestrel reads named endpoints from its `Kestrel:Endpoints` section, from
any settings source, an environment variable too. Those endpoints are added beside the ones written in code. Left to
its defaults, Kestrel reads that section again whenever a settings file changes, and binds a new endpoint while the
service runs.

So the listener is held three ways. First, the builder hands Kestrel a settings section of its own, empty and never
read again. Kestrel then takes no endpoint from the program's settings, at start or later, whatever a file, an
environment variable or an argument says. Settings may change what the service does, never where it listens.

Kestrel's section doesn't cover the host's `urls`, `http_ports` and `https_ports`, so the second wall is the guard.
Before anything is built, `LoopbackGuard`, in the `Guards` folder, looks for any of those settings: any entry under
`Kestrel:Endpoints`, a loopback one too, or `urls`, `http_ports` or `https_ports`. A key that's there but empty counts
as well. If it finds one, the program stops with a message that names the key. Then the builder writes the two
addresses in code, `127.0.0.1` and `[::1]`, both on port 5100.

The last check comes once the server has started. `DeviceService` reads back the addresses the server really
listens on, so an address that came by any way at all is caught. If the list is missing or empty, it proves
nothing, and the service stops. If any address isn't exactly `127.0.0.1` or `[::1]`, the service stops and names it.
A name such as `localhost` is refused too, since the program binds by address, never by name. And Kestrel reads a
name it doesn't know, such as `*` or `+`, as every address.

That check runs after the server has opened its sockets, so for a moment the server already takes requests. The
startup gate, `StartupGate`, covers that moment. It's the first middleware the service adds, ahead of everything
else, and it starts closed: while closed, it answers every request 503 with no body, `/mcp` and any other path alike.
`DeviceService` opens it only when the check finds the two loopback addresses and nothing else. A service the check
refuses never opens it, so it serves nothing before it stops. Nothing else can open it: the gate is internal to the
service's project, and so is the service's container, so a program using the service can reach neither. The gate
can only be opened, never closed again, and it
doesn't stop the server opening its sockets: it stops a request getting past. That's a fail-safe default: shut
unless the check says otherwise.

Once refused, the service stops whatever its caller does. The stop doesn't take the caller's cancellation token, so a
caller who gives up can't cut the stop short or swap the refusal for a cancellation. The host's own shutdown timeout
still bounds it. If stopping fails, the caller still gets the refusal, with the failure to stop as its inner
exception.

The camera's range comes from the settings as an option, .NET's options pattern: `CameraOptions`, bound from the
`Camera` section. `CameraOptionsValidator` checks it, with `ValidateOnStart`, so a bad range is caught before the
service serves a call. In practice it's caught as the service is put together, since the MCP server reads its tools
then, and the tools need the range. The range must run from a lower angle to a higher one. It must also sit inside
the camera's own reach, which the camera states in code. So the settings can narrow how far the camera turns, never
widen it. A range that breaks either rule stops the program with an `OptionsValidationException`, naming the
numbers.

The device's own name comes the same way: `DeviceOptions`, bound from the `Device` section, with `Device:Id` set to
`camera` by default. Every address the device hands out for a picture carries it, so `DeviceOptionsValidator` checks
it as the service starts. It must be a plain name: one to 63 lowercase letters, digits and hyphens, neither starting
nor ending with a hyphen, as a host name's label is in RFC 1123. Such a name sits in an address or a log line as it
is, with nothing to escape. Any other stops the program, naming the id it was given.

Every stop here throws, with its words from `DeviceServiceStartMessage`. Nothing is logged as a warning and carried
past.

*Decided in:* [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md),
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md), [the framework's ADR 0024](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md)
(a setting that opens access fails shut).

### 2. A request from this machine, and only from it

Listening on loopback keeps other machines out, but not a web page open in a browser on this one, which can make the
browser send a request to the service. So before a request reaches `/mcp`, two checks look at where it came from.

The first is ASP.NET Core's host filter, which reads the `Host` header, the name a request is addressed to. It must
be one of this machine's three names, `localhost`, `127.0.0.1` or `[::1]`, on any port. Any other `Host` is answered
400, and so is a request with no `Host` or an empty one. The list is written in code. ASP.NET Core reads the
`AllowedHosts` setting only when that list is empty, so even `AllowedHosts` set to `*` changes nothing.

The second is `OriginGuard`, a middleware that stands in front of `/mcp`. A browser names the page a request comes
from in its `Origin` header, and MCP's
[transport rules](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports) say a server must check
it, to prevent DNS rebinding attacks. A request with no `Origin` goes on, since a native MCP client sends none. One
with an `Origin` goes on only when it holds exactly one value, written character for character as one of the
service's own three: `http://127.0.0.1:5100`, `http://[::1]:5100` or `http://localhost:5100`. That's the form a
browser sends, so nothing is parsed or tidied first. The guard builds the three from the same three names and the
service's port.

Anything else is answered 403, with no body, and never reaches the tool: another site, `null`, a value that isn't an
origin, two values, a path, a trailing slash, capitals, a query, a user name, another port or `https`. Nothing passes for only looking like this
machine, so `http://localhost.evil.example:5100` is another site too.

Neither check is authentication. They say where a request came from, not who sent it; the token every call will
carry is what says who.

*Decided in:* [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md).

### 3. Listing the tools

![A pan and its refusals: the client lists the tools, a pan of 30 turns the camera, a pan of 400 is refused, a pan while turning is refused, and a cancelled pan stops the camera where it got to](diagrams/Nagwag.Devices.Service-sequence.svg)

A client, a test or the MCP Inspector today, sends `tools/list` to `/mcp`. The service answers with one tool,
`camera_set_pan`. Its name comes from the contract's `DeviceTool`, so the service, the brain and the tests can't
spell it differently.

The listing carries what a model reads to decide how to use the tool. Its title is `camera.set_pan`. Its four hints
say it isn't read-only, it destroys nothing, it's idempotent (the same angle twice leaves the camera where once did),
and it's open-world (it changes something outside the program). Its description says it turns the camera to an
absolute angle, not by an amount, and answers the angle the camera now faces. Its one input, `degrees`, says 0 is
straight ahead, negative is left and positive is right. It adds that the device checks it against the camera's range.

The service serves MCP stateless, so each request stands alone.

### 4. A pan inside the range

The client calls `camera_set_pan` with `degrees` set to 30. `CameraTools` asks the range first, `PanLimits`, which
answers whether 30 is allowed. It is, from -35 to 35 by default. Then it asks `CameraMotion` to take the camera for
this pan. The camera is still, so the pan goes ahead.

The tool asks the camera to turn, passing on the call's cancellation token. Once the turn is done, however it ended,
the camera is freed for the next pan. The answer is the angle the camera now faces, `30`, as plain text.

### 5. A pan past the limit, refused with isError

The client calls it with 400. The range doesn't allow 400, so the tool answers at once and the camera is never
asked. The answer reads: "The camera can't turn to 400 degrees, only -35 to 35. It did not move."

The answer is marked `isError`, MCP's flag for a tool that didn't do what it was asked. That flag is what tells the
caller the camera didn't move. A plain answer that only reads like an error would be taken as a turn that happened.
The range is always asked first, so a pan past it is refused for the range even while the camera is turning.

### 6. A pan while turning, refused

A motor must never be told two things at once, and MCP's server handles requests side by side. So `CameraMotion`
knows whether the camera is turning, and to which angle. A pan that arrives mid-turn is refused at once, marked
`isError`, naming the angle under way: "The camera is still turning to 20 degrees. Ask again once it has stopped."
It never reaches the camera.

That's the Balking pattern: act only in the state that allows it, and refuse otherwise. The class's own summary gives
its reason for refusing rather than queuing. A pan that waited in a queue would turn the camera to an angle chosen for
a moment that has passed. So the caller hears where the camera is going, and asks again.

### 7. A cancelled pan stops at the angle reached

A caller can give up on a pan halfway. Over stateless HTTP, the client's cancelled call ends its request, and the
request's end cancels the token the tool passed to the camera. The camera stops where it got to and faces that
angle. The tool frees it, and the next pan goes ahead as usual. The caller has stopped waiting, so it reads no answer:
its call ends cancelled.

This is the camera's job, through the contract: the service passes the token on, and a camera honours it. The
pretend camera turns at once, so it only honours a token already cancelled before it turns. The tests prove a
cancelled turn with a camera of their own, held mid-turn until the test cancels it. MCP's own
[cancellation rule](https://modelcontextprotocol.io/specification/2025-11-25/basic/utilities/cancellation) says a
receiver should stop processing a cancelled request and send no response.

## Structure

This is the place to look things up.

![Nagwag.Devices.Service, its types: the program, the builder and the service it builds, the loopback guard, the camera's options and the device's, each with its validator, the tools with the camera's motion, and the two message enums](diagrams/Nagwag.Devices.Service-classes.svg)

| File | What it is |
|---|---|
| `Program.cs` | Makes the pretend camera, builds the service with `DeviceServiceBuilder`, and runs it |
| `Hosting/DeviceServiceBuilder.cs` | `Create`, `WithCamera`, `Build`, and `WithWebHost` for the tests alone: no camera refused, the web host changes, then the setting check, Kestrel given no settings to read, the two loopback addresses on port 5100, the camera's range and the device's id as checked options, MCP with the camera's tools, the host filter's three names, then `StartupGate` first and `OriginGuard` in front of `/mcp` |
| `Hosting/DeviceService.cs` | Starts the service, reads back the addresses it listens on, and opens the startup gate if they're loopback only; otherwise stops it, whether or not its caller still waits |
| `Hosting/CameraOptions.cs` | The camera's range from the `Camera` settings, an option, -35 to 35 by default |
| `Hosting/CameraOptionsValidator.cs` | Checks the range as an option: it runs left to right, within the camera's own reach |
| `Hosting/DeviceOptions.cs` | The device's id from the `Device` settings, an option, `camera` by default |
| `Hosting/DeviceOptionsValidator.cs` | Checks the id as an option: a plain name, one to 63 lowercase letters, digits and hyphens, no hyphen at either end |
| `Guards/LoopbackGuard.cs` | Knows a loopback address, and finds a setting that would open one or an address that isn't loopback |
| `Guards/OriginGuard.cs` | A middleware in front of `/mcp`: no `Origin` goes on, one of the service's own three goes on, anything else gets 403 |
| `Guards/StartupGate.cs` | The first middleware: closed from the start, answering 503 with no body, and opened only once the addresses are checked |
| `Tools/CameraTools.cs` | `camera_set_pan`, its title, hints and descriptions, and its refusals past the range and while turning |
| `Tools/CameraMotion.cs` | Whether the camera is turning and to which angle, so one pan reaches it at a time |
| `Messages/Start/DeviceServiceStartMessage.cs` | Why the service didn't start or stopped as it started: seven texts |
| `Messages/Start/Holes/` | One record for each start text's holes, such as `OpeningSettingHoles` and `AddressNotLoopbackHoles` |
| `Messages/Camera/CameraToolMessage.cs` | What the camera's tools answer a caller in words: past the limit, and still turning |
| `Messages/Camera/Holes/` | One record for each camera text's holes: `PanPastLimitHoles` and `CameraTurningHoles` |

The project takes `ModelContextProtocol` and `ModelContextProtocol.AspNetCore` at 2.4.1, the framework's
`LouisAgent.Abstractions` 0.1.0 for `MessageText`, and references `Nagwag.Devices.Emulators`, which brings the
contract with it.

## Configuration

`appsettings.json` holds three things. `Logging:LogLevel` sets `Default` to `Information` and `Microsoft.AspNetCore`
to `Warning`. `Camera:MinDegrees` and `Camera:MaxDegrees` set the camera's range, -35 and 35, read as
`IOptions<CameraOptions>`. They may narrow it within the camera's reach, and a range that runs backwards or reaches
past it stops the program. `Device:Id` is the device's name, `camera`, read as `IOptions<DeviceOptions>`; an id that
isn't a plain name stops the program. `launchSettings.json` sets only `ASPNETCORE_ENVIRONMENT` to `Development`.

The address isn't a setting, and no setting may name one. It's written in code until the token check comes in N2.4,
by [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), so no `appsettings.json`, no
environment variable and no argument can open it. A setting that tries at start stops the program, naming the key,
and a Kestrel endpoint written into a settings file while the service runs is never read. The port, 5100, is written
in code beside it. So are the names a request may be addressed to and the origins it may come from: the
`AllowedHosts` setting is never used, and no setting names an origin.

## Extending it

A new tool for the camera is a new method on `CameraTools`, made into an MCP tool the way `SetPanAsync` is. Its name
is a new member of the contract's `DeviceTool`. Its words to the caller go in `CameraToolMessage`, in
`Messages/Camera/`, each with a holes record beside it in `Holes/`, as `hosts.md` asks of a program. A tool that moves
something asks the device's limits and its motion before the hardware, as `camera_set_pan` does. Then the pretend device and the real one refuse alike.

## Tests

`tests/Nagwag.Devices.Service.Tests` runs them, with `dotnet test tests/Nagwag.Devices.Service.Tests`.
`CameraToolsTests` calls the tool through a real MCP client and server, joined in memory. It holds the listing with
its hints and descriptions, a pan that turns, the two refusals in their exact words, and a cancelled pan.
`HeldCamera` is a camera those tests keep mid-turn. `LoopbackGuardTests` checks addresses and settings offline.
`ReloadTests` writes a Kestrel endpoint into the settings file while the service runs on Kestrel, and holds that it
is never bound. `HostFilterTests` and `OriginGuardTests` send a pan straight to `/mcp` in memory, through
`PanRequest`, with the `Host` and `Origin` each names. They hold that this machine's names and the service's own
origins are served, and that every other `Host` gets 400 and every other `Origin` 403, with the camera unmoved.
`StartupGateTests` hold the service's start with `HeldStart` after the server serves and before the address check.
They hold that every request then gets 503 and never reaches the camera, that the same pan is served once the check
passes, and that a service the check refuses still answers 503 after its refusal. They also hold that neither the
gate nor the service's container is part of the public API.
`DeviceServiceBuilderTests` holds the builder's refusals, that the range is read as an option, and that a narrower
range is the one the tool keeps. It holds that the device's id is read as an option, that the default starts the
service, and that seven ids that aren't plain names are refused by name, beside four plain ones that start.
`DeviceServiceTests` serves the whole service in memory over HTTP, then on Kestrel's real loopback sockets at port
5100. So a copy of the service already running on the same machine makes those two Kestrel tests fail, and
`ReloadTests` too. Those three bind a real loopback socket and carry no `Integration` category, so the check on GitHub
runs them with every other unit test.
[The tests' README](../../tests/README.md) says what each holds.

## Limits and plans

It offers one tool, for one camera, and only the pretend camera stands behind it. It checks no token and speaks no
HTTPS, so it keeps to the loopback address and its port is fixed. The tests hold a second pan while one is held
mid-turn, but not two pans that arrive at almost the same instant. What comes next is in
[the work log](../work-log.md).

## Related docs

[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), the tool's name, the range and the camera's interface;
[Nagwag.Devices.Emulators](Nagwag.Devices.Emulators.md), the pretend camera; [decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md),
a device's limits; [decision record 0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md), the token every
call will carry; [the building block view](../architecture/05-building-block-view.md), where it sits among Nagwag's
projects.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
