# NFX13, the camera's tests end only their own child (27 December 2026)

![NFX13 at a glance: the pretend child tells no exit code while it still runs, a test catches an adapter that doesn't wait for the end, and a program is ended only when its number, its name and its start all fit](diagrams/NFX13-only-their-own-child.svg)

NFX13 is a small fix to the tests of two things that start another program: the camera, and Piper, which turns a sentence
into speech. A program started like that is called a child. The camera's pretend child was more trusting than the real
world. So was the code that ends a real child left running, in both sets of tests. Now neither is. Reading the code
turned both up, and neither had been seen to go wrong. The fix works on two skills of the [goal](../GOAL.md):
reliability (14), and testing and shipping (18).

To take a picture, the camera's driver starts `rpicam-still` and waits for it to finish. The tests can't use the real one
on a PC, so they have two stand-ins. One is a pretend child, which a test plays by hand in memory. The other is a small
real program, `ScriptedRpicamStill`, which plays whatever part the test names. In Piper's tests it stands in Piper's
place.

## The pretend child was kinder than the real one

When a child ends, it leaves a number behind, its exit code, and 0 means all went well. A real process won't tell you
that number while it still runs. .NET
[throws an error](https://learn.microsoft.com/dotnet/api/system.diagnostics.process.exitcode) if you ask.

The pretend child didn't. Asked while it was still running, it answered 0. So imagine the adapter, the piece of the
driver that runs the child, reading the code a moment before it has waited for the end. It would hear "all well" and
carry on, where the real camera would give it an error.

Now the pretend child refuses too. One new test has it write a whole picture, close what it writes to, and keep running.
The capture must still be waiting. Then the child ends with a failure, and the capture must say that it failed.

To prove the tests see the mistake, it was put into the adapter on purpose. Take the wait out altogether, and two of the
239 tests of that part fail. They are the new one, and one that [NFX10](NFX10-a-photo-is-never-cut-short.md) brought for
a wait that fails. Now keep the wait, but read the code a moment before it. With the pretend child answering 0 as it used
to, only the new one catches that.

The idea to keep is that a fake must be as strict as the real thing. A fake that forgives more than the real one hides
exactly the mistakes you wrote the test to find.

## Check who it is before you end it

The other weak spot is in the integration tests, the ones that start the small real program. It writes down its process
number as it starts. After each test, any child still running is ended.

The camera adapter's tests looked a child up by that number alone, and the others by the number and the name. But a system
can give a number out again once its owner has ended. So in theory a test could have ended somebody else's program.

Now neither the number nor the name is enough. The program must have the stand-in's name. It must also have started after
the test began, and no later than the number was written down. A second of slack allows for coarse clocks. If anything
doesn't fit, or the system won't say, the program is left alone.

The name alone wouldn't do, because another run of the tests has a stand-in of the same name. The start time tells them
apart. The tests also open a handle to the process before they look, which on Windows keeps its number from being
reused.

One more test got honest along the way. It calls a capture off and then checks that no child is running. It now checks
first that it could see the child while it ran. Otherwise "I see none" would say nothing.

## What holds it

No model was called and no eval measured this fix. `FakeStillChildTests` holds that the pretend child keeps its exit
code to itself until it ends, and that the adapter waits for it. `StandInChildrenTests` tries names and start times that
fit and that don't. It, `RpicamCameraHardwareTests` and `PiperProcessTests` also start real programs that don't fit, and
hold that none of them is ended or counted as the test's own.

**What isn't covered.** The code handles a process that the system refuses to tell about, but no test has such a process.
One test asks about an empty one, with nothing behind it, and that is as close as it gets.

## For the framework

Nothing to move.

## What to read

[The drivers' page](../projects/Nagwag.Devices.Drivers.md) tells how the camera's driver runs its child. The fix's
record is its [issue](https://github.com/bosbevk/louis-planning/issues/394).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
