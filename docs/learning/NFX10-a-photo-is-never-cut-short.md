# NFX10, a photo is never cut short (26 December 2026)

![NFX10 at a glance: the parts stop side by side with the lights held dark first, a photo runs to its end even when its caller leaves, the Eye looks for another camera program before it starts one, the camera's program has a session of its own, each deadline is checked at the start, and none of it has run on the Pi yet](diagrams/NFX10-a-photo-is-never-cut-short.svg)

The Eye takes each photo by starting a small program of Raspberry Pi's, `rpicam-still`. NFX10 is a fix that stops our
program from killing that one halfway. It works on two skills of the [goal](../GOAL.md): reliability (14), and testing
and shipping (18).

## A camera that only a restart brought back

On the bench the camera hung, and only a restart of the Pi freed it. The likely cause is a camera program killed in its
first second, while it is still opening the camera. The kernel then waits for something that will never come.

That is likely and not proved. It comes from reading the kernel's source beside what the Pi showed, and nobody has
repeated it to make sure. It was also seen with the program that keeps the camera open for many pictures, `rpicam-vid`. That
the single-photo program can hang the same way hasn't been shown.

Still, our service could do exactly the dangerous thing. When whoever asked for a photo gave up, the driver killed the
program at once, however young it was. A kill that may cost a restart of the Pi is a poor way to say "never mind".

So the rule is now: let the program end by itself, and kill it only when its own time is up.

## The stop gets room first

The first commit makes room for that rule. A photo that nobody cuts short may take up to 9 seconds: 7 for the photo, and
2 to end a stuck one. The service used to stop its parts one after another, all within 10 seconds. A slow photo would
have left the presence sensor about one second, and the log would have blamed the sensor.

Now the stop holds the lights dark first, and waits at most 2 seconds for that. Then every part stops at the same moment,
each on a thread of its own, and each has all the time that is left. This is called a *bulkhead*, after the walls in a
ship that keep one leak in one room. One part's trouble can't use up another's time.

We could have made the one deadline longer instead. But that number grows with every new part, and somebody at the Eye
waits longer. We could also have stopped the sensor before the camera. A sensor that hangs would then take the camera's
turn.

The same commit makes a closed window, or a lost SSH line, stop the service as Ctrl+C does. Before, the service just
died there. This isn't a protection, and nothing may lean on it: a power cut says goodbye to nobody.

## Whose cancel ends the work

The second commit is the fix itself. A *cancel* is the caller saying it no longer wants the answer. It used to end two
things at once: the waiting, and the work. Now it ends only the answer.

The program runs on until it ends by itself or its own 7 seconds are over. The caller still gets no picture, and hears
that once the program is gone. Until then the camera is busy. A photo that hangs or ends badly keeps its own reason, so a
broken camera never hides behind "cancelled".

That is the idea to keep. A piece of work can have its own end, apart from the person waiting for it. Ask who may stop
it, and what stopping it costs.

We could have killed it 3 seconds after the caller left. But a healthy photo on the bench took
[1.7 to 4.1 seconds](../../hardware/eye/bench/2026-12-24-camera-pir-radar/twin-differences.md), so a slow good one would
still die. We could have asked it to stop with a signal. The photo program only listens for that with an extra option,
and without it the signal is a kill.

A usual photo on a warm camera now has 7 seconds, as the first one does, where it had 5. Too short may kill a healthy
photo, while too long costs 2 seconds more, and only when a photo hangs.

The review found two ways the early kill could still come back. A setting could give a photo as little as 2 seconds,
so the code now refuses anything under 4 seconds beyond the time the camera takes to settle or to find focus. And a
failure nobody foresaw while the photo was read still killed the program at once. Now that program, too, runs to its
own end or its own time first.

## Never two camera programs

The third commit is about programs that our service didn't start, or has forgotten. Suppose the service crashed and you
started it again. It knows nothing of the photo program that may still be running.

So before every photo the Eye now looks at the list of programs for a camera program, whoever started it. If one runs, or
if the list can't be read, it starts nothing. This is a *precondition check*: look first, instead of trying and reading
the error. Trying would put a second program beside one that may be stuck.

A service started again right after a crash would find the last photo's program, which is about to finish. So the first
look waits up to 5 seconds, looking again every quarter of a second. Every later look answers at once.

The photo program also runs in a *session* of its own. In Linux, a terminal's programs belong to a session, and Ctrl+C or
a closing window signals them. So the Ctrl+C that asks our service to stop in good order also reached the camera's
program, which just ended. In its own session it hears neither.

## A deadline longer than what waits under it

A deadline is only fair if the work under it can finish in time. A healthy camera under a short deadline gets marked
broken. So the service works it out at the start, and refuses to run if a number doesn't fit.

The start's deadline is now 15 seconds, because it may hold 5 of waiting, 7 of photo and 2 of clean-up. The stop's must
be longer than the slowest photo plus 2. This is *failing fast* again, as in [NFX8](NFX8-the-motion-sensor-read-often-enough.md):
you learn of the bad number at your desk.

## How it was tested

The tests use pretend camera hardware, a clock they move by hand, and a small stand-in that is a real program. They move
the clock to 7 seconds without waiting for them, and see exactly when the kill comes.

Mistakes were also put back on purpose, to see that the tests notice. In the first commit there were ten, such as
stopping the parts one after another again, or waiting for the lights without a limit. A test caught each of them.

Some things only Linux can show, such as a closed window's signal and a program's session. Your PC runs Windows, where
those tests are skipped, so they were run in Linux inside Docker.

## What only the real camera can show

**Nothing of this fix has run on the real camera.** The tests prove what our code does, not what the camera does.

On the Pi it still has to be seen that Ctrl+C and a closed window leave no camera program behind. So does starting again
after a `kill -9` in the middle of a photo. Nobody has timed the look for programs there, or seen it find another user's.

Nor do we know that 7 seconds is enough for every healthy photo, or 5 for every left-over one. They rest on a small
number of photos.

## What didn't work

Killing on a cancel looks tidy: nobody wants the picture, so end the work. With this camera that tidiness could cost a
restart of the Pi.

One test of the first commit also failed now and then, though the code was right. The stops run on threads of their own
now, so the test's clock could run ahead of them. It waits a short real moment there, which can only give a false alarm,
never a false pass.

## For the framework

Nothing to move.

## What to read

[The drivers' page](../projects/Nagwag.Devices.Drivers.md) tells how a photo's program is run and ended, and how the look
before it works. [The service's page](../projects/Nagwag.Devices.Service.md) has the stop and the three deadlines.
[Set the camera's settings on the bench](../guides/set-the-camera-on-the-bench.md) has the numbers you can change, and
[decision record 0004](../adr/0004-a-devices-limits-live-in-the-device.md) says why a device bounds every call itself.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
