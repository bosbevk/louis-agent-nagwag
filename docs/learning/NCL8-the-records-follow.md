# NCL8, the records and pages follow the Eye without infrared

![NCL8 at a glance: seven records and the pages follow the Eye without infrared, and a lone sighting that repeats finds a sensor that died quiet](diagrams/NCL8-the-records-follow.svg)

Nagwag's Eye lost its infrared light and its spotlight, and it gained a way to wake, to find a person and to be changed
by settings. A decision record is the rule that later code is held to, so when the design moved, the records had to
move first. This cleanup does that in three steps: the seven records, then the hardware pages that still spoke of
infrared, then the front page, the architecture pages and the map that still offered a spotlight. It exercises skills
5, 14, 15, 16 and 17 of the [goal](../GOAL.md). The first step wrote the new words into the seven records. The second marked
the infrared pages "not used". The third took the spotlight out of the front page, the architecture pages and the map.
This write-up closes the cleanup.

## What a decision record is for

A decision record says what forced a choice, what was chosen, and what it costs. It is not a description of the code.
It is the rule the code is checked against, which is why a record can say something before any code does it. You will
see that all through the seven records below: where a sentence describes something not built yet, it says so in the
same line.

Changing a record is not like changing code. Code changes by a test that fails first and then passes, and anyone on the
project may propose it in a step. A record changes only on Louis's word, because a rule that later work must follow
should not move by accident. And a changed record keeps its history. It keeps who accepted it, when, and each
amendment with its date, and where a rule was replaced it names the old words, so a later reader can see what was
true when. That is why record 0001 and record 0003 still tell how the spotlight came to have a Raspberry Pi: it is
history, and it stays as written.

## What changed in the seven records

Louis approved the new words of all seven as one set on 21 December 2026, so each record reads the same way about the
same Eye.

Records 0001 and 0003 lose the spotlight, so no device service of ours runs on a spotlight. The Eye's white light is a
proposal and is not built. Record 0003 now says our own devices run one C# device service, the camera first.

Record 0004 gains two rules. The Eye's light goes dark a set time after it was last asked for, whoever asked and
whether or not any link is up, so a lost connection can't leave it on. And a working number may be a setting inside a
limit that lives in code, while a protection never is. The first is a number you can tune. The second, such as the
heat and current protection and the light's watchdog, stays out of reach of every setting.

Record 0005 says the filter uses that camera's own wake rule: both sensors must notice, or either. Louis's words were
"on both but it must be configurable". It also says a sensor that can't be trusted is left out, and what a lone
sighting is, which the next part explains.

Record 0006 widens what the agent may do while it is only looking. Turning the camera, and lighting its own light in the
first turn, count as looking. "Too dark to tell" becomes an answer of its own and never "nothing", since a picture too
dark to read is not a picture of an empty yard. And a change that makes the Eye notice less takes Louis's yes, and is
never made while an area is armed or during an event.

Record 0007 says a token says who is calling, Louis or the AI, and the AI's token never says Louis.

Record 0017 gathers the camera's own side. The camera has its own wake rule. A caller may turn the camera in Verification
too. An event keeps the settings it was made under, the way it already keeps the armed state it was stamped with. The
light goes dark on entering Watching, Recovery and Fault, the last two as settings. And a caller may light the Eye in
Verification, Tracking, Interaction and Alert, which changes Louis's earlier pick of "Only Watching", whose reason was
that the light could not be seen.

## A lone sighting, and a sensor that dies quiet

The Eye has two sensors that wake it, a radar and a motion sensor. Under the wake rule "both", an event passes only when
the two agree within a window. A lone sighting is one sensor noticing while the other, which counts, stays quiet within
that window. By itself it proves nothing about who is there: it may be a gust that moved only one sensor. So it is
written down and not acted on.

A sensor "dies quiet" when it breaks without saying so. Its health check still reads green and it simply never notices
anything. That is the dangerous failure under "both", because a dead sensor that stays quiet means the two never agree,
and nothing ever wakes the Eye while everything looks healthy.

Record 0005 now answers that with a run. One lone sighting means little, but the same sensor noticing alone again and
again while its partner stays silent is how the silent one is found. That sensor is then left out until the two agree
again. This is a sensor cross-checking its partner: a plausibility check between two sensors that should mostly agree.

The embedded engineer's plan for it is not built. Three clear movements that the radar sees and the motion sensor misses,
at least a minute apart, leave the motion sensor out, and five lone pulses leave the radar out. The healthy one then
wakes the Eye alone, and the other comes back when the two agree again. The numbers wait for the bench, and up to two
visitors may be missed before a sensor is left out. It is a small child of its own, planned after N7.5.

## The idea behind it

The idea is that silence is not the same as nothing. When a part says nothing is wrong and also says nothing at all, you
can't tell a quiet night from a broken part, so a safe system asks a second witness before it believes either.
The record turns that into a rule code can check. It sits in reliability (skill 14), because the Eye must go on waking
when a sensor fails, and in observability (skill 17), because a lone sighting is written down so the run can be seen.
The rest of the set is safety (skill 15), where the AI's token never says Louis; human in the loop (skill 16), where a
change that makes the Eye notice less takes his yes; and structured outputs (skill 5), where "too dark to tell" is its
own typed answer.

## What is not built

Records are ahead of the code in several places, and each record says so beside the sentence. Today either sensor alone
wakes the camera, so "both" as the default is not in the code yet. Nothing counts a run of lone sightings, and a motion
sensor or radar that dies quiet still reads as healthy. There is no settings tool (N2.6), no token that names its
caller (N2.4), no light that ends by itself (NCL7 step 3), no "too dark" answer in the verdict (N2.5), and no turning in
Verification yet (N2.7). The light going dark in Recovery and Fault is not built either (NCL7 step 5), nor is a caller
lighting the Eye in Tracking, Interaction and Alert (NCL7 step 6), nor an event keeping its settings. Watching's
darkening is built.

The Eye's lights are proposals. Louis's later word, on 21 December 2026, is "just have a normal light in the ball and
keep the spotlight on top for last". So the plan is one ordinary white light in the moving ball now, and a strong light
on top of the Eye's own body added last as N7.10, and neither is built. The separate spotlight unit, part 8, stays
dropped and its number unused. The code still has the infrared lights' driver under its old name. The hardware pages
still hold an earlier proposal of four white LEDs. Nothing is drawn, bought or placed, and those pages follow the
plan's change to one light in the ball.

## What is still open

One point is not settled: how the camera's wake rule reaches the filter on the siren's board. It is the systems
architect's, in N2.6's plan. The work log and the goal now show N8 and N2.2.2 as dropped, with
part 8's number left unused.

## What was measured

`Nagwag.Rules.Tests` ran whole after the records, the pages and the pictures changed, with no failure. The picture tool's
check ended with no stale picture. Nothing was run on a device, since nothing about the new rules is built.

## For the framework

Nothing to move: the records and pages here are Nagwag's own.

## What to read

[Records 0001](../adr/0001-three-standing-rules.md), [0003](../adr/0003-other-makers-devices-behind-a-csharp-gateway.md),
[0004](../adr/0004-a-devices-limits-live-in-the-device.md), [0005](../adr/0005-a-filter-in-code-then-the-agent-judges.md),
[0006](../adr/0006-what-nagwag-may-do-alone.md), [0007](../adr/0007-a-tool-call-carries-a-short-lived-token.md) and
[0017](../adr/0017-the-camera-keeps-its-own-operating-state.md). Read the wake rule's bullet in 0005 and the amended
part of 0017 first.

---
[Write-ups](README.md) · [Goal](../GOAL.md)
