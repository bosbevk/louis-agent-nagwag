# Work log

> Historical snapshot through f76ba6d. Use [GitHub Issues](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag) for all updates.

| Kind | Done | Open |
|---|---|---|
| Parts (`N`) | 9 | 34 |
| Fixes (`NFX`) | 1 | 0 |
| Cleanups (`NCL`) | 0 | 4 |

A child (`N0.1`) counts as its own row. "Open" is the table below, one row per item.

## Open (38)

The parts are in the plan's order, and the phase says when each is built. The dates are the plan's estimates from
Louis's picks of 5 December 2026, one reviewed step a day and a bench demo on 28 February, which put the seven nights
at his home ending about 12 April. A part
that is the framework's own work keeps its row here and names its framework id, and its plan, branch and pull
request live in louis-agent. An item's detail lives in its plan, never in its row. Part 15, the brain and the siren
on the bench, is proposed and waits for Louis's yes, so it has no row yet.

| Id | What | Phase |
|---|---|---|
| N0 | The public repository says what the mail says, and the repository's way of working; six children | Now |
| N0.5 | Hardware, brand and selling: nine skills | After the seven nights, about mid April |
| N0.6 | The screens: four skills | After the seven nights, about mid April |
| N1 | The framework uses a device's MCP server; the framework's F36 | Beside N0.1 to N0.4, in louis-agent |
| [N2](plans/N2-the-device-tools.md) | The device tools and their pretend devices; five children | Before the bench demo of 28 February |
| N2.2 | The complete camera; its second child, the pretend spotlight (N2.2.2), is dropped | After N2.1 |
| [N2.2.1](plans/N2.2.1-the-complete-camera.md) | The complete camera unit of Rev L; eight children. Reopened on 6 December 2026: its first partial delivery, the four night tools, is [#29](https://github.com/bosbevk/louis-agent-nagwag/pull/29), with its [write-up](learning/N2.2.1-the-cameras-night-tools.md); its plan approved 7 December 2026 | Now |
| [N2.2.1.2](plans/N2.2.1.2-tilt-and-infrared.md) | Tilt and infrared: one two-axis head, `camera_set_tilt`, `infrared_set_illumination`; four children, merged one after another | Now |
| N2.2.1.2.4 | Exposure: the action-aware gate, `infrared_set_illumination`, `nagwag://infrared`, the controller's lights | Now |
| N2.2.1.3 | The other senses: `thermal_read_grid` and `sonar_measure_distance` | After N2.2.1.2 |
| N2.2.1.4 | Hearing: the microphone and voice-activity contracts, `audio_get_events`, `audio_get_status`, the mute | After N2.2.1.3 |
| N2.2.1.5 | Listening: the transcriber, `audio_listen`, `audio_stop_listening`, bounded windows | After N2.2.1.4 |
| N2.2.1.8 | Bounded driver calls ([record 0004](adr/0004-a-devices-limits-live-in-the-device.md)): a deadline the service sets for every driver operation and health check, cancellation reaching the driver and honoured, a truthful health state on a timeout (N2.2.1.2.3's qualification deadline is its first case: the walk-away, the register's hold and `driver_timed_out`, which this extends to every call, keeping its cap: a driver with an abandoned call still running is not called again until it ends), no orphaned operation still acting on the hardware, a rule to recover or isolate a driver that can't be stopped, and tests with a driver that ignores cancellation | Before N2.2.1.6 relies on the controller's reader, and before any real driver |
| N2.2.1.6 | The camera's alarm: `audio_play_alarm`, `audio_stop_alarm`, the event's fail-safe, its own lifecycle; open events and alert causes survive a process restart, and completed event records have a bounded lifecycle without losing the ability to handle duplicate or delayed outcomes safely | After N2.2.1.5 and N2.2.1.8 |
| N2.2.1.7 | The whole camera unit proved: every state change on the pretend unit, and what is left of the policy for a visit the radar can't end once N2.8 builds the visit that [record 0017](adr/0017-the-camera-keeps-its-own-operating-state.md) now bounds, how it is surfaced and handled without PIR quiet as gone, a prerequisite for closing it, and whether Recovery's clear period counts through presence it can't read | After N2.2.1.6 |
| N2.3 | Each sensor's reach and the halo's states | After N2.2, beside N3 |
| N2.4 | Who may call: the device's certificate, its check of the token, its address past loopback | After N1's token-server pick, before N7 |
| N2.5 | The picture read into a typed record, and pictures of people deleted after set days | After N2.2 |
| [N2.8](https://github.com/bosbevk/louis-planning/issues/257) | The Eye steers itself: the radar's direction turns the head to a person and keeps on them, and a quiet radar no longer ends a visit ([record 0017](adr/0017-the-camera-keeps-its-own-operating-state.md)); nine steps | After the bench demo of 28 February |
| [N2.9](https://github.com/bosbevk/louis-planning/issues/258) | The brain follows: one look after another, "still there", "out of sight" or "can't see", and the end of a visit by a picture; seven steps | After N2.8 |
| [N2.10](https://github.com/bosbevk/louis-planning/issues/261) | A camera that is too warm takes fewer pictures, keeps pointing where its radar last saw the person and tells Louis ([record 0006](adr/0006-what-nagwag-may-do-alone.md)); six steps | After N7.5.3, before the motors |
| N3 | The night, replayed | Before the bench demo of 28 February |
| N4 | Events wake the brain; three children | After N3, to about 29 March with N5 and N6 |
| N5 | What Nagwag may do alone | After N4 |
| N6 | Wake the house, reach a phone; four children, and the first relay after the wall | 6 to 29 March, after N5 |
| N7 | Our own camera, on the bench | Before the bench demo of 28 February |
| [N7.10](https://github.com/bosbevk/louis-planning/issues/259) | The strong light on top of the Eye's own body, added last | After the rest of N7 |
| [N7.11](https://github.com/bosbevk/louis-planning/issues/260) | The real radar, the LD2450, which wakes the Eye and points it; the LD2410C's driver goes after it; seven steps | After the bench demo of 28 February, after its buy |
| N9 | On your wall: the seven nights; the backup unit comes after the wall | 30 March to about 12 April |
| N10 | Farm to farm | Later |
| N11 | The brand | Beside N0, to the end of January |
| N12 | Ready for the pilot | Later |
| N13 | The wall disc | After the wall |
| N14 | The outside disc | After the wall |
| NCL2 | Move out to the framework: what each part's write-up lists under *For the framework*, such as the in-memory MCP test helper, moved as released packages | After Nagwag is done, last of all |
| NCL1 | `write-a-skill`'s trial: a path rule loads once per session, so each kind of file is read in a session where its rule hasn't loaded | With the next change to `write-a-skill` |
| [NCL8](learning/NCL8-the-records-follow.md) | The records and pages follow the Eye without infrared: the approved words in seven records, what is left of infrared in `hardware/eye`, and the spotlight out of the front page and the architecture | Now |
| [NCL9](learning/NCL9-the-motors-tests-wait-on-the-loop.md) | The motors' tests wait on the loop's own signs and not on time, so the drivers' tests take 30 seconds on the laptop where they took 7 minutes 48 | Now |

## Done

A done row is added here, newest first, with its date and what it delivered.

| Id | When | What |
|---|---|---|
| N2.2.1.2.3 | 9 December 2026 | The lights' protection: `InfraredLightsDriver` in the new `Nagwag.Devices.Drivers`, written once over the `ILightsHardware` port that `PretendLightsHardware` fills; a sealed history with a marker saved before the lights go on; over-current and heat tripped in its own safety loop, a watchdog over it asserting the inhibit; the exposure record; recommissioning that counts only once its commit record is durable; the service qualifying it within `Qualification:Deadline`, a late driver held as `driver_timed_out`, and stopping it inhibit first within `OrderlyStop:Deadline`; record 0004's general rule; its [write-up](learning/N2.2.1.2.3-the-lights-protection.md) |
| N2.2.1.2.2 | 8 December 2026 | The durable write: `Nagwag.Storage`, whose `DurableWriter.Replace` leaves what was there before or the new content through a power cut, never a mix; its own checked syncs, proved with `strace`; every name relative to one folder handle locked for the whole replace; only xfs, btrfs and journaled ext trusted; a failure naming its stage and whether the disk is uncertain; and its test-only fake, `Nagwag.Storage.Testing`, walled off from `src/`; its [write-up](learning/N2.2.1.2.2-the-durable-write.md) |
| N2.2.1.2.1 | 8 December 2026 | Tilt: one two-axis head, `IAimMount`, aimed at both axes in one call with `Aim` kept in memory and a lost position the head's own `PositionLost`; each axis's range checked on its own, only narrowing the head, with an unknown key under `Camera` stopping the start; `camera_set_tilt` beside `camera_set_pan` over one move, each keeping the other axis, bringing it inward and answering both angles; the sweep home first then at tilt 0, Recovery home in one aim, and nothing moving a head in Fault; its [write-up](learning/N2.2.1.2.1-tilt.md) |
| N2.2.1.1 | 7 December 2026 | The camera's states and health: Rev L's nine states run by the camera's own controller from one transition table, one change at a time; generations and leases, so a call caught in a change is refused or stopped; the gate's `Allows(state, tool)` on every call and read; the event ledger and its alert causes; each part's health in the register, Boot's check and Fault, with what can't be watched shown as `Monitoring`; and the event flow opened again after each loss; its [write-up](learning/N2.2.1.1-states-and-health.md) |
| NFX1 | 6 December 2026 | Only this machine, and only once it is checked: Kestrel reads no endpoints from settings, a foreign or missing `Host` and a foreign `Origin` are refused, a startup gate answers 503 until the bound addresses are checked, and the check on GitHub pins its actions and keeps its tokens to where they're needed; its [write-up](learning/NFX1-only-this-machine.md) |
| N2.1 | 6 December 2026 | The contract and the first tool: `camera_set_pan` over MCP on the pretend camera, refused past its range and while turning, a cancelled pan stopping the camera, the device service on loopback alone until N2.4, three test projects and the check on GitHub ([#24](https://github.com/bosbevk/louis-agent-nagwag/pull/24)); its [write-up](learning/N2.1-the-first-tool.md) |
| N0.4 | 6 December 2026 | Ship and write: seven skills, from writing a doc to shipping a merge, each rewritten from the framework's for Nagwag with its three test jobs, and `Nagwag.DocDiagrams`, Nagwag's own drawing tool on the framework's released packages (decision record 0015); its [write-up](learning/N0.4-ship-and-write.md). Closed on Louis's word without the trial or the check in a project cloud thread |
| N0.3 | 6 December 2026 | The build loop: eight skills, from putting a choice to Louis to closing a part, each rewritten from the framework's for Nagwag with its three test jobs, and the first trial's fixes; its [write-up](learning/N0.3-the-build-loop.md) ([#16](https://github.com/bosbevk/louis-agent-nagwag/pull/16)). Closed on Louis's word without a second trial or the check in a project cloud thread |
| N0.2 | 6 December 2026 | The rules: nine rules files in `.claude/rules/`, two that load in every session and seven that load with their kind of file, each rewritten from the framework's with Nagwag's paths and records, and tried in fresh Rider sessions and in a project cloud thread; its [write-up](learning/N0.2-the-rules.md), and an overview picture for each write-up ([#12](https://github.com/bosbevk/louis-agent-nagwag/pull/12)) |
| N0.1 | 5 December 2026 | The foundation: `CLAUDE.md` and the hard stops, `write-a-skill`, this work log, the docs index, the goal, `hardware/`, and the rule on authorship held by git's own hook with a small guard in Claude Code ([#8](https://github.com/bosbevk/louis-agent-nagwag/pull/8)); its [write-up](learning/N0.1-the-foundation.md) ([#9](https://github.com/bosbevk/louis-agent-nagwag/pull/9)). Closed on Louis's word without his two checks in a thread with both repositories open and in a project cloud thread |

## Dropped

A dropped row is kept, marked, with the day it was dropped, and its number is never used again, as the plan for the Eye without infrared says. Louis said of the spotlight on 21 December 2026: "yes it comes out".

| Id | When | What |
|---|---|---|
| N8 | 21 December 2026 | The separate spotlight unit: dropped, and part 8's number stays unused. The Eye's own lights, one ordinary white light in its ball now and a strong light on top added last as N7.10, are proposals and not built |
| N2.2.2 | 21 December 2026 | The pretend spotlight: aim, brightness, status, travel and warm-up. Dropped with N8, and N2.2 keeps only N2.2.1 |

---
[The development guide](CLAUDE.md) · [The plan](plans/nagwag-plan.md) · [Decisions](adr/README.md)
