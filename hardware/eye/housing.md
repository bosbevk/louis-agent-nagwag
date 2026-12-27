# The Eye's housing: the pipe with a ball, draft 0.16

![The Eye's housing at a glance: its fits and printing, its holders and screws, its service path and test prints, and its files](diagrams/housing-overview.svg)

This is a reference for the Eye's housing as it is drawn today, draft 0.16 of the pipe with a ball. It answers what
the housing is, how every piece fits and is held, how it comes apart for service, which small test prints prove each
fit, and which sizes are still to be measured. It is a proposal. Three pieces have been printed in PLA and found right, and [the table of them](#printed-and-validated)
says which. A few have since been printed in ASA and partly tried, and the text under that table says how far that goes. No other fit below is proved: a check of the model only shows that the model agrees with itself, and the
test prints S1 to S10 are what will show whether a printed part fits. Nothing has been measured with a caliper. When a
piece is printed and tried, its record goes in [the bench folder](bench/README.md), and this page changes to match.

**Draft 0.16 of the pipe's back is unfinished, so print no pipe shell from it.** That holds for the front and the back shell
and the four covers, in both versions. The new back, with its two openings, their covers and the tie points, is drawn and
exported, but it hasn't been reviewed and no piece of it has been printed. The turning sweep, the way each part slides
out, the radar's and the PIR's views and the bench stands haven't been checked on it;
[the runs](#how-it-was-checked-and-what-that-proves) are told below. And the Pi's USB lead is
[drawn to the wrong edge of the Pi](#where-the-loose-leads-go), so the back shell still has to change. The ball's pieces and
[the camera's stand](camera-stand/README.md) don't wait for any of this.

The page first tells the story of the housing from the wall down to the ball, then how it was checked and what that
check can and can't say. After that come the tables you look things up in: the fits, the printing, each part's holder,
the motor, the screws, the way apart, the test prints, what is still to measure, what changes for a white Eye, and the
files.

![The pipe with a ball, seen from the front as it hangs](pictures/look-pipe8-front.png)

The look picture above, and its view from the wall, [look-pipe8-wall.png](pictures/look-pipe8-wall.png), were drawn
for draft 0.8. The later drafts changed mostly the inside, with small outside details such as the collar's ears, so
they show the look and not the exact shape: they draw the PIR's dome 8.6 mm out of the front, and the real one is
expected to stand about 4.6 mm out. The pictures of the back are rendered from draft 0.16's exports, and the
others on this page from draft 0.15's, both of the version with brass inserts. None of them proves a fit.

## Printed and validated

Validated means that Louis printed the piece in PLA, fitted it and found it right. It is no proof for ASA, which the
housing is meant for and which still needs its own print. A row holds only for the file it names: if that file's shape
changes, the row no longer holds. The eight characters are the start of the STL's SHA-256.

| Part | File | STL | Plastic | Date | Verdict | Record |
|---|---|---|---|---|---|---|
| PIR holder, inner holes 28.4 apart | `cut/pir_holder.stl` | `53ff916a` | PLA | 2026-12-22 | Passed | [bench run](bench/2026-12-22-pir-holder-pla/README.md) |
| Pi bracket, without inserts | `no-insert/pi_bracket-no-insert.stl` | `74add900` | PLA | 2026-12-22 | Passed | [bench run](bench/2026-12-22-pi-bracket-and-stand-pla/README.md) |
| Pi's bench stand | `cut/bench_pi.stl` | `c92ac28a` | PLA | 2026-12-22 | Passed | [bench run](bench/2026-12-22-pi-bracket-and-stand-pla/README.md) |

**The first two are printed in ASA too,** from the same files, and they aren't validated in it. Both came out whole on the
photos and flat by hand and eye. The bracket's sizes and screws haven't been tried. The holder's two inner holes took two
screws through a real board, but the holder sits the wrong way round on that board and stays so as a trial piece, so a new
one is printed when the pipe's front is built. [The bench record](bench/2026-12-27-camera-stand-and-holders/README.md) has
both. The ball's front half with the camera's carrier and cover, also in ASA, are [told below](#the-balls-front-half-and-the-cameras-carrier).

## What the housing is

The Eye hangs on a wall as a round pipe, 124 mm across, with a ball 112 mm across under it. From the bottom of the ball
to the top of the cap it stands 360 mm. The pipe holds the boards, the speaker, the radar and the PIR, and the ball
holds the camera, the light, the thermal sensor and the motor that nods it. The ball turns left and right with the
turning end it hangs in, and nods up and down on two pins.

![The pipe cut open, with the front shell, the cap and the collar's front half left out](pictures/pipe-cutaway.png)

**The pipe.** Its wall is 2.4 mm of ASA. The pipe is two half shells, front and back, each 202 mm tall, so that each
fits the printer's 220 mm bed standing up. They meet in a half-lap seam, held by four M2.5 screws, into brass inserts
or straight into the plastic ([two versions](#with-brass-inserts-or-without)), with a plug over each screw head. A cap
closes the top with three screws, and a collar near the top clamps round the pipe with two screws. The back half of
that collar carries the arm that goes on the wall, with six 4 x 30 screws in 6 mm wall plugs. The back collar goes on
the wall first, and the pipe is clamped into it.

**The radar's window.** The front of the pipe is flat where the radar looks out: 63 mm wide and 3.9 mm thick. The
radar's manual asks for a flat cover of even thickness, best half a wavelength in the plastic, which is 3.92 mm for a
permittivity of 2.5, within 20 per cent. It also asks for the aerials to sit 12.4 mm behind the cover's inside face,
within 1.2 mm. The board sits behind that flat in its holder, leaning 1.5 degrees down, so its ends lie 12.4 ± 0.58 mm
from the window, or ± 0.93 with the holder's slot play and the printer's error. Behind the board a shield of copper
tape, three 10 mm strips overlapped to 22 by 50 mm, sits in a 0.6 mm pocket of the holder's crossbar, as the manual
suggests. No metal and no metallic paint sits in front of the radar.

**What sits inside the pipe.** Each part has its own holder at its own height, given here as z, measured up from the
ball's middle, and each span here is the part's own, read from the model's solids. The PIR sits low in the front, its
dome's middle at z 100, the radar above it from z 124 to 168, and the speaker behind slots in the front from z 186 to
286. At the back the Pi stack stands from z 124 to 180 on its bracket, whose screws sit at z 128 and 176; the light
board from z 186 to 276 on its tray, screwed at z 203 and 253; and the power board from z 190 to 270 on its tray,
screwed at z 193 and 267. The 24 V socket stands upright behind the light board from z 180 to 216, held by a collar
from the back wall. The mute switch is centred at z 230 on its plate, which runs from z 219 to 241, with its lever to
the wall, and once the Eye hangs it is about 2.83 m up, so it needs a ladder.

**Where the flat ends.** The collar needs a round pipe to clamp, so the flat can't run all the way up. At z 262 the wall
leans out at 45 degrees, 2.4 mm thick like the rest of the pipe, until it meets the round at z 270.6, behind the
collar, whose lower edge is at 268. So the wall is closed all the way round, the slope sheds rain, and the shell can
print standing up with no support under it. The slope starts above the speaker's slots and well above the radar's
window, and takes no room from the speaker inside. [With the collar on](pictures/front-shell-top-in-collar.png), only
the lower part of the slope shows.

![The front shell's top with the collar off: the flat leans out into the round pipe, with no gap](pictures/front-shell-top.png)

**How the PIR is held.** The HC-SR501 looks out through a round hole in the flat front, and its board stands 6.5 mm
behind that front's inside face. Its back is crowded: a capacitor stands at each corner, and the pots, the jumper and
the pins line the two long edges. So the holder sits in front of the board, round the square base of the lens, and
touches the board only at its two screw holes. Two M2 x 6 screws go in from behind, through the board and into the
holder, and two M2.5 x 6 beside the board hold the holder to two short posts on the front shell. All four cut their own
thread in the plastic, so the PIR needs no brass inserts. A ring 1.5 mm tall stands round the dome on the shell's inside
face, and a bead of silicone on it seals the dome.

![The PIR from behind, pulled apart and as fitted, in four numbered steps: the board onto its holder, two M2 x 6 into the inner holes, both onto the front shell's posts, two M2.5 x 6 through the outer holes](pictures/pipe-pir-holder.png)

It goes together in four steps, as the picture numbers them. Set the board on the back of the holder, with the lens
through the frame, and turn the two M2 x 6 through the board into the holder's small inner holes. Then set both on the
shell's two posts and turn the two M2.5 x 6 through the outer holes into them.

The two inner holes are drawn 28.4 mm apart, centre to centre, and 1.95 mm wide. PiShop's page puts the board's holes
28 apart, and the holder first printed, drawn that way, didn't line up with the board. Louis first asked for 28.2, then
for 28.4, and the holder printed at 28.4 was right on the real board in PLA. It is their fit and not a measured size.
In ASA it lines up too: two screws of unknown kind went through a second HC-SR501 into
[a holder printed in ASA](bench/2026-12-27-camera-stand-and-holders/README.md). ASA shrinks more than PLA as it cools, which
would draw the two holes closer together than in a PLA print, but not so far that those screws didn't go in. At 28.4 the M2's
head, 3.8 across, also ends only 0.07 mm inside the board's edge. **That head is too wide for the board's back:** in bare
metal it may be 3.3 mm at most, as [the screws](#the-screws) tell, and the right screw isn't chosen yet.

**Mind the way round.** The holder's flat side lies on the board, and its two blocks point forward beside the dome. The other
way round it can be screwed on just as well, but by the drawing the board then sits 2.4 mm too far back: its plug is in the
turning gear's way, and the dome comes 2.2 mm out of the front instead of 4.6.

Fit the board with its pins up. The two pots are then at the bottom, where a small screwdriver reaches them from below
once the front shell is off, and the wires leave upward, toward the sensors' board. The turning gear passes 0.73 mm
behind a straight plug 14 mm long on the pins, so there is no room for the wires to bend there: see
[For the electronics engineer](#for-the-electronics-engineer).

**The turning end and the ball.** The bottom of the pipe holds a plate, and on the plate a hobby servo turns a pinion
that drives the hub gear of the turning end, with the gears' shafts 33.9 mm apart. The turning end hangs from that
gear, which rests on the plate's boss as a thrust face. The turning end holds the ball on two pins through its poles,
with 1.4 mm of room all round the ball. Where the turning end's skirt rises inside the shells' bottom ring, a felt ring
of two 1 mm layers keeps insects out while it turns. Four drains, each with a patch of stainless mesh, let water out of
the cup the ball sits in.

![The gear path: the pinion on the servo and the hub gear of the turning end, seen from above](pictures/pipe-gears.png)

**How far it moves.** The turning end turns up to 40.25 degrees each way before its stop meets a post. Within 35
degrees each way it clears every fixed part by at least 0.19 mm. The gears keep 0.14 to 0.15 mm between their teeth
across the whole turn. Swept through 40 degrees of nod each way, the ball comes nearest at 0.28 mm to the right pin, which is that
pin's running fit, and at no turn or nod can it reach a fixed part: its farthest point is 56.0 mm from its middle,
against 81.1 mm to the nearest fixed part. The camera's view is clear at every pose but full nod up, where 11 per cent
of it is covered; the thermal sensor's view is 18 per cent covered at a nod of 20 degrees up and 93 per cent at 35.

**The ball itself** is draft 0.6's, with its screws' holes and posts corrected since. Its sources are in `ball/`, and the
pipe reads its exported solids from `b7/`. The front half's three posts for the closing screws run all the way up to its
wall, so each one grows out of the piece as it prints. The camera's carrier is screwed down through two ears that reach
back into its body. Its nodding motor's holder has not been checked against the motor now on the bench.

> **Don't close the ball with M2.5 x 20 screws yet.** The light's metal isn't there. By the drawing, each screw's head
> sits on that metal at z -20.5 in the ball's own frame, and its tip ends at -0.5. On the bare plastic at -18.4 the tip
> would be at +1.6, but the hole without inserts ends at +0.6, so the screw meets the end before it clamps. With inserts
> it meets the end too, since that hole ends at +1.0. To try the two halves, hold them together by hand.
>
> Washers under each head, 2 mm in all, cure the depth: the tip is then at -0.4, and without inserts the screw has 4.3 mm
> of thread past the lead-in. From 1.5 to 2.5 mm works, the washers at most 6 mm wide, and they come out when the metal
> goes in. An M2.5 x 18 does the same on the bare plastic. Neither an M2.5 washer nor an x 18 is on
> [the parts list](parts.md) or the order list. Even so, the ball stays open until row C of
> [the screw test piece](screw-test-piece/README.md) is good. All this is from the drawing, not tried.

![The housing pulled apart in the order it goes together](pictures/pipe-exploded.png)

## The openings in the back and their covers

![The back from behind: the high opening with its slotted cover beside the mute switch, and the low one with its blank cover at the bottom right](pictures/pipe-back.png)

The boards warm the air in the pipe, and warm air wants to go up and out. So the back shell has two openings: a low one,
where cool air comes in, and a high one, where the warm air leaves. They face the wall, so nobody sees them, and they sit
on opposite sides of the pipe, so the air crosses it on the way. There is no fan: it would stand behind the radar, and the
radar's manual warns of movement there. [Before this draft](pictures/pipe-back-before.png) the back had neither.

| | Low opening | High opening |
|---|---|---|
| Where, with 0° at the right as seen from the front and 90° at the wall | 113 to 142°, z 95 to 121 | 50 to 74°, z 218 to 261 |
| Size | 29.8 x 26 mm, its two top corners cut 6 mm | 25.4 x 43 mm, cut the same |
| Free area in the shell | 739 mm² | 1,056 mm² |
| Through the cover's slots, before the mesh | about 340 mm² | about 440 mm² |
| Thinnest plastic: behind a screw's hole, and at the ledge the mesh lies on | 1.7 and 1.6 mm | 1.2 and 1.6 mm |
| Nearest neighbours | the turning plate's groove, 3 mm under it; the Pi's lower left post, 3 mm over it | the light tray's post, 1.8 mm beside it; the mute switch's nut, 5.4 mm from the cover |

**Covers you can swap.** Each opening has two covers with the same outside: a blank one, and one with slots for the
insect mesh. Round each opening a flat pad stands on the outside of the pipe, and the cover is screwed to it with four
M2.5 x 6. The screws' holes end inside the pad, so no water can follow them in. The covers are the same in both versions
of the housing.

![The four covers as they lie on the bed: their outside down, the frame that holds the mesh up](pictures/pipe-covers.png)

**The mesh.** It is stainless mesh cut from the same splatter screen as the speaker's, one piece of 33 x 29.2 mm and one
of 28.6 x 46.2 mm, with the same two corners cut. It lies in a recess in the pad, and a frame on the cover's back presses
on its edge. Leave it in under the blank cover too, so the opening is never open to insects. How fine the screen is, no
shop says.

**The rain.** The slots fall 45 degrees outward, so drops run back out, and only 0.6 mm of each can be seen straight
through. The opening's floor falls outward too, and three small channels on the cover's back let out what still gets in.
Before the cover goes on, run a thin line of neutral-cure silicone along its top edge and its two sides, and leave the
bottom edge open so that water can leave. None of this has been in the rain yet.

**The low cover stays blank for now.** Outside air coming in low blows past the turning motor. A probe there would then
read cooler than the motor is, which is the unsafe way to be wrong. So the low cover stays blank until the motor's own
probe is fitted on its case, under foam. The high cover may take its mesh from the start.

**Two things to know before unscrewing.** The covers' screws point at the wall, so the pipe comes out of its collar
first. And the low cover lies over the plug of the lower left seam screw, left as seen from the front, so that cover
comes off before that screw.

**Places kept free.** The motor's own probe will take the old clip's place on the turning plate, about 22 mm wide, 7.4
high and 16 deep, beside the motor's case. It isn't drawn, and nor are the changes to the turning plate, the gears, the
turning bench stand or a holder for the other radar, the LD2410C. They wait for the SER0047, the probe and that radar to
be measured. Nothing in this draft stands in their room. The old clip is still on the plate, empty, since the plate
waits as a whole.

## Where the loose leads go

One evening the radar on the bench opened the camera 50 times in 16.7 quiet minutes, with nobody there. After the loose
cables near it were moved, it did so 0 times in 44.7 minutes. That was one evening, one place for the cables and another
radar, the LD2410C, and nobody put the cables back to see it return, so the cause isn't proved. It is reason enough for a
rule: **no lead hangs in front of the radar or close beside it, and every lead is tied down.** Each tie point is a small
block on the wall with a tunnel for a 2.5 mm cable tie.

| Tie point | Where | For |
|---|---|---|
| Low, back shell | 88°, z 109 | the probes' leads; their slack loop stays between 88 and 110°, so it doesn't hang in the low opening |
| Beside the high opening, back shell | 78°, z 211, just under the opening's corner by the mute switch | the Pi's USB lead as it is drawn today, and a fan's lead if one ever comes |
| Under the radar, front shell | 325°, z 112 | the PIR's lead, so that it goes round the side and back, never up past the radar |
| Over the radar, front shell | 325° and 215°, z 177 | the speaker's lead, on whichever side it leaves |

**The USB lead still goes to the wrong place.** The model has the Pi's USB sockets on a short edge. Raspberry Pi's drawing of
the Zero 2 W puts them on the long edge opposite the 40 pins, with the power socket 54 mm from the card's end. In the pipe
that socket looks down, about 21 mm to the side of the middle. There seems to be room for the plug under it, but neither the
plug nor its bend is drawn there. So the way described next, and its clearances, end at the wrong place.

A better way was worked out against the exported pieces, and it isn't in the model yet. It goes from the gland under the cap to
the left, down the wall at 160° from z 254 to z 112, round over the plate at z 98 to 100, and up into the plug, about 233 mm in
all. By that sum it stays 0.39 mm from the shell, against which it lies, 0.72 mm from the light tray and over 5 mm from
every turning part. It needs two tie points of its own on the back shell, at 160° and about z 132 and z 215.

The USB lead's way as it is drawn today is about 155 mm long: from the gland down past the mute switch, through the high tie, over
the body's probe, between two posts at the right, and down to the Pi's plug. At 3.5 mm thick, which is assumed, it
clears every part it passes by at least 0.28 mm, and the body's probe and its lead by more than 6. The radar's own lead
and the wires that go down into the ball have no tie point yet. The radar's is tied close behind its plug when its holder
is drawn again. The ball's wires can be tied through the Pi bracket's window, round its lower bar, and that isn't tried.

**Check it before the Eye goes on the wall.** With every lead tied, watch the radar for ten quiet minutes.

## How heat builds up

The heat sums below are the checker's, run on draft 0.13's source. They are models, not measurements, and the watts in
them are the electronics engineer's figures.

**In the ball,** with its light on, 3.6 W: the LED's 2.1 W into its aluminium pad, and about 1 W from the camera, 0.3 W
from the thermal sensor and 0.2 W from the nodding motor into the ball's air. The turning end's floor sits 1.4 mm over
the ball's top, so the ball loses some of its cooling there, and the sum is run three ways. On a 35 °C night, with the
light on all the time, the camera's air reaches 50 to 57 °C, and it reaches the camera's 48 °C stop after 14 to 29
minutes. On a 30 °C night it reaches 45 to 52 °C. The LED's pad stays at 51 to 56 °C, under its 60 °C switch.

**In the pipe,** shut, the wall passes 0.22 W per kelvin. One watt inside warms the air 4.6 K over the outside, 3 W
warms it 13.8 K and 6 W warms it 27.5 K. The camera's heat isn't in that: the camera hangs in the ball, and it makes
most of the ball's heat.

With both openings open the pipe stays a little cooler. For 2.5 W inside, the sum gives 11.5 K over the outside with the
pipe shut, 9.2 K with both open and mesh that is half open, and 9.9 K when only 30 per cent of each opening is left free.
The slots and the mesh together leave about a third free, if the mesh is half open, so count on about 9.9 K. At 4 W both
open give 14 to 15 K. While the low cover is blank, count the pipe as shut: air can't stream through one opening the way
it does through two.

In direct sun the sum adds about 9 K, to the pipe and to the ball, and then nothing here keeps the Eye cool enough. So
it must hang in shade.

**The colour changes that figure.** The 9 K lets the plastic take in half of the sunlight. Black takes in about 0.80 to
0.95 of it, and white about 0.25 to 0.40. For the ball, in sunlight of 600 to 900 W/m², from a breeze to still air, black
then rises about 7 to 23 K and white about 2 to 10 K. The pipe, in still air at 600 W/m², rises about 17 K black and
6 K white. All of these are sums, not measurements.
[Engineering ToolBox's table](https://www.engineeringtoolbox.com/solar-radiation-absorbed-materials-d_1568.html) gives
dark blue to black 0.80 to 0.90 and white smooth surfaces 0.25 to 0.40.
[A Penn State table](https://courses.ems.psu.edu/eme811/book/export/html/7) gives a black paint 0.98 and a white acrylic
paint 0.26. Neither is a figure for this ASA.

**The turning motor** is the SER0047, which reports its angle. It is held at 45 °C, read on its own case; the pipe's air
is only an extra reading. No code has a 48 °C rule for the pipe's air, and the probe on the motor's case isn't fitted
yet. The 45 is a start: the maker's sheet gives a working range up to 50 °C, and the case may be 2 to 4 °C warmer than
the probe reads, which is an estimate. The checker's older runs still name a 48 °C rule.

## How it was checked, and what that proves

Every number on this page is read from the model, `pipe.scad`, from the checker's runs in `runs/`, or from a named
source. Each exported STL in `cut/` has a stamp beside it, a `.src` file holding the SHA-256 of the `pipe.scad` it
came from. The source here has a hash that starts `3508302f`. The two shells, the covers, the leads and the screws' lists
are stamped with it. The pipe's other pieces, 54 files, still carry the hash of an earlier source. Every print file
among them was compared with its piece drawn alone from this source and has the same shape, but the stamps aren't renewed yet. The ball's
exports in `b7/` are stamped the same way, with one hash over the ball's five sources joined together, which starts
`d808d222`.

The checker, in `tools/checker/`, reads those STLs and writes both hashes and its own at the top of every run. If an
export is missing, or its stamp doesn't match the source beside it, the checker names it and stops before it checks
anything, since every answer after that would be about another model. The word `stale-ok` lets a stale export through
for a quick look while drawing. The header names it, and the run's last line says that such a run clears nothing for
printing. A missing one always stops it. So does a word the checker doesn't know, or a file that is damaged. Each run keeps a copy of
the `pipe.scad` it read in `runs/`, named by its hash.

The checker tests the model against itself: each printed piece, the ball's ten among them, is one solid and fits the bed,
and one in loose bits is counted as a fault; fixed parts touch only where they are meant to; the moving parts are swept through their whole range in half degrees; each part is slid out
along its way in; the radar's view is cast as rays; and each screw is followed from head to tip, open and tightened.
It samples the model at points, so it is a sampled model, not a fit. A render is a picture of the model too. Only a
printed test piece, measured, shows a fit.

**The screws' holes are measured, not taken on trust.** The checker lists every screw it can follow, 104 in each
version: the pipe's, the boards' in their trays, the Pi's standoffs, the ball's and the bench stands'. For each one it
sends rays out from the screw's own line in the exported piece, all the way down. It names a fault when the hole was
never cut, when no plastic stands round it, when it is the wrong size for its screw and the way it prints, when the
screw reaches the hole's end before it clamps, or when it doesn't reach its insert or enough thread. It gives the
thinnest wall round each hole and behind its end too, and marks one under 1 mm as thin. It then sets each bench stand
under the part it holds, and checks that they meet and don't run into each other. A run ends with the exit code 0 when
it is clean, 1 with a fault, 2 when it was stopped, and 3 when it found no fault but clears nothing, because an old
stamp was let through or one file was read in another's place.

The sizes it expects are the ones under [the screws](#the-screws), and most of those are worked out, not measured. So
a clean line says that the hole matches the page, and only a printed one shows that the screw holds. The ball's and
the boards' screws are written in the checker itself, apart from the drawing, so a mistake in a hole isn't copied into
what it is checked against.

**The print files themselves are read too.** A source can hold two drawings that answer to one name, and then its export
holds both. So every print file, the stands' and the bench holders' too, is compared with its piece drawn again alone, by
calling the piece's own module. The file must be one closed body, held together by whole edges, so two boxes that only
touch at a corner count as two. It must hold the very same triangles as the drawing, in any order, because OpenSCAD can
write them in another order on another day. If it doesn't, points 0.6 mm apart on every face of each must lie within
0.005 mm of the other's surface, and the volumes must agree. The file's stamp and the drawing's are both checked against today's
source, for the small prints too. A stamp holds the hash of the piece's own source, so a file that source
borrows from isn't seen: the camera's stand is drawn round the ball, and a new ball wouldn't make its stamp old.

Then each piece is set in its place among its neighbours, the ball at rest between its pins and the two mesh covers in
their openings among them, and a piece that runs more than 0.02 mm into another is a fault. A soft part's squeeze is
printed and is no fault. For the camera's carrier, its cover and the air sensor's holder, the files themselves are what
is set there. `only:` checks just the files whose names begin as given, so the ball's can be checked while the pipe's
stamps are old. It names every neighbour it left out for an old stamp. `tools/ex.sh` guards the other end: it refuses to export a name that
has no drawing or more than one.

It doesn't follow the wall's six screws in their plugs, the screws of the motors' horns, whose holes are still to be
measured, or the bolts through the ball's metal, which hold no printed thread. The checker's blind spot is still a
wrong drawing of a bought part: a holder that fits the drawing passes, whatever the real part's size. So the PIR, its
holder and its bench stand were checked again with overlaps worked out in OpenSCAD, by
`history/draft-0.11/pir-overlaps.scad`, on a drawing of the module at its real size. The module touches the holder
only at its two screw holes and nothing else. Draft 0.14 ran the same overlaps again with the M2 screws 14.2 out each
side in place of 14, and found nothing new. The module drawing's two holes are at 28.4 too, so this shows the holder
against that drawing, and not against the real board.

**The checker is tested on bad files.** `tools/checker/planted/try.sh` gives it 17 that must fail, one at a time, in a
throwaway folder of plain boxes: a hole that moved, a hole of 0.3 mm that isn't drawn, two boxes that meet at a corner,
two boxes 0.0004 mm apart, a file cut off, an old stamp, a mistyped job, a ball run into its pin and more. It must also
pass the folder with nothing wrong, and print a soft part's squeeze. The build before this one, `2bf7a844`, missed all
17, and the older ones weren't tried. So the runs in `runs/` that read the print files prove less than their last line
says: that no corner of a file lay off its drawing and the volumes agreed, and not that every hole stood where it is drawn.

**What it still finds.** Eight faults are open, the same ones in both versions. They are all in the screws through the
two motors' ears, and they stay open, and keep failing, until those screws are measured.

| Screws | What is wrong | Where |
|---|---|---|
| Turning motor's ears x2, taken as M2 x 6 | pilots 1.70, against 1.95; 3.3 of thread, against 4.0 | the plate, `cut/pan_plate.stl` |
| Nodding motor's ears x2, taken as M2 x 6 | pilots 1.60, against 1.95; 3.2 of thread, against 4.0 | the cradle, both versions of it |

A servo's screws are often made for plastic, and then these sizes don't apply to them. So on each motor, measure one
of the two screws that go through its ears, not the small one that holds the horn: across the outside of its thread,
its length under the head, and whether its tip is pointed or flat.

**The runs.** No run on draft 0.16 is kept in `runs/` yet, because its source still has to change for the USB lead. While it was
drawn, the checker looked at its print files, its pieces, the parts against each other and the screws and their holes, with
old stamps let through, and found only the eight faults above. The turning sweep, the way each part slides out, the
radar's and the PIR's views and the bench stands haven't run on it. They run once the source stands still, for both versions
and with no old stamp let through. The runs named after draft 0.15 are kept as they were.

`runs/checks-0.15-files.txt` and `runs/checks-0.15-no-insert-files.txt` ran on draft 0.15's files, one
for each version, and hold the print files, the pieces, and the screws and their holes. `runs/checks-0.15-files-known-bad.txt`
reads an earlier file of the camera's carrier, kept in `history/draft-0.15/`, which held two carriers in one, to show that
the check finds it. `runs/checks-0.15.txt` and `runs/checks-0.15-no-insert.txt` ran just before that file was put right,
when the ball's sources hashed to `76cb79ab`. No other shape has changed since, and they read the carrier as the ball draws
it, not from that file, for all but its size and its cover's screws. They hold every export's hash, the pieces, the fixed parts against each other, the screws and their holes, the
stands, the way each part slides out and the radar's and the PIR's views. `runs/checks-0.15-sweep.txt` has the turning
sweep of the version with inserts, and `runs/checks-0.15-no-insert-sweep.txt` that of the version without, with the same
answers. `runs/checks-0.15-known-bad.txt` and `runs/checks-0.15-no-insert-known-bad.txt` counted the solids in draft
0.14's files, to show that the count finds the loose posts and ears. The heat was not run again, since nothing in that
draft changed it; it is in `runs/checks-0.13.txt` and `runs/checks-0.13-no-insert.txt`. The older drafts' runs are kept beside them. `runs/checks-probe-lead.txt` ran on draft 0.10's final
source, `6725b6d4`. The probe's lead, its board and the turning parts haven't changed since, so it still holds.

Each run names the build of the checker that made it, by the first digits of its dll's SHA-256: `2aae01dd` for draft
0.10's runs, `9a9f46df` for draft 0.11's and 0.12's, `9c428e48` for the two that end in `holes` on drafts 0.13 and 0.14,
`cf0a9462` for draft 0.15's, `0d6f1003` for the three whose names end in `files` or `files-known-bad`, and `acd7b4de` for draft 0.13's other four and for the two named `checks-0.12-holes` and `checks-0.12-no-insert-holes`, which
read draft 0.12's holes with a newer checker. The source of each build is in `tools/builds/`. The dll's hash holds the
path of the folder it was built in, so the same source built in another folder or on another machine gives another
hash; the source, not the hash, is what repeats.

## The fits

The printer's error, PE, is assumed to be 0.15 mm either way on any printed width or diameter, until test print S1
measures it. So each radial gap below can move by up to 0.15 mm either way.

| Fit | Gap as drawn, mm | With PE, mm | Note |
|---|---|---|---|
| Hub in the plate's bearing | 0.2 radial | 0.05 to 0.35 | |
| Hub gear on the hub's flats, then screwed | 0.2 | 0.05 to 0.35 | |
| Hub gear resting on the plate's boss | 0, a thrust face | — | the turning end hangs from it; the gear's teeth then clear the pinion's horn plate by 0.6 axially (horn plate thickness MEASURE) |
| Left pin, 25 across, in the ball's left pole, 26 | 0.5 radial | 0.35 to 0.65 | left and right as seen from the front |
| Right pin, 22 across, in the ball's right pole, 22.6 | 0.3 radial | 0.15 to 0.45 | |
| Pins in the arms | 0.2 | 0.05 to 0.35 | |
| Pin flanges in their pockets | 0.2 | 0.05 to 0.35 | the pockets sit 1.5 shallower and the flanges stand 1.5 proud |
| Collar band before the clamp closes | 0.1 | -0.05 to 0.25 | |
| Collar clamp, open to shut | 0.8 closing | — | the screw's tip still 1.4 short of its hole's end when shut |
| Cap spigot | 0.2 | 0.05 to 0.35 | |
| Half-lap seam | 0.3 radial and at the ends | 0.15 to 0.45 | lips 1.05 thick, left to S1. The outer lip ends at z 272, where the collar's groove starts, since the groove left it only 0.25 thick; the inner one ends at 270.6. Above them the seam is a plain butt joint, 6 mm high, under the cap |
| Skirt to the shells' bottom ring | 0.89 | 0.74 to 1.04 | |
| Felt on the skirt against the ring's lip, two 1 mm layers, the inner cut 300.3 long and the outer 306.6, joints at the front and the back | 0.5 squeeze | 0.15 to 0.85 | not in this range: the plate's radial play (up to about 0.23), the seam's 0.3 lap, the felt's spread and its set under load; S3 measures the squeeze round the ring and the felt after a week squeezed. The skirt's off-centre travel, 0.2 of play and 0.15 of PE, comes off the squeeze on one side and adds on the other. One layer's thickness is MEASURE, and the lip's radius, 47.8 + 2 x layer - 0.5, is set from it, so the felt's own tolerance drops out once it is measured |
| Body probe's board in its clip on the back shell, a grooved post at its inner edge and a silicone dab | 0.2 each side, 0.4 at the groove's floor | 0.05 to 0.35 | a slot 2 wide for a 1.6 board, open at its outer end; proved on the first back shell |
| Body probe's lead past the turning parts | over 6 | — | to the pinion, the motor and the hub gear at rest, on the final source (`runs/checks-probe-lead.txt`) |
| Cover's frame in its pad's recess | 0.3 all round | 0.15 to 0.45 | |
| Cover's frame over the mesh | 0.15 | — | for a mesh 0.35 thick, assumed: MEASURE. The frame is 0.9 high in a recess 1.4 deep |
| Mute bush: 6.8 hole for 6.35 (or 6) | 0.225 | 0.075 to 0.375 | |
| PIR dome in its hole, then a silicone bead | 0.35 | 0.2 to 0.5 | for a lens 23 across, PiShop's figure |
| PIR lens's square base to the holder's bosses | 0.3 each side | 0.15 to 0.45 | for a base 24 across, scaled off a drawing: MEASURE. A base up to 24.4 fits |
| PIR lens's square base to the silicone ring | 1.6 | — | for a base 3.4 thick, scaled off a drawing: MEASURE. A base up to 5.0 fits |
| PIR holder's bosses to the shell's posts | 0.5 | 0.2 to 0.8 | |
| Radar board in its slot, then silicone | 0.2 | 0.05 to 0.35 | |
| Radar board to the window, ends to middle | 12.4 ± 0.58 from the 1.5° lean | 12.4 ± 0.93 with 0.2 of slot play and PE | the manual allows ± 1.2; at 2° it would be ± 1.12, at 3° ± 1.50 |
| Brass inserts: 3.2 hole for a 3.5 knurl | 0.15 interference | 0.075 to 0.225 | S7 |
| TPU gland | 0.1 press | soft | its bores 0.2 under each measured lead |
| Seam and cap plugs, in silicone | 0.05 | — | |
| Drain mesh patches, 12 x 4.5 over slots 7 x 3, in silicone | on the cup's wall | — | the screen's hole size and a pour test on S3 or the turning end are still open |
| Turning stand's recess for the plate | 0.1 radial (r 58.3 for the plate's 58.2), as in the shells | -0.05 to 0.25 | |
| Board trays sliding out | 0.5 | — | |

## Printing

Every printed piece of the housing is ASA unless its row names another material. The bench stands stay indoors, so six
of them are PETG, from the kilogram Louis already has; the radar's stand alone is ASA, since it is test print S5's
coupon and its flat must be the same plastic as the shell's window. Prusa's ASA page, read on 22 December 2026, gives a
nozzle of 260 °C, a bed of 105 °C for the first layer and 110 °C after, and a temperature resistance up to 93 °C. It
calls ASA "suitable for outdoor use, due to its high UV light and temperature resistance", and warns of significant
warping, so a large part needs an enclosure. The printer is Louis's Flashforge Adventurer 5M Pro, which is enclosed.
Its build volume is 220 by 220 by 220 mm by Flashforge's product page as a search reported it on 22 December 2026; the
page itself refused to load that day, so the height is not confirmed at its source. The checker tested each piece
against 220 by 220 and an assumed 250 mm of height. No piece is larger than 202 mm in any direction, so each fits a
220 mm cube whichever way it lies.

Every ASA piece prints with the same settings, and the screw holes were judged at them:

| Setting | Value |
|---|---|
| Nozzle, layer | 0.4 mm, 0.2 mm |
| Walls and infill | 3 walls, 20 per cent |
| Filament | **Fil-X ASA**, 1.75 mm. In the slicer, start from "Flashforge ASA Basic", which was made for another ASA, and set the numbers below |
| Nozzle temperature | 260 °C, the first layer too. Fil-X gives 240 to 260 |
| Bed | **105 °C on the textured plate**, in all layers. Fil-X gives 90 to 110. Check the number for the plate you use: Flashforge's profile has 60 for a textured one |
| Flow limit, "max volumetric speed" | **9 mm³/s**, the number in Fil-X's own profile. Flashforge's has 18 |
| Fans | 10 to 20 per cent, and off for the first 2 layers. The profile leaves two at 80: turn "overhang and bridge fan" and "support interface fan" down to 20 |
| Brim | 5 mm, on the outside only, where the piece's row below asks for one |
| The printer | door and lid closed, its filter on, and the room aired, since ASA gives off fumes |
| The plate | glue on it, and the bed warmed for 15 minutes first |

The fan, the glue, the warming and the air come from Flashforge's own ABS and ASA guide. The same guide puts the bed at 90
to 100 °C, a little under its own profile's 105. We keep 105, which Fil-X allows and which is also what Prusa's page gives for the first
layer. Fil-X's numbers and their source are on [the screw test piece's page](screw-test-piece/README.md#sources).

A fit test may be printed in PLA, from the same files, since it is cheaper. Every size here is for ASA, and there is no
second set for PLA. A PLA print shows whether the parts line up, clear each other and come apart again. It doesn't show
how a screw's thread grips in ASA, how much ASA shrinks, or what heat does. The self-cut screw holes are a little tight for
PLA, which is stiffer, so a screw turns in harder there and can split a thin boss. Prusa's PLA page, read on 22 December
2026, says PLA goes soft over 60 °C, breaks into shards on impact and isn't for outdoor use. So PLA is fine for a first
fit indoors, but not for a warm Eye in use, and no PLA piece goes outside or stays under a lit lamp. The radar's stand
stays ASA whatever the test, because the radar looks through its flat, and another plastic would change what is
measured. The slice for S1 is ASA too, since it measures the printer's error on the plastic the housing is made of.

The checker's volume model, with no slicer, puts the whole set at about 54 hours of printing and about 776 g before
supports, all of it weighed as ASA: the housing's pieces about 37 hours and 530 g, and the seven bench stands about 17
hours and 246 g. Of those, the radar's stand is 37 g of ASA, and the six PETG stands come to about 208 g by ASA's
weight; the checker has no figure for PETG, so their weight in PETG is not worked out. That puts the ASA at about 567 g.
The ball's ten printed pieces, which the checker counts from draft 0.15 on, add about 7 hours and 88 g.

The checker's hours are an estimate from volume, and they are well above a slicer's. For the front shell the plate
picture below says 6.2 h. The ball's front half, in the version without inserts, and the screw test piece were sliced on 26 December
2026, and the camera's carrier on 27 December, with Flash Studio Desktop 2.4.2, at the settings above:

| Sliced piece | Weight | Time |
|---|---|---|
| Ball's front half, supports on, "on build plate only", its 5 mm brim on the outside, the drain hole's support blocked | 41.18 g | 1 h 45 min 52 s |
| Camera's carrier alone, with an earlier notch of 17.2 mm; the one of 20.4 hardly differs | 2.15 g | about 7 min 41 s |
| Camera's carrier and its cover on one plate | 3.52 g | 12 min 49 s |
| Screw test piece, with its 5 mm brim | 4.68 g | 19 min 32 s |
| Its strip, with its 5 mm brim | 0.72 g | 3 min 20 s |

The front half's line is from a later slice, with the Fil-X settings. The other slices of 26 December were made before
the flow limit was set to 9 mm³/s, so those pieces may take longer than it says here.

**The front shell's flat must print solid.** It is the radar's window, and it was worked out as 3.9 mm of plastic all the
way through. Three walls at 0.4 mm on each side don't fill that by themselves, so set 100 per cent infill for the flat's
band in the slicer, and look at a layer there before printing. The radar's coupon (S5) prints solid too.

The supports in the table below are judgements from the shapes. Only the pieces with [a bench record](bench/README.md) have
been printed.

![Every printed piece laid out flat](pictures/pipe-parts-plate.png)

| Piece | Lies on | Supports |
|---|---|---|
| Front and back shells | standing, 202 tall, seam faces vertical | under the horizontal posts, up to 39 long, but **kept out of the sideways screw holes**, the eight round the two openings too: block them there, since a scrap left in a 2.2 mm hole stops its screw. The two openings need none, so block them as well: their tops bridge 17.8 and 13.4 mm between corners cut at 45°. The pads, the tie points and the probe's clip stand on 45° feet and need none. The speaker slots' 30° roofs bridge (S8) |
| Cap | its top | none |
| Turning end | **not settled, so don't print it yet.** It can't lie on its top ring, since its hub stands 51 mm above that ring | not settled either; they follow from how it lies. The pin bores and the side caps' pockets are the fits to mind (S6) |
| Turning plate | flat, the boss up | none |
| Hub gear | the boss's bottom face, the thrust face | tree supports under the tooth ring, faces cleaned after (S4); the two screw pads print as short horizontal cylinders and need a touch of support |
| Pinion | its horn plate | none |
| Pins | the flange | none |
| Side caps | the inside face | none |
| Front collar | flat | none |
| Back collar | the wall face | the upper arm's band from the plate; the back ears, 8 deep, lie flat to the bed |
| Trays, Pi bracket, mute plate | flat | none |
| The four covers | the outside face, the frame up: place the outside on the bed in the slicer | none; the slots lean 45° |
| Radar holder | the crossbar's back face | none; the box leans 1.5° |
| Speaker holder | the front face | none |
| Gland | flat, in TPU | none |
| Seam plugs x4 and cap plugs x3 | the flat end, the seam plug's curved face up | none |
| Plug strip, the U round the joint board's plugs | one open end, the U standing up | none; the window in its back bridges 20.4 |
| Joint carrier | its plate, the two posts up | none |
| Lens sleeve | one end | none |
| Ball's front half | its flat front face: turned 180° about X from how the file is saved, so the open back and the three posts point up. A 5 mm brim, on the outside only | **on, "on build plate only", at 30°**; see [below](#the-balls-front-half-and-the-cameras-carrier) |
| Camera carrier | as saved, the pocket on the bed | **on**, in the pocket and its notch; see [below](#the-balls-front-half-and-the-cameras-carrier) |
| Camera cover | as saved, its flat side down, the four small posts up | none |
| Ball's back half | as saved, its outside on the bed: the rim and the posts' ends touch it | **on, "on build plate only"**: the inner wall lies 2 mm above the bed inside the rim, so all of it needs support, and it comes away from outside. Block it in every screw hole, the nodding motor's two sideways ones above all |
| Thermal holder | its flat frame, the four posts up | none |
| Thermal lens's blank cap | its wide flange | none: its hole is 6 mm across and closes over by itself |
| Air sensor's holder | as saved, the pocket up | none |
| Cable comb | its flat plate, the round slot up | none |
| [Screw test piece](screw-test-piece/README.md) | as saved | none |
| [Camera's stand](camera-stand/README.md) and its loose stop, PETG | as saved: the foot down, the stop flat | none |
| Radar's bench stand, in ASA | standing on its foot, so the coupon's layers run as the shell's window does | **on**, under its two posts, 7.4 across, which stand out sideways. **Block it in the two posts' screw holes** |
| PIR holder | its flat back face, the two bosses up | none |
| PIR's bench stand, in PETG | standing on its foot, as the radar's, so its holes print the way the shell's do | **on**, under its two posts, 7.4 across and 4.3 long, and inside the round window for the PIR's dome. **Block it in the two posts' screw holes,** and pull the window's support out before the PIR goes near it. None under the foot |
| Bench stands for the Pi, the light board and the power board, in PETG | the four feet | under the plate, 6 above the bed, between the feet; the posts stand up from it |
| Ball's bench stand, in PETG | its base | none; the arms are solid, with the sphere cut out |
| Turning bench stand, in PETG, 183 tall with its tie post | its legs' ring | under the ring whichever way it lies; the tie post stands straight up from the ring and needs none; not split |

### The ball's front half and the camera's carrier

**The ball's front half.** Each of its two windows sits in a round recess in the flat face, 24.6 mm across. The half
prints on that face, so the recess is open to the bed and the ledge the window rests on starts in the air, 2.0 mm up. The
ledge is 1.7 mm wide round the camera's window and 1.5 round the light's. So both recesses get support. When it is off,
scrape both ledges clean and flat, and try each window in its recess before any glue goes near it: a window that rocks on
a scrap lets water in.

The slicer also puts a thin support outside, 50 to 57 mm from the middle on one side, up to about 19 mm. It holds up the
roof of the 3 mm drain hole. That hole is small enough to print without help, so the support isn't wanted: block it
there, or if it was printed, break it off and see that the hole is open right through. Inside, by the two holes for the
pins, a short edge hangs 1.7 mm on one side and 3.2 on the other. Nothing holds those up, since the wall is under them and
not the bed, so they may droop a little. Trim them if they do.

It gets a brim because its first layer is 92 mm across, and Flashforge's guide gives a brim as one answer to ASA pulling
off the plate as it cools. If that face lifts, neither window lies flat. The brim goes on the outside only, so none grows
into the recesses. Trim it off with care, since its edge is the edge people see.

**The camera's carrier.** It lies as it is saved, its pocket open to the bed. The pocket's ceiling is 3.5 mm up and spans
24.6 mm, so support stands under it. The wall at the top has a notch, open to the bed as well, and the support reaches
through that and up to about 4 mm out of the piece. In the slicer's preview, before printing, look for three things. The
support fills the pocket and ends under its ceiling, round the opening in the middle. The two holes in the ears and the two
for the cover's screws are empty from top to bottom. And support stands outside the piece only at the notch. In the
version with inserts the cover's two holes are closed at the top, over 3.2 mm, and the slicer may want to fill them: block
them, since that small a roof prints by itself.

To take the support out, loosen the tongue in the notch first. Then pull all of it straight out of the pocket's open side,
the way the camera goes in. Never lever against the wall over the notch, which is the thinnest of the piece. Then scrape
the ceiling flat, because the camera's board seats against it.

**The notch.** The camera's ribbon leaves over the top edge of its board, and the socket's latch lies there too. So the
notch is 20.4 mm wide, for a socket 19.61 wide, and 2.4 deep, up to the back of the board. How far the closed latch stands
out isn't on the maker's drawing; the model keeps 2 mm free for it. Print only a file with this notch: the first ones had
none and shut the ribbon in, and one had a notch of 17.2 mm, too narrow for the socket. The wall over the notch is 1.9 mm
wide and 2.3 high, held at both ends. If it sags, file it until the ribbon and the latch lie free.

**Two test pictures.** On 24 December the Pi found the camera only after its ribbon was
[reseated](bench/2026-12-24-camera-pir-radar/README.md). Here that means taking the camera out of its carrier again. So
take one picture before the cover goes on, and one after the carrier is in the ball.

**Printed once.** On 27 December 2026 the front half, the carrier and the cover, all without inserts, were printed in ASA by
Fil-X. All three came out whole on the photos, and a broken camera was screwed into them.
[The bench record](bench/2026-12-27-front-half-and-camera-fit/README.md) says what was seen and what was still open then:
the ribbon, the drain hole, the ledges, and a close look at the carrier and round the screws. Nothing was measured. Later
that day the working camera went into the front half with its ribbon and
[took pictures from the stand](bench/2026-12-27-camera-in-the-front-half/README.md). Since then the user has seen no crack
round the four screws, by eye.

The other outdoor materials are TPU for the gland, whose life in UV is unverified; sticky acrylic felt about 1 mm
thick, in two layers, since no 2 mm felt is in local stock; closed-cell foam for the microphone seals; neutral-cure
silicone; stainless mesh cut from a kitchen splatter screen for the speaker and the four drains, its grade unverified;
brass inserts M2.5 x 4, 3.5 across; stainless 304 screws; and copper tape for the radar's shield.

## Each part, its holder, its spot and its bench holder

Every part has its own holder and every holder its own spot, and each has a bench holder so it can be tried on the
bench before it goes into the housing. Every bench holder is one solid and fits the bed. Only the
PIR's has been checked in the model against the part it holds. The motors are held only inside bigger pieces, the
turning plate and the ball, so a bare SER0047 on the table has [a bench holder of its own](motor-bench-holder/README.md), with a
pointer and a scale of degrees. [The clip](motor-probe-clip/README.md) that holds a temperature probe against a bare SER0047 fits
that holder, and neither the plate nor the ball. Both are drafts, and neither has been printed.

![The bench holders, each with its part](pictures/pipe-bench-holders.png)

Each spot is the part's own span from the model's solids, with the holder's screw line where it differs. Each size is
in millimetres, with where it comes from; a board marked "ours" is the electronics engineer's and isn't drawn yet, so
its outline is a placeholder.

| Part | Size, and its source | Holder | Spot in the pipe | Bench holder |
|---|---|---|---|---|
| Pi stack: the Pi Zero 2 W, the sensors' board on 11 mm standoffs (the height waits on the 40-pin socket, MEASURE), the ReSpeaker on top | Pi 65 x 30, holes 58 x 23 (the Pi's drawing); sensors' board 70 x 56 (ours); ReSpeaker 65 x 30 (its microphones' places MEASURE) | Pi bracket | back shell, z 124 to 180, the bracket's screws at z 128 and 176 | bench_pi |
| Light board | 90 x 74, tallest part 24.6 (ours) | light tray | back shell, z 186 to 276, the tray's screws at z 203 and 253 | bench_board_light |
| Power board | 80 x 60, tallest part 21.6 (ours) | power tray | z 190 to 270, the tray's screws at z 193 and 267 | bench_board_power |
| LD2450, with its copper tape behind | 15 x 44 (Hi-Link's manual V1.00); its thickness and back parts MEASURE | radar holder | behind the flat, z 124 to 168 | bench_radar, the S5 coupon |
| HC-SR501 | 32.34 x 24.03, 24.66 high with its lens, lens 23 across, two 2 mm holes, drawn 28.4 apart (PiShop's page says 28; 28.4 is a fit by trying, right in PLA and in ASA, not measured); the lens's base 24 square and 3.4 thick and the dome 15 off the board, scaled off a drawing without those figures, MEASURE; its back parts placed from photos, MEASURE | PIR holder, 47.8 x 29.6 x 4.6, in front of the board | the dome's middle at z 100, the part z 88 to 112, the holder's screws at z 100 | bench_pir, its window, hole, ring and posts the shell's own |
| Speaker | 100 x 45 x 21 (PiShop's page) | speaker holder | z 186 to 286, the holder's ears at z 200 and 250 | its own holder stands on the bench |
| Mute switch, 8011PCB-SH toggle | body 12.7 x 11.43, nut 9.5, bush 6 (Communica's listing); every size MEASURE | mute plate | centred at z 230, the plate z 219 to 241, lever to the wall | its own plate |
| 24 V socket, 2.1 mm with screw terminals, Communica CCTV-ADPT-MJ077 | 12 x 12 x 36 drawn; every size MEASURE | a collar from the back shell's wall, and a cable tie round its lower end | back shell, upright behind the light board, z 180 to 216, the collar z 190 to 204 | none |
| Turning motor and gears | SER0047, 22.9 x 12.2 x 28.5 (DFRobot's sheet); its real size MEASURE | plate | the plate z 80 to 108, the motor's case from z 79, the hub gear up to z 124 | bench_turn, its plate recess r 58.3 as in the shells, a tie post for the probe's lead, and its felt lip 0.6 tall at r 49.3 as in the shells |
| Ball: camera, LED, thermal sensor, nodding motor, joint board | the ball's own, draft 0.6, sized in `ball/` | the ball's own | the turning end | bench_yoke, both pins and flanges, each screw in 3.3 of plastic |
| Body's DS18B20 on its board, above the Pi | 12 x 10 x 1.6 (ours); its legs MEASURE | a clip printed with the back shell | 70°, r 47 to 57, z 186 to 198, under the high opening; its lead tied at the low tie point (88°, z 109) and plugged into a 3-way socket at the sensors' board's lower edge | none |
| Turning motor's own probe | not drawn: it waits for the motor and the probe to be measured | a holder on the turning plate, in the old clip's place | on the motor's case, under foam | none |

## The turning motor

The Eye turns and nods with two DFRobot SER0047 motors, which report their own angle, and the turning plate and the ball
are drawn for them from DFRobot's sheet. That sheet shows the holes in the motor's ears as notches, open at the ear's
end, where this model draws closed holes. So the turning plate, the gears and S4 wait until the real motors are
measured.

### The turning motor: the MG90S on the bench

**The MG90S is not used in the Eye.** It is a loose motor for the bench, and this part is kept for that. TowerPro's own page,
read again on 22 December 2026, gives 22.8 x 12.2 x 28.5 mm, a stall torque of 1.8 kg·cm at 4.8 V and 2.2 at 6.6 V,
and 0 to 55 °C. Its drawing table gives A 32.5, B 22.8, C 28.4, D 12.4, E 32.1 and F 18.5 without saying which letter is
which, so the letters below are a reading of the usual servo drawing and are unconfirmed. Takealot's listing, read on
22 December 2026, gives 2.0 kg·cm at 4.8 V and 2.8 at 6 V, three plastic arms with their screws, a 30 cm lead, and
nothing about a position wire.

| Size | SER0047 as drawn | MG90S, sourced | What it means for the holders |
|---|---|---|---|
| Case length | 22.9 | 22.8 (B, and Takealot) | fits the plate's 23.5 pocket |
| Case width | 12.2 | 12.2 (TowerPro, Takealot) or 12.4 (D) | fits the 12.8 pocket either way, 0.2 a side at the wider |
| Case height | 28.5 | 28.5 (TowerPro, Takealot) or 28.4 (C) | the same within 0.1 |
| Ears' span | 33.4 | 32.5 (A, if A is the span) | shorter, so it fits; the ears' posts are under the holes, not the ends |
| Ears' underside from the base | 18.3 | 18.5 (F, if F is that height) | sits 0.2 higher on its posts: the pinion's mesh height moves 0.2, inside the hub teeth's 0.6 axial gap |
| Ear holes' spacing, and the shaft's place between them | 28, the shaft 8.6 from one hole | not given | the plate isn't drawn for it |
| Output and horn | round horn 20 across, two screws at 6.5 into the pinion | three plastic arms; spline not given | the pinion's underside recess, 20.8 round, is for the round horn |
| Stall torque | the 13.8 N at the stop came from the SER0047 | 1.8 to 2.8 kg·cm, as above | higher than the figure the stop's load was worked out from, so it must not drive the turning end |
| Position wire | one, 0 to 3.3 V | none | the reason the Eye doesn't use it |
| Temperature | -10 to 50 °C (its sheet); held at 45 °C on its case | 0 to 55 °C | the SER0047 has the lower limit |

## With brass inserts, or without

The housing comes in two versions, drawn from one source. In the first, most screws go into brass inserts melted into
the plastic. In the second there are no inserts: each screw cuts its own thread in a smaller hole, and the collar's
clamp holds two steel nuts. From outside they look the same, and both are sized for ASA.

The two can't be mixed up by name. `cut/` and `b7/` hold the version with inserts, whole. `no-insert/` holds only the
eleven pieces that differ, and each file's name ends in `-no-insert`. Every piece that isn't in this table has no
insert in it, so one file serves both: the cap and its plugs, the front collar, the plate and gears, the pins and side
caps, the holders for the radar, the PIR, the speaker and the mute switch, and the rest of the ball. The seven bench
stands serve both too, since none of them takes an insert.

| Piece | With inserts | Without | Without inserts, each hole takes |
|---|---|---|---|
| Front shell | `cut/shell_front.stl` | `no-insert/shell_front-no-insert.stl` | seam 4, M2.5 x 10; cap 2, M2.5 x 20; radar holder 2, **M2.5 x 8**; speaker 4, M2.5 x 6 |
| Back shell | `cut/shell_back.stl` | `no-insert/shell_back-no-insert.stl` | cap 1, M2.5 x 20; light tray, power tray and Pi bracket, 4 each, M2.5 x 6; the two covers, 4 each, M2.5 x 6 |
| Light tray | `cut/light_tray.stl` | `no-insert/light_tray-no-insert.stl` | its board 4, M2.5 x 6 |
| Power tray | `cut/power_tray.stl` | `no-insert/power_tray-no-insert.stl` | its board 4, M2.5 x 6 |
| Pi bracket | `cut/pi_bracket.stl` | `no-insert/pi_bracket-no-insert.stl` | the Pi's 4 brass standoffs, by their male ends |
| Turning end | `cut/hood.stl` | `no-insert/hood-no-insert.stl` | pin flanges 4, M2.5 x 6 |
| Back collar | `cut/collar_back.stl` | `no-insert/collar_back-no-insert.stl` | clamp 2, M2.5 x 8 into **steel M2.5 nuts** |
| Ball, front half | `b7/0.stl` | `no-insert/ball_front-no-insert.stl` | closing 3, M2.5 x 20; camera carrier 2, **M2.5 x 8**; thermal holder 4, M2.5 x 6; air sensor 1, **M2.5 x 8** |
| Ball, back half | `b7/1.stl` | `no-insert/ball_back-no-insert.stl` | nodding motor 2, **M2.5 x 8**; cable comb 1, **M2.5 x 8**; joint board's carrier 2, M2.5 x 6 |
| Nodding motor's cradle | `b7/6.stl` | `no-insert/ball_motor_cradle-no-insert.stl` | no thread; its ears are 0.6 thicker, for the longer screws |
| Camera carrier | `b7/cam_carrier.stl` | `no-insert/ball_camera_carrier-no-insert.stl` | camera cover 2, M2.5 x 6 |

A screw in bold is longer than the one the insert version takes in the same place, because an x 6 there would have
under 3 mm to bite. Print the two halves of the ball, and the back half and its cradle, from the same version, so that
each screw meets the hole it was drawn for.

**The holes.** The pilots rest on the same guide as the PIR's, explained under [the screws](#the-screws): 2.45 mm for
an M2.5 that prints upright and 2.2 for one that prints sideways, each with a 0.3 mm lead-in that isn't counted as
thread. They are worked out, not measured, so every one is MEASURE. The numbers below were read from the exported
pieces.

| Hole | Prints | Pilot | Thread | Hole past the tip | Thinnest plastic round it |
|---|---|---|---|---|---|
| Seam x4 | sideways | 2.2 | 3.7 | 0.6 | 1.9; 1.4 behind the hole's end |
| Cap x3 | upright | 2.45 | 5.7 | 1.6 | 2.5 |
| Radar holder x2 | sideways | 2.2 | 4.5 | 0.8 | 2.6 |
| Speaker x4 | sideways | 2.2 | 3.5 | 0.8 | 2.6 |
| Light tray, power tray, Pi bracket, x4 each | sideways | 2.2 | 3.3 | 1.0 | 2.6 |
| Low cover x4 | sideways | 2.2 | 3.3 | 1.0 | 2.0; 1.7 behind the hole's end |
| High cover x4 | sideways | 2.2 | 3.3 | 1.0 | 2.0; 1.2 behind the hole's end |
| Pin flange x4 | sideways | 2.2 | 3.0 | 0.9 | 2.2; 1.5 behind the hole's end |
| Boards on the two trays x8 | upright | 2.45 | 4.1 | goes right through | 2.1 |
| Pi standoffs x4 | upright | 2.45 | 4.3, for a male end 6 long | 1.4 | 1.8 |
| Closing the ball x3 | upright | 2.45 | 4.2 | 1.1 | 1.8 |
| Camera carrier x2 | upright | 2.45 | 4.7 | 0.8 | 2.5 |
| Camera cover x2 | upright | 2.45 | 3.6 | goes right through | 2.0 |
| Thermal holder x4 | upright | 2.45 | 3.3 | 1.0 | 2.5 |
| Air sensor x1 | upright | 2.45 | 4.9 | 0.6 | 2.5 |
| Cable comb x1 | upright | 2.45 | 4.7 | 0.8 | 2.5 |
| Joint board's carrier x2 | upright | 2.45 | 3.7 | goes right through | 2.5 |
| Joint board x2, M2 x 6, both versions | upright | 1.95 | 4.2 | goes right through; 0.3 to the ball's wall behind | 1.7 |
| Thermal board x4, M2.5 x 6, both versions | upright | 2.45 | 4.1 | 0.7 | 1.9; 0.9 behind the hole's end |
| Nodding motor x2 | sideways | 2.2 | 3.9 | goes right through | 2.6 |
| Collar clamp x2 | — | 2.9 clear hole, nut slot 5.3 x 2.3 | the nut's own | 2.2 open, 1.4 shut | 2.1 in front of the nut, 1.7 at the two steps round the screw |
| Bench stands: light, power, Pi, x4 each | upright | 2.45 | 3.3 | over 6 | 2.5 |
| Bench stand: radar x2, M2.5 x 8 | sideways | 2.2 | 4.5 | over 10 | 2.6 |

**When a hole comes out wrong.** Nobody has tried any of this yet; the screw test piece shows first whether it is needed.

| The hole | What to do |
|---|---|
| Too tight | Open it by hand with a 2.2 mm drill bit, then with 2.3 if it is still stiff. Never with a machine |
| Too loose, the camera carrier's two posts in the ball's front half | Turn an M3 x 8 into the same hole. An M3 wants a hole of 2.34 to 2.68 mm by the two guides used here, and 2.2 mm of wall is left. Open the carrier's two ears from 2.9 to 3.3 mm for it |
| Too loose, a closing post of the ball | Don't use an M3: it leaves only 1.5 mm of wall. Fill the hole with two-part epoxy, let it harden, and drill it 2.2 mm |
| Too loose, any other | Drill it 3.2 mm and press in a brass M2.5 insert, the hole of the version with inserts. None are bought |

**The Pi's standoffs.** Their male end is taken as 6 mm long, through a board 1.4 thick, and is MEASURE: the shop's
page doesn't give it. Brass is a poor tool for cutting a thread, so turn a steel M2.5 x 6 in and out of each post
first, then turn the standoff in with your fingers.

**Where a thread in plastic isn't good enough.** The collar's clamp keeps the Eye on the wall, and plastic under a
steady pull slowly gives. So it gets two steel M2.5 nuts, which slide in from the band's inside face, where the pipe
then covers them. The slot takes a third of the ear's height, and how much pull the ear then holds isn't worked out:
S2 has to show it. The nut is drawn 5.0 across its flats and 2.0 high, from DIN 934, and is MEASURE. Until the nuts
are in and S2 is proved, the no-insert collar is for trying on the bench, and the Eye must not hang from it.

The other joints carry little and are good enough to build and test with, but a thread in plastic wears. The seam
opens at every service, so it wears first. The pin flanges have 3.0 mm of thread, the guide's least, though the pins
and their pockets carry the ball and not the screws. The ball's closing screws and the hub gear's are seldom undone.
When a hole wears out, it can be opened to 3.2 mm for an insert, as in the other version.

**The ball with inserts.** The ball's M2.5 x 20 closing screws end 0.5 mm short of where the two halves meet. So the
front half has three posts, 6 mm across, that reach 5 mm down into the back half's posts, in both versions. With
inserts, each insert goes into its post's lower end, where the screw runs right through it. Press them in before the
halves meet, one at a time, and let each post cool before the next: the post is slim, and if the heat bulges it by
more than the 0.4 mm of room drawn, it won't go into its 6.4 mm bore. The nodding motor's two inserts sit in a boss each, on the back
half's rib. The joint board's carrier takes no insert in either version. These are the checker's numbers.

| Hole | Prints | Wide | Held | Past the tip | Thinnest plastic round it |
|---|---|---|---|---|---|
| Closing the ball x3, M2.5 x 20 | upright | 3.2, for the insert | 4.0, all of the insert | 1.5 | 1.4; 8.0 behind the hole's end |
| Nodding motor x2, M2.5 x 6 | sideways | 3.2, for the insert | 2.8 of the insert's 4 | goes right through | 2.1 |
| Joint board's carrier x2, M2.5 x 6 | upright | 2.45, own thread | 3.7 | goes right through | 2.5 |

A fastener shop's sheet asks for a boss of at least 5.0 mm round an insert 3.5 across in a 3.2 hole, and the slim posts
are 6. The sheet is for moulded or printed plastic in general and lists that insert as an M2, so it is a guide, and S7
has to show that a post this slim takes the heat.

## The screws

Every screw size here is in stock at a South African shop. PiShop, read on 22 December 2026, sells cheese-head
slotted M2.5 stainless 304 screws with a minimum order of 10 of each: x 6 at R0.90 (524 in stock), x 8 at R0.81 (939),
x 10 at R0.81 (944) and x 20 at R1.10 (548). These are a proposal, never an order; the list to buy from is
[the mechanical parts list](parts.md).

The checker follows each screw in its open and its tightened state, and reports how much plastic stands behind each
hole's end before the next cavity. It samples eight points round each screw at three radii, so it reads the hole's
walls and not only its centreline. Every shank passes its clearance holes, every head is clear of its neighbours and
every driver reaches its head.

This table is for the version with brass inserts. [The other version's holes](#with-brass-inserts-or-without) have
their own.

| Joint | Screw | What holds it | Hole past the tip | Shut | Wall behind the hole's end, on the axis and at the end face's edge | Driver |
|---|---|---|---|---|---|---|
| Seam x4 | M2.5 x 10 | insert 4.0 | 0.6 | — | 1.4 | pipe off the wall, plug out; meets the wall at 86.5 |
| Cap x3 | M2.5 x 20 | insert 4.5 | 1.6 | — | 4.4 | from above, plug out |
| Collar clamp x2 | M2.5 x 8 | insert 3.5 | 2.2 open | 1.4 with the 0.8 closed | 1.8 | from the front |
| Wall x6 | 4 x 30 in 6 mm plugs | 4.5 plastic, the rest in the wall | into the wall | — | — | back collar alone on the wall |
| Pin flange x4 | M2.5 x 6 | insert 3.3 | 0.9 to 1.0 | — | 1.5 on the axis, 1.3 at the end face's edge, to the ball's room | side caps off |
| Hub gear x2 | M2.5 x 8, own thread | 3.5 in a 2.2 pilot | 0.5 | — | 1.1 to the cable bore | front shell off |
| Radar holder x2 | M2.5 x 6 | insert 2.8 | 1.8 | — | over 10 on the axis, 9.7 at the end face's edge | front shell apart |
| PIR holder x2 | M2.5 x 6, own thread | 3.5 in a 2.2 pilot, past a 0.3 lead-in; it prints sideways | 0.5 | — | 3.9 to the outside, 2.6 round it | front shell apart |
| PIR board x2 | M2 x 6, own thread; [head 3.3 at most in bare metal](#for-the-white-eye) | 4.2 in a 1.95 pilot in the holder, past a 0.2 lead-in; it prints upright | 0.6 to the silicone ring | — | 0.93 to the boss's inner face, 0.83 to its outer | front shell apart, from behind the board |
| Speaker x4 | M2.5 x 6 | insert 3.8 | 0.8 | — | 7.5 | front shell apart |
| Light tray x4 | M2.5 x 6 | insert 3.5 | 1.0 | — | 8.7 on the axis, 5.8 at the end face's edge | parts in front off first |
| Power tray, Pi bracket, x4 each | M2.5 x 6 | insert 3.5 | 1.0 | — | over 10 | parts in front off first |
| Low cover x4 | M2.5 x 6 | insert 3.6 | 1.0 | — | 1.7; 1.5 round the insert | pipe out of its collar |
| High cover x4 | M2.5 x 6 | insert 3.6 | 1.0 | — | 1.2; 1.5 round the insert | pipe out of its collar |

The hub gear's screws stop 0.5 mm short of the cable bore, so an M2.5 x 10 must never go in there. The insert's 4 mm is
only partly filled on some joints, from 2.8 mm on the radar holder up to 3.8 mm on the speaker; one diameter of thread
in brass is assumed to be enough for these loads, which is unverified, so S7 covers it.

Not in the table: the Pi stack's brass standoffs, M2.5 male-female, whose height waits on the socket's measured height;
the servos' own screws, MEASURE; and the ball's
bench stand's four M2.5 x 6, which cut their own thread through 3.3 mm, with 0.5 to spare and 1.6 behind the hole's end.

**The PIR's four screws.** They cut their own thread in the plastic, which suits a light part that is seldom taken off.
The holder's two M2 pilots are drawn 1.95 mm and the posts' two M2.5 pilots 2.2. Both are worked out, not measured, so
both are marked MEASURE. Here is what they rest on.

**The M2 screw's head is too wide as drawn.** The design's M2 x 6 has a head 3.8 mm across. On the back of the board,
the regulator's metal tab is about 0.6 mm from a 3.2 mm head by a photo, which is good to about 0.4 mm either way. So a
bare metal head may be 3.3 mm at most, and no ordinary washer goes under it. The other screw's head may lie on a track of the
board, so look there too before that board gets power. This is judged from photos of one HC-SR501, not measured. The right
screw isn't chosen yet. The drawing still has the 3.8 head; [the table for the white Eye](#for-the-white-eye) carries the change.

No source was found for a machine screw in printed ASA. Two come close. TR Fastenings, which makes screws for plastic,
gives the finished hole in ASA as 0.78 of the screw's width: 1.56 mm for an M2 and 1.95 for an M2.5. Its screws have
another thread than ours. Bambu Lab's screw-hole guide is for machine screws, and wants the finished hole a bit smaller
than the middle of the thread, 1.74 and 2.21. So the finished holes should come out between those pairs of figures.

A printed hole comes out smaller than it is drawn, and by how much depends on which way it prints. One that prints
upright, its mouth flat to the bed, closes up more than one that prints sideways. The guide's sizes to draw allow for
it: for an M2 upright, 1.95 in PETG HF and 2.10 in PETG Basic, and for an M2.5 sideways, 2.15 and 2.20. The holder's
pilots print upright and the posts' sideways, so ours are taken from those. The guide has no ASA, and tells you to go
by the plastic's stiffness: Bambu's ASA is listed at 1920 MPa in bending, near its PETG HF's 2050. A general design guide,
Rigid Prints, adds 0.4 mm to a hole in ASA, which would bring the M2's 1.56 to 1.96.

Bambu's guide asks for at least 4 mm of thread for an M2 and 3 for an M2.5, and the PIR's have 4.2 and 3.5. Its
table of tightening torques is for 4 and 5 mm, so the M2.5 screws are turned in lightly. The M2's boss is the weak spot.
TR Fastenings' table has 2.00 beside ASA in the column taken here as the boss's width in screw widths, 4 mm for an M2. This
boss is 6.4 mm one way but 3.7 the other, and only 0.93 mm of it stands between the pilot and the lens's base, and 0.83 mm between the pilot and its outer face. It
can't grow that way, since the base starts 0.3 mm further on. If it splits, the base is there to lean on, and the
holder is a gram of plastic to print again.

An M2 is only 0.05 mm wider than its pilot as drawn, so its thread comes from the hole closing up as it prints, and no
print has shown yet how much this printer does that. If an M2 spins without gripping in ASA, draw `PIRM2` smaller. If it
won't start, or the boss whitens or cracks, draw it larger. Turn each screw in by hand and stop when it seats.

**The 60 °C switch's two screws, in the ball.** The 60 °C switch by the LED's pad lies on the aluminium
strip's foot, and two M3 screws hold it there, through the switch's bracket, the strip's foot and the first
disc, with a nut on each. Their spacing, 24 mm, is assumed. The model draws them as M3 x 8, running from z -21.2 to
-13.2 in the ball's own frame, and the strip's foot ends at z -15.28, so an M3 x 8's tip stands only 2.08 mm past the
foot. That 2.08 mm has to hold the switch's bracket and a nut, and neither height is known: the bracket isn't
measured, and PiShop's nut page gives no height. So the screws to buy are M3 x 10, which leave 4.08 mm, the length
[the mechanical parts list](parts.md) gives for all six M3 screws. The checker sees the drawn screws reach 2.08 mm into
the switch as the ball draws it, a plain block on the foot, and 1.37 mm into the metal; neither contact is named in
the model yet. The next draft draws them as M3 x 10 and names both.

With inserts, the pipe takes 40 of M2.5 x 6 (the 32 in the table and 8 for the boards on their two trays), 4 of x 8, 4
of x 10 and 3 of x 20, with 51 inserts: the table's 39, the trays' 8 and the Pi bracket's 4. Without them it takes 38
of x 6, 6 of x 8, 4 of x 10, 3 of x 20, two M2.5 nuts and no insert. Either way the PIR's board takes 2
small screws, drawn as M2 x 6 and still to be chosen, and the ball's bench stand adds 4 of M2.5 x 6.

## Taking it apart for service

The way apart was traced with the tools and cables in place, and the checker slid each part out along it. Every step
is free but one: the ball can't leave straight down, where it meets the turning end 0.56 mm deep at 15 mm, so it leaves
by a quarter turn, with 1.71 mm to spare. The turning end drops out with its felt past the back shell's ring, the felt
squeezed up to 0.50 mm on the way and nothing else nearer than 0.20 mm.

1. Take the pipe off the wall. The seam screws' driver would meet the wall 86.5 mm out, so it comes down first.
   Take the low cover off too, since it lies over the lower left seam screw's plug.
2. Take the front shell off. The speaker, the radar and the PIR come out with it, toward the inside.
3. From the front, take out the light tray, then the power tray.
4. Take out the Pi bracket's four screws and slide the bracket about 20 mm forward. The body probe's plug on the
   sensors' board's lower edge then has about 30 mm behind it instead of 10.45, enough to pull it back the 6 mm it
   needs. Unplug it, then take the bracket out. The lead stays tied to the back shell.
5. Slide the plate, motor, gears and turning end about 40 mm forward together. The body probe stays behind on the back
   shell. Once the turning motor has its own probe, that one's plug comes off here first.
6. Take out the two hub gear screws, from their pads at r 17.5, and lift the gear off its boss. The turning end then
   drops out of the plate and the back shell's ring with its felt.
7. Take off the side caps, then the pin flanges, and take the pins out.
8. Turn the ball a quarter in the yoke and take it out downward.
9. Take the cap off upward once its three plugs and screws are out.
10. The drain mesh patches stay in the cup, and are cleaned from inside the cup once the ball is out.
11. To put it back, start with the back collar on the wall. The felt's joints go to the front (inner layer) and the
    back (outer layer).

**How the body probe's lead is tied.** The lead is 150 mm long, and 121 of them are used on the way from the clip above
the Pi, down past the low tie point, to the socket. One 100 x 2.5 cable tie goes through the tie point's tunnel, which is the back
shell's block in the housing and the post on the turning stand on the bench. The 29 mm left over makes a small loop, laid along the wall toward
the back and never past 110°, where the low opening starts, and the tie closes round the lead and the loop together. The
loop isn't drawn in the model; drawn, the lead itself is more than 6 mm from every
moving part. It was not slid out, since it stays tied.

## The test prints

Each test print isolates the tightest fit of one joint in a small piece, so that it can be measured before the whole
housing is printed. Each needs the printer's settings and the measured gaps recorded in a bench run. **S10 comes first:**
nearly every joint of the version without inserts rests on its answer.

| Print | What it proves |
|---|---|
| S1 | A slice of the seam in ASA, its lips 1.05 thick; it also measures the printer's error, PE |
| S2 | The collar's band and its clamp, with its two inserts, or its two steel nuts in the version without |
| S3 | The bottom ring, the felt and the skirt: the felt's squeeze round the ring, the felt after a week squeezed, peeling after five assemblies, and a pour test for the drains; the pull limit worked out for an earlier, lighter squeeze no longer applies, and no new one has been worked out |
| S4 | The gear pair with the plate's bore and hub, the tree-supported tooth ring, the ribbon and wires pulled through the 15 mm bore, and the stop posts' creep; it waits for the SER0047's real sizes |
| S5 | The radar's coupon, a 3.9 mm flat printed solid, from the same roll as the shell it stands for, on bench_radar |
| S6 | The pins, first by hand in the two halves of the ball, then in a sample of one arm's pin hole with its flange screwed in, as told [under this table](#s6-the-pins-in-the-ball-and-in-an-arm) |
| S7 | The mute bush's hole, an insert in a horizontal post with its engagement, and one in the end of an upright post 6 across, as in the ball's front half: the post must still slide into a 6.4 bore; measure one insert first, since PiShop's page lists M3 and 5 mm across in its specification against M2.5 x 4 x 3.5 in its title |
| S8 | The speaker's slots and their 30° roofs |
| S9 | The radar holder's bevelled lips and its silicone dab |
| S10, printed first | [The screw test piece](screw-test-piece/README.md): whether steel screws hold in a thread they cut themselves in ASA. It copies five holes of the version without inserts, each with a neighbour 0.1 narrower and one 0.1 wider: the seam, the camera's carrier and its cover, the ball's closing posts and the PIR's board. It prints with 3 walls and 20 per cent infill, as every ASA piece here must for its answer to hold |

### S6, the pins in the ball and in an arm

**First, by hand, the pins in the ball.** The ball splits through the pins' axis, so each half has only half of each
pole. The try needs both halves, from the same version, held together by hand, with no screws. Push `cut/pin_l.stl` into
the wider hole and `cut/pin_r.stl` into the other, from outside and never forced, until 6 to 7 mm of gap is left between
the left pin's flange and the ball.

It passes when the ball then turns a full turn on the two pins without binding or scraping. It needs no motor, horn or
caliper, and it says nothing about the effort to turn or about wear. The front half alone shows only that a pin lies in
its notch. All this is from the drawing, not tried.

**Then, a sample of one arm's pin hole.** The try by hand says nothing about the holes in the turning end's arms, which
print with support. So the second part is a sample of one of them, printed the way the turning end is printed, with a
pin's flange screwed into its pocket. It asks three things: does the pin go in, does the flange seat, and do the two
screws hold? The sample isn't drawn yet, and waits for how the turning end lies on the bed to be settled. It comes before
the turning end itself.

## Still to measure

These sizes come from no maker's drawing. Most are marked MEASURE in `pipe.scad`; the 60 °C switch's bracket and nut
heights are marked so in [the mechanical parts list](parts.md), and the drain screen's hole size is given by no shop's
page, as that list says. Each is measured on the real part, and the model changes to match before the print that depends on it.

| Size | Why it matters |
|---|---|
| The printer's error, PE (S1) | every gap on this page moves with it |
| One layer of the felt | sets the bottom ring's lip radius |
| The SER0047's ears, whose holes may be open notches, the shaft's place between them, and its horn's height and holes | the turning plate, the gears' centres and the pinion's underside (S4) |
| The probe's bare chip, for the turning motor's case | its holder on the plate, not drawn yet |
| The horn plate's thickness | the hub gear's 0.6 axial gap over it |
| The servos' own screws | their pilots |
| The LD2450's board thickness, its back parts and the plain margin at each end | the holder's lips must clear the aerials |
| The HC-SR501's lens base, 24 square and 3.4 thick assumed | the base goes between the holder's bosses, 24.6 apart, and clears the silicone ring if it is no thicker than 5.0 |
| The HC-SR501's dome, 23 across and 15 off the board assumed | the PIR's hole and bead, and how far the dome shows |
| The PIR's four pilots as they print, 1.95 upright in the holder and 2.2 sideways in the posts | whether each screw grips without cracking its boss, in ASA (S10) |
| The bare board round each of the HC-SR501's two holes, front and back | in front the holder's pad needs 3.2 up and down from the hole's middle; behind, the M2 head is drawn 3.8 across and, at 28.4, ends 0.07 inside the board's edge; a bare metal head may be [3.3 at most](#for-the-white-eye) |
| The space between the HC-SR501's two holes, drawn 28.4 | whether both M2 screws go in square; the page's 28 didn't fit a PLA print. 28.4 did, and in ASA it took two screws of unknown kind |
| The speaker's fixing holes | its holder |
| The ReSpeaker's microphones' places | the microphone seals |
| The 40-pin socket's height | the standoffs' 11 mm |
| The Pi's own USB plug, on the Pi's long edge | the room under the bracket, and the lead's bend there |
| The mute toggle's body, bush (6 or 6.35), nut and lever | its plate and hole (S7) |
| Every size of the 2.1 mm socket with screw terminals | its place in the collar |
| The two leads through the gland, 4.0 and 3.5 assumed | the gland's bores, 0.2 under each |
| The DS18B20's legs | its board in the clip |
| The joint board's XH sockets, about 12 tall | the room in the ball |
| The 60 °C switch's screw spacing, 24 assumed | its two M3 screws in the ball |
| The 60 °C switch's bracket height, and the M3 nut's height | whether M3 x 10 leaves room for both past the strip's foot |
| The drain screen's hole size | whether the four drains' mesh lets water through and keeps insects out (S3's pour test) |
| Which of the thermal board's pins carry crimped plugs | the printed band that holds them |
| The brass insert itself (S7) | its 3.2 hole, and whether a post 6 mm across takes one without bulging |
| The no-insert version's pilots as they print, 2.45 upright and 2.2 sideways | whether each screw grips without splitting its post, in ASA (S10) |
| The M2.5 nut, 5.0 across its flats and 2.0 high assumed | the slot in the no-insert collar |
| The Pi's standoffs' male end, 6 long assumed | the thread in the no-insert Pi bracket, and the room under it |

## For the white Eye

The first whole Eye is a black prototype, for the bench and indoors. The one after it, for outside, is white. This table
holds what the prototype teaches for the white one, and it grows as more is learned.

| What was learned | What changes in the white one | How sure |
|---|---|---|
| The PIR's M2 x 6, with a head 3.8 across, is too wide: on the back of the board the regulator's metal tab is about 0.6 mm from a 3.2 mm head, by a photo good to about 0.4 mm either way. The other screw's head may lie on a track | a bare metal head 3.3 mm at most, and no ordinary washer; a look at the track before the board gets power | judged from photos of one HC-SR501, not measured |
| The camera and its light share the ball, so its inside must stay dark | both halves of the ball in black ASA, painted white on the outside only | a lamp behind a white test piece of 1 to 4 mm may change it; the piece isn't drawn, and the paint isn't tried |
| White takes in less of the sun than black, as [the heat sums](#how-heat-builds-up) say | the pipe's outside pieces in white ASA | sums, not measured |
| The radar looks through the front shell's flat | its test window, S5, from the same white roll as the shells, 3.9 mm, printed solid, no paint | white isn't expected to do worse than black before the radar, but no measured figure was found; S5 isn't printed |
| Metal and carbon don't belong in front of a radar | never a paint with either before the radar, and the pipe isn't painted at all | [the radar's manual](#what-the-housing-is) rules out metal and conductive coatings, and carbon conducts |
| The screw test piece's holes are proved in black only | it is printed once more, in white, before the white pieces | only rows B and D have been tried, in black |

## For the electronics engineer

These are the housing's electrical and thermal assumptions, and each is the electronics engineer's to confirm. The heat
sums use the electronics engineer's watts, and the pipe's real watts are not known yet, so whether the turning motor
reaches its 45 °C depends on them.
The copper tape's page calls the tape conductive but doesn't say its glue conducts, so its overlaps may need a dab of
solder. The two leads through the gland are assumed to be 4.0 and 3.5 mm. The body's DS18B20 is drawn
plugged into a 3-way socket at the sensors' board's lower edge, which is the longer of its two ways. When the turning
motor's own probe comes, that one takes the lower socket and the body's goes to a second one at the upper edge, on the
same GPIO24.

Two points about the PIR are the electronics engineer's to settle. **Its plug.** With the pins up, three one-way crimp
housings 14 mm long, the size Harwin gives, end 24.9 mm from the pipe's middle, and the turning gear's stop tab passes
0.73 mm behind them, so the wires can't bend there without rubbing on it. With the pins down the plug runs into the turning plate. So
the three wires need a low way off the board, such as soldered to the pins and laid upward. **Its screws.** The steel
M2 heads are 3.8 across, and on one back photo the nearest small resistor starts about 2 mm from the hole's middle, so
a head may come within about 0.1 mm of it. The regulator's tab sets a tighter limit: a bare metal head of 3.3 mm at
most, as [the table for the white Eye](#for-the-white-eye) says.

An older point is closed by this draft. The body probe's board stood 4.61 mm from the turning motor's case, so it read
the motor and not the air. It stands above the Pi now, more than 6 mm from the Pi and the light board, and reads the air
on its way out.

## The files

This is the place to look things up. Everything here is in `hardware/eye/`.

| Path | What it is |
|---|---|
| `pipe.scad` | the housing's OpenSCAD source, draft 0.16, both versions; its SHA-256 starts `3508302f`, and the shells', the covers' and the leads' stamps in `cut/` hold it |
| `pictures.scad` | the plain pictures, from the STLs in `cut/` and the ball's in `b7/` |
| `cut/` | each piece's STL, its `.src` stamp, and `fasteners.echo`, the screws' list the checker reads |
| `no-insert/` | the eleven pieces that differ in the version without brass inserts, each with its stamp, and that version's screws' list |
| `b7/` | the ball, each piece by its number with its stamp, exported with its aluminium pad 2 mm lower (`pad=7.4`), which `pipe.scad` imports |
| `ball/` | the ball's OpenSCAD sources, `eye6-draft.scad` and the four files it builds on; `b7/` is exported from it with `part="p6"`, `item` set to the piece's number and `pad=7.4`. Only that part renders from here: the files' other parts import solids from `stl/`, `stl3/`, `stl4/` and `../work/b6/`, which are not beside them, so they are kept to be read, not run |
| `history/` | [how the housing was drawn](history/README.md), kept as a record; `history/draft-0.16/` holds a copy of this source, `history/draft-0.15/` draft 0.15's, the ball's sources and the seven files that changed, `history/draft-0.14/` draft 0.14's source and two pieces, `history/draft-0.13/` draft 0.13's four and the ball's sources, and `history/draft-0.12/` the pieces older than that |
| `runs/` | the checker's runs, each with the copy of the source it read, named by its hash |
| `tools/ex.sh` | `all` exports every piece to `cut/` with its stamp, `no-insert` the other version's to `no-insert/`, and `ball` the ball's pieces to `b7/`; it runs OpenSCAD at `C:\Program Files\OpenSCAD`, one export at a time unless `JOBS` says how many. It refuses a name with no drawing or more than one, `one` followed by files' names, as `one cut/hood no-insert/fasteners-no-insert`, exports just those, and `names` checks them all without exporting. An export with a warning gets no stamp, and each waits until 4 GB of memory is free |
| `tools/print-files.txt` | every print file, with the module that draws its piece alone |
| `tools/alone.sh` | draws each of those pieces alone into a folder outside the repository, for the checker's `files` job |
| `tools/pic.sh` | renders the plain pictures to `pictures/` |
| `tools/checker/` | the checker's C# source, its project, `build.sh` and, in `planted/`, the bad files it is tested on; it is not part of the solution, and its route check reads `electronics/order-list.md` beside the folder it checks |
| `tools/builds/` | the source of each checker build, by the first 16 hex digits of its dll's SHA-256: `2aae01dd0636a0cf`, `9a9f46df38b3a8b2`, `acd7b4dee7e404c7`, `9c428e487b7f84c7`, `cf0a94622c6eacb0`, `0d6f10034054b445`, `a388f46466ecd57a`, `2bf7a844c27c8025` and `37ccad4c7655fb26`, the one in use, all built on Louis's Windows machine |
| `pictures/` | the look pictures and the plain renders |
| `camera-stand/` | the stand that holds the camera in the ball's front half, still, on a table, [with its own source, print files and checks](camera-stand/README.md) |
| `screw-test-piece/` | test print S10, the small piece that shows whether screws hold in ASA, [with its own source, print files and checks](screw-test-piece/README.md) |
| `motor-probe-clip/` | the bench clip that holds a temperature probe against each SER0047, [with its own source, print file and checks](motor-probe-clip/README.md) |
| `motor-bench-holder/` | the bench holder for one bare SER0047, with a pointer and an angle scale, [with its own source, print files and checks](motor-bench-holder/README.md) |
| `archive/infrared-prototype/` | the first, infrared casing, [kept as a record](archive/infrared-prototype/README.md) |

The checker runs as `check <the cut folder> <the b7 folder> <jobs>`, where the jobs are any of `manifest`, `solids`,
`static`, `fasteners`, `holes`, `stands`, `sweep`, `slide`, `rays`, `gears`, `route`, `boxes` and `heat`, or
`gap:<piece>:<piece>` for the least gap at rest between two pieces, read up to 6 mm. `where:<piece>:<piece>` names the places where two pieces run deepest into each other. `files:<folder>` reads the print files against the drawings
`tools/alone.sh` put in that folder. `use:<file>=<another>` reads another file in one's place, to see a wrong one caught. The word `no-insert` among them
reads the version without inserts, by its own file names, `only:<the start of a name>` beside `files:` reads just those
print files, and `stale-ok` lets a stale export through, in a run that then clears nothing. It finds
`pipe.scad`, `ball/`, `no-insert/` and `runs/` beside the folder it reads.

## Sources

Read on 27 December 2026, for the sun on black and white: the two tables linked under
[How heat builds up](#how-heat-builds-up).

Read on 27 December 2026, for the openings and their covers: Prusa's ASA page again, for its use outdoors and in heat; and
Prusa's page on modeling for printing, through a search, which gives 45 to 60 degrees for an overhang that prints clean.

Read on 22 December 2026: Prusa's ASA page, https://help.prusa3d.com/article/asa_1809 ; TowerPro's MG90S page,
https://www.towerpro.com.tw/product/mg90s-3/ ; Flashforge's Adventurer 5M Pro page,
https://www.flashforge.com/product/adventurer-5m-pro-3d-printer , through a search, since the page refused to load.
Read on 22 December 2026 when the draft was drawn: Takealot's MG90S listing, https://www.takealot.com/x/PLID100767250 ,
and PiShop's M2.5 screw pages, linked from [the mechanical parts list](parts.md). The Hi-Link HLK-LD2450 manual V1.00,
sections 7, 7.1, 9.2 and 9.3, for the radar's cover, its thickness, its distance and its shield. For the PIR, read on
22 December 2026: PiShop's HC-SR501 page, https://www.pishop.co.za/store/pir-infrared-motion-sensor-hc-sr501 , for its
sizes; the manual that page links, Cytron's PIR sensor module V1.1, section 3.1, for its side view; Rapid's sheet
74-1108 v2, https://static.rapidonline.com/pdf/74-1108_v2.pdf , and Electrokit's,
https://electrokit.com/upload/quick/17/af/010a_41015509-ds.pdf , for photos of its back; Harwin's M20-1060100,
https://www.harwin.com/products/M20-1060100 , for the plug; DIN 84's table, https://fasten.it/Norms/Norm/DIN_84 , for
the screws' heads; and Bambu Lab's forum, https://forum.bambulab.com/t/how-to-design-screw-holes-for-3d-printing/217352 ,
for screws in plastic; and the bending stiffness of two of Bambu Lab's filaments as shops list it, ASA at
https://www.memoryexpress.com/Products/MX00137509 , through a search, since the page refused to load, and PETG HF at
https://www.matterhackers.com/store/l/bambu-lab-petg-hf-filament-175mm-1kg/sk/MJ4HMHGD . For holes in ASA: TR
Fastenings' Plas-Tech 30 guide,
https://www.trfastenings.com/Knowledge-Base/Fasteners-for-Plastic/Plas-Tech-30-installation-guide , and Rigid Prints,
https://rigid-prints.pages.dev/design-guide/holes-bosses-threads . For PLA, Prusa's page,
https://help.prusa3d.com/article/pla_2062 . For the wall round an insert: Albany County Fasteners' heat-set insert
specifications, 2025, https://www.albanycountyfasteners.com/media/64/3d/5a/1764619189/heat-set-insert-specs.pdf . The model's own
comments name the source of every other size.

---
[Docs index](../../docs/README.md) · Related: [mechanical parts](parts.md), [electrical parts](electronics/parts.md), [the bench runs](bench/README.md), [the guides](guides/README.md), [the infrared prototype, kept as a record](archive/infrared-prototype/README.md)
