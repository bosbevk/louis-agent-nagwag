# NFX14, an Eye with a broken radar goes on noticing people

![NFX14 at a glance: every sighting belongs to a numbered visit, somebody new while the Eye is busy is written down as an event that waits, the next sighting after a fresh look is a new visit, and once a board has confirmed somebody, leaving the door ends a visit](diagrams/NFX14-an-eye-with-a-broken-radar-goes-on-noticing-people.svg)

With its radar broken, the Eye wrote down the first visitor and then nobody else. Now it writes down those who come
later too. It isn't on the real Eye yet.

This part works on three skills of the [goal](../GOAL.md): state (9), reliability (14), and testing and shipping (18).

## What was wrong

The radar is the sensor that can say a place is empty. The motion sensor can't, since somebody who stands still is quiet
to it. So with the radar out, the Eye notices somebody, goes to Detection to look into it, and nothing tells it they have
left. And in Detection nobody new was written down. Three visits made one event, which is the Eye's note that somebody
was noticed.

One sensor broke, and the other one couldn't do its share.

## Four rules

**Every visit has a number.** The sensors are read twice a second by default, so the same person is heard over and over.
The number goes up only for somebody new: after ten seconds in which the radar counted and nobody was there. A change of
state doesn't start those ten seconds again.

Where nobody can say the place is empty, time decides. Somebody is new when the last one was said two minutes ago or
more, and they haven't just stayed in view. Since [NFX17](NFX17-a-watching-eye-writes-down-as-much.md), the two minutes
count from the last one written down. A clock set back counts as new too.

**Somebody new while the Eye is busy gets an event of their own.** In Detection, Verification, Tracking, Interaction and
Alert, a visit number with no event yet opens one. That event waits. The state, the event that drives the Eye, the light
and the head all stay as they were. Hearing the same number again opens nothing.

**After a fresh look, whoever comes next is new.** The Eye looks afresh when it starts watching or recovering. It also
does when the board takes back an event it had accepted, and when a cause of the alert ends. An Eye that isn't busy
notes people again at those moments, so a busy one has to as well.

**Leaving the door ends a visit, once the board has confirmed somebody.** Say somebody was within 3 m, and then the
radar counted ten seconds with nobody that close. Whoever is in view at the next reading is a new visit. With the radar
out this never happens.

The condition matters. Without it, one person who steps back and forth at the door, with no board, made 92 events an
hour. With it they make 2.4, one for each stay, as before.

## What it costs, and whom it can miss

- One note isn't one person. With the radar out, people ten seconds or more apart can share a note for just under four
  minutes, and a few minutes longer with a board. People closer together than that share one for as long as they keep
  coming, as they did before. Somebody who stays can be noted again after two minutes or more. NFX17 has since brought
  the first figure to just under two minutes after the last note, with a board or without.
- A loose motion sensor with the radar out can write up to 30 notes an hour, where it wrote one.
- With a board connected, one busy person can make several hundred notes an hour. The part that connects the board, N4,
  has to handle that first.

**Without a siren's board, nobody is lost:** no one the old Eye wrote down went unwritten on 40,000 made-up nights. The
old Eye here is the one just before this fix.

**With a board it can miss a few.** It writes down many more people, but not quite all of the same ones. On 9,000 of the
hardest nights it missed 154 people the old Eye wrote down, all while the Eye had a fault. There a fresh look notes
whoever is in view, and their two minutes start at that moment. Somebody who comes soon after can share their note.

Now and then it misses one soon after a fault too. During the fault the two Eyes write down different events, so the
board later says "not confirmed" of one only the old Eye had. The old Eye then looks afresh and this one doesn't. The
code's review played 6,000 nights of its own with a board and 107,931 people. This Eye missed 8 whom the old one noted,
7 in a fault and 1 soon after. It wrote down 68,520 people in all, and the old one 56,414. No board is connected today.

The other numbers are the design's, run on a trial copy of the code before it was built.

## What the made-up nights found

A review read the plan closely and found the first big hole. A busy Eye never heard that it should look again, so with a
board it could lose people. The fresh look came from that.

Then thousands of made-up nights went through the old code and the new, side by side, to see whom only one of them noted.
They found what reading hadn't. Somebody leaves the door, and another comes within ten seconds and is taken for the
first. That gave the door rule. The nights also showed that the rule, always on, buried the log, hence its condition.

And they caught a tidy-looking change. Counting the two minutes from when the visit began lost 23 people on 3,000 busy
nights, with no board at all. So they count from when somebody was last said, which NFX17 later narrowed to last written
down.

Running two versions on the same made-up input, and looking at where they differ, is called *differential testing*.

## The ideas to keep

- A receiver that may hear a thing twice and acts once is an *idempotent receiver*. The visit's number does that.
- The Eye counts how often it has looked afresh, instead of clearing old answers wherever they are kept. Whoever compares
  the counts knows. That is an *epoch number*.
- A new row in the table takes something in without leaving the state.

The build taught one thing about tests. A mistake planted to prove a test can be undone by the test's own quiet
readings. It stays green, and only a second case, timed at the very first reading, turns it red.

## What holds it

No model was called and no eval measured this part. `VisitNumberTests` holds the number, and `VisitWhileBusyTests` holds
the new event and that the light and head stay put. `RadarOutVisitTests` holds the visits with the radar out,
`FreshLookTests` the fresh look, and `LeavingTheDoorTests` and `DoorEventsTests` the door rule. `RadarBackTests`,
`HeatSensorOutVisitTests` and `BoardsWordTests` hold what follows when a sensor comes back, when the motion sensor breaks
instead, and when the board says no more. And `NightsWithABoardTests` plays four hundred made-up nights with a board that
answers: at every reading where an Eye that notes people only in Watching and Recovery opens an event, this one does too.

## What it replaces in N7.18's write-up

[The N7.18 write-up](N7.18-an-eye-in-fault-still-notes-what-moves.md) keeps its own story. These sentences of it are no
longer true:

- "While the Eye verifies it, somebody new opens no event". Somebody new now opens one, and it waits.
- "of the rows that keep the state, only somebody noticed in Fault opens an event". Somebody sensed now opens one in the
  five busy states too.
- "no other row opens one", of the rows that keep the state. One new row does.
- "So one person who stays can be several events, but only in Fault". In Detection, "it stays one event" no longer holds
  either.
- "With each event accepted as it opens, it's four". It is now seven, the same as with none accepted.

## What isn't there yet

It hasn't run on the real Eye. The check there is a walk past with the radar's wires off, and a second one more than two
minutes later. The second should be an event of its own, with the first still driving.

A visit held in Detection is still not ended. So a later visitor is written down, but gets no turn, no light and no
closer look. That is N2.2.1.7's, before the home trial. Which of several accepted events should drive is N4's question.

## For the framework

Nothing to move.

## What to read

[The device service's page](../projects/Nagwag.Devices.Service.md) tells how the visit's number, the ledger and the fresh
look work, in its parts 15 and 16.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
