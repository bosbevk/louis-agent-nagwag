# NFX20, a start that is late or breaks doesn't leave the Eye down

![NFX20 at a glance: a camera may try again, the sensors come back once they read well, and lights stay dark until the program stops](diagrams/NFX20-a-start-that-breaks-goes-on.svg)

An Eye that hangs outside has nobody to restart it. Yet two kinds of bad start counted on somebody doing that. A camera
whose first photo came too late stayed down until the program was started again. And one part that broke in a way nobody
foresaw ended the whole start, with nothing to start it again. Now the Eye starts anyway. And one sensor that hung could
blind the other. That is mended here too. None of it has run on the real Eye.

It works on three skills of the [goal](../GOAL.md): state (9), reliability (14), and testing and shipping (18).

## One compartment for each part

A *driver* is the code that runs a part. At the start, some drivers must first prove that their parts work. These are
the camera's, the infrared lights', the presence sensors' and the head motors'. They do it side by side, each within a
deadline, 17 seconds unless set.

One part's trouble must end with that part. So each driver proves itself in a compartment of its own, like the
bulkheads of a ship. One that hangs or breaks can't sink the start. The start goes on without it, and its trouble
gets one line in the log. Asking the program to stop still ends the start, even if a driver breaks just as you ask.

## Who may come back

A camera that was late or broke is down, and says so. After a rest it takes one trial photo, and a good one brings it
back, because one good photo proves it. The late photo itself counts for nothing. No trial is taken while that photo
still runs, nor before the watch over the camera's heat has looked once.

The radar and the motion sensor come back by themselves too. Their health rests on what they really read, so the next
health check that finds them reading well lets them in. Until then they are named as down, and their silence is never
read as nobody there.

Lights are stricter. Nobody can tell how far a broken or late proof came, so nothing they say later counts, not even
"I'm fine". They're *held* until the program stops, and they are made dark at once, not only at the stop. If that goes
wrong, the log says so and the start goes on. Lights whose first reading fails are made dark the same way. The head's
motors, which have only ever turned as pretend ones, are held too.

## One sensor that hangs

Both sensors' lines used to be read by one loop, one after the other. If the motion sensor's line hung, nobody read the
radar's line any more. Once somebody showed up, the radar disagreed with that old reading, and it was soon taken for
broken too. So one hung line could cost the Eye both sensors, at the start or in the middle of a night.

Now each line has a loop of its own. This is the same bulkhead, one level down. And a read of the radar's line that
never ends counts as a lost line, so the Eye says that the radar is down.

## What a second chance opened

Letting the camera come back meant two older rules weren't enough.

The driver asked only whether the watch over the heat had started. But a start can be given up while the watch is still
on its first look. A trial could then have come before anybody knew how warm the Pi was. Now it waits for that look.

And each trial that broke in an unforeseen way wrote a warning. A camera that keeps breaking for days would fill the
log. Now it says so once, and again only after a trial has brought a photo back.

## What to look at closely

In `StartupQualification`, `LeaveOut` has three paths. A camera that owes trials (`IProvesAgain`) is told first and
marked down second. So a health check that starts after the mark finds a driver that already knows. The presence sensors
are only marked down. Everything else is held, so a driver added later is held until somebody decides otherwise. And a
proof that ends in the very moment its deadline passes is late, not broken.

## What holds it

`LateAndBrokenStartTests` runs the whole service after a bad start, and `LeftOutSensorsTests` does it with a sensor line
that hangs. `HangingLineTests` holds that neither line blinds the other. `LeftOutLightsTests` and `RealLightsStopTests`
hold that lights left out are dark. `StartupQualificationTests` covers the start's own cases, and `WatchAtTheStartTests`
the wait for the heat.

## What the review found

The review made six findings, and two of them held up the merge. Sensors that were late stayed out until a restart, and
broken lights had nothing guarding them. While mending the first, the older shared loop turned up too.

Five findings are mended. One is left open on purpose. Lights whose proof broke get no stop of their own. They get only
the inhibit, the order to stay dark, at the start and again at the stop. It takes three faults together to matter, and
only pretend lights exist. It is asked again before the first real lamp is wired in.

## What isn't proved

Nothing of this has run on the real Eye. Of the parts a start leaves out, only the lights and the head's motors stay
held until a restart. A camera whose heat watch couldn't start stays down till then too. So does a motion sensor that
locked itself out after three stuck faults in a day.

## For the framework

Nothing to move.

## What to read

[The device service's page](../projects/Nagwag.Devices.Service.md) tells the start in its part 1 and the camera's trials
in its part 17. [The drivers' page](../projects/Nagwag.Devices.Drivers.md) tells the two line loops.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
