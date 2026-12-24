# Nagwag.Packs.Watch

> **Explanation.** How the watch pack works, and where to look in it. **Elsewhere:** the program that uses it today is
> [Nagwag.Bench.Cli](Nagwag.Bench.Cli.md), and where the pack sits among Nagwag's projects is in
> [the building block view](../architecture/05-building-block-view.md).

![Nagwag.Packs.Watch at a glance: a library with no tool yet, holding one connection to the Eye, EyeConnection, the read of the Eye's health over it, EyeHealthReader, and what such a read brought, HealthRead](diagrams/Nagwag.Packs.Watch.svg)

A pack is the framework's word for a set of tools an agent is built with. This one is for the tools that are Nagwag's own.
It's a library. It takes the devices' contract and one open package, the client for MCP, and nothing else of Nagwag's.

## Purpose

Some things an agent of Nagwag's does aren't a tool the Eye serves. They need a talk of their own with the Eye, on the
computer the agent runs on. This pack is where that code lives, so every program with an agent in it can use the same.

Only the first piece is here: the read of how an Eye is, and the connection it goes over. There is no tool the agent can
call yet. The bench's command line uses the read already, to tell you which Eye you have and to notice when another one
takes its place. The story below follows that read from the address to the answer. The table after it is the place to look
things up.

*Decided in:* [the framework's ADR 0027](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0027-engine-identities-and-packs.md).

## How it works

### 1. One connection to the Eye

An Eye answers over MCP, the standard way a program offers tools to an agent. `EyeConnection.OpenAsync` opens one
connection to it, at the address you give, and hands you the MCP client on it. Close it when you're done. When it can't be
opened, you get the failure and there is nothing left to close.

It goes to that address and nowhere else. When the Eye tries to send it on to another address it doesn't follow, and it
asks no proxy. You also say two things as you open it: how many bytes one reply may hold, and how long one may take. The
MCP client reads a reply as it streams in, and .NET's own cap on a reply's size doesn't count that. So `CappedReplyHandler`
reads each reply whole first, and gives up on one that is too big.

It carries no token yet, which is allowed for now, as
[the bench's page](Nagwag.Bench.Cli.md#9-no-token-yet) tells.

### 2. Reading how the Eye is

A device says how it is at `nagwag://health`. `EyeHealthReader.ReadAsync` opens a connection, reads that, and closes it
again. The whole read gets 5 seconds, and a reply may hold 16 KB, where a true one is about 2 KB.

The answer is read into the contract's own records, whole or not at all. One word the contract doesn't know, a number in
place of a name or a value that is missing, and the whole answer counts as unread. .NET would otherwise fill the gap with
the first part or state there is, and that would be a guess. What the Eye says beside its health is left out.

.NET's reader still misses two things. It lets an empty place in a list through, and it adds up two names written as one.
So `EyeHealthReader` looks at the lists, the state and the pretend parts itself. One wrong word does get past both: two
names that add up to a third one, as "watching, detection" is read as `verification`. How ready the Eye is and the work
it holds aren't looked at a second time either. The device service never writes any of that.

The read never throws. What comes back is a `HealthRead`, and it holds one of two things. Either it has the health, or it
has the kind of failure, by the name .NET gives it, such as `TimeoutException`. The failure's own message is never kept,
since it may hold words the Eye wrote. No address to ask at is such a failure too.

The pack makes no sentence of it. How a person is told is each program's own business, and in the bench `OpeningLine`
does that.

*Decided in:* [the framework's ADR 0041](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md).

### 3. Is it still the same Eye

The same address can answer with another Eye a minute later. So a `HealthRead` can be held against an earlier one, with
`IsSameEyeAs`. It compares which parts are pretend and nothing else, since an Eye changes its state and its parts' health
by itself. Two reads that both failed count as the same, because they tell nothing new. When only one of them failed, it
isn't the same.

Two Eyes with the same pretend parts look the same to it, so it can't tell one pretend Eye from another.

## Structure

| File | What it is |
|---|---|
| `Connection/EyeConnection.cs` | One open connection to an Eye: `OpenAsync(address, replyBytes, patience)`, the MCP `Client` on it, and `DisposeAsync` |
| `Connection/CappedReplyHandler.cs` | Gives up on a reply that is too big, for that one connection |
| `Health/EyeHealthReader.cs` | Reads an Eye's health: `ReadAsync(address)` |
| `Health/HealthRead.cs` | What one read brought, the `Health` or the kind of `Failure`, and `IsSameEyeAs`, whether two reads may be of the same Eye |

`Health/` uses `Connection/`, and never the other way round.

Of Nagwag's projects it references `Nagwag.Devices.Contract` alone. The bench's command line references this pack, so
`BenchCliReferencesTests`, in `tests/Nagwag.Rules.Tests`, would find a driver, a pretend device, the device service or the
siren's board here too.

## Configuration

The pack reads no settings. Whoever asks gives the address, and the read's two limits are in the code, in
`EyeHealthReader`. It takes one package, `ModelContextProtocol`, for its client.

## Extending it

Something else that has to ask the Eye opens an `EyeConnection` of its own, with the limits that fit what it asks. It
closes it again when it has its answer.

## Tests

`tests/Nagwag.Packs.Watch.Tests` runs offline. `EyeHealthReaderTests` holds what an answer is read as. A whole health is
read, with all that the device service writes in it, and a second reason beside a part's first too. A health with one
thing wrong, nineteen cases of it, is unread, and so are an answer that is no health and free text with control
characters. A failed read gives its kind and never its message. `HealthReadTests` holds what a read may hold, and when two
of them may be of the same Eye.

What needs a real connection is in the device service's integration tests, since they already start an Eye on port 5100.
`EyeHealthReaderTests`, in their `BenchCli/Opening/`, reads the health of the pretend Eye, of one whose answer is too big,
of one that never answers and of an address where nothing is.

## Limits and plans

No test holds yet that a redirect isn't followed. There is no tool here yet either. What comes next is in
[the work log](../work-log.md).

## Related docs

[Nagwag.Bench.Cli](Nagwag.Bench.Cli.md), which uses the read, and
[Nagwag.Devices.Contract](Nagwag.Devices.Contract.md), which holds the health's records.

---
[Docs index](../README.md) · Related: [Projects](README.md) · [The work log](../work-log.md)
