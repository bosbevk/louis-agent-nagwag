# The motor bench holder

This is a reference: the printed holder that keeps one bare SER0047 motor still on the bench, with a pointer on its
shaft and a scale of degrees round it, how it goes together, how to print it, and what to measure first.

![The motor bench holder at a glance: how it holds the motor, what the scale shows, what keeps it still, and what is still open](diagrams/motor-bench-holder-overview.svg)

**It is draft 0.2, and nothing here has been printed, fitted or measured.** Its shape is draft 0.1's; what changed is
the rules for the horn, the screws, the clamp and the middle. The motor's sizes come from DFRobot's own drawing, the
horn's are guesses, and the pictures are renders of the model. A render can't prove a fit.

| Piece | Print now? | On a motor with power? |
|---|---|---|
| **The small sample** | **Yes, in PETG**, with the holder's settings | it only tries the fit |
| **The holder** | **Not yet.** It waits until the sample fits and measures 1 to 4 pass. Print one, and the second when everything has fitted cold | **Not yet.** It waits for a sample and a holder that fit, and for the shove test and the hand-turn test with the holder clamped |
| **The pointer** | **No, not from the file that is here now.** It is drawn round a guessed horn. Measure the real horn, set its numbers, run `export.sh`, and print that one | **Not yet.** It waits for all of that, and the motor's first start is done without it |

The probe's clip and the electronics side's own checks, the motors' switch among them, come before any power too.

A motor on the bench must not lie loose while it turns, and you want to see for yourself whether it went where the
service says it did. The holder does both. Print two, one for each motor.

![The holder from the front, with the pointer at the middle of the scale](pictures/holder-from-the-front.png)

## How it holds the motor

The plate leans back 25 degrees so that you can read it standing up. The motor goes in from behind, its shaft end
first, until its two ears lie flat on the plate's back. A screw through each ear goes into the plate. The shaft comes
out at the front.

