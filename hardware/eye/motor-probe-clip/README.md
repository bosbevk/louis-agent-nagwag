# The motor probe clip

This is a reference: the small printed clip that holds a temperature probe against the case of each SER0047 motor on
the bench, how it goes on, how to print it, and what to measure before trusting it.

![The motor probe clip at a glance: where it sits, what holds it, how a slip is seen, and what is still open](diagrams/motor-probe-clip-overview.svg)

**It is draft 0.2, and nothing here has been printed, fitted or measured.** The motor's sizes come from DFRobot's own
drawing and photos, and the pictures are renders of the model. A render can't prove a fit. Draft 0.1 must not be
printed: its two ties ran straight through the probe.

**The motors' probe changed on 24 December 2026, and this clip doesn't fit it yet.** The driver will take only a genuine
chip, so the probe is now a DS18B20+ by Analog Devices or Maxim, the bare three-legged part in a TO-92 case, not a steel
probe on a cable. The rest of this page, its pictures and `cut/motor_probe_clip.stl` are still the steel probe's. The
source has a bare version, but it was never exported or drawn. In it the whole clip rests on a chip only 4.8 mm long,
with nothing else to hold it level, so it could tip, and it needs a change first. **Don't print a clip for the motors until that change is
exported and reviewed.**

| Piece | Print now? | On a motor with power? |
|---|---|---|
| **The clip** | **Not yet.** It waits for the version for the bare chip | **Not yet.** It waits for a printed clip that passes its measures, [the bench holder](../motor-bench-holder/README.md), and the warm-water test passed on that motor in its holder. The motors' switch and its checks come first too |
| **The second clip** | **Not yet.** It waits until the first one fits | the same |

The probe is there to tell the software how warm the motor is, so that it can hold the motor still when it gets too
warm. That code isn't written yet. The clip's own job is only that the probe stays on the motor.

![The clip on the motor, with its two ties round the case and a third on the lead](pictures/clip-on-the-motor.png)

## What it can guard against, and what it can't

**The clip guards only against a motor that warms up slowly. It never guards against a stall.** The probe sits on the
outside of a plastic case, so it warms up minutes after the motor inside does. A jam is far quicker. By the electronics
reviewer's sums a stalled motor takes about 4.4 W. If that heat stays in half a gram of copper, the winding warms by
80 °C in about 3.5 s; if it spreads at once through the metal can, in about a minute. Nobody has measured which, so plan
for a few seconds, long before the probe has moved at all. A stall has to be caught by the angle check and by cutting the
motors' supply.

