# NFX1, only this machine, and only once it is checked (6 December 2026)

![NFX1 at a glance: four ways round the device service's loopback rule, each closed: no setting adds a listener, a foreign Host or Origin is refused, a startup gate answers 503 until the addresses are checked, and the check on GitHub holds only what it needs](diagrams/NFX1-only-this-machine.svg)

NFX1 is Nagwag's first fix. Until N2.4 brings the device's check of a token, the device service is kept safe by one
rule: only this machine can reach it, and it serves only pretend drivers. N2.1 merged with that rule held twice, a
guard before the build and a read-back of the real addresses after start. Its boundary review had never run, so it
ran after the merge, on `main` at `2acd443`. It found nothing Critical or High, but it found three ways round the
rule and one loose end in the check on GitHub. Louis put the four together as one fix, picked how each closes, and
NFX1 closed them in four steps and this close. It works on three skills of the [goal](../GOAL.md): protocols (11),
safety and security (15), and testing and shipping (18).

## A setting could open the service while it ran

The first finding was the sharpest. `WebApplication.CreateBuilder` hands Kestrel its `Kestrel` settings section and
watches the settings file, and Kestrel binds a new endpoint when that section changes. The start guard checked once,
at start, so an endpoint written into `appsettings.json` while the service ran was bound and nothing looked again.
The review's probe printed `after the edit: http://127.0.0.1:5191, http://127.0.0.2:5192` and
`connect to 127.0.0.2:5192: True`. Kestrel's own line about it is logged at Information, under a category the program
sets to Warning, so it was silent too.

The fix closes the door where it opens. The builder now hands Kestrel a settings section of its own, empty and
never read again, before its two `Listen` calls. The plan hadn't confirmed that this replaces the loader the defaults
gave Kestrel, so step 1's test proved it. `ReloadTests` starts the real service on Kestrel from a settings folder of
its own, writes an endpoint for `127.0.0.2:5102` into the file while it runs, and waits for the reload. Before the
fix the service listed three addresses and `127.0.0.2:5102` took a connection; after it, the two loopback addresses
alone, and the connection is refused. The start guard stays as the second wall, and it's the only one for the host's
`urls` and port settings, which Kestrel's section doesn't cover. Settings may change what the service does, never
where it listens.

`ReloadTests` binds a real loopback socket, as N2.1's Kestrel tests do. Louis picked "Run it in the check", so it
carries no Integration category, and the check on GitHub runs it with every other unit test.

## A web page could reach it through the browser

Listening on loopback keeps other machines out, but not a page open in a browser on this one. No `AllowedHosts` was
set, so ASP.NET Core's host filter let every host through, and the MCP SDK 2.4.1 checks neither `Host` nor `Origin`.
The review's request with a foreign `Host` and `Origin` was answered 200, and the pretend pan was set. MCP's
transport rules say a server must check `Origin`, to prevent DNS rebinding attacks.

By Louis's pick "Both: Host filter and Origin check", two checks now stand before `/mcp`, both lists in code. The
host filter takes this machine's three names, `localhost`, `127.0.0.1` and `[::1]`, and refuses a missing or empty
`Host` too, which its default allows. `OriginGuard`, a middleware that runs on every request that reaches it, ahead of everything the service maps, which is `/mcp` alone
today, lets a request with no `Origin` through, since a
native MCP client sends none, and otherwise wants exactly one value whose scheme, host and port are one of the
service's own three. Anything else gets 403, with no body. Nothing passes for only looking like this machine:
`http://localhost.evil.example:5100` is another site. Step 2's tests send a pan straight to `/mcp` in memory with the
headers each names, and every refused pan leaves the camera where it was. The plan's open question held: a list in
code wins over the `AllowedHosts` setting, so `--AllowedHosts=*` changes nothing. Neither check is authentication.
They say where a request came from, not who sent it, which is N2.4's.

## A request could arrive before the check

`DeviceService.StartAsync` read back the addresses Kestrel really bound only after Kestrel had started serving, so a
request that arrived in between was carried out. By Louis's pick "A startup gate", `StartupGate` is now the first
middleware the service adds. It starts closed and answers every request 503, `/mcp` and every other path, and the
service opens it only when the check passes. A refused service never opens it. That's a fail-safe default: the safe
state is the one it starts in. The gate doesn't stop Kestrel opening its socket for that moment; it stops a request
getting past.

Testing a moment needs the moment held still. `HeldStart`, work inside the service in the tests, waits in .NET's
`StartedAsync`, which the host runs only once every service has started, the web server included. So a test can
send its requests exactly between "the server serves" and "the check runs", and let the start go after.

## The check on GitHub held more than it needed

The workflow was written with the common defaults. Its two actions were pinned by tag, which can be moved; checkout
left its token on disk; and the framework feed's token went to every step. Step 4 pins each action to the commit its
release tag names, checked against GitHub with `git ls-remote` first, turns off checkout's stored credentials, and
gives the feed's two variables to the restore step alone. The build runs with `--no-restore` and the tests with
`--no-build`, so neither reaches the feed. A configuration step has no test first: the check's own run on the pull
request is its proof.

## What was measured

No model was called and no eval measured this fix. The device service's 77 tests pass, the four new classes among
them, each seen failing first for the reason it names. By hand, the service run from its project listened on
`127.0.0.1:5100` and `[::1]:5100`. A pan with no `Origin` was answered `200 OK` with `20`, one with
`Origin: http://evil.example` `403 Forbidden`, and one with `Host: evil.example` `400 Bad Request`. On GitHub, the
pull request's check runs the same suite on Linux with the pinned workflow, and its result is on the pull request.

## What didn't work

The guards themselves went in as planned, and the three open questions in the plan that a test could answer held:
the empty section replaced Kestrel's loader, a list in code beat `AllowedHosts`, and the test server could send a
request with no `Host`. The friction was in the tools.
Rider's refactoring through its MCP server moves a type's namespace but not its file, so the move to `Guards/` was
Rider's namespace move followed by `git mv`. Rider's formatter pushed a test's raw JSON string far past 120 columns
until the string started on its own line.

The pull request's review found two more things, and both are closed. The gate could be opened from outside: it was
public, and so was the service's container, so a program using the service could open it before the check. Both are
internal now, and a test holds that neither is part of the public API. And the first `OriginGuard` read the header
through .NET's `Uri`, which can't tell an origin with no path from one ending in `/`, so `http://127.0.0.1:5100/`
passed. It wasn't another site, but it was a looser match than the rule. The guard now compares the header character
for character with the service's own three, the form a browser sends, and a trailing slash or capitals get 403.

A real browser rebinding a name to 127.0.0.1 wasn't tried; the fix doesn't rest on it, since MCP's rule holds either
way.

## For the framework

Two pieces could guard any MCP host on loopback. They move in NCL2, as released packages, not now.

- `src/Nagwag.Devices.Service/Guards/OriginGuard.cs`: no `Origin`, or exactly the host's own, on every request that reaches it, ahead of everything mapped (`/mcp` alone today).
- `src/Nagwag.Devices.Service/Guards/StartupGate.cs`: every request answered 503 until the host has checked where it
  listens.

## What to read

[The device service](../projects/Nagwag.Devices.Service.md) tells how it starts and checks a request now, and
[the fixes](../fixes/README.md) keep NFX1's symptom and cause. The rule behind it is decision record
[0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md). Outside sources: MCP's
[Transports](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports), and Microsoft's
[Host filtering with Kestrel](https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/host-filtering).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
