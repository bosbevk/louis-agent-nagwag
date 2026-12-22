# The motor bench holder

This is a reference: the printed holder that keeps one bare SER0047 motor still on the bench, with a pointer on its
shaft and a scale of degrees round it, how it goes together, how to print it, and what to measure first.

![The motor bench holder at a glance: how it holds the motor, what the scale shows, what keeps it still, and what is still open](diagrams/motor-bench-holder-overview.svg)

**It is draft 0.1, and nothing here has been printed, fitted or measured.** The motor's sizes come from DFRobot's own
drawing, the horn's are guesses, and the pictures are renders of the model. A render can't prove a fit.

A motor on the bench must not lie loose while it turns, and you want to see for yourself whether it went where the
service says it did. The holder does both. Print two, one for each motor.

![The holder from the front, with the pointer at the middle of the scale](pictures/holder-from-the-front.png)

## How it holds the motor

The plate leans back 25 degrees so that you can read it standing up. The motor goes in from behind, its shaft end
first, until its two ears lie flat on the plate's back. A screw through each ear goes into the plate. The shaft comes
out at the front.

Behind the plate, everything the motor needs stays open. The [probe's clip](../motor-probe-clip/README.md) sits on the
side that faces up, with its ties and the probe's lead. The motor's own wires come out beside it. Both run to one side,
and a cable tie through the two slots in the foot holds them, so a tug on a lead stops there. The plugs lie on the
table behind the holder, where you can reach them.

![The holder from behind: the motor in the plate, the probe's clip on it, and the foot with its slots and screw holes](pictures/holder-from-behind.png)

## Clamp it down, always

**The holder must be clamped or screwed down before the motor gets power.** DFRobot gives the motor 1.5 kg·cm, up to
1.6, when it is held still at 6 V, which is about 0.16 N·m. That tries to roll the holder over sideways, and it would
take about 280 g sitting on it just to resist. The print weighs 80 to 110 g. So a loose holder can tip at full torque.

A clamp ends the worry: about 6 N is enough, counting double for a motor that suddenly turns the other way, and a
hand-tightened G-clamp gives far more. These are sums, not tests. The foot runs 82 mm back, and its last 22 mm, all
104 mm across, is clear for a clamp up to 35 mm above it. The two 50 mm G-clamps in [the mechanical parts](../parts.md)
would do, one for each holder, if the table's edge is no thicker than about 40 mm. How deep they reach isn't known,
because the shop's page didn't load.

If a clamp doesn't suit your table, the foot has two holes 60 mm apart for 4 mm wood screws. Screw both holders to
one board, and the board must then be clamped too.

## Keeping the pointer clear, and on

DFRobot's page gives the motor a longest travel of 220 degrees, and it warns that blocking it damages it for good. So
there is no stop anywhere. In the model the pointer goes all the way round and touches neither the plate, the
screws, the clip nor the table. It passes 3 mm in front of the scale and 5.8 mm above the table at its lowest.

It isn't glued or pushed on. The pointer sits over the motor's own two-armed horn, in a shallow groove that takes an
arm 3 to 6.5 mm wide, and two small cable ties go round pointer and horn, one on each side of the shaft. The horn is
held by its own centre screw, which you reach through the hole in the pointer. Three things would have to fail before
anything came loose. **Check all three, and keep your face out of line with the pointer, before each run.**

## Reading it

The scale has 0 in the middle, a line every 5 degrees and a longer one every 10, out to 90 on each side. The thick lines
at 35 are the head's own limit, with an arc drawn between them. The ones at 70 are there because the turning motor
drives the head through gears of 2 to 1. When the head turns 35 degrees, that motor's own shaft turns 70. For the
nodding motor, read the 35.

The numbers are 6.5 mm high, which a common rule of 1 in 200 makes readable from about 1.3 m. Nobody has written down
where you stand at the 24 V plug, so that distance is my assumption. Turn the holder to face you. Because the pointer
is 3 mm off the scale, reading it from 20 degrees to one side puts you about 2 degrees out. From straight in front,
expect to read it to about 1 degree. DFRobot allows the motor itself up to 3 degrees between left and right.

There is no plus or minus on the scale. In the service, a negative turn is to the left as the camera looks, and which
way this motor turns for that isn't known until it moves.

**Setting the middle.** The horn only fits on the shaft in steps, so the pointer won't land exactly on 0. The scale is
therefore also a [paper sheet](drawings/faces-real-size.svg). Cut it out, and with the service holding the motor at its
middle and nobody touching the pointer, note what the printed scale says. Then take the power off, turn the paper by
that much, and tape it down. The paper is also easier to read than marks pressed into black plastic. Filling the printed
marks with a white paint marker works too.

![The two paper scales, with a 50 mm line](pictures/paper-scales.png)

## What goes with it

| For each motor | Size | Note |
|---|---|---|
| Holder | 104 wide, 74 high as printed, 80 to 110 g | `cut/motor_bench_holder.stl` |
| Pointer | 51 long, 2 g | `cut/motor_bench_pointer.stl` |
| Two-armed horn and its centre screw | from the motor's bag | DFRobot's photo shows them; no sizes are given |
| Ear screws | 2, M2, 6 to 8 mm long, **never over 10** | the bag's own two self-tapping screws, or the M2 x 6 in [the mechanical parts](../parts.md) |
| Small cable ties | 3, 100 x 2.5 mm | two on the pointer, one for the leads |
| G-clamp, 50 mm | 1 | already listed in the mechanical parts |

## Putting it together

Do all of this with the motors' supply off.

1. Print the small sample first and try the motor and one ear screw in it. That is the cheapest way to find a wrong size.
2. Put the motor in from behind and screw it in by its two ears. Stop when the ears lie flat. The plastic strips if you
   go on.
3. Fit [the probe's clip](../motor-probe-clip/README.md#putting-it-on-and-taking-it-off). It has to come after the
   screws, because its ties cover the way to one of them.
4. Push the horn onto the shaft with its long arm up, and put in its centre screw.
5. Lay the pointer over the horn and pull a small tie round both on each side of the shaft. Cut the tails off short.
6. With the power off, turn the pointer slowly by hand through its whole range. It must touch nothing. DFRobot's page allows
   this: "users can manually make the servo rotate in 360 degrees". It doesn't say how gently, so don't force it.
7. Tie the leads to the foot with a little slack, then clamp the foot down.
8. Push the top of the plate sideways, hard. If the foot moves, it isn't clamped.

## Printing it

Print it in **PETG**, as the other bench stands are. Only the ears touch the holder, and the room round the case is
0.3 mm, so it stays cooler than the clip does. PLA is fine for the sample, and not for a holder that runs.

| Setting | Holder | Pointer |
|---|---|---|
| Lies on | the scale, face down, as the file is saved | its flat top, as the file is saved |
| Supports | none | none |
| Layer | 0.2 mm, 0.4 mm nozzle | 0.2 mm |
| Walls and infill | 4 walls, 30 per cent | 4 walls, 100 per cent |
| Brim | 5 mm, since it stands 74 mm high with the foot in the air | 5 mm |
| Heat | the slicer's own PETG setting for the Adventurer 5M Pro | the same |

No slicer was run, so the time isn't known. The settings are our choice, not a maker's.

![The holder as it lies on the bed, scale down](pictures/holder-as-printed.png)

![The pointer as it lies on the bed](pictures/pointer-as-printed.png)

## The sizes, and the room left round them

![The holder from the front and from the side, with its sizes and a 50 mm line](pictures/holder-real-size.png)

[drawings/views-real-size.svg](drawings/views-real-size.svg) is the same sheet at its real size. Print both sheets at
100 per cent on A4, landscape, and check that the line is 50 mm long.

| Fit | Drawn | Room |
|---|---|---|
| Case, 22.9 x 12.2, through the plate | 23.5 x 12.8 | 0.3 each side, 0.15 with the printer 0.15 out |
| Ear screw in its hole | 1.8 | an M2 screw cuts its own thread; tried on the sample |
| Horn's arm in the pointer | a groove 7 wide at its mouth | takes 3 to 6.5 wide |
| Horn's middle in the pointer | 8.4 across | 0.7 each side, for a ring taken as 7 |
| Pointer over the scale | 3.0 | the horn may sit 2 lower than drawn and still clear |
| Pointer's tip over the table | 5.8 | |
| Foot for the clamp | 22 deep, 104 wide, 35 high | |

## What to measure first, and what to do when it's wrong

| # | Measure | Drawn for | If it fails |
|---|---|---|---|
| 1 | The case's length and width at the ears | 22.9 x 12.2, up to 23.3 x 12.6 | send me the number, `SV` |
| 2 | The ears' two holes, middle to middle, and their width | 28 apart, 2.0 wide | up to 0.3 out still goes in; more, send me the number, `EAR_H` |
| 3 | The shaft's middle from the end of the case nearest it | 6.05 | the scale is centred on it: over 0.5 out, send me the number, `SV_X0` |
| 4 | The ear screws' width, length and head | 2.0, 6 to 8, head to 4.6 wide and 1.6 high | wider, set `EAR_PILOT` to 0.2 under it; over 10 long, don't use it |
| 5 | With the horn pushed home, its front face over the ears' front | 13 | 11 to 15 is fine. Otherwise send me the number, `HORN_TOP` |
| 6 | The horn's arm 9 from the middle: its width, and how far each arm reaches | 5 wide, at least 11 long | 3 to 6.5 wide fits; shorter arms can't take the ties, so send me both |
| 7 | The raised ring and screw head in the horn's middle | under 8.4 across | send me the number, `HUB_D` |
| 8 | Your table's edge, and how deep the clamp reaches | up to 40 thick, at least 10 deep | use the screw holes and a board |
| 9 | Your eyes to the plug's place on the bench | up to 1.3 m | send me the distance, and the numbers grow, `NUM` |

"Send me the number" means the mechanical engineer changes the source and exports again.

## The files

| Path | What it is |
|---|---|
| `motor-bench-holder.scad` | the source; it reads the clip's source to check against, and changes nothing in it |
| `cut/` | the holder, the pointer and the small sample as STL, each with the SHA-256 of its source in `.src` |
| `drawing.scad`, `drawings/` | the two sheets at their real size |
| `pictures/` | renders of the model |
| `export.sh` | exports the parts, runs the checks and draws the pictures |

The checks look for plastic shared between the holder and the motor, the clip with its ties and lead, a straight
screwdriver, the clamp and the table. They turn the pointer, the horn and its ties through the full circle against all of
that, also with the horn 2 mm lower than drawn. They try the motor and the clip at three places on their way in, and look
for anything printed over air. All 24 checks passed on this source, and seven of those are known-bad cases that had
to be caught. They prove the model, not the part.

## Sources

Read on 22 December 2026: DFRobot's SER0047 page, https://www.dfrobot.com/product-1971.html, and its data sheet with the
drawing and the torque, a copy of the product page dated 2-17-20, https://static.chipdip.ru/lib/350/DOC011350844.pdf.
The rule of 1 in 200 for lettering came from a search's summary that credits the FAA, and its page wasn't opened. The
turning gears' 18 and 36 teeth are in the housing's own source, `pipe.scad`.

---
[Docs index](../../../docs/README.md) · Related: [the housing](../housing.md), [the probe's clip](../motor-probe-clip/README.md), [mechanical parts](../parts.md), [the bench motor kit](../electronics/bench-motor-kit.md)
