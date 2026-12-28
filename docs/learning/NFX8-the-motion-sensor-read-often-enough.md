# NFX8, the motion sensor read often enough (24 December 2026)

![NFX8 at a glance: the motion sensor's line is read ten times a second, a sighting is held for two seconds, only that answer is held and never the line's health, the service refuses to start when it would ask too slowly, a loose wire that only touches low is called stuck, and a failed read is told once](diagrams/NFX8-the-motion-sensor-read-often-enough.svg)

The Eye's motion sensor, a PIR, feels a warm body move and says so by putting one wire high. NFX8 is a small fix so that
a short high is no longer lost between two looks at that wire. It works on two skills of the [goal](../GOAL.md):
reliability (14), and testing and shipping (18).

## A wire that is high for only a moment

[The bench run of 24 December](../../hardware/eye/bench/2026-12-24-camera-pir-radar/README.md) watched the sensor's wire
while somebody walked. It went high 11 times in 49 seconds, and each high was over after about 0.4 to 1.9 seconds.
Nagwag's driver, the code that reads the wire, looked at it every half second. It had been built on highs of three to
five seconds, which you had read by eye. A comment in the code even said that no high could fall between two looks.

A shorter high can. One of 0.4 seconds, looked for every 0.5, is missed about one time in five. That run didn't record
Nagwag missing one, because its log writes down only what it noticed. The run showed that it could happen, and a watcher
that misses a short movement gives no sign that it did.

## Looking more often wasn't enough

The driver now looks ten times a second. That alone isn't enough, because a second part also looks only now and then.
The device service, the program on the Eye, asks the driver every half second who is there. The driver used to answer
with the last level it had read. So it could see a high, see the wire fall again, and answer "nobody" when the service
asked a moment later.

So the driver now remembers. It goes on saying that someone is there for 2 seconds after it last read the wire high.
Think of a doorbell with a lamp that stays lit for a while, so that you see it when you next look up. Engineers call
this a hold, or pulse stretching. Two seconds is four of the service's looks, so a short high is still told when one
look is missed.

There were two other ways. A screw on the sensor sets how long a high lasts. But nothing in our code can see that screw,
and a knock or a new sensor would undo it. The Pi can also tell a program the moment a wire changes. That catches even
shorter highs, but it takes more code, and the regular looks would have to stay beside it. It is the next step only if a
finer timing finds highs shorter than a tenth of a second. The two timings so far found none under 0.65 seconds.

The hold has a small price. A visit may end up to 2 seconds later than before, though never sooner. Two movements close
together can also run into one. On the bench the wire was low for at least 2.18 seconds between two highs. The hold can
fill all but 0.2 to 0.3 of those. So someone who walks steadily can look like one long movement to a caller that asks
once a second. And when an alert is cleared while a sighting is still held, the same movement can open a second event.
That is settled later, in N2.6.

## Only the answer is held, never the health

The driver also judges whether the sensor can be trusted. A wire that is still high more than 10 seconds after its last
real low is called stuck, since a cut wire reads high too. Imagine that rule going by the held answer. Between two highs
of someone who keeps moving, that answer can say "nobody" for only 0.2 to 0.3 seconds. A sensor that works would soon
look stuck, and the Eye would stop trusting it.

So `HeatSensorWatch` keeps the two apart. The answer is held. The stuck rule and the lockout after three faults go by
the wire itself. So does the time a stuck wire must stay low before it is trusted again. A wire that can't be read makes
the sensor count as unheard at once, even in the middle of a hold. So an old sighting never hides a sensor that has just
gone deaf.

## A loose wire that only touches

Looking more often also took something away. A loose wire reads high, but now and then it may touch and read low for a
moment. The stuck rule used to start its 10 seconds again at every low it saw. At the old pace that did little harm,
because about four in five touches of a tenth of a second fell between two looks. The wire then soon passed its 10
seconds and was found. At ten looks a second nearly every touch is seen. The time would start again at each one, and the
Eye would hear "someone" all night from a wire it called healthy.

So a low now counts for the stuck rule only once it has lasted a full second. A working sensor's lows on the bench were
2.18 seconds or longer, so they still count, and a brief touch doesn't. The second is short on purpose. Calling a good
sensor stuck costs more than missing a loose wire, because the Eye then notices less.

One case stays open. A faulty wire may keep low for a second or more between its highs. It then looks just like a
working sensor, and the driver can't tell the two apart.

## A failed read is told once

Sometimes a read of the wire simply fails. That used to last until the next look, half a second later, so the service
nearly always saw it. Now the next look comes after a tenth of a second, and about four in five single failures would be
over before the service asked. So the driver remembers one, and tells it at the next ask even if the wire reads well
again.

