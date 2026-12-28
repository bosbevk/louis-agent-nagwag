# NFX22, a log that hangs never holds the heat's stop

![NFX22 at a glance: a log that hung held the round that watches the camera's heat, each note now waits in a short queue, and the camera's stop gives its last notes a second](diagrams/NFX22-the-log-never-holds-the-heat-stop.svg)

The Eye watches how warm it gets, and stops the camera before it cooks. A log that never answered could switch that
watch off. This fix takes the log out of its way. It hasn't run on the real Eye.

It works on three skills of the [goal](../GOAL.md): state (9), reliability (14), and testing and shipping (18).

## A round that never ended

Every 10 seconds a round of the heat watch reads how warm the Pi's chip is and looks at the camera. It wrote what it saw
in the log itself. If that write never came back, the round never ended and no other began. A Pi that turned too hot
later no longer stopped the camera. The stop at 75 °C was gone. The health could say it couldn't read the heat, but not
that the log was why. The camera chip's own stop at 50 °C stayed.

The two presence sensors' loops wrote their notes the same way. Somebody could walk past unseen, though their health
would have said they were down.

It wasn't seen on the real Eye, and it would take two faults there. The service's log is a queue that drops lines when it
is full. Only after one write has failed does it write on the thread of whoever logs, and then a write that hangs could
hold that thread. But a protection may not rest on the log it happens to be given. The gap had been in the main code since
[N2.10.1.2](N2.10.1.2-the-driver-guards-each-photo.md).

## A short queue

Now a driver drops its note in a short queue and goes straight back to work. A thread beside it writes the notes, one at
a time and in order. The head motors' notes already worked so, and now all three share one `NoteQueue`.

Sixteen notes may wait, and a seventeenth is lost. The older ones tell how the trouble began, so they are the ones to
keep. This is *producer and consumer*: one side makes, the other writes, and the queue between them has an end.

## A second for the stop

The program may end right after the camera stops, and "the camera stays on" is what a person needs to read. So the
camera's stop waits for its last notes, for one second at most and never past its deadline.

So that line doesn't always get its second. A stop that has already run out of time doesn't wait for its own last line.
The service still writes a line of its own, saying that this part's stop failed.

## How it was found

A test on GitHub was red now and then. It looked like the test's fault, and the first reading said so. Before anybody
ran it again, somebody asked: can the driver itself be held there? The answer was yes. The test had a race of its own
too, and that is mended here with another unsteady one.

The idea to keep: when a test fails now and then, ask what the code would do if the test is right.

## What to look at closely

`NoteQueue.TryTakeNext` takes the next note and ends the writer under one lock. Without that, a note handed over in
between would wait for a writer that has just left. The camera, the sensors and the head each hand over a note and never
wait for it.

## What holds it

`HeldLogTests` hangs the log for good over a round's line and then turns the Pi too hot: the camera still stops, and
takes no photo. `NoteQueueTests` tries the moment the writer leaves, many times. `PresenceSensorDriverTests` walks
somebody past while the log hangs.

## What the review found

Nothing held up the merge. The review found one medium thing and five small ones. Two tests now hold the stop to its
one second, and some words are mended.

Two things are left on purpose. A note lost to a full queue isn't told again, though the health still says the trouble.
Nothing in the log says that a line is missing, and that is logged for later. And a stop out of time doesn't wait for
its own last line, since the service's own line tells of that stop.

## What isn't proved

Nothing of this has run on the real Eye. The infrared lights' driver still writes its own notes. Only pretend lights
exist, and it is mended before the first real lamp.

## For the framework

Nothing to move.

## What to read

[The drivers' page](../projects/Nagwag.Devices.Drivers.md) tells the camera's notes in its part 25 and the queue in its
part 30.

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
