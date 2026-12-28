# NFX15, an Eye that can note nobody doesn't say it is well

![NFX15 at a glance: the Eye says it is waiting while neither sensor's word counts, only what it says changes, a read that gives nothing counts as a failed one, and one broken sensor doesn't cost the other's reading](diagrams/NFX15-an-eye-that-can-note-nobody-doesnt-say-it-is-well.svg)

The Eye could be unable to notice anybody while its health page said it was ready. Now it says it is waiting. It
hasn't run on the real Eye.

This part works on four skills of the [goal](../GOAL.md): state (9), reliability (14), observability (17), and testing
and shipping (18).

## What was wrong

The Eye notices people with two sensors, the radar and the motion sensor. A part's health check is how the Eye asks it
whether it's all right. When the sensors' check failed, or reading them kept failing, nothing they said was believed, or
nothing came at all. Whoever walked past then wasn't written down.

That much is as it should be, since a sensor nobody can see has nothing to say. The fault was the page. It went by each
part's last good answer, so it said ready.

## What it says now

The Eye says ready only while at least one of those two sensors is ok and seen in every way it is watched. When neither
is, it says waiting, and .NET's health check says degraded. As soon as one sensor is back, it says ready again. A device
that has lost something it needs still says lost.

With one sensor broken and the other working, it stays ready and writes people down.

**Only what it says changed.** Its state, its events, its light and its head are all as they were.

## Why the controller doesn't hear it

The controller is the part of the Eye that moves it between its states, such as Watching and Fault. It could easily have
been given the new answer too, and that would have been a trap.

When the Eye leaves a Fault it goes through Boot, and Boot takes anything but ready straight back to Fault. Say the
speaker broke, so the Eye went to Fault, and meanwhile the sensors couldn't be seen. The speaker comes back, the Eye
hears "waiting", and it never watches again. So the controller goes on hearing what the parts themselves answered.

## A lost read counts now

The Eye reads both sensors twice a second by default. A read that hits one sensor's fault gives neither sensor's half.
A read that answers too late gives nothing either. Neither used to count as a failed read, so this could go on while the
page said ready. Now both count, and three in a row mean the sensors aren't being read.

The log stays quiet about it until that third one, since a fault already has its own line, and a read that missed its
deadline always has one too.

That leaves a promise to keep: a broken sensor must not take the other one's reading with it, over and over. The real
driver already throws a sensor's fault only once, as it begins, and answers after that. Nothing said a driver had to.
Now the sensors' contract says it, and one shared check holds every driver it runs on to it. A *contract* is what any
driver of a part promises the rest of the Eye.

## What it doesn't do

- Whoever passed while the Eye couldn't notice is still lost.
- No siren's board is connected, so you only see "waiting" when you look at the page. Nobody is told.
- The health check runs every 30 seconds unless set shorter, so a failing one can take that long to show.
- If the check keeps failing and coming back, one person who stays can be written down again every few minutes. That
  comes from the last fix, [NFX14](NFX14-an-eye-with-a-broken-radar-goes-on-noticing-people.md), with or without this
  one.

## The ideas to keep

- Running and able to do the job are two different questions. Kubernetes calls them *liveness* and
  [*readiness*](https://kubernetes.io/docs/concepts/workloads/pods/probes/). An Eye with no sensor to go by is alive and
  not ready. A health signal is only *honest* when it answers the second one.
- What a system says of itself and what steers it can be kept apart. Here one is for you and the other for the
  controller.
- A test with a pretend clock can cheat by accident. The clock can jump ahead while a read is still going, so the read
  looks late, and a sensor seems to have failed when nobody broke it. When the pretend read was made 50 ms slow, 7 of 18
  old tests failed. Now they wait for each read before the clock moves.

## What holds it

No model was called and no eval measured this part. `PresenceFaultContract` holds that a broken sensor costs one read at
most. `SamplingFailureTests` and `OverdueSampleTests` hold that a fault and a late read count, and what gets logged.
`SaidReadinessTests` holds when the register, the part that keeps every part's health, says waiting.

`SaysItCantNoticeTests` plays it through the whole service, the way out of Fault too. `OneSensorBrokenTests` holds that
with one sensor broken the Eye stays ready and writes people down. `FlappingCheckTests` holds what a check that comes
and goes does, the extra notes included.

## For the framework

Nothing to move.

## What to read

[The device service's page](../projects/Nagwag.Devices.Service.md) tells how the Eye works out what it says, in its part
12, and how it reads its sensors, in its part 16.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