Even when the motor warms slowly, the metal can inside is hotter than the reading. The reviewer puts it at some 20 to
60 °C hotter, also an estimate. So [the electronics engineer's pick](../electronics/records/decisions/n7.7-h1-switch.md#the-probes-hold-and-what-it-is-worth)
has the software hold the motor at 45 °C on the probe, and keeps the first runs short. A run holds at most 60 s of moving.
Once a signal wire is on the Pi, the 24 V is also in for at most 5 minutes, added up, and holding still counts. Then both
probes are read at once and again 3 minutes later. The run is over if either is 10 °C or more over its room reading at
once, or 5 °C or more at 3 minutes. Otherwise the motors rest at least 10 minutes, and until each probe is within 2 °C of
its room reading. [The kit](../electronics/bench-motor-kit.md#stage-3-the-ser0047s-on-the-device-service) has the whole
rule. Only the bench can show what the reading means for the inside.

## A slipped probe can't be noticed by the software

**If the probe comes off the case but still answers, the software can't tell.** It then reads the room, which is a
perfectly believable temperature, so the motor looks cool however hot it gets. The software can only notice a probe
that stops answering. So a slip has to be seen by a person, and there are two kinds of it.

The clip can come away from the motor, with the probe still sitting neatly in it. That is the one that matters most.
The probe can also slide along inside the clip. Look at every row here, with the motors' supply off, and take the
photo before each run, as [the switch's picks](../electronics/records/decisions/n7.7-s2-s4.md) ask.

| Look at | It is right when | If not |
|---|---|---|
| The gap between the clip's flat face and the case, seen from the base, at both ends | a 2 mm drill's plain shank won't go in | the pad isn't pressed. No run |
| The caliper reading across clip and case, at the same two places | no more than 0.2 over the reading written down when it was fitted | the pad has slackened. No run |
| The two long ties | both are there, and neither turns when you push it with a finger | no run. Cut them off and fit new ones |
| The pad. Look from the base side, with a torch | it is squeezed, and bulges a little along its whole length | no run. Fit the clip again with a new pad |
| The lift notch, in the lower edge of the clip next to the motor's wires | the flat face of the case shows inside the notch. A clip that only lies loose shows this too, so the drill comes first | the clip has lifted. No run |
| The lip under the base | it touches the base | the clip has slid down. No run |
| The pen line, drawn across the clip and the case when you fitted it | it is still one straight line | something has moved. No run |
| The gap at the probe's tip, and the 3 mm hole in the end | the steel touches the end of the groove, and a toothpick meets it 4.9 mm in | the probe has slid. No run |
| The two notches on the tail | the end of the steel tube lines up with them | the same |
| The roots of the two cheeks | no white line or crack | no run |

**Where the drill goes.** Push the shank in from the base side, next to the case. Try it near the wires, and again just
before the sight gap, the opening where you see the probe's tip. Inside the sight gap it always goes in, and past it the
lip is in the way. The 2 mm shank is for the pad as drawn, 1 mm thick. A probe that isn't quite 6 mm wide moves the gap
too: one of 5.5 mm would pass this check with nothing pressed. So measure the loose gap once while fitting, as step 6
says. Use a shank at least 0.2 mm thinner than your loose gap: 2.0 for a loose gap of 2.2 or more, 1.9 for 2.1.

**One tie missing means no run.** Nobody has shown that one tie is enough. By the reviewer's estimate a single tie
tilts the clip over until its edge meets the case, and presses the probe with far less than half the force.

Nothing in the clip's shape can stop it sliding down off the base. The only part of the motor that could stop it is
the front of the ears, and that is where [the bench holder](../motor-bench-holder/README.md) sits. The ties' grip stops
it, and the lip and the pen line show it.

![Seen from under the motor's base: the lip, the wires, the notch beside them, and the metal can through the case](pictures/clip-from-the-base.png)

## Where it sits, and why there

The motor's case is clear blue plastic, so there is no metal on it to press against. Inside, the small metal can that
makes the heat stands upright at the end away from the shaft, and DFRobot's photo of the side without the label shows
it plainly. Its middle is about 5.4 mm in from that end, read off an angled photo, so it could be 1.5 mm out. That
matters little, since the can is drawn 7.2 mm wide. The clip goes on that side, with the probe's tip over the can.

The can is taken to be the hottest part, which no source says. The probe lies along the case and sticks out past the
shaft's end, beside the motor's own wires. Everything stays below the ears, with 0.9 mm free under them, and the shaft
and the horn aren't touched. One tie runs above the probe and the other below it, so both clear the steel.

![The motor, the thermal pad, the probe and the clip, pulled apart, with the metal can showing through the case](pictures/clip-pulled-apart.png)

## What goes with it

| For each motor | Size | Note |
|---|---|---|
| Printed clip | 45.3 x 19.4 x 13.2 mm, about 5 g | `cut/motor_probe_clip.stl` |
| DS18B20 probe with a steel tip | 6 across, 30 long, on a 91 cm lead 4 thick | No longer the motors' probe: that is a genuine DS18B20+ in TO-92 (24 December 2026). The two steel ones on the PiShop list were not ordered, 24 December 2026 |
| Thermal pad | a strip 20 x 6 mm, 1 mm thick | Takealot, the electronics engineer's pick. Not bought: Louis still has to order it (23 December 2026) |
| Cable ties round the case | 2, **2.5 mm wide and 150 to 200 mm long** | 14 for both motors, with the spares; see below |
| Cable tie on the lead | 1, 100 x 2.5 | |

**A 100 mm tie is too short to go round the case, and a 3.6 mm one is too wide.** The way round the motor and the clip
is about 93 mm on the inside, and the tie also needs its head and a tail to pull. The wider tie doesn't fit between
the probe and the edge of the clip. Buy 14: each of the two clips is fitted three times for the warm-water test, which
uses 12, and measure 14 cuts up to 2 more.

**Two joined 100 × 2.5 mm ties may not reach:** the longer strap must lock at about 80 mm, and a 100 mm tie is rated for
69. They count only if a pair passes this on the table: lock one tie into the other's head at 82 mm from head to head,
and hang a full 5-litre bottle on it for a minute. If it slips or won't catch, wait for the long ties. If a pair does
pass, both motors take 28 of them. Put both heads on the label side, one near each end of the case, thread the plain
strap through the window first, and pull tight with the second tie. For the readings of step 6 the caliper's tips then go
no more than 2.8 mm in, since a head sits near each end.

[The picks](../electronics/records/decisions/n7.7-s2-s4.md) first described a clip that presses by itself, with a tie as
backup. Here the ties do all the pressing. A clip's own spring would depend on the exact size of a motor nobody has
measured, and printed plastic slowly loses its spring when it is warm. A tie fits any motor, and you can see when it
has gone. [The electronics engineer confirmed it](../electronics/records/decisions/n7.7-h1-switch.md#the-clip-and-a-test-that-can-fail). What is lost is the backup, so one missing tie means no run.

A probe 35 mm long fits too, and only the tail grows: set `PROBE_L` to 35 in the source and export again. The width is
`PROBE_D`. A bare DS18B20 can be chosen with `probe="bare"`, but it isn't exported.

## Putting it on and taking it off

Do this with the motors' supply off. For the first cold fit the motor can be loose. For a test or a run, screw it into
[its holder](../motor-bench-holder/README.md) first, because the ties cover the way to one ear screw.

1. Stick the pad on the side without the label, level with the middle of the can and centred along the case.
2. Lay the probe in the groove and push its tip against the end of the groove.
3. Fix the lead to the tail with the small tie. The steel tube must end at the two notches.
4. Bring the clip to the motor from the side, with its small lip under the case's base.
5. Pass the two long ties through the windows in the tail, one above the probe and one below, along the grooves and
   round the case, with their heads on the label's side.
6. Push the clip up until the lip touches the base. Draw both ties up only until the clip stops rattling, and measure
   across the outside: caliper from the base side, one jaw on the clip's back, the other on the case's label side, tips no
   more than 3.5 mm in, so they stay below the lower tie. Do it twice, once towards the wires and once towards the can,
   where no tie head is in the way. Drawn: 22.4 mm. The gap is this reading, less the case's width (measure 4), less 8.0.
   Loose, that is 2.2. Write both readings down. Then pull both ties by hand, a little at a time, until the pad bulges
   along its whole length. Never use a tie gun: the case and the clip's cheeks are thin plastic.
7. Measure the gap again, the same way as in step 6, and write both readings down. It can't close: 1.2 mm is
   left even with the pad squeezed flat. **If the clip does touch, or the gap is under 1.2, cut the ties and take it
   off.** The pad is missing, or the probe isn't home in its groove or is too thin. Put that right and use new ties.
8. Draw a thin pen line across the clip's lip and the motor's base, and another across the cheek by the wires and the
   case.
9. Label the lead at both ends with its motor and the probe's id, and take the photo.

To take it off, cut the two long ties. The motor, the probe and the clip are all used again.

## Printing it

Print one in **PETG** first, and the second when that one fits. The clip stands beside a case held at about 50 °C, and it
is planned for 60 °C. That isn't much room: makers' sheets give 64 to 76 °C as the point where PETG starts to bend under
load, and the reviewer read 68 °C on Prusa's own, from garbled text. So the margin is about 8 °C. ASA has more, since
Prusa puts its use up to 93 °C, and Louis has both. Use ASA if the warm run in the list below marks the PETG. **Don't use
PLA for a clip that goes on a running motor:** it goes soft over 60 °C.

| Setting | Value |
|---|---|
| Lies on | its back, as the file is saved, with the groove facing up |
| Supports | none; the widest bridge is the 3.8 mm groove for the lead's tie |
| Layer | 0.2 mm, 0.4 mm nozzle |
| Walls and infill | 4 walls, 100 per cent |
| Brim | 5 mm. The strips outside the tie grooves are only 1.2 mm wide on the bed, so clean the brim out of the grooves |
| Heat | the slicer's own PETG setting for the Adventurer 5M Pro; Prusa's page gives 230 then 240 °C, bed 85 then 90 °C |

No slicer was run, so the time isn't known. The layers, walls and brim are our choice, not a maker's.

![The clip as it lies on the bed](pictures/clip-as-printed.png)

## The sizes, and the room left round them

![The clip on the motor in three views, with its sizes and a 50 mm line](pictures/clip-real-size.png)

[drawings/clip-real-size.svg](drawings/clip-real-size.svg) is the same sheet at its real size. Print it at 100 per cent
on A4, landscape, check that its line is 50 mm long, and hold the motor against it before printing any plastic.

| Fit | Drawn | Room | With the printer 0.15 out |
|---|---|---|---|
| Case, 22.9 long, between the cheeks | 23.7 | 0.4 each end | takes a case up to 23.5 |
| Case, 12.2 wide | open, held by the ties | any width | — |
| Probe, 6 across, in the groove | a V that touches it along two lines, 6.8 wide at the mouth | 0.4 each side | 5.5 to 6.5 goes in; the gap's numbers hold for 5.9 to 6.1 |
| Tie, 2.5 wide and about 1.1 thick, in its groove and window | groove 2.9 wide; window 2.9 x 2.6 | 0.2 each side; 1.5 in thickness | 0.05 each side |
| Tie to the steel probe | nearest edge of the groove 3.3 from the probe's middle | 0.3 | 0.15 |
| Lower tie to the motor's wires | groove from 3.8 above the base | 0.6, with the wires taken as ending at 3.2 | the wires' height is off a photo |
| Upper tie to the ear screws' heads | groove to 16.2 above the base | 0.5, for a head 1.6 high | the head is assumed |
| Clip's face to the case | 2.2, with the pad 1.0 | 1.2 left even with the pad squeezed flat | 1.05 |
| Clip's top to the ears | 0.9 | nothing thicker goes under the ears beside the clip | 0.75 |
| Lip to the case's base | 0.2 as drawn; pushed up to touch when fitted | | |

## What to measure on Monday, and what to do when it's wrong

Do these before trusting the fit. One test print may come first, but if the motor is already here, take measures 1 to 9
before printing, since a wrong one means a number in the source changes. "Send me the number" means the mechanical
engineer changes the clip.

**Take all of these with the motors' supply off. If the motor has been run, end the run as
[every run ends](../electronics/bench-motor-kit.md#stage-3-the-ser0047s-on-the-device-service) and wait 10 s first.**

| # | Measure | Drawn for | If it fails |
|---|---|---|---|
| 1 | The case is clear, and the can stands behind the side without the label | as in DFRobot's photo | if it is solid coloured or the can is elsewhere, stop: the probe would sit in the wrong place |
| 2 | The can's middle from the end away from the shaft | 5.4, up to 1.5 out | send me the number, `CAN_X` |
| 3 | The case's length below the ears | 22.9, up to 23.5 | longer won't go between the cheeks: send me the number, `SV` |
| 4 | The case's width | 12.2, between 11.5 and 13 | the ties' path changes: send me the number |
| 5 | The base to the underside of the ears, and to the underside of the ear screws' heads once they are in | 18.3, at least 17.8; and 16.7, at least 16.5 | the upper tie would sit on a screw's head: send me both, `EAR_Z` |
| 6 | The top of the four wires where they leave the case, above the base | 3.2, at most 3.7. Added to measure 7 it is at most 3.9 | the lower tie would press on them: send me the number, `WIRE_Z` |
| 7 | The base's corner screws and notches: how far any metal stands out | flat, at most 0.5 | the lip would sit lower: send me the number, `LIPG` |
| 8 | The seam round the case: its height above the base, and whether it stands out | about 5, flat | a tie pulls on a raised seam: send me both |
| 9 | The probe's width and length, a tie's width and thickness, and the pad's thickness | 6 and 30; 2.5 and 1.1; 1.0 | a probe outside 5.9 to 6.1: set `PROBE_D` and `PROBE_L` and export again before any power; a tie over 2.7 wide is the wrong tie; a pad outside 0.8 to 1.2 changes `PAD` |
| 10 | Where the sensor sits in the probe: warm only the tip with two fingers, then only the middle | 4 from the tip | if the middle moves the reading faster, set `PROBE_CHIP` and export again |
| 11 | On the printed clip: between the cheeks, the groove's width, a tie groove's width | 23.7, 6.8, 2.9, each within 0.15 | tune the slicer's flow, then print again |
| 12 | Thread both long ties with the probe already in place | each slides through freely, beside the steel | don't force them. Stop and send me a photo |
| 13 | With the ties tight, the gap at both ends, measured the same way as in step 6 | 1.2 to 1.9, and the same at both ends within 0.3. It is also at least 0.3 less than the loose gap of step 6 | over 1.9 the pad isn't pressed: new ties. Under 1.2 the pad is missing or the probe is too thin: step 7. Write both gaps down |
| 14 | On a cold motor, cut one tie and tug the lead | is the pad still squeezed? | either way a missing tie still means no run. Write down what happened |
| 15 | After the first warm run: both ties, and the roots of the cheeks | no slack, no white marks, no bend | stop, and print it in ASA |

Then, with the power still off, pull on the lead by hand, turn the horn slowly by hand through its range, and go through
the slip table again. [The kit's rule for turning a motor by hand](../electronics/bench-motor-kit.md#how-it-goes-together)
holds here: a motor with power holds its shaft, and forcing it can damage it. Whether the reading really follows the
motor is shown by [the warm-water test](../electronics/bench-motor-kit.md#the-warm-water-test-is-the-probe-really-pressed-on).
The motor is already in its holder, and a soft bag of warm water lies on the holder's foot, pressed against the case all
along the label side, where it moulds round the ties and their heads. The test compares a pressed probe with one held off
the case on purpose, by the pad's thickness. The lifted run comes second and the pressed run last, so the clip that
passed stays on. If its ties are ever cut, do the test again. No run may count on the probe until a motor has passed it.

## What holds the motor itself

This clip doesn't hold the motor. [The bench holder](../motor-bench-holder/README.md) does, by the motor's two ears,
and it is drawn round this clip. It hasn't been printed either, so no motor turns until it has.

The clip doesn't fit in the Eye itself. The turning plate crosses the motor's case from 7.2 to 10.9 mm above its base,
and the ball's cradle wraps the case almost to the ears, with 0.3 mm to spare. So in the finished Eye the probes need
a place of their own.

## The files

| Path | What it is |
|---|---|
| `motor-probe-clip.scad` | the source, with the probe's size at its top. Its comment on `AIR` still says 0.2 mm is left with the pad flat; the right figure is 1.2, and the comment is put right at the next export |
| `cut/motor_probe_clip.stl`, `.src` | the print file, and the SHA-256 of the source it came from |
| `drawing.scad`, `drawings/` | the sheet at its real size |
| `pictures/` | renders of the model |
| `history/` | draft 0.1's source, kept so that the checks can be seen to catch its fault |
| `export.sh` | exports the print file, runs the checks and draws the pictures |

The checks look for plastic shared between the clip and the motor, its wires, a horn 20 mm long turning all the way
round, the ear screws, the probe and the lead, on the motor and at five places on the way in. They trace each tie's whole
loop against everything already in place, at both edges of its groove, and they look for anything printed over air. All
65 checks passed on this source, for a probe 30 long, one 35 long and a bare one. Some are known-bad cases that had to
be caught, among them draft 0.1's own ties. They prove the model, not the part.

## Sources

Read on 22 December 2026: DFRobot's SER0047 page, https://www.dfrobot.com/product-1971.html, with its photos
`SER0047_Main_01`, `SER0047_Dim_02` and `SER0047_Back_03`; DFRobot's own drawing, on page 2 of its SER0047 data sheet,
a copy of the product page dated 2-17-20, which the page no longer shows, read from
https://static.chipdip.ru/lib/350/DOC011350844.pdf; PiShop's probe,
https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras; TI's TO-92 drawing LP0003A,
https://ti.com/lit/pdf/msot002, for the bare sensor, since Analog Devices' own sheet didn't load; Prusa's PETG and ASA
pages, https://help.prusa3d.com/article/petg_2059 and https://help.prusa3d.com/article/asa_1809. The limit for PLA is
the one [the housing](../housing.md#printing) gives from Prusa's page.

Some numbers came only from a search's own summary, and the pages themselves weren't opened: the range for other
makers' PETG, and RS South Africa's 2.5 mm ties, https://za.rs-online.com/web/p/cable-ties/2879481 at 150 mm and
https://za.rs-online.com/web/p/cable-ties/2856236 at 200 mm. Nobody has confirmed that a shop here has them in stock. The
ties' heat limit wasn't found.

---
[Docs index](../../../docs/README.md) · Related: [the housing](../housing.md), [the bench holder](../motor-bench-holder/README.md), [mechanical parts](../parts.md), [the bench motor kit](../electronics/bench-motor-kit.md)
