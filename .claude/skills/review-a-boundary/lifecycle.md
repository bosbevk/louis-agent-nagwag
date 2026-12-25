# What a change leaves behind

Detail for [`/review-a-boundary`](SKILL.md), step 4. Read it before you look at what a change leaves behind.

**A cut, a restart, a silence.** Ask what each of these leaves: a power cut in the middle of a write, a restart, a dead
or silent model, a board that hangs, and a first run cut off half way. Ask too whether a part's health ages when its
background loop stops: a reading nobody refreshes must go stale, never stay healthy. Records [0009][n0009] and
[0012][n0012] say what must hold: an event saved before it is answered and finished after a restart, a service that
hangs ended and started again. "In doubt the siren sounds again" is a guard, and a doubt left silent weakens it. A guard
that holds on a clean board and fails after a power cut is a finding.

**A fault, a watchdog, a script.** Ask of each fault whether it clears on evidence or only on a timer, and what if the
stop arrives in the middle of it. For a watchdog ask three things: what shows it can see, what stops the thing it
watches when the watchdog is gone, and how long that takes when the thing is slow to stop. For every way a script can
end, name what runs its clean-up. For each way a call can fail, name who remembers it. A failure only the register
heard is undone by the next health check.

**A trial that can go back, and a person's press.** For each trial, can a second one start before the first ends, and
what is left to go back to? When a rule names a crash, does it also name a hang? Follow a person's press through every
state in between, and a step back to an older version. Can a program answer a yes by itself, with nobody there?

**Data kept for days.** Ask what deletes it, and whether a setting back at its default or a wrong clock does. Ask too
whether an open copy reaches the disk through swap, a log or a crash copy.

**A guard that is taken out later.** When a guard goes once a test or a run has passed, ask whether that run uses the
very part the guard protects, and shows the thing it guards against. A run on a pretend part shows neither. Ask too
whether a review still follows the commit that takes the guard out.

**A program put together anew.** When a later part builds the program in another way, ask which guards its builder brings
back as a setting, or in another order.

**A part that may now fail alone.** When one part may fail while the rest runs on, ask what still says that it works: a
page, a health reply, a light, the last line in a window or a log.

**A change of pace.** When a loop, a read or a retry runs faster or slower, ask of each fault: how often can this happen
in a minute, what does each time cost the other parts, and which faults were found only because of the old pace? NFX8
read a sensor's line five times as often. A loose wire's brief touches then kept it from ever being called stuck, and
most single failed reads were over before anybody asked.

[n0009]: ../../../docs/adr/0009-an-event-is-written-down-before-it-is-answered.md
[n0012]: ../../../docs/adr/0012-the-sirens-board-restarts-itself-in-three-layers.md
