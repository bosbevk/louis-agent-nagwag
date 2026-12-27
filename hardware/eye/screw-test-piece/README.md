# The screw test piece

This is a how-to: print one small piece, turn three kinds of steel screw in and out of it, and find out whether they
hold in ASA before the parts of the Eye that need them are printed.

![The screw test piece at a glance: what it copies, how it prints, what to do with it, and what it can't show](diagrams/screw-test-piece-overview.svg)

**It is draft 0.1. It has been printed once, and two of its five rows have been tried: B and D each held a screw.** That
print was made on 27 December 2026 in ASA by Fil-X, a South African maker, and from a photo its look was judged good. [What
the screws showed](#what-the-screws-showed) is further down, and all of it is in [the bench
record](../bench/2026-12-27-screw-test-piece-fil-x/README.md).

The Eye is built without brass inserts, so nearly every screw cuts its own thread straight into the plastic. Nobody has
shown yet that this works for all of these holes in ASA on this printer. The two earlier test prints, [the PIR's
holder](../bench/2026-12-22-pir-holder-pla/README.md) and [the Pi's bracket and
stand](../bench/2026-12-22-pi-bracket-and-stand-pla/README.md), were PLA, and how their screws gripped wasn't written
down. So this piece comes first.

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

The seam has a row of its own because its screws come out at every service, so it wears first.

### Which way the holes open

**Not every hole shows from above, and that is right.** Row A opens at the front, in the side of the three tall blocks.
Rows B and C open on top. Rows D and E open underneath: the round posts of row D are closed on top, while row E's holes go
right through, so you can see light through all three. From behind, only B, C and the small ends of E show, and the
columns stand the other way round, with **+** on the left.

### What each row decides

| Row | What waits for it |
|---|---|
| **B** | the ball's front half, where the camera's carrier is screwed in |
| **D** | the camera's carrier, where its cover is screwed on |
| **C** | closing the ball, later |
| **E** | the PIR's holder |
| **A** | the pipe's two shells |

**For the first camera set, rows B and D are enough**, since the ball stays open at the back. But the three posts of row C
are part of the front half too. If row C turns out to need another width, a front half printed before that has to be printed
again before the ball can close.

## Print it

Print both files together, in ASA. They lie on the bed as they are saved. These are the settings of the print of
27 December 2026, read in the sliced file before it was printed.

| Setting | Value |
|---|---|
| Files | `cut/screw_test_piece.stl` and `cut/screw_test_strip.stl`, one of each |
| Supports | **none.** The slicer would fill the holes of row A with them |
| Layer and nozzle | 0.2 mm, 0.4 mm nozzle |
| Walls and infill | **3 walls, 20 per cent** |
| Brim | 5 mm, on the outside only, so that no brim closes the openings underneath |
| Filament | **Fil-X ASA**, 1.75 mm. In the slicer, start from "Flashforge ASA Basic", which was made for another ASA, and set the numbers below |
| Nozzle | 260 °C, the first layer too. Fil-X gives 240 to 260 |
| Bed | **105 °C on the textured plate**, the first layer too. Fil-X gives 90 to 110. Check the number for the plate you use: Flashforge's profile has 60 for a textured one |
| Flow limit, "max volumetric speed" | **9 mm³/s**, the number in Fil-X's own profile. Flashforge's has 18 |
| Fans | 10 to 20 per cent, and off for the first 2 layers. The profile leaves two at 80: turn "overhang and bridge fan" and "support interface fan" down to 20 |
| The printer | door and lid closed, its filter on |

**Look at these numbers again in the slicer's window just before you print.** The slicer has been seen to put its own
profile back after signing in: bed 60, flow limit 18 and two fans at 80. Save a filament of your own in the slicer, call it
Fil-X ASA, and pick it by hand after signing in.

**The walls and infill are the ones every ASA piece of the Eye gets.** The slicer's own setting is 2 walls and 15 per
cent, which its maker's guide keeps for parts that carry nothing. With 3 walls, three lines round the hole and three
round the outside meet in anything up to 2.5 mm thick, so the plastic beside each hole is solid at its thinnest side.
It isn't solid all the way round in row A: that hole lies sideways, so there can be infill above and below its three
lines. The real seam can have more of it, since its block is 14 mm tall and this one 10. If a real piece is printed with
other walls, this test says nothing about it. The same goes for another filament, heat or flow limit, since each can change
how wide a hole comes out.

Flashforge's guide for ASA asks for three things: dry the roll first, 8 to 12 hours at 75 to 85 °C in a dryer, put glue
on the plate, and warm the bed for 15 minutes before starting. The same guide puts the bed at 90 to 100 °C, a little under
its own profile's 105; we keep 105, which Fil-X allows. Air the room and don't sit beside it, since ASA gives off fumes. Let the
piece cool with the door shut, then peel the brim off. Don't drill or file the holes.

Sliced with these settings and the brim, the two together on one plate weigh 5.33 g and take 23 min 10 s.

**The tops look rough, and that is normal.** The letters are cut 0.4 to 0.6 mm deep into very small faces, so the nozzle can
only lay short, broken lines there. Don't change the heat or the flow to smooth them. Push one post of row C sideways with
your thumb, the one in column **-**. It should stay firm. If it snaps between two layers, dry the roll and print again.

## What you need

| Screw, steel | How many, one of them spare | Goes in rows |
|---|---|---|
| M2.5 x 8 | 2 | B |
| M2.5 x 6 | 2 | A, C and D |
| M2 x 6 | 2 | E |

You also need the screwdriver or the key that fits, and a ruler. Nothing here measures torque.

**Any steel screw will do whose head is at most 6 mm wide and 3 mm high, and flat underneath.** Measure it with the ruler.
The head's type doesn't matter then. A wider head comes too close to the camera's ribbon where the carrier is screwed into
the ball: at 6 mm there is 1.5 mm left, and on the strip 1 mm to each side. A higher one takes the room behind the camera's
cover once the ball is closed: at 3 mm there is 1.1 mm left to the motor's holder. These are sums from the model, not
measurements. The model itself is drawn for the slotted screws of [the Eye's own list](../parts.md).

| Head, M2.5 | Widest | High | Turned with |
|---|---|---|---|
| Slotted, a cheese head | 4.5 mm | 1.6 mm | a small slotted screwdriver |
| Cross, a round pan head | 5.0 mm | 2.0 to 2.1 mm, by maker | a PH1 screwdriver |
| Cross, a low and wide truss head | 5.7 mm | 1.6 mm | a PH1 screwdriver |
| Allen, a tall round cap | 4.5 mm smooth, 4.68 ribbed | 2.5 mm | a 2 mm key |
| Allen, a low rounded button | 4.5 to 4.7 mm, by maker | 1.5 mm | a 1.5 mm key |

**Never use a cone-shaped head**, the kind that sinks into the surface. It wedges the hole open and can split the plastic.
Its length is also counted with the head, so it bites less deep than its number says. Use no washer either.

There is no M2 x 6 yet, **so row E waits.**

**Measure one screw of each length with the ruler, from under the head to the tip.** It must be 8 mm or 6 mm. In row D
only 0.3 mm is left past the tip, so a longer screw pushes against the closed end. Then wipe any oil off the screws, since it
may harm ASA; that is our own caution, not a maker's.

Black doesn't change the thread. But if it is black oxide on plain steel, it resists rust only mildly and in dry places. Such
a screw is fine for this test and indoors, and not for the Eye outside. Write down which head you used, because the answer
counts for that kind of screw.

The real seam takes an x 10 and the ball's posts an x 20, but those pass through thicker plastic first. The short ones here
bite as deep in rows B and E, and 0.1 to 0.2 mm less in A, C and D.

The **strip** is what the screws hold down. It has four steps, and each step has the letters of its rows on it. Always
use the step with your row's letter, since its thickness sets how deep the screw goes. The step marked **AD** serves both
of those rows. Without the strip a screw is too long for rows A and D, and pushes against the plastic behind the hole.

![The strip on row B, with a screw in rows A, B and C](pictures/piece-with-screws.png)

## Try the screws

Use the holes in column **0**: rows B and D first, for the camera, then C, then E once there is an M2 x 6, and row A last.
Touch the - and + holes only when 0 isn't right.

**Holding a cross screwdriver.** The bit must fill the cross without play. PH1 is the size for the two cross heads in the
table; a screw from a laptop may need a smaller one. Lay the piece on a folded cloth, press firmly and straight down the
screw, and turn slowly. If the bit starts to climb out, stop, and press harder before you turn on, because a slipping bit
ruins the cross.

**Holding an Allen key.** Put its **long arm** in the socket, straight and all the way in, and twist that arm between two
fingertips. Never turn it by the short arm as a lever: that is far too strong for plastic, and in the ball the long arm would
sweep into the camera's ribbon. If the key has play in the socket, it is the wrong size.

1. Lay the strip on the hole with its flat side down and the right letter over it. Row A is on the front. Rows D and E are
   underneath, so turn the piece over. It leans that way up, and pressing on it tips it, so lay it on a folded cloth and
   hold it by its sides. **Keep every finger away from behind the hole and out of line with the blade**, in every row: a
   screwdriver or a key slips.
2. Set the screw straight in the hole. The first time there is no thread yet, so press lightly and turn it forwards.
   Every time after that, turn it **backwards** until you feel a small click, and only then forwards. That way the screw
   finds the thread it cut before instead of cutting a second one.
3. Turn it in slowly, with the screwdriver or the key's long arm held between your thumb and two fingertips, not in your fist. It should feel
   stiff but even all the way.
4. Stop when the head touches the strip. Then give it **about an eighth of a turn more**, and no further.
5. Pull the free end of the strip firmly with two fingers, and try to turn the strip round the screw.
6. Take the screw out and look at the hole and the plastic round it. Then put it back: **three times in all for rows B,
   C, D and E, and ten times for row A**, with step 5 after the last.

![The same piece from below: rows D and E](pictures/piece-from-below.png)

**Too hard** is a push you can't keep up with your fingers, any push sideways, or plastic that turns white. Then the hole is
too narrow: stop, and try **+**. No source gives a safe force for ASA, so this is our own judgement.

## What counts as good

A row is good when all of these are true after its last time in:

- the screw went in straight and by hand, and got stiff again at the end, every time;
- the strip sits flat and doesn't move when you pull or turn it;
- the plastic has no crack and no white line, and no layer has opened;
- the screw's slot or socket isn't damaged.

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

## What the screws showed

On 27 December 2026, in the print of that day, each in column **0**. The screws were black, with a cross in a low round
head about 5 mm wide, which is a rough estimate from a photo:

| Row | Screw | What was seen | Still to do |
|---|---|---|---|
| **B** | M2.5 x 8 | it went in well, and the strip stayed put when pulled and twisted. In and out twice more and still tight, as understood from a short yes | a close look at the plastic round the hole |
| **D** | M2.5 x 6 | its head sat flat, and the strip stayed put when pulled and twisted: "a good fit". In and out twice more, and it still gets firm each time | a close look at the plastic round the hole. Nothing has been reported on cracks or white lines |
| **C, A** | | not tried yet | all of it |
| **E** | | not tried yet | all of it, once there is an M2 x 6 |

This came by photo and by word, not seen by the writer. The photos show nothing odd round the two holes, but a photo can't
show a hairline crack. The print's settings were read in the sliced file before the print; the printer's own values were not
read. The ball's front half was sliced with the same settings but for its supports, so what the rows show counts for it too.
While that half was printing, the printer's screen showed nozzle 260 and bed 105, as in its file. Flow and fans weren't read
off the printer for either print.

**So the camera's carrier and its cover may be printed.** Before the working camera's screws go
into the real parts, look closely at the plastic round B and D for a crack or a white line. Until then neither row counts as
good. Before the ball is closed, row C must be good.

## What to do with the answer

Write down for each row which of -, 0 and + was good, which head the screw had, how often it went in, and what the bad
ones did. A photo of each side helps. That goes into [a bench record](../bench/README.md), good or bad.

If 0 is good in rows B and D, the holes of the first camera set can stay as they are drawn. If it is good in all five, so can
the rest. If another column is better, the mechanical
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
known-bad cases have to be caught. They use the slotted head, 4.5 wide and 1.6 high. The Allen and cross heads, and the limit
of 6 by 3 mm, were worked out by hand from the same numbers. All of it proves the model, not the thread.

## Sources

Read on 26 December 2026: Flashforge's ABS and ASA usage guide, sections 1, 3, 4 and 5,
https://wiki.flashforge.com/resource/pictures/filament/print_defect_and_solution/abs_and_asa_usage_guide-en.pdf , for the
fan, the walls, the infill, drying, glue, the brim and the fumes; Bambu Lab's guide to screw holes,
https://forum.bambulab.com/t/how-to-design-screw-holes-for-3d-printing/217352 , for the torques, which has no ASA;
and DIN 84's table, https://fasten.it/Norms/Norm/DIN_84 , for the screws' heads. No source was found for a machine screw
in printed ASA, for how often one can go in and out, or for how much a screw's length may be out. The 0.1 mm steps, the
0.24 mm, the three and ten times and the eighth of a turn are ours. The real holes were read from the housing's exported
pieces, draft 0.15, the camera carrier's after its file was put right.

Read on 27 December 2026: Fil-X's ASA page, https://www.filx.co.za/products/asa/ , for the nozzle and the bed, and its own
profile for a Bambu P1S, linked from https://www.3dfox.co.za/filx/blprofiles.html , for the flow limit; the tables of
DIN 912, https://fasten.it/Norms/Norm/DIN_912 , and ISO 4762, https://engineersedge.com/iso_socket_head_screw.htm , for the
cap head; Accu, https://accu-components.com/au/socket-button-screws/8089-SSB-M2-5-3-A2 , and Westfield Fasteners,
https://www.westfieldfasteners.co.uk/Standards/ScrewBolt-SHBtn-M.pdf , for the button head, whose standard leaves M2.5
out; the tables of DIN 7985, https://fasten.it/Norms/Norm/DIN_7985 , and ISO 7045,
https://fasten.it/Norms/Norm/DIN_EN_ISO_7045 , for the pan head and its cross; Zoro,
https://www.zoro.com/zoro-select-m25x045-x-6-mm-phillips-truss-machine-screw-passivated-stainless-steel-100-pk-1-mpt-25-6/i/G616461506/ ,
for the truss head; iFixit's guide to bits, https://www.ifixit.com/Guide/Choosing+the+Right+Screwdriver+Bit/93991 , for how one
must fit; and McMaster-Carr, https://www.mcmaster.com/product/91290A115/ , for black oxide and rust.

---
[Docs index](../../../docs/README.md) · Related: [the housing](../housing.md), [mechanical parts](../parts.md), [the bench runs](../bench/README.md)
