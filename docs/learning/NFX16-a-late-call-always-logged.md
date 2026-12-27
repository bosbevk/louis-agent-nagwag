# NFX16, a late call always has its line in the log

![NFX16 at a glance: a deadline is two timers that can fire in either order, a driver that stopped at once left no line, lateness is now judged once for the caller and the log, and the tests fire the two timers by hand](diagrams/NFX16-a-late-call-always-logged.svg)

The Eye gives its calls to a part's driver a deadline, and a call that misses it should leave a line in the log. Now and
then one didn't. The caller heard "timed out", and the log said nothing.

This fix works on three skills of the [goal](../GOAL.md): reliability (14), observability (17), and testing and shipping
(18).

## Two timers, and either can be first

A deadline is two timers, set for the same time. One tells the driver to stop. The other lets the caller go. Either can
fire first.

Suppose the driver's timer came first and the driver stopped at once. The call was then over before the wait for it saw
the deadline. The caller was still told that it timed out. The log went by the wait, so it saw nothing late. In a probe
on the real clock this happened in 4 of 400 calls, and after the fix in none.

## Judged once

Whether a call was late is now judged in one place, once, as the wait for it ends. The caller and the log both go by that
answer.

Each missed call leaves two lines, that it missed its deadline and that it ended. You need the second, since the first
says the parts are out of reach until then. A caller who cancelled, and whose driver then stopped, missed no deadline and
leaves no line. If that driver runs on past the deadline, the call has both.

An answer that comes just past the deadline, before the wait has seen it, still counts as in time. It leaves no line.

The idea to keep is that when two things must agree, one should decide and the other should read what it decided.

## What holds it

A real clock picks the order of the two timers itself, and mostly picks the harmless one. So the tests use a clock whose
timers fire only when a test fires them. `CallEndingsTests` plays both orders on it. No model was called and no eval
measured this fix.

## For the framework

`tests/Nagwag.Devices.Service.Tests/Clocks/HandFiredClock.cs` is a test clock whose timers fire only when a test says so.
Nothing in it is Nagwag's own, and any product with two timers to race could use it.

## What to read

[The device service's page](../projects/Nagwag.Devices.Service.md) tells what happens to a call that runs past its
deadline.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
