# How the pipe with a ball was drawn

![How the pipe with a ball was drawn: drafts 0.2 to 0.6, the look study, drafts 0.7 to 0.9, draft 0.10's tables and the reviews](diagrams/history-overview.svg)

This folder is a record. It keeps every step on the way to [the housing in use](../housing.md), draft 0.16, so that
any number in it can be traced back to the draft and the review it came from. Nothing here is measured or
proved, and nothing here should be printed: the current files are one folder up. Two shapes in here were printed, in PLA, on 22 December 2026: the
PIR holder of drafts 0.11 to 0.13, whose holes didn't line up with the board, and draft 0.14's, which was right. Each draft is in its own folder
with its OpenSCAD source, its picture source, its export script, its STLs with their stamps, its checker's C# source,
its check runs and its pictures, and the mechanical reviews that sat between the drafts are in `reviews/`.

**The ball and box, drafts 0.2 to 0.6** (`draft-0.2-to-0.6/`), all drawn on 21 December 2026, came first. Draft
0.2 was a clean sheet; 0.3 put one strong light inside the ball; 0.4 chose one ordinary 3 W light in an 80 mm ball,
with a light bar left as an add-on for later; 0.5 drew every board; and 0.6 grew the ball to 112 mm with a flat face for
the camera, the thermal sensor and the light, and put the radar and the PIR in the body. Each draft builds on the one
before it, `eye6-draft.scad` including `eye5-draft.scad` and so on down to `eye-draft.scad`, and the `stl` folders and
pictures beside them are their exports and renders. Draft 0.6's ball, exported piece by piece, is in `work/b6/`, where
its own pictures look for it. The notes written beside these drafts are in `notes/`: the proposal for the Eye without
infrared, an earlier heat sum it replaced, the first priced parts list, and `inv.txt`, a list of the bench photos.

**The look study** (`looks/`), on 21 December 2026, drew three outsides round the insides of the ball and box of
draft 0.6: a round pipe with a ball under it, a bar and a disc. `looks.scad` and `new-shapes.scad` draw them in
OpenSCAD, and `src/` holds the small C# picture program that rendered the finished look pictures in `pictures/`; the
plain OpenSCAD renders are in `openscad/` and the first quick previews in `preview/`. Louis picked the pipe with a
ball, 124 mm round and 360 mm high, that day.

**Draft 0.7** (`draft-0.7/`) was the first pipe drawn in full: two half shells standing on the bed, a cap and a wall
collar, the radar behind a flat 3.9 mm window, the turning end with its gears under the pipe, and draft 0.6's ball on
two pins. Its first checker swept the moving parts and slid the parts out, and its runs are `checks.txt` to
`checks5.txt` and the two sweep files. The review of 0.7 found it not ready for a full print. Its biggest finding was
that the hub gear's two screws couldn't be fitted, so nothing held the turning end up; it also found the radar board
not held toward its window and the speaker's posts too shallow.

**Draft 0.8** (`draft-0.8/`) answered that review. The hub gear's screws moved above its teeth; the radar board got
lips, a slot and a silicone dab; the speaker moved up 6 mm; the cap's and the seam's holes were deepened; the gears
became true involutes after the checker showed the old teeth overlapping; and the collar got its clamp, the turning
joint its felt, the joint a 15 mm cable bore and the turning end four drains. The checker began stamping each run
with its source's hash and gained its screw check. What the engineer handed over is in `handback.txt`. The review of
0.8 found it much closer and let test prints S1, S4, S5 and S7 go ahead.

**Draft 0.9** (`draft-0.9/`) answered the second review. The collar clamp's holes were deepened, the hub gear came to
rest on the plate's boss as a thrust face, the pin flanges' pockets were made shallower, both bench stands were
corrected, the radar's lean dropped to 1.5 degrees, the felt became two 1 mm layers squeezed 0.5 mm, and the body's
DS18B20 temperature probe joined the plate. The checker began telling a stale STL by content rather than by file time,
and kept each build's source under `builds/`. Its tables are `handback-tables.md`, and `checks-probe-felt.txt` holds
the probe's and the felt's sweep. The review of 0.9 found it ready for the bench and most of the test prints.

**Draft 0.10** (`draft-0.10/`) keeps its source, `pipe.scad`, and its exports with their stamps, `cut/`; its runs are
in the `runs/` folder one up, beside the later ones. The tables handed to the reviewer,
`draft-0.10/handback-tables.md`, are kept beside them, since [the housing doc](../housing.md) grew from them. It cut the felt's two layers to their own lengths, clipped the probe's board and tied its lead, set the service
path for unplugging it, enlarged the drain patches, renamed the pipe's radius so it no longer hid OpenSCAD's circle
constant, and made the checker keep each run's source under `runs/`.

**Draft 0.11** (`draft-0.11/`) keeps its source and exports, with `pir-overlaps.scad`, which works out the overlaps below. It changed the PIR alone. Louis saw in the slicer that draft 0.10's PIR holder was too
long and too narrow for the sensor. Its frame sat behind the board and ran into the capacitors at the board's corners,
the two pilots for the board's screws were never cut, and the silicone ring stood 0.4 mm into the lens's base. The new
holder sits in front of the board, 47.8 mm long instead of 55.4, and the shell's posts, its ring and the PIR's bench
stand changed with it. So draft 0.10's `pir_holder`, `shell_front` and `bench_pir` must not be printed.

**Draft 0.12** (`draft-0.12/`) keeps a copy of its source, the ball's sources and both sets of exports, with
`ball-overlaps.scad`, which works out the ball's overlaps. Louis had no brass inserts, so it added a second version
that needs none, and kept the first. Three ways to hold the two were weighed: two copies of the source, which would
drift apart; one set of small holes to drill out for inserts, which would have changed the version with inserts; and
one source with a switch, which was picked. The version with inserts kept every shape but the screw holes of four
bench stands, for the radar, the light board, the power board and the Pi, whose holes were too tight or too short for
a screw that cuts its own thread. Measuring the holes also showed three faults in the ball, which is still draft
0.6's: closing screws that end short of their inserts, motor inserts with no plastic round them, and joint-board
screws that bottom. The version without inserts corrected them, and the version with inserts kept them until draft
0.13.

**Draft 0.13** changed only the ball: its two halves in the
version with inserts, and in both versions the thermal holder and the joint board's carrier. `draft-0.13/` keeps
`pipe.scad`, the ball's sources and those four pieces, and every other piece is draft 0.12's. Draft 0.12's two halves
are beside its own source, in `draft-0.12/b7/`. The checker came first. It learned to measure every screw's hole in
the exports, and on draft 0.12 it found the three faults, in the insert version alone, and eighteen more in pieces
both versions share. Its two runs on that draft are `runs/checks-0.12-holes.txt` and
`runs/checks-0.12-no-insert-holes.txt`. Then the ball was corrected. Three ways to close it were weighed. An M2.5 x 25
would reach the inserts where they were, but a longer screw would have to be bought. A screw cutting its own thread,
as in the no-insert version, would hold too, but that thread wears each time the ball is opened, which is what the
version with inserts is there to avoid. The pick was the no-insert version's longer posts with an insert in each one's
lower end, which the M2.5 x 20 already on the list reaches. The motor's inserts got the no-insert version's bosses,
and the carrier's holes now go right through.

Ten of the other eighteen were corrected next. The joint board's two M2 x 6 reached the end of their holes 0.9 mm
early, so its pilots now go right through the carrier, 1.95 wide. The thermal board's four pilots went from 2.1 to
2.45, the size every other M2.5 that prints upright has here. The other two ways were to leave 2.1 until a print
showed how tight it is, or an insert, which the version without them couldn't use. The last eight, in the motors'
ears, wait for the motors' own screws to be measured.

**Draft 0.14** changed the PIR alone. The holder was printed in
PLA from draft 0.13's files, and its two inner holes didn't line up with the real board ([the
record](../bench/2026-12-22-pir-holder-pla/README.md)). Louis first asked for them 28.2 apart, then 28.4, so they are
drawn 28.4 apart in place of the 28 on the shop's page, still 1.95 wide, and nothing else on the holder moved.
`draft-0.14/` keeps `pipe.scad` and the two pieces that changed shape, the holder and the module's drawing. No caliper
reading stands behind the 28.4; the holder printed at that size was right in PLA, and ASA is not yet printed.

**Draft 0.15** closed what an audit found. The audit of every file for printing, on 26 December
2026, named three faults in the shapes, each in both versions, and none of them had been printed. The front shell's
flat stopped at z 262 while the round wall began again further out, which left a slot into the pipe under the collar.
No draft or review ever asked for an opening there. Three ways to close it were weighed. A level ledge would have
closed it, but it would hang in the air over 40 mm while printing. A deeper collar would only have hidden it. The pick
was to lean the wall out at 45 degrees until it meets the round, which prints standing up and sheds rain. A skin 0.30
mm thick beside the turning plate's groove, at z 86 to 90, was taken away in the same change, since it is thinner than
one line of a 0.4 mm nozzle. In the ball, the front half's three closing posts stopped short of its wall, so two of
them joined nothing and would have been printed in the air, and the camera carrier's two ears stood 0.34 mm clear of
its body. The posts now run up to the wall, and the ears reach back into the body.

The review of draft 0.15 then found that the camera carrier's print file held two carriers. The name `cam_carrier` was
answered twice, by the carrier in use and by draft 0.2's, which `eye-draft.scad` still drew, and OpenSCAD joined them. The
old one brought a block for an air sensor that ran 2.59 mm into the thermal board, and it closed the far ends of the
cover's two screw holes. Every check had read the carrier as the ball draws it, which was right, so none saw the file.
Three ways out were weighed. Exporting it under the older name `cam3c` would have changed no source, but it would have left
the trap for the next export. Renaming the carrier in use would have left the old one answering to the name everyone
knows. The pick was to take the name away from draft 0.2's carrier and cover, so that only today's answer. The shapes of
all the other pieces stayed the same, corner for corner. The wrong files are kept in `draft-0.15/` as the checker's
known-bad case, and must not be printed.

The checker had counted the pipe's pieces but never the ball's, which is why it never named the loose ones. It now
counts the ball's ten too, and calls any piece that isn't one solid a fault. `draft-0.15/` keeps `pipe.scad`, the
ball's sources and the seven files that changed. Draft 0.14's shapes of them are in `draft-0.12/` and `draft-0.13/`,
all but the camera's two in the version with inserts, which are in `draft-0.14/b7/`.

**Draft 0.16** is the one being drawn, and its back is unfinished. It hasn't been reviewed or printed. The turning sweep, the slide-outs, the sensors' views and the bench stands haven't been checked on it, and its USB lead goes to the Pi's short edge while the real socket is on the long one. No pipe shell may be printed from it. Its files
are one folder up, and `draft-0.16/` keeps a copy of its source. It opens the back. The heat sums had shown that the shut pipe runs warm, and the drafts since 0.10 had only marked
where two openings might go. A fan was weighed against bigger openings and against less heat inside, and the openings were
picked, since a fan would turn behind the radar. The upper one's place was limited by the wall arm, which slopes down over
the pipe's back: a square cover touched it, so the cover's top is rounded and clears the arm by nearly 1 mm however the
pipe is turned in its collar. Slots that fall 30 degrees were tried on paper and dropped for 45, which prints without
support and hides more of the opening from rain. The body's probe moved up to the back shell, where it reads the air and not
the turning motor, and the leads got their tie points. The seam's lip, 0.25 mm thick behind the collar's groove, now ends below it.

Four mistakes were caught on the way, and each left something behind. The USB lead and the probe's lead first ran through a tray's
post, the Pi's plug and a tie block, because no lead had been drawn there before; both leads through the gland are in
the model now. OpenSCAD drew a piece with an undefined place in it and only warned, so an export with a warning gets no
stamp any more. The checker read long thin triangles in single precision and saw covers 0.03 mm inside the shell where they only
touched, so it reads them in double precision. And ending both of the seam's lips at one height left the front shell's
wall open just above them, about 0.25 mm thick at its thinnest, so the inner lip ends 1.4 mm lower than the outer.

**The camera's carrier in 0.16.** The carrier of draft 0.15 shut the camera's ribbon in: the ribbon leaves over the top edge
of the board, and a whole wall stood there. No check saw it, because neither the ribbon nor its latch had been drawn. The
first notch was 17.2 mm wide, for the ribbon alone, and the review before the print found it narrower than the socket,
whose ends and latch it covered. The one in use is 20.4 mm wide. The ribbon's end and the latch's room are solids in the
model now, and both older carriers are kept here because the checker must refuse them: the one without a notch in
`draft-0.15/`, ending in `-no-notch`, and the narrow one in `draft-0.16/no-insert/`.

The ball's exports failed once on the way too. The export script overwrote a piece's name and asked for a part named "1",
and OpenSCAD refused the empty drawing. `ex.sh names` now checks that every export asks for its part by its name.

**The reviews** (`reviews/`) are the mechanical reviewer's three: of drafts 0.7, 0.8 and 0.9, the last with what draft
0.10 resolved. `reviews/probes/` holds the reviewer's own exports of the hub gear and the radar board, made while
checking.

A few things were not kept. The checkers' built programs (`bin/`) and build folders (`obj/`) are build output, made
again from the source. OpenSCAD's render logs are ignored by the repository's `.gitignore`. The checkers' and the
picture program's project files are kept, though none of them is in the solution. The small Python scripts the early drafts were worked out with are left out too, since no Python may sit
in a device's folder. The makers' documents and pictures and the copies of the shops' pages are not kept, since they
are others' work and the repository is public; [sources.md](sources.md) lists each one with its maker, its address and
the day it was read. Where a file named the machine's own temporary folder, that part of the path now reads
`<scratchpad>`.

---
[Docs index](../../../docs/README.md) · Related: [the sources](sources.md), [the housing](../housing.md), [mechanical parts](../parts.md), [the infrared prototype, kept as a record](../archive/infrared-prototype/README.md)