Behind the plate, everything the motor needs stays open. The [probe's clip](../motor-probe-clip/README.md) sits on the
side that faces up, with its ties and the probe's lead. The motor's own wires come out beside it. Both leave on the
left, seen from the front, and a cable tie through the two slots in the foot holds them, so a tug on a lead stops there.

The side with the label faces down, 17 to 25 mm above the foot. That space is where the soft bag of warm water goes in
[the warm-water test](../electronics/bench-motor-kit.md#the-warm-water-test-is-the-probe-really-pressed-on).
So the test is done with the motor in its holder and the clip in its final place, and the clip then stays on.

![The holder from behind: the motor in the plate, the probe's clip on it, and the foot with its slots and screw holes](pictures/holder-from-behind.png)

## Clamp it down, always

**The holder must be clamped or screwed down before the motor gets power.** DFRobot gives the motor 1.5 kg·cm, up to
1.6, when it is held still at 6 V, which is about 0.16 N·m. That tries to roll the holder over sideways, and it would
take about 280 g sitting on it just to resist. The print weighs 80 to 110 g. So a loose holder can tip at full torque.

**Best:** screw both holders to one board, about 300 x 400 mm and at least 15 mm thick, scales towards you, and clamp
the board's front corners to your table. Set the holders at least 20 mm back from the board's front edge, so that no
clamp comes near a pointer. The board's 400 mm side runs along the table's edge. Leave at least 50 mm of board free
outside each holder, for the clamps.

**Without a board:** set the holder's right side, seen from the front, along the table's edge. Clamp the last 22 mm of
the foot from that side, at least 15 mm in, and read from the end of the table. The leads leave on the left. No plug may
hang over an edge. This suits one holder; for both motors at once, use the board.

How hard to clamp comes from sums, not tests, and they count double for a motor that suddenly turns the other way.
Against tipping, about 20 N is enough for a clamp 15 mm in from the side. The motor also tries to twist the holder round
on the table, and against that one clamp needs about 80 N, with a friction of 0.3, which I assumed. Both are ordinary
hand-tight for a G-clamp, but a clamp that is only nipped up isn't enough, so do the shove test. The strip at the back of
the foot is 22 mm deep and 104 mm wide, and clear up to 35 mm above it. How deep the 50 mm G-clamps in
[the mechanical parts](../parts.md) reach isn't known, because the shop's page didn't load.

## Keeping the pointer clear, and on

DFRobot's page gives the motor a longest travel of 220 degrees, and it warns that blocking it damages it for good. So
there is no stop anywhere. In the model the pointer goes all the way round and touches neither the plate, the
screws, the clip nor the table. It passes 3 mm in front of the scale and 5.8 mm above the table at its lowest.

**That holds only for a pointer drawn round the real horn.** The horn's sizes work together: a horn that sits 2 mm lower
than drawn and an arm only 3 mm wide would together take the whole 3 mm away. So the file here isn't printed, and the
gap is checked again on the real one: 2 mm or more, all the way round.

The pointer isn't glued or pushed on. It sits over the motor's own two-armed horn, in a shallow groove that takes an
arm 3 to 6.5 mm wide, and two small cable ties go round pointer and horn, one on each side of the shaft. Both heads sit
on the front face, never behind or at the side, because a head behind the horn hits the motor. The horn is held by its
own centre screw, which you reach through the hole in the pointer. **Check the screw and both ties, and keep your face
out of line with the pointer, before each run. No hand goes near the pointer, the paper or the plate while the 24 V is
in.** A finger in the pointer's way stalls the motor, and that can cook its winding in seconds.

## Reading it

The scale has 0 in the middle, a line every 5 degrees and a longer one every 10, out to 90 on each side. The thick lines
at 35 are the head's own limit, with an arc drawn between them. **On this bench there are no gears and the software counts
bare motors, so read the 35 for both.** The 70 is for later, once the software holds the gears. In the finished Eye the
turning motor drives the head through gears of 2 to 1, so its own shaft turns 70 when the head turns 35. Today a motor
that goes on to 70 is a fault.

The numbers are 6.5 mm high, which a common rule of 1 in 200 makes readable from about 1.3 m. Nobody has written down
where you stand at the 24 V plug, so that distance is my assumption. Turn the scale to face you.

**Read the blade's lower edge, the one nearest the scale, from straight in front.** That edge is 3 mm off the scale, so
from 20 degrees to one side it reads about 2 degrees out. The blade's top edge stands 11 mm off, and from there it is
about 6 degrees out. From straight in front, expect to read it to about 1 degree. DFRobot allows the motor itself up to
3 degrees between left and right.

There is no plus or minus on the scale. In the service, a negative turn is to the left as the camera looks, and which
way this motor turns for that isn't known until it moves.

**Setting the middle.** The horn only fits on the shaft in steps. DFRobot doesn't give the number of teeth, and its photo
shows 17 to 21, so the nearest step can be up to about 11 degrees off 0. The scale is therefore also a
[paper sheet](drawings/faces-real-size.svg), and turning the paper takes that error out. It can't mend a horn put on
before anybody knew where the shaft stood, so the horn and pointer stay off for the first turn, as step 8 says. From
then on read only the paper.

After the paper is set, the pointer must come back to within 3 degrees of 0. That is 1 degree for setting the paper by
eye, 1 for reading the pointer, and 1 for where the motor stops, since the service may leave each turn half a degree out
and this compares two turns. A mark of 1 degree would fail a good one. DFRobot's own 3 degrees, between left and right,
is about the ends of the travel and isn't part of this.

![The two paper scales, with a 50 mm line](pictures/paper-scales.png)

## What goes with it

| For each motor | Size | Note |
|---|---|---|
| Holder | 104 wide, 74 high as printed, 80 to 110 g | `cut/motor_bench_holder.stl` |
| Pointer | 51 long, 2 g, with the guessed horn | not `cut/motor_bench_pointer.stl` as it is now; export it again first |
| Two-armed horn and its centre screw | from the motor's bag | DFRobot's photo shows them; no sizes are given |
| Ear screws | 2, M2, 6 to 8 mm long under the head, **never over 8** | the bag's own two self-tapping screws, or the M2 x 6 in [the mechanical parts](../parts.md) |
| Small cable ties | 3, 100 x 2.5 mm | two on the pointer, one for the leads |
| Wood screws, for the board | 2, 4 mm, shorter than the foot and the board together: 16 mm for a 15 mm board | four for both holders are in [the order list's home table](../electronics/order-list.md#look-for-these-at-home-first) |
| The board | one for both holders, about 300 x 400 mm, at least 15 mm thick | in the same table |
| G-clamps, 50 mm | 2 for the board | already listed in the mechanical parts |
| Paper scale and paper flag | one of each | the scale is on [the sheet](drawings/faces-real-size.svg); the flag is a strip of plain paper 3 x 100 mm |

**Tools:** a thin screwdriver with a shaft of 75 mm or more, cross-head for the bag's screws or slotted for the M2 x 6;
side cutters; small pliers for the ties; a caliper; a 2 mm drill; a torch; scissors, tape and a fine pen; a printer at
100 per cent. For a board: a drill and a larger screwdriver. Nothing here is soldered.

## Putting it together

All the work by hand here is done with the motors' supply off. Fit the motor and the clip with the holder in your hand,
before it is clamped.

1. Print the sample in PETG, with the holder's settings, and try the motor and one ear screw in it. If the wall beside a
   hole whitens or bulges, or the screw won't bite, stop and send me a photo.
2. Put the motor in from behind and screw it in by its two ears. Stop when the ears lie flat. The plastic strips if you
   go on.
3. Fit [the probe's clip](../motor-probe-clip/README.md#putting-it-on-and-taking-it-off). It has to come after the
   screws, because its ties cover the way to one of them.
4. Do [the warm-water test](../electronics/bench-motor-kit.md#the-warm-water-test-is-the-probe-really-pressed-on) now,
   with the holder in its tray, before it is fixed down and before the motor's plug goes in. The clip then stays on.
5. On the table, lay the pointer over the horn and pull a small tie round both on each side of the middle. Both heads on
   the front face, never behind or at the side. Cut the tails off short. If this pointer will be used for the small push,
   CR-2, do [the ties' test with 200 g](#pulling-the-pointer-sideways-with-a-thread) now, before the horn goes on the
   shaft. Then take the thread off until CR-2, so it can't catch on anything.
6. Tie the leads to the foot with a little slack, then fix the holder down, to the board or with the clamp. Push the top
   of the plate sideways, hard, and try to twist the whole holder. If the foot moves, it isn't clamped.
7. Try it cold. Push the horn with its pointer onto the shaft, put in the centre screw, and turn it slowly by hand
   through its whole range. It must touch nothing, and the gap over the scale must be 2 mm or more all the way round.
   DFRobot's page allows this: "users can manually make the servo rotate in 360 degrees". It doesn't say how gently, so
   don't force it. Then take the horn and pointer off again.
8. Set the middle, as the next part says. It needs power, so everything in the table at the top comes first.

### Step 8, the middle

**No hand goes near the flag, the pointer, the paper or the plate while the 24 V is in.** Before every touch, end the run
as [every run ends](../electronics/bench-motor-kit.md#stage-3-the-ser0047s-on-the-device-service): stop the service, see
the LED go dark, take the 24 V out. Then wait 10 s.

**First the flag.** The motor's first turn is made with the horn and pointer off and a paper flag on the bare shaft,
because a bare shaft shows nothing on a film. Put the paper scale on with its 0 straight up, line up its round edge with
the plate's, and tape it lightly. Then lay the strip of paper round the outer end of the shaft, bring its two halves out
together as one arm, and tape them. A strip wrapped like that shows you only its thin edge, so give the arm a quarter
turn close to the shaft until its flat side faces you, and tape the twist. Cut it to a point that ends on the scale's
lines, about 38 mm from the shaft. It must touch nothing else.

The strip is 3 mm wide because the shaft stands only 4 mm out of the motor. That leaves 1 mm free behind it, and in the
model the flag then goes all the way round clear of everything: 3.5 mm in front of the plate, and 4 mm above the table at
its lowest. A strip 4 mm wide would rub on the motor.

Before the first turn, with the power off, the flag must stand at the angle the service's last note gave, on the side
that the turning by hand showed. If it doesn't, take it off and tape it on again at that angle, without turning the
shaft. Only then draw a pen line across the shaft's end and the tape, so that a slip shows. The film of that turn is read
from the flag. If the turn didn't land, the horn stays off.

**Then the horn.** When that turn has landed, end the run and take the flag off. Without turning the shaft, push the horn
on at the step nearest 0, with the pointer already tied to it. Hold the horn still while you put in its centre screw
through the pointer's hole. If the pointer stands more than 11 degrees from straight up, another step is nearer: take it
off and fit it again.

**Then the paper, still with the power off.** Turn it, without moving the pointer, until its own 0 is under the pointer.
Line up its round edge with the plate's and tape it firmly.

**Then look, hands off, with one person at the 24 V plug.** At the next start, once the motor holds its middle, the
pointer must stand within 3 degrees of 0. Write down where it stands, even when it passes. If it is further off, end the
run and set the paper again. From then on read only the paper.

### Turning the shaft by hand with a bare horn

The bench plan's case AW-3 turns each shaft slowly by hand, about 30 degrees one way and 60 back, with a horn on it and no
pointer. **Before every turn, and before the horn goes on or comes off, end the run as in step 8 and wait 10 s.** A motor
with power holds its shaft, and forcing it can damage it. The bare horn itself is fine, and it may stay on for that
motor's starts, photos and notes. In the model a bare horn and a fingertip at each end of its arm clear the plate, the
screws, the motor and the clip all the way round. Use another horn from the motor's bag, with arms no longer than 25 mm,
so the pointer can stay tied to its own. Push it fully home, without its centre screw. Turn it with a finger at both ends
of the arm, or on one arm close to the middle, by hand only, and stop if it won't move easily. Pull it straight off
afterwards. Hands are away before the 24 V goes in, as always.

### Pulling the pointer sideways with a thread

The bench plan's case CR-2 hangs a small bag of coins on the pointer to see what a small push costs, at 30, 60 and 90 g.
**By my sums the pointer, its ties, the horn and the holder carry 90 g**, once the ties have passed the test below. Nothing
of this has been tried. This part says where things sit. The plan has the steps and their order. **Before you touch the
thread, the rod, the bag or its box, change a weight or look closely at the pen line, end the run as in step 8 and wait
10 s.** While the 24 V is in, never catch or steady the bag.

| What | At 90 g, with the rod's friction taken as half as much again | It can take |
|---|---|---|
| Pull on the thread | 1.3 N | |
| Turning force on the shaft, 35 mm out | 0.31 kg·cm, 0.47 with the friction | the motor stalls at 1.2 to 1.6 |
| Bending of the blade, at its root | about 1.7 MPa; the tip bends 0.1 mm, or 0.2 degrees | 39 to 42 MPa, where a printed PETG of Prusa's gives way |
| The groove pushing itself off the horn | about 4 N at each tie | a tie of this size holds 80 N; pulled tight by hand, not known, so test it |
| Tipping the holder | 0.10 N·m | loose, the lightest print only about 0.04, so it must be clamped. The clamp is set for 0.32 |
| Twisting the holder on the table | 0.06 N·m | under half of what the clamp is set for |

**The thread.** Use plain polyester sewing thread, doubled. Tie it round the blade 35 mm from the shaft, which is 3 mm in
from the tip: two turns and a double knot, with the knot on the side that faces you. Wrap one narrow strip of tape round
the blade over it, so it can't slide off the tip. Trim the ends, so nothing hangs towards the scale. The thread then
runs level and 7 mm in front of the plate, and in the model it touches nothing.

**The rod.** It is the smooth round shaft of a slim screwdriver, 3 mm thick and 75 mm long. It lies from front to back
across the top of an upright piece of wood, with its handle to the back, held by tape round the wood. The wood is about
40 mm wide, 20 mm thick and 120 long. Two wood screws hold it to the end of the board, its top 71 mm above the board and
its front edge 60 mm behind the board's front. Put the shaft along the wood's outer edge, 20 mm past the board, with the
rest of it sticking out at the front. Put one turn of tape on the shaft at each side of the thread, 10 mm apart, so it
can't wander.

- The top of the shaft is level with the thread at the pointer, within 3 mm. In the model that is 74 mm above the board.
  Measure it on the real pointer.
- The thread goes straight across, side to side, so it crosses the shaft about 47 mm behind the board's front edge when
  the holder is 20 mm back. The front clamp stays in front of that.
- That end of the board is level with the table's end, so the bag hangs free beside the table. Its box stands on a chair
  there.
- The bag hangs at least 150 mm below the shaft. By my sums a motor that runs the wrong way pulls in at most 49 mm.
- With the pointer at home, the bag hangs at least 4 mm clear of its box. At 35 mm from the shaft, 10 degrees of turning
  lifts the bag 6 mm and 15 degrees lifts it 9, a little less if the thread stretches.

**Try the ties first, on the table, with 200 g.** Before that horn goes on the shaft, draw a pen line across horn and
pointer. Hold the horn's middle in small pliers and hang 200 g from the thread for a minute, pulling sideways. If the line
breaks, fit new ties and try again. Look at the line again after every weight.

Why so much: at 90 g the friction at the rod can make the pull as much as 135 g, and that half is itself a guess. 200 g is
half as much again as that, and still loads the blade to only about 2.5 MPa.

It needs no solder and no new print. The piece of wood and its two screws, about 4 x 40 mm, are in
[the order list's home table](../electronics/order-list.md#look-for-these-at-home-first). Drill a thin hole for each
screw first, or the board's edge may split. The screwdriver is on [the mechanical parts](../parts.md) list, and so is
masking tape. A rod needs the board: without one there is nothing to fix it to.

## Printing it

Print it in **PETG**, the sample too, as the other bench stands are. Only the ears touch the holder, and the room round
the case is 0.3 mm, so it stays cooler than the clip does. A PLA sample would show the window's size but not the screw
holes, which come out differently in PETG. Only 1.35 mm of plastic stands between each hole and the window.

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
| Pointer over the scale | 3.0, once it is exported for the real horn | 2 or more on the real one, all the way round |
| Tie behind the horn to the motor | 2.4 at the motor's raised round part | see measure 6 |
| Ear screw past the front of the plate | 0.3 for one 8 long | 2.7 to the pointer's blade |
| Pointer's tip over the table | 5.8 | |
| Foot for the clamp | 22 deep, 104 wide, 35 high | |
| Bag of warm water, between the foot and the motor | 17 to 25 | 12 to 20 under the ties' heads |

## What to measure first, and what to do when it's wrong

**Take all of these with the motors' supply off. If the motor has been run, end the run as in
[step 8](#step-8-the-middle) and wait 10 s first.** Some of them put your hands on the horn and the shaft.

| # | Measure | Drawn for | What to do with it |
|---|---|---|---|
| 1 | The case's length and width at the ears | 22.9 x 12.2, up to 23.3 x 12.6 | bigger: send me the number, `SV` |
| 2 | The ears' two holes, middle to middle, and their width | 28 apart, 2.0 wide | up to 0.3 out still goes in; more, send me the number, `EAR_H` |
| 3 | The shaft's middle from the end of the case nearest it | 6.05 | the scale is centred on it: over 0.5 out, send me the number, `SV_X0` |
| 4 | The ear screws' width, length under the head, and head | 2.0, 6 to 8, head to 4.6 wide and 1.6 high | wider, set `EAR_PILOT` to 0.2 under it; over 8 long, don't use it |
| 5 | With the horn pushed home, its front face over the ears' front | 13 | set `HORN_TOP` to 21 plus this number, whatever it is |
| 6 | The horn's arm 9 from the middle: its width, its thickness, and the space behind it down to the motor's raised part | 5 wide, 2 thick, 3.5 behind | set `HORN_T` to its thickness. The width is only a check: 3 or more. Under 3 wide, or under 2.1 behind, send me all three |
| 7 | The arm just outside the raised ring, where a tapered arm is widest | 5, up to 6.5 | set `HORN_W` to this number, since the pointer rests there. Wider won't lie in the groove: send me the number |
| 8 | How far each arm reaches from the middle | each arm 11 to **15** long | set `HORN_R` to the longer one; outside that, send me both |
| 9 | The raised ring and screw head in the horn's middle | under 8.4 across | send me the number, `HUB_D` |
| 10 | Your table's edge, and how deep the clamp reaches | edge up to 40 thick, or 25 with a 15 mm board on it; at least 15 deep | use a bigger clamp |
| 11 | Your eyes to the plug's place on the bench | up to 1.3 m | send me the distance, and the numbers grow, `NUM` |
| 12 | The teeth on the brass shaft: count them | about 20; a photo shows anything from 17 to 21 | write the number down. It sets how finely the horn can be placed, which the finished Eye's gears need |

Measures 5 to 9 are for the pointer. Set the numbers, then run `export.sh` and print the pointer from that export only.
If the script doesn't end with "all ok", don't print it, and send me what it said. With the pointer on, the gap over the
scale must be 2 mm or more all the way round.

"Send me the number" means the mechanical engineer changes the source and exports again.

## The files

| Path | What it is |
|---|---|
| `motor-bench-holder.scad` | the source, with the horn's sizes near its top; it reads the clip's source to check against, and changes nothing in it. Its comment on `HORN_W` still says 9 from the shaft; measure 7 is right, and the comment is put right when the horn's sizes go in |
| `cut/` | the holder, the pointer and the small sample as STL, each with the SHA-256 of its source in `.src`. **The pointer's is for a guessed horn: don't print it** |
| `drawing.scad`, `drawings/` | the two sheets at their real size |
| `pictures/` | renders of the model |
| `flag-and-thread.scad` | the checks of the paper flag, the bare horn and the thread, over the same source |
| `export.sh` | exports the parts, runs the checks and draws the pictures. It keeps a print file as it was when its shape is the same, facet for facet |
| `history/` | each draft's source, as it went to review |

The checks look for plastic shared between the holder and the motor, the clip with its ties and lead, a screwdriver with
its handle, the clamp and the table. They turn the pointer, the horn and its ties through the full circle against all of
that, then draw the pointer again for a horn that sits 2 mm lower and 2 mm higher, with the arm at its narrowest, widest,
shortest and longest, and turn those too. They try the motor and the clip at three places on their way in, the four heads
of two pairs of joined ties, and anything printed over air. They turn the paper flag and a bare horn with two fingertips
all the way round too, and run the thread out to its rod. The script also tries its own comparison of two print files, on
empty and broken ones too. All 59 checks passed on this source, and 21 of those are known-bad cases that had to be
caught, among them the reviewer's own. They prove the model, not the part.

## Sources

Read on 22 December 2026: DFRobot's SER0047 page, https://www.dfrobot.com/product-1971.html, and its data sheet with the
drawing and the torque, a copy of the product page dated 2-17-20, https://static.chipdip.ru/lib/350/DOC011350844.pdf.
The rule of 1 in 200 for lettering came from a search's summary that credits the FAA, and its page wasn't opened. The
turning gears' 18 and 36 teeth are in the housing's own source, `pipe.scad`. Two figures for the sideways pull came from a
search's summary, and the sheets weren't opened: 80 N for a 2.5 x 100 tie, from TME's sheet, and 39 to 42 MPa for Prusa's
PETG V0, a flame-safe kind and not the black PETG that will be used.

---
[Docs index](../../../docs/README.md) · Related: [the housing](../housing.md), [the probe's clip](../motor-probe-clip/README.md), [mechanical parts](../parts.md), [the bench motor kit](../electronics/bench-motor-kit.md)
