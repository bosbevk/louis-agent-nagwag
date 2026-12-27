# NFX17, a watching Eye writes down as much as one in Fault

![NFX17 at a glance: a visit said again is not a visit written down, the two minutes now count from the written one, somebody new while the Eye checks its parts after a fault has an event, and two hundred made-up hours compare a watching Eye with one in Fault](diagrams/NFX17-a-watching-eye-writes-down-as-much.svg)

An Eye without motors used to stand in Fault, the state for a failed part, where it noted who came and did nothing about
it. [N7.17](N7.17-an-eye-without-motors.md) let it watch. Watching, it noted a little less in two rare cases. This fix
mends both. It hasn't run on the real Eye.

It works on three skills of the [goal](../GOAL.md): state (9), reliability (14), and testing and shipping (18).

## Said isn't written down

An *event* is the Eye's note that somebody was noticed. With the radar out, nothing can say that somebody has gone. So
the Eye goes by time, and two minutes later the next movement can be a new visit.

Those two minutes counted from when somebody was last *said*. A new state says the same visit once more. In Detection,
where a watching Eye goes when it wakes, that opens no event. It started the two minutes again all the same. So a second
visit could go unwritten for just under four minutes.

Now the two minutes count from when somebody was last **written down**. With the radar out and nothing going wrong, an
Eye that watches opens its events at the very same readings as one in Fault.

The old code didn't. With nothing answering it, the two differed on 8 of 200 made-up hours. With a board answering every
event, the watching Eye was behind at some moment on 181 of them, with 5,335 events against 5,674. The board is the
siren's board, which isn't connected yet.

With the radar out, a watching Eye never writes down fewer visits than before, but it can now be somebody else who is left out.
Say somebody moves at 0 and 110 seconds, a second person passes at 125 and a third at 231, less than two minutes later.
The old code wrote the first and third; now the first and second are written, as in Fault. Nothing is kept of the third:
no event, and in the same state no line in the log. That can happen for just under two minutes after the last visit
written down, where on the old code it was just under four.

The rule still allows 30 events an hour at most with the radar out. A fresh look, where the Eye starts over on who is in
view, and going into Fault can add to that.

## Somebody in the check after a fault

After a fault the Eye checks its parts, in a state called Boot, for five seconds at most by default. Somebody new who
came and went in those seconds had no event. Now they have one. It waits, and by itself it wakes, turns, lights and
sounds nothing.

Somebody who comes then and stays has two events, one from the check and one from watching. The second one *drives*,
which means the Eye acts on it. Somebody already written down in Fault gets no extra one in the check. When the service
first starts, no sensor is read until that check ends, so nobody is noticed there.

## The idea to keep

When you count from the last time something happened, ask which of those times left a record. Here a visit was said
again, nothing was written, and the clock started over anyway.

The made-up nights had compared new code with old many times. They had never compared the Eye with itself in another
state, and that is the comparison that shows this.

## What holds it

`WatchingAndFaultTests` plays two hundred made-up hours with the motion sensor alone, once watching and once in Fault.
In two hundred more the camera fails every few minutes and mends. There the two don't keep to the same readings. But at
each event of the one in Fault, the other opens one too, or opened one less than two minutes before. `VisitInBootTests`
holds the event in the check. No model was called and no eval measured this fix.

## For the framework

Nothing to move.

## What to read

[The device service's page](../projects/Nagwag.Devices.Service.md) tells how the visit's number and the ledger of events
work, in its parts 15 and 16.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
