# The screw test piece

This is a how-to: print one small piece, turn three kinds of steel screw in and out of it, and find out whether they
hold in ASA before any part of the Eye is printed.

![The screw test piece at a glance: what it copies, how it prints, what to do with it, and what it can't show](diagrams/screw-test-piece-overview.svg)

**It is draft 0.1, and it hasn't been printed or tried.** The Eye is built without brass inserts, so nearly every screw
cuts its own thread straight into the plastic. Nobody has shown yet that this works in ASA on this printer. The two
prints made so far, [the PIR's holder](../bench/2026-12-22-pir-holder-pla/README.md) and [the Pi's bracket and
stand](../bench/2026-12-22-pi-bracket-and-stand-pla/README.md), were PLA, and how their screws gripped wasn't written
down. So this is the first thing to print.

**PLA can't stand in for ASA here.** PLA is stiffer, so a screw turns in harder and splits a thin wall sooner, and its
holes close up by another amount as they print. A PLA piece would answer the question for PLA only.

![The piece as it prints, with the strip in front of it](pictures/piece-as-printed.png)

## What the holes copy

Each row is a real hole of [the housing without inserts](../housing.md#with-brass-inserts-or-without), with the same
lead-in and the same plastic at its thinnest side. The depth is the same too, but for row D. It also prints the same way
round, because that decides how much a hole closes up. The three columns are three widths: **0** as the housing draws it, **-** 0.1 mm
narrower and **+** 0.1 mm wider. If 0 turns out wrong, its neighbour shows which way to go.

| Row | The real hole | - / 0 / + | Hole deep | Plastic at its thinnest | Prints |
|---|---|---|---|---|---|
| **A** | the pipe's seam, opened at every service | 2.1 / 2.2 / 2.3 | 4.6 | 1.9 beside it, 1.4 behind | lying sideways |
| **B** | the camera's carrier into the ball's front half | 2.35 / 2.45 / 2.55 | 5.8 | 2.5 | upright, opening on top |
| **C** | the three posts that close the ball, the thinnest wall round an upright M2.5 | 2.35 / 2.45 / 2.55 | 5.6 | 1.8 | upright, opening on top |
| **D** | the camera's cover into its carrier | 2.35 / 2.45 / 2.55 | 4.1; the real one goes right through, 4.7 | 2.0 beside it, 0.6 behind | upright, opening on the bed |
| **E** | the PIR's board into its holder, the thinnest wall round any M2 | 1.85 / 1.95 / 2.05 | 4.6, right through | 0.8 | upright, opening on the bed |

**Row D stops where the real hole doesn't.** The carrier's two holes for its cover go right through its 4.7 mm, and here
0.6 mm of plastic closes the end. The screw's tip never gets that far in either, so row D still copies the width, the
lead-in, the wall beside it and the thread. It doesn't copy the open end.

Rows B and D are the first two real parts, the ball's front half and the camera's carrier. The seam has a row of its own
because its screws come out at every service, so it wears first.

## Print it

Print both files together, in the black ASA. They lie on the bed as they are saved.

| Setting | Value |
|---|---|
| Files | `cut/screw_test_piece.stl` and `cut/screw_test_strip.stl`, one of each |
| Supports | **none.** The slicer would fill the holes of row A with them |
| Layer and nozzle | 0.2 mm, 0.4 mm nozzle |
| Walls and infill | **3 walls, 20 per cent** |
| Brim | 5 mm, on the outside only, so that no brim closes the openings underneath |
| Filament | **Flashforge ASA Basic**, the maker's own profile in the slicer. Not "Generic ASA", which leaves the bed at 60 °C on a textured plate |
| Nozzle and bed | 260 °C, and 105 °C whichever plate is on. Check both numbers, the bed's for the plate you use |
| Fans | **20 per cent at most, everywhere.** The profile leaves two at 80: turn "overhang and bridge fan" and "support interface fan" down to 20 |
| The printer | door and lid closed, its filter on |

**The walls and infill are the ones every ASA piece of the Eye gets.** The slicer's own setting is 2 walls and 15 per
cent, which its maker's guide keeps for parts that carry nothing. With 3 walls, three lines round the hole and three
round the outside meet in anything up to 2.5 mm thick, so the plastic beside each hole is solid at its thinnest side.
It isn't solid all the way round in row A: that hole lies sideways, so there can be infill above and below its three
lines. The real seam can have more of it, since its block is 14 mm tall and this one 10. If a real piece is printed with
other walls, this test says nothing about it.

Flashforge's guide for ASA asks for three things: dry the roll first, 8 to 12 hours at 75 to 85 °C in a dryer, put glue
on the plate, and warm the bed for 15 minutes before starting. The same guide puts the bed at 90 to 100 °C, a little under
its own profile's 105; we keep the profile's. Air the room and don't sit beside it, since ASA gives off fumes. Let the
piece cool with the door shut, then peel the brim off. Don't drill or file the holes.

Sliced with these settings and the brim, the piece weighs 4.68 g and takes 19 min 32 s, and the strip 0.72 g and 3 min
20 s. Together on one plate they weigh 5.33 g and take 22 min 28 s.

## What you need

| Screw | How many, one of them spare | Goes in rows |
|---|---|---|
| M2.5 x 8, steel, slotted | 2 | B |
| M2.5 x 6, steel, slotted | 2 | A, C and D |
| M2 x 6, steel, slotted | 2 | E |

They come out of the same pack as [the Eye's own screws](../parts.md), which has not been ordered. The real seam takes
an x 10 and the ball's posts an x 20, but those pass through thicker plastic first. The short ones here bite as deep in
rows B and E, and 0.1 to 0.2 mm less in A, C and D. You also need a small slotted screwdriver, and nothing that measures torque.

The **strip** is what the screws hold down. It has four steps, and each step has the letters of its rows on it. Always
use the step with your row's letter, since its thickness sets how deep the screw goes. The step marked **AD** serves both
of those rows. Without the strip a screw is too long for rows A and D, and pushes against the plastic behind the hole.

![The strip on row B, with a screw in rows A, B and C](pictures/piece-with-screws.png)

## Try the screws

Use the holes in column **0**, row B first, then C, D and E, and row A last. Touch the - and + holes only when 0 isn't
right.

1. Lay the strip on the hole with its flat side down and the right letter over it. Row A is on the front. Rows D and E are
   underneath, so turn the piece over. It leans that way up, and pressing on it tips it, so lay it on a folded cloth and
   hold it by its sides. **Keep every finger away from behind the hole and out of line with the blade**, in every row: a
   screwdriver slips.
2. Set the screw straight in the hole. The first time there is no thread yet, so press lightly and turn it forwards.
   Every time after that, turn it **backwards** until you feel a small click, and only then forwards. That way the screw
   finds the thread it cut before instead of cutting a second one.
3. Turn it in slowly, with the screwdriver held between your thumb and two fingertips, not in your fist. It should feel
   stiff but even all the way.
4. Stop when the head touches the strip. Then give it **about an eighth of a turn more**, and no further.
5. Pull the free end of the strip firmly with two fingers, and try to turn the strip round the screw.
6. Take the screw out and look at the hole and the plastic round it. Then put it back: **three times in all for rows B,
   C, D and E, and ten times for row A**, with step 5 after the last.

![The same piece from below: rows D and E](pictures/piece-from-below.png)

## What counts as good

A row is good when all of these are true after its last time in:

- the screw went in straight and by hand, and got stiff again at the end, every time;
- the strip sits flat and doesn't move when you pull or turn it;
- the plastic has no crack and no white line, and no layer has opened;
- the screw's slot isn't damaged.

| What you see | What it means | What to do |
|---|---|---|
| The screw keeps turning at the end, or drops in | the hole is too wide | try **-** in the same row |
| It gets stiff again only the first few times, then turns freely | the thread wears out | try **-**. If that wears too, that joint needs another way of holding, and that is worth knowing now |
| It won't start, or you need your fist | the hole is too narrow | stop, and try **+** |
| The plastic whitens, cracks or bulges | the hole is too narrow for that wall | try **+** |
| The post snaps between two layers | the layers don't hold to each other | not the hole's fault. Dry the roll, check the fan, and print the piece again |
| - and + both fail | the width isn't the trouble | stop, and don't print the real part with that hole |

One more question can be answered with the same plastic. When row A's 0 hole has passed, put the M2.5 x 6 in it once more,
now through the step marked **B**. It then has 2.7 mm to bite, a little less than the 3.0 of the screws that hold the
ball's pins. If it still gets firm, those are good too. If it doesn't, write that down, because the pins' screws then
need a closer look.

## What to do with the answer

Write down for each row which of -, 0 and + was good, how often the screw went in, and what the bad ones did. A photo of
each side helps. That goes into [a bench record](../bench/README.md), good or bad.

If 0 is good in all five rows, these holes can stay as they are drawn, and the camera's carrier and the ball's front half
need no change for their screws. If another column is better, the mechanical
engineer changes that number and exports the parts again, before they are printed:

| Row | The number to change |
|---|---|
| A | `M25P` in `pipe.scad` and `own_s` in `ball/eye-draft.scad`, 2.2 |
| B, C, D | `M25U` in `pipe.scad` and `own_u` in `ball/eye-draft.scad`, 2.45. One number serves all three; if the rows disagree, each gets its own |
| E | `PIRM2` and `JBP` in `pipe.scad`, 1.95 |

## What it can't show

- **Heat.** On a 35 °C night with its light on all the time, the camera's air reaches 50 to 57 °C by [the housing's own
  sums](../housing.md#how-heat-builds-up), and warm plastic slowly gives under a pull. This piece is tried in a cool
  room, on one day.
- **Months of holding.** It shows a thread that holds today.
- **Holes further apart or closer together.** The holes stand in rows of three to fit a small piece, not at the distances
  the real ones have. A real part can also pull a little out of line as it cools, so whether two screws meet their two
  holes is something only that part shows.
- **The joints it doesn't copy.** The hub gear's screws end closer to a wall than any row here, the motors' ear screws
  have narrower holes, and the Pi's brass standoffs aren't steel.
- **How hard is safe, as a number.** Bambu Lab's guide gives 0.20 N·m for an M2.5 with 5 mm of thread and 0.13 for an M2
  with 4, in plastics that aren't ASA. The threads here are mostly shorter, and an eighth of a turn by fingertip is a
  careful guess, not a measurement.

## The files

| Path | What it is |
|---|---|
| `screw-test-piece.scad` | the source of both pieces |
| `cut/screw_test_piece.stl`, `cut/screw_test_strip.stl` | the print files, each with its `.src`, the SHA-256 of the source it came from |
| `pictures/` | renders of the model |
| `export.sh` | exports both, runs the checks and draws the pictures |

The checks ask, for all fifteen holes, whether the tip of a screw 0.24 mm too long still stays inside its hole and
whether the strip, the screw's head and the driver have room, and whether all fifteen screws could be in at once. Two
known-bad cases have to be caught. They prove the model, not the thread.

## Sources

Read on 26 December 2026: Flashforge's ABS and ASA usage guide, sections 1, 3, 4 and 5,
https://wiki.flashforge.com/resource/pictures/filament/print_defect_and_solution/abs_and_asa_usage_guide-en.pdf , for the
fan, the walls, the infill, drying, glue, the brim and the fumes; Bambu Lab's guide to screw holes,
https://forum.bambulab.com/t/how-to-design-screw-holes-for-3d-printing/217352 , for the torques, which has no ASA;
and DIN 84's table, https://fasten.it/Norms/Norm/DIN_84 , for the screws' heads. No source was found for a machine screw
in printed ASA, for how often one can go in and out, or for how much a screw's length may be out. The 0.1 mm steps, the
0.24 mm, the three and ten times and the eighth of a turn are ours. The real holes were read from the housing's exported
pieces, draft 0.15, the camera carrier's after its file was put right.

---
[Docs index](../../../docs/README.md) · Related: [the housing](../housing.md), [mechanical parts](../parts.md), [the bench runs](../bench/README.md)
