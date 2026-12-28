# NFX7, a red test, a missing line and an empty setting (26 December 2026)

![NFX7 at a glance: a setting that holds nothing and stops the start, while an empty bench switch is only off, only GPIO2 to 27 usable, a log whose missing line proves nothing until the log is shown to be whole, a log nobody reads that drops lines while the Eye keeps watching, and four tests that lost a race while the code was right](diagrams/NFX7-a-red-test-a-missing-line-and-an-empty-setting.svg)

NFX7 is a batch of small fixes. Most of them are about the same trap: something is missing, late or empty, and it gets
read as an answer. For whoever runs the Eye, four things change. A setting that holds nothing now stops the start and is
named. A sensor's pin that can't be used is refused. The Eye keeps watching when nobody reads its log. And by the bench's
rules a run no longer passes just because its log says nothing bad.

The rest is in the tests. Four of them could go red though the code was right, and the test programs share a helper that
had a fault of its own. The batch works on three skills of the [goal](../GOAL.md): reliability (14), observability (17),
and testing and shipping (18).

The tests have run on Linux, in GitHub's check. **None of this has run on the Pi.**

## A setting that holds nothing

Say you want a setting back at its default, and you write this in the Eye's settings file:

```json
{ "Composition": { "Presence": null } }
```

`Composition:Presence` chooses whether the radar and the motion sensor are the real ones or their **pretend twins**, the
stand-ins we test with. `null` is JSON's word for "nothing here". You'd expect the default, or an error. You'd get
neither.