Telling it has a price. The driver tells a fault by throwing it, which ends the whole ask, and the radar's reading is
lost with it. The old rule was ready to throw again as soon as one read went well. A wire that failed every other time
could then take one radar reading after another. So after one throw, `PartOnset` throws nothing more for that sensor
until a health check has shown it working. The service checks about every 30 seconds unless set shorter, so one bad
wire costs the radar about one reading in that time. The motion sensor itself sits out until that check, even after a
single failed read.

The log needed the same care. A wire that fails every other time would write five warnings a second. The first is now
written at once, and then at most one a minute for each wire.

## A slow setting stops the start

How often the service asks is a setting, `Controller:PresenceSamplePeriod`. Set too slow, it would quietly bring the
fault back. So the service now refuses to start with a period of 1 second or more, because two of those don't fit inside
the 2 seconds. At 1.9 seconds every look would still land inside the hold, but a single missed one could lose the
movement.

The message names the setting, its value and the hold. The check runs with the pretend sensor too, although that one
holds nothing. A bad number is then found on the PC, long before the bench. This is called failing fast: a program that
can't do its job says so at the start, where a person is looking.

## What was measured

No model was called and no eval measured this fix. The tests run the real driver on pretend wires, with a clock they
move by hand. `ShortHighTests` holds that a high of 0.15 seconds, begun and ended inside half a second, is still told at
the end of it. `ShortHighSampleTests` holds the same through the service's own looking, at half a second and at 0.95.
`LastingLowTests` has a wire that touches low for one look every 8 seconds, and it is called stuck. Highs of 1.9 seconds
with lows of 2.3 aren't. `FailedReadTests` has a wire that fails every other read for 25 seconds, and it costs the radar
one reading.

Before the review, mistakes were put back on purpose, to see whether the tests notice. With the old pace alone, both of
those service tests failed. With the hold alone taken out, the same two failed. So neither half of the fix is
enough by itself, and no later change can drop one of them unseen. With the health judged by the held answer, the tests
that keep the two apart failed too. After the review came 18 more rounds, for the loose wire, the failed read and the
limit on the log. Each one turned red the test that was meant to catch it.

Later that day the sensor itself was timed twice, by a script on the Pi and not by our driver.
[That run](../../hardware/eye/bench/2026-12-24-pir-highs-and-lows/README.md) read the wire more than 90 times a second,
never more than 16 milliseconds apart. For five minutes one person walked in and out of the room three times. Then, in
a recording of four minutes, one person kept moving in the room for about 18 seconds. The wire went high 23 times in all,
for 0.66 to 2.23 seconds, and sixteen of those highs were about 0.66. Between two highs it stayed low for at least 2.18
seconds. Those 18 seconds of movement gave six short highs, never one long one.

So no high was as short as the 0.4 seconds of the first run, whose script looked only about every 0.45. The old driver,
looking every half second, would have read each one, though with little to spare. But the wire could be low again before
the service asked. What the faster look and the hold add is room, for a shorter high, a late look or a missed one.

That loss was seen on the real sensor too, in the second recording, with Nagwag's build from before this fix. It was
asked once a second who is there, and two of the wire's eleven highs never reached whoever asked.

**What isn't known yet.** Ten looks a second has still not run on the Pi in our driver, and nor has the rest of this fix.
Nobody has measured what that pace costs the Pi's processor. A high shorter than 0.1 seconds can still be missed. The
times are those of one sensor on one day, and nobody wrote down how its screws were set. So another sensor must be timed
before it is fitted. The numbers in `PresenceLimits.Provisional` stay provisional, as their name says, until the driver
itself has run with them on the Pi.

## What didn't work

The old pace rested on a number read by eye, and the code's comment turned it into a promise. The sensor's older tests
never caught it. It took the bench to show it.

The first version of the fix also guarded only the setting's default, in a test. A settings file could still have asked
every 4.9 seconds, and nothing would have said a word. The software architect found that, and the check at the start
came out of it.

Then the review found the loose wire and the failed read, after the faster look had been built and tested. Both had been
caught only because the driver looked slowly, and nobody had asked what the slow look was doing for us. So that is the
lesson to keep. When a change makes something run faster or slower, ask which faults were found only because of the old
pace.

## For the framework

Nothing to move.

## What to read

Part 18 of [the drivers' page](../projects/Nagwag.Devices.Drivers.md) tells how the wire is judged, number by number, and
part 21 how a fault is thrown. [The real PIR and radar](N7.5-the-real-pir-and-radar.md) is the write-up of the driver
this fix changes. The fix's record is its [issue](https://github.com/bosbevk/louis-planning/issues/360).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
