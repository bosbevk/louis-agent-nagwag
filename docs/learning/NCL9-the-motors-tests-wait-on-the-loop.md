# NCL9, the motors' tests wait on the loop

> **Explanation.** Why the motor driver's tests were slow, the races that came with making them fast, and what they
> teach about waiting. **Elsewhere:** how the tests move the clock is in
> [Nagwag.Devices.Drivers](../projects/Nagwag.Devices.Drivers.md).

![NCL9 at a glance: the motors' tests wait for a sign from the loop instead of for a set time, each call listens for its own sign, each new pass waits for the driver to be at rest, and a race is proved by widening its gap](diagrams/NCL9-the-motors-tests-wait-on-the-loop.svg)

The head's driver does its work in a loop, and one round of that loop is a **pass**. Its tests run on a fake clock that
moves only when the test moves it. A **test rig**, the code that sets up the pretend hardware for them, steps that
clock one pass at a time. So the tests should take almost no real time. On your laptop the whole drivers' project took
7 minutes and 48 seconds. It now takes 30 seconds. Then GitHub's check ran the fast tests and went red, which is the
best part of this story and comes further down.

What the driver does to the motors, and when, is as it was. It has six members that only the tests read, four of them
new here. This cleanup works on skill 18, testing and shipping, of the [goal](../GOAL.md).

## Where the time went

After moving the clock, the rig has to let the real code catch up. It did that with short rests: look, rest a
millisecond or a few, look again. Windows doesn't keep that promise. Its timer is coarse, so
[a delay that short lasts about 15 ms](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task.delay).

That was paid once or twice in every pass. A start whose temperature probe never answers takes 140 passes before it
gives up. The 33 tests about what the head notes while it holds still took a minute and a half. On the first fast rig
they took about a third of a second.

## Wait for a sign, not for time

A rest of a set length is a guess about how long the other code needs. Guess long and every run pays for it. Guess
short and the test fails on a busy day, though nothing is wrong. The way out is a **sign**: something the code itself
says once it has done the thing you're waiting for.

The loop already counted the passes it had ended. Now it also says whether the head's start is decided, and which turn
it still has to carry. The rig waits for exactly that. It looks again at once, and only after 20 ms does it rest
between looks. A limit of 10 seconds stays, so that a sign that never comes fails the test loudly.

One kind of check has no sign. "This call hasn't ended yet" is about something not happening, so the test gives a
wrong ending a short real moment to show up. Four of these checks had no such moment of their own, and each now waits
before it looks. Three of them had leaned on the slowness. The fourth, on stopping the head, never did: it looked the
instant the stop began, and had been too weak from the start.

## Whose sign is it?

The first fast rig was fast and wrong. It asked whether *a* turn was in hand, when the question was whether *its* turn
was.

Only one turn runs at a time, and a second aim waits behind the first. When the loop ends the first turn, the driver
lets the second aim in. It does that a moment before the first caller hears that its turn is over. In that moment the
rig looked, saw a turn in hand, and took it for the first one. So it moved the clock on by one pass too many.

![The race: the loop ends the first turn, the driver lets the second aim in and it asks for its turn, the rig sees a turn in hand and moves the clock, and only then does the first caller hear](diagrams/NCL9-the-race.svg)

That happened in about 1 run in 1,300. The old rig had hidden it, because it gave the first caller about 15 ms to hear
before it moved on. Repeating one test thousands of times found it.

The fix is that the rig keeps the sign that belongs to its own call: the end of that very turn. Once that turn has
ended, it moves no clock until its caller has heard, whatever else is in hand.

Two new tests hold that. The first asks for twenty turns, one at a time, and each must end at exactly the time in its
own note. The second holds the race's own order. Its first caller hears late on purpose, with the second turn
already in hand. No pass may go by until that caller has heard.

The second test has two lessons in it. Try a new test against the very mistake you say it catches, and see it go red.
The first test wasn't tried that way until the code review. With the first fast rig's question put back, every test
stayed green, that one too.

And before you say no test can hold an order, ask what the code under test really sees. It looked impossible, because
nothing in the driver can be held in that gap. But the rig sees only the call it is given, so the test makes that call
slow. With the first fast rig put back, it went red 10 times out of 10. On the fixed rig it was green 10 times out
of 10, and 10 more with the machine busy.

## Widen the gap before you count repeats

A **race** is a bug that shows only when two things happen in one particular order. Repeating a test can't tell you much
until you know how rare that order is. At 1 in 1,300, a run of 900 green repeats would come out by luck half the time,
with the bug still there.

So first make the bad order happen every time. A 50 ms delay was put in the gap on purpose and never committed. With
it, the first fast rig went red 10 times out of 10. The fixed rig stayed green 10 times out of 10. That shows the gap
is the cause, and that the fix closes it.

Then count. With the delay gone, the fixed rig ran green 12,000 times. If the bug were still there at 1 in 1,300, that
much luck would be about one chance in 10,000. So the confidence is over 99.9%. The rate itself rests on few failures,
so read it as rough.

Hold on to what that number is about. It's about this one race, on this one computer. It says nothing about any other.

## Did any test lose its teeth?

A faster test that no longer catches anything is worse than a slow one. A **planted mistake** is a bug you put in on
purpose to see a test go red. Seven of them were run on the old rig and on the new one, and each turned a test red on
both.

The list that said which test should catch which was wrong in two rows. Other tests caught those two mistakes, and the
list was corrected. Two more mistakes were planted to check what those two rows were after.

## Then GitHub's check went red

The rig had been through 12,000 green repeats. Both code reviews passed the code, and every run on your laptop was green.
Then GitHub ran them and 2 of 1,163 went red. A second computer, with Windows, failed one more in one of three runs.
The driver was right every time. All the faults were in the test rig.

**A read that was still on its way back.** A test holds a temperature probe's read, then lets it go. Letting go isn't
the same as being back, because the read's thread still has to wake. A machine with fewer processors can be slow to
wake it. The rig ran on, the driver skipped a round because one read was still out, and the rig counted that round.

**A clock that moved during a pass.** A test moved the clock itself, and the pass that this began was still under way.
The rig then asked for one more pass and took the old one's end for the new one's. So it moved the clock before anyone
had looked. A delay planted there gives the message that fits the Windows failure. That computer's own message is still
to come, so take this cause as likely and not yet shown.

**A tick that gets lost.** A **tick** is a timer saying that its period is over. The fake clock drops one if you move it
while it is still giving that one. Nobody has seen this go wrong. It was found by reading the code.

The first two had been there all along, under the 15 ms rests. Making the rig fast uncovered them.

The mend starts with one door to the clock, so moves come one after another. Then comes a rule for the usual way of
letting time pass, one pass at a time. The rig moves the clock only when the loop and the temperature reader both wait
for their next tick. That is what **at rest** means here. If a test holds a probe's read on purpose, the rig doesn't wait
for the reader. To say they're at rest, the loop and the reader keep hold of the wait they were already making.

Two ways of moving the clock don't wait for rest at all. `MoveTheClock` is for a test that holds the loop itself, or lets
it stand still. And when an angle read hangs, `PassWithAReadHungAsync` moves on in steps of 10 ms in the middle of the
pass. Only that read's deadline can end the pass, so waiting for rest would get nowhere.

Each of the three faults was planted. The old rig went red 10 times out of 10, and the mended one stayed green 10 times
out of 10. Five mistakes planted in the new code, and a note written in local time, each turned a test red.

The mend reaches into the driver's own code, so on your yes it had a short extra look of its own, on 24 December. That
look was by reading, with nothing run, and it found no fault in the driver.

Here's the lesson, the way you'd tell it to a friend. A rig that had passed 12,000 repeats was still wrong, because the
machine that broke it was slower in one spot. Repeating a test is waiting for luck. Planting a delay in that spot showed
in seconds what luck hadn't.

## Why this matters when an agent writes the code

An AI agent that changes code learns whether it did well from the tests. Each run is its feedback. Slow tests mean
fewer tries for the same time and money. A test that goes red by chance is worse, because the agent may "fix" code
that was never broken. A test that passes by luck tells it that broken code works.

The same two questions serve an agent that waits on anything. What sign says it happened? And is that sign about my
request, or somebody else's? An agent with two calls out at once has to match each answer to its own call.

## What was measured

All on your laptop, unless it says otherwise.

| What | Before | After |
|---|---|---|
| The drivers' tests | 7 m 48 s, 1,160 tests | 30 s, 1,166 tests |
| `HeadHoldNotesTests`, 33 tests, on the first fast rig | 1 m 30 s | about 0.35 s |

On GitHub's Linux the drivers' tests took 53 s before this cleanup, and 22 s on the run that went red.

On the mended rig they ran whole 27 times with no red. Some runs had nothing else going on, some had 23 processors kept
busy, and some had only 2 processors, or 1. Runs with many processors had missed what a slower spot showed, so the few
were worth having.

No eval measured this part, since no model takes part in it. Nothing ran on a device either.

## What to look at closely

Read `FinishTurnAsync` in `HeadRig` with the race picture beside you. See how it keeps `itsEnd` from the very first
look that finds it, and what it waits for after each pass. Then read
`ATurnWhoseCallerHearsLate_LetsNoPassGoBy_ThoughTheNextIsInHand`, and see how it makes the first caller slow.

Then read `MoveTheClock`, the one door, and `ComesToRestAsync`, the wait that a pass puts in front of it. Ask of each
caller of the door whether it needs that wait.

## For the framework

Nothing has been moved. One small helper could serve any product built on the framework. `CountingCaller`, a private
class in `tests/Nagwag.Devices.Drivers.Tests/Motors/Loop/HeadLoopTests.cs`, counts work sent back to a caller's thread.
A test of any waiting helper could use it. The rule about moving a clock only at rest travels too, but its code is tied
to the head.

## What to read

[Nagwag.Devices.Drivers](../projects/Nagwag.Devices.Drivers.md) tells how the rig moves the clock and what it waits
for. The [tests' rules](../../.claude/rules/tests.md) say the same about waiting in any test here. The write-up of
[the motors' driver](N7.7.1-the-motors-driver-on-fakes.md) tells what these tests protect.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
