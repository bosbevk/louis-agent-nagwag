# Goal

> **Explanation.** What Nagwag is for, which skills it teaches, and when a part counts as done. **Elsewhere:**
> what's next in the [work log](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag), what is built and in what order in [the plan](plans/nagwag-plan.md).

**Take the framework to hardware by building Nagwag, a night watcher a home, a farm or a business can trust, and
learn what an AI agent needs before it may act in the real world.**

This is the one fixed aim, in Louis's words of 5 December 2026, which he approved "for now" and then widened from a
farm to a home and a business: "not just a farm a home also general home / farm / busniess saftey with AI". The plan
to get there changes as the parts are built, and this page changes only when what Nagwag is for changes.

## What it teaches

Nagwag learns by [the framework's skill map](https://github.com/bosbevk/louis-agent/blob/main/src/docs/GOAL.md),
plus the skills the map lacks (Louis's answer of 5 December: "Framework's map, plus new skills"). The map's twenty
skills stay defined there and are not copied. This table says which of them Nagwag exercises, and in which parts of
[the plan](plans/nagwag-plan.md#the-parts-in-order), as the plan reads today. Each part's own plan confirms its rows
when it is written.

| # | The framework's skill | Where Nagwag exercises it |
|---|---|---|
| 1 | Models and providers | N3: the cheapest model that passes the replayed nights |
| 3 | Prompt design | N1.1: a voice for the bench's agent that claims no more than a sensor knows. N3 and N5: the watcher's prompts and its rules |
| 4 | Tool design | N2: the device tools, each with its limit and its refusal. N2.2.1.2.1: two tools that each move one axis of one head, over one move given the axis, each answering both angles. N2.2.1.2.4: one lights tool that takes only *on* or *off*, judged by what the call does rather than by its name |
| 5 | Structured outputs | N2: a camera's picture read into a typed record. N2.2.1: presence and hotspots answered as typed records in MCP's structured content, with their schemas. N2.2.1.2.4: a value the lights never measured sent as a record that says so, never as a zero |
| 6 | The agent loop and planning | N4: an event starts a turn with no person involved |
| 7 | Context engineering | N0: what loads always, for one job, and for one kind of file. N2.2.1: a picture returned by reference, so only a caller that reads it pays for it |
| 9 | Sessions and state | N4 and N6: an event written down and finished after a restart, the armed state. N2.2.1.1: the camera's nine states from one table, one change at a time, and a ledger of its events and alert causes. N2.2.1.2.3: the lights' history, a marker saved before they go on, and a reset that counts only once its commit record is durable. N2.2.1.2.4: the camera's own lights chained state by state and fenced by the state's generation, and one question on the state's ticket for the moment between two states |
| 10 | Multi-agent orchestration | N10: agents on different farms that owe each other nothing |
| 11 | Protocols | N1 and N4: a device's tools over MCP, its events over MQTT 5. N1.1: another program's tools used over MCP, from a terminal. N2.1: a tool's error marked `isError`, and a cancellation that reaches the device, over Streamable HTTP. N2.2.1: a `resource_link` read through `resources/read`, and a not-found answer that follows the protocol version agreed. N2.2.1.1: a filter on every call and read, which sorts a failure by how far the call got. N2.2.1.2.4: the lights' reading served as a resource, `nagwag://infrared`, in every state |
| 12 | Evaluation | N3 and N9: the nights replayed, then seven real nights counted |
| 13 | Cost and token economics | N1.1: what one question to the Eye costs. N3 and N9: the cost of each night, read from the ledger |
| 14 | Reliability | N1.1: a program that stops before anything is paid for, and says which parts are pretend. N4 and N6: restarts, and the internet gone. N2.2.1: a store of pictures bounded in count, bytes and age, that lets go on its own timer. N2.2.1.1: each part's health deciding Boot and Fault, the camera's own work retried then held, and the event flow opened again after each loss. N2.2.1.2.1: the sweep starting from home, so a retry after a failed move starts from a known place. N2.2.1.2.2: a file replaced so a power cut leaves what was there before or the new content, never a mix, with syncs of our own whose every failure is reported, and a failure that says when the disk is uncertain. N2.2.1.2.3: a driver qualified within a deadline and walked away from past it, a watchdog over the lights' own loop, and a stop that goes dark first even when the controller fails. N2.2.1.2.4: every switch of the lights and every read-back bounded, and a switch that hangs inhibiting the lights at its deadline. N7.5: a deadline on every presence call whoever makes it, a stuck line that clears after a hold and latches on repeats, and a serial link opened again with a growing wait. N7.7.1: every angle read bounded, a slow probe or journal that never holds up the loop, and a call that hangs leaving the motors to the switch. N7.6: a deadline on every call to a bench rig's driver, a part that was not left stopped and free spent for the run, and a device somebody else holds read as inconclusive. N1.6.1: a second voice that steps in when the first fails, each asked once and within its time |
| 15 | Safety and security | N1 and N2: short-lived tokens on every call to a device. N1.1: the program, not the model, naming the only tools there are, and a yes that counts only if the person saw the whole call. N2.1: the device service on loopback alone until N2.4, held before it builds and again once it binds. N2.2.1: speech limited by the device whatever is asked, an address read only when it rebuilds to itself, and readings that refuse a number that isn't finite. N2.2.1.1: a tool let in only in a state that allows it, and a call stopped by its state's lease. N2.2.1.2.1: settings that may only narrow the head, each axis checked on its own, a key no setting has stopping the start, and a head left outside its ranges only ever moved inward. N2.2.1.2.2: a save refused on a file system that only pretends to keep it, a link at the temporary name never followed, and a test fake no shipping project can reach. N2.2.1.2.3: the lights protected in their own driver from heat and current, whoever asks, with a latch only a person clears and a wall that keeps the service from their reset and their *on*. N2.2.1.2.4: a gate that decides by what a call does, *off* in every state and *on* only in Verification with the lights healthy, and walls read from the compiled code that hold who may switch them. N7.5: a sensor that falls silent, sticks or contradicts its own line is a fault and never an empty room, and a cut wire reads as someone there. N7.7.1: a motor that stalls, gets too warm or is lost is let go whoever asks, and a start proves the dead man's switch before any pulse. N7.6: a gate that keeps real parts off every machine but the marked bench board, and a wall that keeps the shared bench code off the drivers. N1.6.1: a key that goes to one address only, and settings refused by name and never by what they held. N4, N5, N6 and N10: a device's own name and key, the rules set beforehand, no port opened on a farm |
| 16 | Human in the loop | N1.1: each order shown whole before it runs, and a yes bound to that one call. N5 and N6: what Nagwag may do alone, and an alert with two choices |
| 17 | Observability | N1.1: the cost of each answer, and what real sensors change. N5 and N9: the record of every call, and each night's counts. N2.2.1.1: what the device can't see shown apart from what it saw last, and each failing streak logged once as it starts and once as it ends. N2.2.1.2.3: a driver that reports typed notes and a program that owns their log lines. N2.2.1.2.4: the lights' reading answered with the UTC time it was read, and a reading gone stale refused as a failed read that marks the lights down. N7.5: each sensor fault, clearing and unreadable line noted once as it begins. N7.7.1: health that names first what only a new start ends, and a fault looked for before the stop it leads to. N7.6: a bench run's readings in one file, the Pi's heat and memory beside them, and readings that stopped early seen by a missing last row |
| 18 | Testing and shipping | N0.3: a skill tried on its jobs in fresh sessions. N0.4: a change goes out by one path, a commit as Louis held by git's own hook, a review, his word before the merge. N1.1: a rule test widened without letting its neighbours through, and the framework's chat released as a package to use it. N2 and N7: the same tests against the pretend device and the real one. N2.1: the first test projects, and the check on GitHub on every pull request. N2.2.1: a fake clock, so every limit that turns on time is proved without waiting. N2.2.1.1: a scenario that reaches the gate only by the camera's real inputs. N2.2.1.2.1: one test set run for two tools, and a guard of what is already there shown failing against a break never committed. N2.2.1.2.2: a library's promise measured with `strace`'s injected failures, and every stage of a replace failed on purpose through a fake at the port. N2.2.1.2.3: the driver that ships run by every test over a pretend hardware port, and a wall read from the compiled assemblies. N2.2.1.2.4: two golden files that pin what the model reads, the tool texts and the device's listing, and walls that each prove they catch an offender. N7.5: one presence contract run on the pretend sensor and the real driver, and hardware libraries kept in their adapters by a rule test. N7.7.1: a driver run over pretend motors on a test's clock, and a planted mistake that turned nothing red until a later test caught it. N7.6: the pretend twins' contracts moved to a library, so the same checks can run on the real part by a program that needs no SDK. N1.6.1: a search for a leaked key that first finds one put there on purpose |
| 19 | Multimodal and computer use | N2 and N3: what the camera sees. N2.2.1.2.4: the camera judging the light in its own scene, and lighting it only when it is Dark |
| 20 | Extensibility | N1.1: an agent put together from the framework's chat and another program's tools, where the program decides which tools exist |

Skills 2 and 8 are not exercised by any part as the plan reads today.

### The skills only Nagwag teaches

| Skill | What it is | Where |
|---|---|---|
| Devices as tools | A device on another machine offers its abilities as tools, with its limits inside it and a pretend twin that serves the same tools | N1, N2, N7, N7.6 and N14. N8, the separate spotlight unit, is dropped on 21 December 2026, and its number stays unused |
| Events that wake an agent | Something in the world, not a person, starts a turn; a repeated or expired event does not, and every event is written down | N4 |
| Physical safety | An agent's call can sound a siren or switch a light, so what it may do alone is set beforehand, a device's limits hold whatever the model asks, and the house still wakes with the model gone | N1.1, N2.2.1.2.1, N2.2.1.2.2, N2.2.1.2.3, N2.2.1.2.4, N5, N6, N7.6, N7.7.1 and N13 (N8, the separate spotlight unit, is dropped), and N15 if Louis says yes to it, by decision records [0004](adr/0004-a-devices-limits-live-in-the-device.md), [0006](adr/0006-what-nagwag-may-do-alone.md) and [0014](adr/0014-only-the-sirens-board-switches-the-house-siren.md) |

## When a part is done

The framework's rule, plus the bench (Louis's answer of 5 December). A part is done when four things are true: its
done-when is met, its tests pass, its docs match the code, and Louis has read its write-up in
[learning/](learning/README.md), which says why this design and not the alternatives.

A hardware part is also proved on the bench. The same tests run against the real device and its pretend twin, and
every difference the bench shows between the two is written down.

---
[Docs index](README.md) · [The work log](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag) · [The plan](plans/nagwag-plan.md)
