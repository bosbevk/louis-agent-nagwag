# 0017. The camera keeps its own operating state; the siren's board keeps the farm's safety state

**Status:** Accepted · **Date:** 2026-12-07 · **Recorded:** 2026-12-07 (Louis, approving N2.2.1's plan: "I approve the separation of the camera's local operating state from the siren board's farm safety state. The controller/caller distinction, event-specific fail-safe, overlapping alarm causes and Fault behaviour are the right architectural decisions.") · **Amended:** 2026-12-07, a presence reading counts only while its health check can see its sensor, and the heat sensor's quiet alone is never absence, both on the review of PR #33; 2026-12-12, a caller asks by action, `Allows(state, action)`, the action resolved from the tool and its arguments before admission, on N2.2.1.2.4's plan; 2026-12-21, the wake rule, turning in Verification, an event keeps its settings and the light's states (Louis, 21 December 2026, "yes to all five", the record words as one set); 2026-12-21, the camera turns itself, and only a picture ends a visit (Louis, 21 December 2026, "yes to both rules and the siren setting, finish unattended"); 2026-12-22, a bench switch lets a caller turn and tilt the camera, take a picture, speak and light the Eye in Watching too, on the Pi bench with a pretend event flow (Louis, 22 December 2026, "yes", to the exact words, after his pick the same day, "B: a bench switch (Recommended)"); 2026-12-24, a picture in Watching may come sooner, by a switch of its own that allows nothing else and is off while a real motor is wired in (Louis, 24 December 2026, "3, yes", to the exact words); 2026-12-24, a caller may ask for one picture with settings of its own (Louis, 24 December 2026, "3, yes", to the exact words); 2026-12-26, the start's log and the Eye's health say when that switch is on, the environment and the start line set it too, and three of its conditions are kept by hand (Louis, 24 December 2026, "yes", to the exact words on the environment and the start line, and 26 December 2026, "yes put them in record 0017", to the other two sentences); 2026-12-28, a picture's own switch is on by default (Louis, asked for a yes to its sentence with what speaks against it: "you are asking me again, now I ask you choose the option which will make the camera smarter")

![0017 at a glance: the camera's local controller runs its nine operating states and acts on its own, a caller asks through one Allows(state, action) policy, the fail-safe alarm is decided per event from the armed state stamped on it, Fault is reported and never switches the camera off, the siren's board keeps the armed state, the events, the verdict's check and the house siren, and a presence sensor its health check can't see, or the heat sensor's quiet alone, is never evidence that nobody is there; on the bench a switch only Louis sets lets a caller take a picture in Watching](diagrams/0017-the-camera-keeps-its-own-operating-state.svg)

## Context

Rev L gives the camera nine operating states, Boot, Watching, Detection, Verification, Tracking, Interaction, Alert, Recovery and Fault, and runs them on the camera. Records [0009](0009-an-event-is-written-down-before-it-is-answered.md), [0010](0010-the-sirens-board-owns-the-armed-state.md) and [0014](0014-only-the-sirens-board-switches-the-house-siren.md) give each area's armed state, the record of every event, the check of the agent's verdict and the house siren to the siren's board, and [0006](0006-what-nagwag-may-do-alone.md) gives the agent its two turns. The two kinds of state were never told apart, so either could be read as the other's: the board could be read as running the camera's body, or the camera as owning whether a farm is armed.

The camera's body is also moved and sounded from two places. Its own code does what each state says it does, and an outside caller, the agent today, asks through MCP tools. If the two were one permission system, the camera sweeping in Watching would make an agent's pan allowed in Watching too.

And the camera's own alarm must hold when the board or the agent fails, which is why 0009 exists. Deciding it from whatever the camera heard last would let a later announcement, or an event that was handled, silence an alarm another event still needs.

## Decision

- **The camera's nine operating states belong to the camera's local controller**, inside its device service. The camera enforces them on its own tools and its own physical behaviour.
- **What the controller does in a state, it does as its own action. What a caller may ask is one `Allows(state, action)` policy** the device service checks on every call, before any tool runs. The one never widens the other, and permission is never widened by implication: an action allowed is that action alone. The gate is the single authority that decides it. An action that depends on the tool's arguments, such as the lights' *on* or *off* through one tool, is resolved from those arguments before admission, and a missing, invalid or unknown argument fails closed. The admitted call carries the action it was authorised for, and the tool checks that the operation it is about to run is that action. A tool is allowed only where Rev L's words for that state name what the tool does, and refused where Rev L is silent until that behaviour is settled.
- **A state change moves to a new generation, cancels what the old state started, and runs that state's own exit and entry actions.** A call admitted under the old generation can't start after it. A stop or an *off* is always allowed and never stale.
- **A transition takes the camera's own sensor evidence and the outcomes of the event flow.** Where Rev L's words name a judgement, such as "candidate confirmed" or "authorised stop", the input is the event flow's outcome, never the camera's guess.
- **The siren's board keeps each area's armed state, every event until its final word, the verdict's check and the house siren.** The agent judges and acts as 0006 says, never owns the armed state, and never sets the camera's state directly.
- **The camera's fail-safe alarm is decided per event.** When the camera makes an event, it stamps it with the area's armed state as it held it, with the version of the board's announcement it came from, or *assumed armed* when it has heard nothing for longer than its set time or nothing since a restart. **An explicit Fault announcement from the board is stamped assumed armed, never disarmed**, because the board acts as if every area is armed while it is in Fault (0010). The stamp never changes for that event, even when a later valid announcement arrives.
- **Both of 0009's paths use that stamp.** A "written down" that never comes, after the camera has sent the event again with the same id, and a final word that never comes, after it has asked the board by the event's id, each sound the alarm if the stamp says armed or assumed armed.
- **The alarm keeps a list of the causes that need it**, one per event and the agent's request in Alert. One event's final state releases only its own cause, and the output sounds while any cause is left. The hard limit runs from its first start and is never extended.
- **Fault is a state the camera reports, never a switch that turns it off.** In Fault the camera keeps sensing with every healthy part, keeps making and stamping events, keeps its retries and asks, and keeps each event's fail-safe, while it holds the head still and refuses the tools whose parts have failed.
- **A presence reading is evidence only while its sensor is currently healthy and its health check can still see it.** When health-check monitoring for that sensor fails, its reading is unknown, not evidence of presence or absence, until health monitoring recovers. This holds for the health check's monitoring (`MonitoringKind.HealthCheck`) alone. Louis, 7 December 2026, on the review of PR #33: "a last-known healthy reading is not necessarily current evidence. A security camera must not interpret a sensor it can no longer verify as proof that nobody is there."
- **The heat sensor's quiet is never absence on its own.** Rev L's heat sensor is a PIR, which feels a change as warmth moves across its two halves, so someone standing still reads as nobody. While the radar doesn't count, the heat sensor's movement is still evidence that someone is there, but its inactivity is unknown: it never produces "gone", and with no radar nobody leaves the zone, since an assumed distance can't stand in for the radar's. Louis, 7 December 2026, on the review of PR #33: "A longer timeout reduces the chance of prematurely ending a visit; it does not make the PIR's negative reading evidence of absence."

### Amended 2026-12-21

Louis, 21 December 2026, "yes to all five", the record words as one set. These five lines change or add to the Decision above.

- **The camera has its own wake rule**, a setting of the camera: *both* sensors notice, or *either* does (record [0005](0005-a-filter-in-code-then-the-agent-judges.md) uses it). The default is both. Not built yet: today either sensor wakes the camera, and the rule becomes a setting with N2.6, and both the default with N2.6.1.
- **A caller may turn the camera in Verification too**, as well as in Detection, Tracking and Alert, which allow it today, and in Watching by the bench switch below. Not built yet: N2.7 step 8.
- **An event keeps its settings.** The settings in force when an event was made stay its own for the whole event, and a later change to a setting does not alter them, as its stamp never changes. This is the same rule 0017 already applies to the armed state. Not built yet: no event carries settings today.
- **The Eye's light goes dark on entering Watching, Recovery and Fault.** Watching always. Recovery and Fault each follow a setting, on by default and able to be turned off ("yes the light can go off then", "but again this is settings"). Watching is built. Not built yet: Recovery and Fault, and their settings (NCL7 steps 5 and 7).
- **A caller may light the Eye in Verification, Tracking, Interaction and Alert**, and in Watching by the bench switch below. Today a caller may light it in Verification alone. This changes Louis's pick of 12 December 2026, "Only Watching", whose reason was that the light couldn't be seen. Not built yet: NCL7 step 6.

### Two more rules, amended 2026-12-21

Louis, 21 December 2026, "yes to both rules and the siren setting, finish unattended". Turning by itself:

> "From Detection through Verification, Tracking and Interaction the camera may turn itself to keep a person in its picture, by
> the direction its radar gives and by its last picture, until a caller aims it or the state ends. A direction says where to
> look. It never says who is there, and no direction never says that nobody is."

And the end of a visit:

> "Once a picture has found a person, only the picture ends the visit. The radar or the heat sensor going quiet never does. The
> person is out of sight when clear pictures of the last place, of both sides and of every place the radar points to show nobody,
> twice; the siren's board passes that on, and the visit ends as out of sight, with where and when they were last seen. Too dark,
> no answer, or a camera that can't turn is not out of sight: somebody may still be there. The camera then holds the visit for a set
> time, goes back to watching and says that it doesn't know whether they left. Neither ending says that nobody is there, neither
> ends an alarm, and the next movement is a new event."

The second replaces the reading, in the Decision above, under which the radar's quiet ends such a visit, one where a picture has found a person, and it bounds the visit that *What it costs* left open for N2.2.1.7. Those older words stay as history.

Not built yet: the camera does not turn itself towards a person, and nothing follows or ends a visit by a picture. By itself it only sweeps in Watching and turns home in Recovery. Today rows 10 and 11 of `TransitionTable` still move Tracking and Interaction to Recovery when the presence it reads is gone or the target leaves. Turning by itself is N2.8, following and the end of a visit are N2.8 and N2.9, and the real radar that gives a direction is N7.11. "Too dark" and the siren's part are in [record 0006](0006-what-nagwag-may-do-alone.md) and [record 0014](0014-only-the-sirens-board-switches-the-house-siren.md).

### The bench switch, amended 2026-12-22

Louis, 22 December 2026, "yes", to these exact words, after his pick the same day, "B: a bench switch (Recommended)".

> **On the Pi bench, a switch lets a caller turn and tilt the camera, take a picture, speak and light the Eye in Watching
> too**, while it is on and the camera's event flow is pretend. It sits in the Eye's own file, off by default, and is
> read once at the start. Missing or unreadable, it is off, and beside a real event flow it is off whatever the file says.
> Only Louis sets it. No tool can, and it is not the switch that lets settings change (N2.6). The
> start's log and the Eye's health say when it is on.
>
> While it is on, the AI may do these four things too, since the Eye can't tell who is asking yet. It opens nothing else,
> in no other state, and it wires in no part. Every limit, health check and protection holds, and so does every condition
> of [record 0004's exceptions](0004-a-devices-limits-live-in-the-device.md#exceptions), the person at the motors' plug included.
>
> The camera keeps watching all the while. No sensor is paused or ignored for a call, and somebody noticed wakes it as
> always. When Watching ends, whatever a caller began there stops, the light too, before the event decides on its
> own light.
>
> It ends with [record 0007's bench exception](0007-a-tool-call-carries-a-short-lived-token.md#exceptions), in the commit that lands N2.4, which takes the switch out. Not built
> yet: none of it comes before the sweep is gone (N2.6 step 2), and the light only once it ends by itself (NCL7 step 3).

### A picture's own switch, amended 2026-12-24

Louis, 24 December 2026, "3, yes", to these exact words.

> A picture in Watching may come before the sweep is gone, by a switch of its own that allows nothing else. While a real
> motor is wired in it is off, whatever its file says. Every other condition of the bench switch holds, its end too.

This switch is built, as `Bench:PicturesInWatching`. The bench switch above is not. The start's log and the Eye's health say when this one is on. The code also takes it from the environment or the start line, so whoever starts the Eye can set it. The code can't tell the Pi's bench from another computer.

Louis, 28 December 2026, asked for a yes to this sentence with what speaks against it:
"you are asking me again, now I ask you choose the option which will make the camera smarter". That is on.

> It is on by default, and only Louis turns it off. Unreadable, it is off.

For this switch alone, it takes the place of "off by default … Missing or unreadable, it is off". So a missing
setting is on, wherever the event flow is pretend and no real motor is fitted, on the Pi's bench or not, and only Louis
gives the setting that turns it off. A real motor and a real event flow still keep it off, it still allows nothing but a
picture, and it still ends with N2.4.

### A picture with its own settings, amended 2026-12-24

Louis, 24 December 2026, "3, yes", to these exact words.

> A caller may ask for one picture with its own zoom, focus, exposure, colour, size and finish, each within the Eye's
> limits, in every state that lets a caller take a picture and in no other, armed or in an event too. The usual settings
> come back however that picture ends; if the Eye can't tell that they have, that is a camera fault. The picture gives way
> when the Eye itself, or a call for an ordinary picture, needs the camera. The Eye marks it. It is never one of the clear
> pictures that record 0006 and this one ask for, nor a reading of the light. It is still read like every other picture of
> the event, so it can add a reason to wake the house, never take one away.

Built: zoom, focus, light, sharpness and size, by the tool `camera_capture_adjusted`. Exposure time and colours aren't
built yet.

## What it costs

Of a picture with settings of its own: an unclear picture of this kind during an event can wake the house for an animal.

A camera whose link to the board is lost moves only on its own evidence and its fail-safe, so its state may lag the board's, and it may sound for an event the board would have handled. Every new tool needs its row in the permission table, and every silent cell stays refused until someone settles it. The camera keeps a small record of its own events and their stamps, beside the board's.

With the radar out, a visit in Tracking or Interaction can stay until the radar recovers, the board's outcome arrives or another row applies, which Louis accepted as better than silently ending a security visit because a person stood still. Such a visit needs a degraded-operation policy that makes it visible and bounds it in operation without making up a "gone"; that policy is not decided yet, and N2.2.1.7 must settle it before it closes.

The bench switch lets a caller disturb a watching Eye. A call that fails takes it to Fault, as in any other state, and until it is back nobody wakes it. Just after a wake the camera may still be stopping a turn or a picture, the speaker may be resting, and the head faces where the caller left it. That is why the event flow must be pretend. Turning the switch off takes a restart.

This record uses 0009's names for an event's final states. The plan's more exact names for two of them, "alarm output switched on" and "alarm ended", still wait for Louis under item 6 of the plan's *Waiting for you*, and 0009 is not rewritten here.

## Links

- [Record 0004](0004-a-devices-limits-live-in-the-device.md), a device's limits live in the device, and [record 0006](0006-what-nagwag-may-do-alone.md), what Nagwag may do alone
- [Record 0009](0009-an-event-is-written-down-before-it-is-answered.md), [record 0010](0010-the-sirens-board-owns-the-armed-state.md) and [record 0014](0014-only-the-sirens-board-switches-the-house-siren.md), what the siren's board keeps
- [N2.2.1's plan](../plans/N2.2.1-the-complete-camera.md), the permission table, the controller's own actions and the alarm's lifecycle
- Rev L, [`design/rev-l/nagwag-camera-design-rev-l.html` at `f7039ac`](https://github.com/bosbevk/louis-agent-nagwag/blob/f7039acd7ef4eb23aebc849889c3151a8842dd29/design/rev-l/nagwag-camera-design-rev-l.html), its state model, first drawn in Rev E
- Martin Fowler, [Lease](https://martinfowler.com/articles/patterns-of-distributed-systems/lease.html)

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