.NET fills a C# number or a choice, and neither of those can be empty. So it puts in the type's own zero. For a number
that's 0, and for a choice it's the first one on the list. Until .NET 10 a null like this in a JSON file stopped with an
error. Since then it goes through without a word, as
[Microsoft's page on the change](https://learn.microsoft.com/dotnet/core/compatibility/extensions/10.0/configuration-null-values-preserved)
says.

The first choice on our list is `Pretend`. Settings also come from several places, and the last one wins. So a null in
a later place would have taken out a `Real` that an earlier one had set. The Eye would have watched with pretend
sensors, and those see nobody. The start's line in the log does list which parts are pretend. But nothing would have
told you that an empty setting had put them there.

Now the device service, the program on the Eye, looks through its own settings before it builds anything. A null stops
the start, and so does an empty `{}`. The message gives the setting's whole name and says what to do: give it a value, or
leave it out for its default. Leaving a setting out works as before. An empty text, `""`, is something somebody wrote, so
each setting's own check still judges it. .NET's own settings, such as `Logging`, are left alone. So is one bench switch,
which the next part tells.

`NullSettingGuardTests` holds this. It finds every setting through the types that read them, and tries a null in each
but that switch. So a new group of settings is tried by itself, and its test stays red until the guard knows the group.

The review found a null that still got past the first version of the check. That version skipped a setting's own null
when something was written beneath it, and in the settings the program ships with, every group has something beneath it.
With a stray key beneath it, a null could even put the pretend sensors back over a `Real`. The test missed it because it
tried the null on its own. The check now refuses a setting's own null, whatever is beneath it. So test a guard over the
real settings file, not only over an empty one.

This is called **failing fast**. A program that can't be sure what you asked for stops at the start. That's when
somebody is looking, and not in the middle of the night.

## The one setting a null doesn't stop

That switch is `Bench:PicturesInWatching`. It lets a caller take a picture while the Eye is only watching.
[Decision record 0017](../adr/0017-the-camera-keeps-its-own-operating-state.md) says that a bench switch that is missing
or can't be read is off. A null can't be read. So here it doesn't stop the start. It leaves the switch off, and the
start's log and the Eye's health say why.

So a null gets two different answers. In most settings nobody can know what you meant, so the Eye stops and says so. For
this switch one answer is safe whatever you meant, and that's off. That is called **failing safe**. The tests hold both
halves: a null in this switch is off, and a null in any other setting still stops the start.

## Only GPIO2 to 27

The pins of the radar and the motion sensor are settings too. Any number from zero up used to be let through as a pin,
0, 1 and 40 too.

Pins 0 and 1 are never ours. Raspberry Pi keeps them for the memory chip of a HAT, a board that sits on the Pi's header.
[Its design guide](https://github.com/raspberrypi/hats/blob/master/designguide.md) allows that chip and its pull-up
resistors there, and nothing else. The Pi also looks for the chip on both pins at every start. So a sensor wired there
would meet the Pi's own signals before our program had even begun. The numbers above 27 aren't on the header at all.

One small type, `UsablePins`, now holds the rule. The check of the settings asks it, and so do the code that hands out
the real pins and its pretend twin. So the three can't drift apart. Its tests were written first, and 33 of them were
red before the change.

This fix also meets the one for empty settings. A null in the motion sensor's pin would have become pin 0, and the old
check let 0 through.

What the software still can't see is where the wire really is. If you set pin 22 and the wire is on 23, the check passes.

## When a log counts

Some bench cases pass because a line is **not** in the log, such as "no fault was written". That's only worth something
if the log would have shown it.

A log can lose lines. The Pi's own log, journald, drops them when one service writes too many at once: by default more
than [10,000 in 30 seconds](https://www.freedesktop.org/software/systemd/man/latest/journald.conf.html). So
[a page beside the bench skill](../../.claude/skills/test-on-the-bench/when-a-log-counts.md) now says how to show that a
log is whole. The start's own line must be there, and so must a later line after the stretch you judge. The lines that
say something was dropped must not be there.

The order of judging matters too. A bad line that's there fails the case, whole log or not. If the log isn't whole, the
case is inconclusive, which means it says nothing either way. Only in a whole log may a missing line help a case pass.

You'll meet the same thing with an AI agent. A test may pass because the agent's record shows no forbidden call. That
counts only if the record is complete. No sign of a fault isn't a sign of no fault.

## A log nobody reads

The Eye's own service can lose lines too, and now it does so on purpose. It hands its log lines to a queue, and one thread
writes them out. If nobody reads the other end, that thread gets stuck and the queue fills up. It holds 2,500 lines,
and a setting can make it shorter, never longer. By default .NET then makes whoever writes the next line
[wait for room](https://learn.microsoft.com/dotnet/api/microsoft.extensions.logging.console.consoleloggerqueuefullmode).
So a stuck window or a slow reader could have held up a request, or the loop that reads the sensors.

Now a full queue drops the line, and the work goes on. A watcher that misses a log line is better than one that stops
watching. .NET counts what it dropped and says so, but only once a later line gets through. A log with that count in it
isn't whole, by the rule above. The choice sits in the code, where no setting can change it.

`LogNobodyReadsTests` starts the service as a real program and reads nothing it writes. Then it sends 3,000 requests,
and every one must still be answered. A stop must still end the program too.

A run that fails now ends too. .NET writes a crash's last words straight to the output, past the queue, so a crash that
nobody read hung the program, alive to look at and watching nothing. Now the Eye's own stop runs whole first, then the
last words get two seconds, and then the program ends with a failing code.

`LogNobodyReadsTests` holds that, and it taught us something. It passed on Windows and went red on Linux, in GitHub's
check, though the Eye's stop had run whole. On Linux .NET writes both outputs under one lock. So while the errors were
stuck, the pretend sensor's "I finished" line to the plain output was stuck too. The sensor now signs a file. A test's
sign mustn't travel through the thing the test has blocked, and Windows alone didn't show that.

## Four tests that lost a race

A **race** is a fault that shows only when two things happen in one particular order. All four were in the tests, and
the code was right each time.

**A sign that came too early.** During a bench run a small sampler reads the Pi's temperature, and once a minute its
memory straight after. The test took the temperature as the sign that the whole reading was over, and moved its clock on.
Once in 14 runs the memory of second 60 was then read at second 65. Now the test waits for the last line about the
memory.

**No sign at all.** Another test lets a late call end, and then checks that the bench runner has stopped counting it. In
between it waited a tenth of a second and hoped. Now it waits for something the runner does only after the count. That is
letting go of the call's **token**, the thing that tells a call to stop.

**Somebody still in the room.** A third test clears an alert, and expects to find the Eye in Recovery, the state that
follows. But its pretend sensors still saw somebody. So half a second later the Eye went on to Detection, and a slow look
found that instead. Now nobody is in the room before the alert is cleared, and Recovery lasts about three seconds. That's
more room, not endless room.

All three were proved the same way. A delay was planted in the gap, and the test went red every time. That was 10 out of
10 for the first two, and 5 out of 5 for the third. With the mend and the same delay, each was green just as often. The
fourth race took longer to understand.

## The clock that ran ahead

On 26 December a test went red on GitHub, on a pull request that had changed only pages. The test starts a whole pretend
Eye and raises an alert. Then it moves the Eye's clock on by an hour, to see that the alert stays on. It moves the clock
half a second at a time. After each half second it waits until the Eye has read its sensors again.

**The first guess was wrong.** The part of the Eye that reads the sensors sets its own timer. Perhaps, on a slow machine,
it set that timer too late and missed a tick. It's a good story, and it fits. So it was tried: the timer was made 400
milliseconds late on purpose. The test still passed. So that wasn't it.

The real cause was a different wait. Every 30 seconds by default the Eye asks its parts if they're well, and gives each
check five seconds. But they're five seconds **of the test's clock**, and that clock moves as fast as the test can push
it. Ten pushes are enough. On a busy machine all ten can be over before the check has had its turn on the processor.

![The clock that ran ahead: the Eye asks its sensors whether they are well, the test moves the clock by half a second at a time and each time the Eye gets a reading, until five seconds have passed; now the check counts as late, so the Eye asks the sensors nothing, while the test waits for a reading with its clock standing still](diagrams/NFX7-the-clock-that-ran-ahead.svg)

The Eye then did what it should. While a check is late it asks that sensor nothing. So for that half second there was no
reading. The test wouldn't move the clock before it got one, and the Eye wouldn't read again before the clock moved. Each
waited for the other until the test's 30 seconds ran out.

To prove it, a health check was made to take 20 milliseconds of real time. That alone brought the failure back. A late
check doesn't always end this way, though. One run with the old wait had 36 of them and still passed.

The engineer also ran the old test and the mended one under load, six runs at once on two processor cores. Every pretend
Eye listens on the same port, its door on the computer, so six at once would have got in each other's way. In a trial copy
of the code each run was given a port of its own. With the old wait all six runs failed, each in this same standstill.
With the mend, 1,020 rounds passed. Done a second time, 5 of 6 runs failed with the old wait, and 360 rounds passed with
the new one.

**Can it happen to a real Eye?** Not this way. Its clock can't run ahead of the machine, and it doesn't stand still
waiting for anybody. If a check really does take more than five seconds, the Eye leaves that sensor alone until the check
comes back. It then trusts its readings again once a later check has answered. The engineer also started the real service
350 times on a real clock, 50 times at rest and 300 under load. Those under load had ports of their own again. It noticed
the person every time. That trial isn't kept in the repository, and neither are the runs under load, so those numbers
are as reported.

**What holds it now.** `DeadlineClock` is a clock for tests that knows which deadlines are still open on it. After each
push the test waits for the reading, and also until no health check is still open. The tests of a failed camera's trials
moved their clock in the same way, so they got the same mend. In both places a test called
`ACheckSlowerThanManyTicks_IsWaitedFor` makes a check slow on purpose. The
[rules for tests with a clock](../../.claude/rules/tests-clocks.md) say it too.

**What isn't mended.** Two helpers in the service's own tests, `ControllerRig` and `CameraScenario`, still move their
clock half a second and then wait a fixed 5 milliseconds. With a read made to take 100 milliseconds, 57 of 360 tests
failed, the engineer reports. Without it all 360 passed. `DeadlineClock` doesn't fit there as it is, because it knows a
deadline only by its length. So this gets a fix of its own.

## The stop key that was heard twice

One more race wasn't in a test, but in a helper that our test programs share. It never touched the real Eye. If you
pressed Ctrl+C just as such a program was closing, the program could crash. The key was heard twice: by the program's
own listener, `PersonsStop`, and by the pretend Eye's **host**, the part that starts and stops it. .NET
[asks the last listener first](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Private.CoreLib/src/System/Runtime/InteropServices/PosixSignalRegistration.Windows.cs),
and the Eye always started after the program's own. So it could break off before the program knew
that somebody had asked. And the key could reach the program's listener after that had been let go.

Those were two crashes, and the first mend took away only one, the engineer reports. Planting the same delay again
showed the other. Now the Eye's host hears no key, and a key that comes too late breaks nothing. `PretendEyeTests` and
`PersonsStopTests` hold that.

## The lesson to keep

**Try to break your own explanation.** The first guess was sensible, and a fix for it could have gone in the same day. The
test fails so rarely that it would have looked mended. What saved us was asking one question before fixing anything: if
this is the cause, can I make it fail at will? The answer was no, so the guess went.

Scientists call that trying to falsify an idea. It matters more once an AI agent writes the fixes, since an agent can
always tell you a good story about a red test. Don't ask it for a better story. Ask it to make the test fail on purpose,
and then to make it pass with the same fault still planted.

**Then try to break your own mend.** Plant the same fault once more when you think you're done. That's how the stop key's
second crash was found.

It also matters which way a test is wrong. The agent learns from the tests whether its work is good. A test that goes red
by chance teaches it to mend code that was never broken.

## What was measured

No model was called, and no eval measured this batch. The proof is told in the parts above. It's the planted delays,
and the 33 red tests for the pins. It's also a null tried in every setting the service has, the bench's switch too, and
3,000 requests to a service whose log nobody reads.

## For the framework

Two things here could serve any product on the framework. `DeadlineClock`, in `tests/Nagwag.Testing/Clocks/`, knows
nothing of the Eye, and any test that moves the clock of a whole program can use it. `NullSettingGuard`, in
`src/Nagwag.Devices.Service/Guards/`, takes the settings and the names of the sections to look through. Any program with
typed settings has the same trap. Nothing has been moved.

## What to read

[The rules for tests with a clock](../../.claude/rules/tests-clocks.md) are short, and hold what these races taught.
[The motors' tests wait on the loop](NCL9-the-motors-tests-wait-on-the-loop.md) tells of the same kind of race, and why
12,000 green runs didn't find it. [The pins](../../hardware/eye/electronics/pins.md) shows what each one is used for. The
fix's record is its [issue](https://github.com/bosbevk/louis-planning/issues/348).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
