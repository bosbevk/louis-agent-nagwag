# NFX20, a start that is late or breaks doesn't leave the Eye down

![NFX20 at a glance: each part's driver proves itself in a compartment of its own, the start goes on without one that is late or broken, a camera may try again, and lights and sensors stay held until the program stops](diagrams/NFX20-a-start-that-breaks-goes-on.svg)

An Eye that hangs outside has nobody to restart it. Yet two kinds of bad start counted on somebody doing that. A camera
whose first photo came too late stayed down until the program was started again. And one part that broke in a way nobody
foresaw ended the whole start, with nothing to start it again. Now the Eye starts anyway. It hasn't run on the real Eye.

It works on three skills of the [goal](../GOAL.md): state (9), reliability (14), and testing and shipping (18).

## One compartment for each part

A *driver* is the code that runs a part. At the start, some drivers must first prove that their parts work. These are
the camera's, the infrared lights', the presence sensors' and the head motors'. They do it side by side, each within a
deadline, 17 seconds unless set.

One part's trouble must end with that part. So each driver proves itself in a compartment of its own, like the
bulkheads of a ship. One that hangs or breaks can't sink the start. The start goes on without it, and its trouble
gets one line in the log. Asking the program to stop still ends the start, even if a driver breaks just as you ask.

## Why only the camera tries again

A camera that was late or broke is down, and says so. After a rest it takes one trial photo, and a good one brings it
back, because one good photo proves it. The late photo itself counts for nothing. No trial is taken while that photo
still runs, nor before the watch over the camera's heat has looked once.

Lights, the radar and the motion sensor are stricter. Nobody can tell how far a broken or late proof came, so nothing
they say later counts, not even "I'm fine". They're *held* until the program stops. The lights stay dark. A broken
sensor is named, and its silence is never read as nobody there. The head's motors, which have only ever turned as
pretend ones, are held the same way.

## What a second chance opened

Letting the camera come back meant two older rules weren't enough.

The driver asked only whether the watch over the heat had started. But a start can be given up while the watch is still
on its first look. A trial could then have come before anybody knew how warm the Pi was. Now it waits for that look.

And each trial that broke in an unforeseen way wrote a warning. A camera that keeps breaking for days would fill the
log. Now it says so once, and again only after a trial has come back.

## What to look at closely

In `StartupQualification`, one question splits the two paths: does this driver owe trials (`IProvesAgain`)? Only the
camera's does. It is told first and marked down second, so a health check that starts after the mark finds a driver that
already knows. And a proof that ends in the very moment its deadline passes is late, not broken.

## What holds it

`LateAndBrokenStartTests` runs the whole service with a camera that is late, a camera that breaks and a presence sensor
that breaks. `StartupQualificationTests` covers the start's own cases, and `WatchAtTheStartTests` the wait for the heat.
`RealLightsStopTests` holds that lights broken halfway stay dark.

## What isn't proved

Nothing of this has run on the real Eye. A radar or motion sensor that is held stays held until somebody restarts the
program, and so do the lights. A camera whose heat watch couldn't start still stays down until a restart too.

The review isn't in yet.

## For the framework

Nothing to move.

## What to read

[The device service's page](../projects/Nagwag.Devices.Service.md) tells the start in its part 1 and the camera's trials
in its part 17.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
