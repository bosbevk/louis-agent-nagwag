# NFX13, the camera's tests end only their own child (27 December 2026)

![NFX13 at a glance: the pretend child tells no exit code while it still runs, a test catches an adapter that doesn't wait for the end, and a program is ended only when its number, its name and its start all fit](diagrams/NFX13-only-their-own-child.svg)

NFX13 is a small fix to the camera's tests. Two of their helpers were more trusting than the real world, and now neither
is. Reading the code turned both up, and neither had been seen to go wrong. It works on two skills of the
[goal](../GOAL.md): reliability (14), and testing and shipping (18).

To take a picture, the camera's driver starts another program, `rpicam-still`, and waits for it to finish. A program
started like that is called a child. The tests can't use the real one on a PC, so they have two stand-ins. One is a
pretend child, which a test plays by hand in memory. The other is a small real program, `ScriptedRpicamStill`, which
plays whatever part the test names.

## The pretend child was kinder than the real one

When a child ends, it leaves a number behind, its exit code, and 0 means all went well. A real process won't tell you
that number while it still runs. .NET
[throws an error](https://learn.microsoft.com/dotnet/api/system.diagnostics.process.exitcode) if you ask.

The pretend child didn't. Asked while it was still running, it answered 0. So imagine the adapter, the piece of the
driver that runs the child, forgetting to wait for the end. It would read the code too early, hear "all well", and pass
every test. On the real camera it would get an error instead.

Now the pretend child refuses too. One new test has it write a whole picture, close what it writes to, and keep running.
The capture must still be waiting. Then the child ends with a failure, and the capture must say that it failed. To prove
the test sees the mistake, the mistake was put into the adapter on purpose. Of the 216 tests of that part, only the new one
caught it.

The idea to keep is that a fake must be as strict as the real thing. A fake that forgives more than the real one hides
exactly the mistakes you wrote the test to find.

## Check who it is before you end it

The other weak spot is in the integration tests, the ones that start the small real program. It writes down its process
number as it starts. After each test, any child still running is ended, along with whatever it started.

The tests looked a child up by that number alone. But a system can give a number out again once its owner has ended. So
in theory a test could have ended somebody else's program.

Now the number isn't enough. The program must have the stand-in's name. It must also have started after the test began,
and no later than the number was written down. A second of slack allows for coarse clocks. If anything doesn't fit, or
the system won't say, the program is left alone.

The name alone wouldn't do, because another run of the tests has a stand-in of the same name. The start time tells them
apart. The tests also open a handle to the process before they look, which on Windows keeps its number from being
reused.

One more test got honest along the way. It calls a capture off and then checks that no child is running. It now checks
first that it could see the child while it ran. Otherwise "I see none" would say nothing.

## What holds it

No model was called and no eval measured this fix. `FakeStillChildTests` holds that the pretend child keeps its exit
code to itself until it ends, and that the adapter waits for it. In `RpicamCameraHardwareTests`, one test tries names and
start times that fit and that don't. Another starts real programs that don't fit, and holds that they are passed over.

**What isn't covered.** The code handles a process that the system refuses to tell about, but no test has such a process.
One test asks about an empty one, with nothing behind it, and that is as close as it gets.

## For the framework

Nothing to move.

## What to read

[The drivers' page](../projects/Nagwag.Devices.Drivers.md) tells how the camera's driver runs its child. The fix's
record is its [issue](https://github.com/bosbevk/louis-planning/issues/394).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
