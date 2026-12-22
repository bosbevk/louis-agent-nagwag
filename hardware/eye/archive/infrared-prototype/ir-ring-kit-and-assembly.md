# The Nagwag Eye first casing: housing parts, the 940 nm carriers, print plans and fit checks (a reference)

![The casing doc at a glance: housing and star parts, the 940 nm carrier prints (not used), the casing's versions, print plans and fit checks](diagrams/ir-ring-kit-and-assembly-overview.svg)

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here. The star ring, the
> 940 nm carriers, the infrared-transmitting disc and the infrared illuminator below are records only. The Eye's light
> is [the white light](../../electronics/parts.md#the-white-light).

This is a reference for the first Eye casing: the housing and star parts for dry fitting, the 940 nm carriers and how to
print and fit them, the casing's versions, the print plans, the camera checks and what is not yet verified. A new
housing is being designed, so the first housing's shape is a reference too: it records what was printed and checked,
and no size or shape of the new housing follows from it. The parts list is in [the mechanical parts list](parts.md)
and [the electrical parts list](../../electronics/parts.md). The wiring and the electrical review are in
[the wiring and electrical review](../../electronics/wiring-and-electrical-review.md). The bench camera start and the
assembly order are in [Connect the bench camera](../../guides/connect-the-bench-camera.md) and
[Assemble the Eye](assemble-the-eye.md).

**The ring of four 850 nm stars was this casing's design, and it is dropped.** The infrared illuminator that followed
it, forty 5 mm 940 nm LEDs in four aimed groups of ten on a 9 x 15 cm protoboard
([its page](../../electronics/ir-driver/README.md)), is dropped too, and neither is built or bought. This page keeps the
star ring's facts for the record, because the casing it describes (the face, the pockets, the clamp bars, the disc and
the lens ring) is real and was printed against. Where this page says "the ring", "the stars" or "the clamp bars", it
means that dropped design.

**Where the white light goes is not designed yet.** One ordinary white light is planned in the moving ball and a strong light on top of the body comes last; neither is built. Nothing on this page says how the light, its driver and its heat sit
in the Eye. The star pockets, clamp bars and backing plates below are not a mounting for it, and nothing here should
be read as one.

## Housing and star parts for dry fitting

The exploded view below describes the 850 nm star build, which is dropped; it is kept as a reference.

![The Eye pulled apart: disc and lens ring in front, face with its pockets and clamp bars, body, and the lid with the Pi](pictures/exploded.png)

**The 850 nm star ring is dropped; it was for unpowered fit checks only.** (The 850 nm 5 mm L-7113SF7BT LEDs
that [the electrical parts list](../../electronics/parts.md#the-850-nm-leds-for-the-illuminator) proposes for the illuminator
are a different part, not approved or bought, and this sentence is not about them.) The hold on the ring's power parts is in the
[electrical review](../../electronics/wiring-and-electrical-review.md#electrical-review-before-integration), and the held
parts are listed in [the electrical parts list](../../electronics/parts.md#the-held-850-nm-parts). On 2026-12-14 Louis chose
**design B, the black mirror**: a disc of infrared-transmitting black acrylic
over the whole face that hides the LEDs the way Arlo-class cameras do, while the lens, the PIR dome and the
thermal bay stay open through cut-outs. The casing prints and assembles without the disc, so the bench
prototype does not wait for the acrylic (his word, 2026-12-14). **Version 0.4 (2026-12-16) deleted the
baffle collar**: it vignetted the Wide camera's 120-degree view to about 54 degrees, and its bosses missed
the lens's true position (the lens sits 6.15 mm off the hole pattern, per the product brief drawing). In
its place a flush printed **lens ring** glues into a seat under the disc's hole, and a **22 mm clear
acrylic window** glues into the ring's front rebate, so the lens looks through glass-clear acrylic with
a recessed front. Check the view and seal on the bench. The full parts
list, glue included, is in [the mechanical parts list](parts.md).

**The dome (Louis, 2026-12-14): left for now, space held.** A clear dome cannot be printed, so no seat is
cut for a dome no page has sized. When one is bought, either a bezel ring on the face's four screws takes
a big dome, or a small lens-only dome seats on the flat ring around the collar; the IR ring stays outside
any dome either way, which is the whole reflection lesson.

**The disc (design B), not priced yet:** 3 mm infrared-transmitting black acrylic, one 116 mm disc cut
from `disc.dxf`. It is a bought sheet, laser-cut, never moulded. No South African shop is confirmed to
stock the IR grade: Stixo, the official Perspex distributor since November 2025 (Johannesburg and Cape
Town, sources special orders), has the enquiry drafted; Plastic World lists only clear and opal but cuts
to size by quote, so a clear disc proves the geometry meanwhile. Maxlaser's R177 3 mm black quarter sheet
(600 x 300, inc VAT) is ordinary black acrylic with no transmission figure on its page, so it may blind
the LEDs; at that price it is a cheap bench test, but the shop is closed 11 December to 4 January and
lists no cutting service. Until a shop confirms, record 0001 counts the IR disc as missing, and the
printed ASA dummy (`disc.stl`) checks fit only. Remove it for optical and radar tests.

**The radar's window.** Its window since v0.3 is the disc itself; whether the LD2410C reads through it is a bench
test in [the wiring doc](../../electronics/wiring-and-electrical-review.md#not-verified). If it fails, a cut-out in the disc over the recess is the
fallback, at a cost to the clean face.

**The audio layout.** The layout reserves room for the ReSpeaker 2-Mics Pi pHAT on the Pi, an 8 ohm 5 W speaker over
the bottom vents, a JST-PH lead and two quick-connect terminal blocks by the cable entry. Two
mic holes line up with the planned pHAT position. Measure the pHAT stack and speaker before drawing the cradle.
The audio parts and their wiring are in [the electrical parts list](../../electronics/parts.md#audio-still-to-buy-prices-read-2026-12-16).

**Not priced:** M2, M2.5 and M3 self-tapping screws, M3 machine screws and nuts (hardware store, or Riaan's
quote), the dome, the acrylic disc and its cutting, foam tape for under the disc.

## The 940 nm desk demo

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here. Print no carrier and fit no LED.

The wiring for the demo is in [the wiring doc](../../electronics/wiring-and-electrical-review.md#the-940-nm-desk-demo); the carriers and their print-and-fit steps follow here.

Use four [v0.5 carriers](led-carrier.scad) in place of the stars. Leave both clamp bars, backing plates
and their fasteners off. Each carrier has a shallow square base and a raised seat for one centred emitter. The
base ends 0.4 mm below the face rear so the PIR board and thermal plug can overlap it. See the
[rear view and section](drawings/led-carrier-drawing.png). All dimensions below are in mm.

1. **Measure before printing.** Sort the emitters as described below. The [PiShop kit listing](https://www.pishop.co.za/store/10pcs-5mm-940nm-ir-infrared-diode-emitterreceiver-led-kit)
   gives a nominal 5 mm lens but no dimensioned package drawing. Measure each barrel, flange diameter
   and thickness, lead spacing and height from the flange face that touches the seat to the dome tip.
   Set `led_h` to the tallest of the four (8.6 assumed). Check every flange is wider than the selected
   bore and at most 6 across. Stop for a revised seat if it falls outside that range. Measure pocket
   width, depth and floor-to-disc distance on the actual face. The model assumes 20.6, 3.8 and 3.0.
2. **Print one sample.** Choose `part = "fit"` in OpenSCAD, render and export STL. Use black PETG for
   this indoor trial, broad front flat on the bed as drawn, no supports. Start with the printer's PETG
   profile and a clean compatible bed. [Prusa's PETG guide](https://help.prusa3d.com/article/petg_2059)
   covers stringing and excessive bed adhesion. Both sources checked 2026-12-18.
3. **Test bare first.** Point the recessed arrow out from the camera along the pocket wire slot. The
   ribs nominally squeeze 0.15 per wall while the flats clear by 0.10. Check actual width across both
   flats and ribs. Seat by hand without shaving, rocking or bowing the face. Grip the raised seat's
   long sides to lift straight out. Check all four pockets, including retention after reinsertion.
   Adjust `carrier_fit` for the flats and `rib_proud` for grip, then repeat if tight or loose.
4. **Try the centred bore off the face.** Insert one emitter from the rear. Start with
   `led_hole_d = 4.9`. If tight, print a second sample with `led_hole_d = 5.0`. Adjust further
   as needed for a light push fit with the flange flat and no cracking or play. Never force
   the lens or pull on leads. Keep the successful setting for `part = "carrier"`. A good
   full-height sample can serve as the first of four.
5. **Fit one emitter per carrier.** The seat stands 2.2 above the rear at the assumed height. Leads emerge
   behind the flange. Allow for measured flange thickness, the straight length before bending, insulation and
   wire bend radius against the pocket, and keep them clear of screw paths. Orienting the anode and handling the
   leads are in [the wiring doc](../../electronics/wiring-and-electrical-review.md#the-940-nm-desk-demo).
6. **Check the stack before making the rest.** The tip should project at most 2.6 past the base
   front and clear the disc by at least 0.4. A centred 5 mm lens clears the 17 mm opening by 6 mm
   radially. Check this before fitting the
   disc. Dry-fit the camera and ribbon, PIR, thermal plug, body and populated lid. Confirm no pinching
   or pressure on any lead. Disconnect power and remove the lid and body. Free the cables,
   remove the PIR and thermal plug (their edges trap the bases), then lift out the camera before
   withdrawing carriers. Leave sealant off during trials. Check grip after reinsertion and repeat
   with all four finished carriers. Record measured
   gaps, nozzle, layer height, material and compensation. Repeat the sample after changing these or
   the geometry. Physical fit and optical transmission still need a bench check.

## The casing, version 0.1

Seven pieces from one OpenSCAD file, every size a named value with its source in the header. The ring: four
star pockets at 45, 135, 225 and 315 degrees on a 26 mm radius, each LED behind its own 45-degree cone
window. The baffle: there is no shared dome, which is what normally bounces IR into the lens; instead a
slip-in collar tube around the lens stands 6 mm proud, so no straight line runs from an LED window to the
glass. The thermal bay: a 26x20 mm opening above the lens, blanked by a friction plug reprinted when the
module is chosen. The PIR dome gets its own hole below, the radar needs none (mmWave is expected to see
through the plastic, not verified), the Pi rides on standoffs on the back lid with zip-tie slots for the
buck and driver, and the body has a teardrop cable hole and bottom vent slots that double as drains.

**The thermal camera's bay.** The casing's bay clears its 55-degree cone; its hole spacing is not on the page, so its bezel (a reprint
of the plug) is drawn when it is in hand. Thermal IR does not pass plastic or glass, so its opening stays
open, unlike the radar's window. The module itself is in [the electrical parts list](../../electronics/parts.md).

**Material: ASA**, since the Eye is headed outdoors (Prusa's page: UV resistant to 93 C), his Adventurer 5M
Pro is enclosed as ASA wants, and he has black ASA on the shelf. Air the room while it prints.

**Seeing it:** the turntable film `eye-turntable.mp4` spins the v0.3 drum and pulls it apart, black disc
included; `cutaway.png` shows the v0.2 parts in place inside; the interactive viewer at
https://claude.ai/artifact/E3n53ZdospKiaqpcpG1MUd still shows v0.2 until it is republished. The five
design concepts he chose from are `design-A.png` to `design-E.png`, each with its where-each-part-sits
view, drawn from `concepts-five.scad`.

Version 0.2 adds the last two boards, so the whole prototype now lives in the one drum: the PIR's board
lies flat against the back of the face on two M2 pilots with its dome through the front hole, and the
LD2410C radar sits in an open-backed recess to the right of the lens, held by a strip of foam or a dab of
glue, because mmWave is expected to pass through thin plastic where PIR never would (expected, proved on
the bench). `assembly-front.png` and `exploded.png` are drawn from the same model, so what they show is
what the files print.

**Version 0.3 is design B.** The face grows to 10 mm thick and gets a 3.2 mm recess holding the 116 mm
disc, flush, under four black M3 button heads whose loose laser-cut holes never stress the acrylic. The
LED cones open under the disc and vanish behind it. The radar's printed window is gone; the disc itself is
its window now. The body gets two mic holes by the pHAT's ends. `disc.dxf` is the cutting file, `disc.stl`
the printable ASA dummy that proves every hole before acrylic is ordered.

**Version 0.4 replaces the collar with the flush lens ring.** The collar's 16 mm bore vignetted the Wide
camera, so it is gone. The disc's lens hole grows to 25.8 mm, and a printed ring (25 mm across, 4 mm
thick) glues into a shallow seat cut below the recess floor, so its front face sits flush with the disc's.
The ring uses a 62-degree half-angle as a starting point for testing the 120-degree
diagonal view, and its front carries a rebate for the 22 mm clear window, which sits 0.2 mm under flush.
The ring also covers the disc's laser-cut inner edge, because light trapped inside an acrylic sheet leaves
at its cut edges (the Hikvision and Axis dome bulletins are the whole lesson: IR gets into the lens
wherever a seal or an edge lets it). The camera's bosses moved onto the lens's true axis in the same
change, so any face or fit piece printed before 16 December proves nothing. `window.dxf` is the window's
cutting file.

**Version 0.4.1 (the outside print review, 2026-12-16)** mirrors the lid's screw holes so they land on the
body's rear pilots after the lid's mounting flip, and lengthens the clamp bars' feet from 3.0 to 4.3 mm so
they press the LED stars instead of stopping 1.2 mm short. His picks the same day became v0.4.2 (the LED
ring moves out to 31 mm) and v0.4.3 (two vertical clamp bars, the PIR board upright).

**Version 0.4.4 (the second outside review and the bench, same day)** fixes four proven faults: the
50-degree star lens reached 0.6 mm into the disc, so the pockets sit 1 mm deeper (the floor is now derived
from that clearance, and the clamp feet reach 3.3); the ring's buried seat asked the printer to bridge
25.4 mm of flat roof, which shredded on the bench, so the seat is gone and the ring, now 3 mm tall, glues
flat on the recess floor with the disc's own hole as the jig (the 4 mm ring printed on 16 December is
scrap); the two mic holes bored into screw bosses and never reached the cavity, so they move to the boss
gaps at 0 and 180 degrees; and the star-turning instruction in [Assemble the Eye](assemble-the-eye.md) was corrected. The full dimensioned
drawing set, with the tolerance table, the 28-pair interference report and the printability table, is in
[drawings/drawings.md](drawings/drawings.md); Louis reviews it before anything else prints.

**Version 0.4.5 (the third outside review, same evening)** fixes what that review proved: the fit piece
grows to 73 x 107 so the thermal bay, the PIR hole and both PIR pilots are complete on the coupon instead
of cropped notches, the lid's zip-tie slot pairs move to x -5 and 21.8 so each pair actually straddles
its own board (the old pairs crossed empty space beside the buck and caught the buck's edge instead of
the driver), plate 3 below now says the face needs tree supports on the build plate (front down leaves
the recess floor 3.2 mm over the bed; the scar hides under the disc), and the caliper method in the
drawing notes now compares each printed size against its own CAD number, so the designed clearance is
never fed into the printer compensation.

**Version 0.4.6 (the fourth outside review, and the cooling, same evening)** fixes the two faults that
review proved in the model: the three bottom vent slots now cut 7 mm deep, because the curved wall
runs away from a straight cutter and the outer two slots only broke through by 0.19 mm; and the fit
piece reaches down to the lower PIR pilot at -52.5, so the coupon proves the whole PIR mounting, not
just the dome hole. It also builds in Louis's cooling picks: the casing stays fanless (fan noise sits
right next to the microphones, dust and weather hate vents, and a fan is one more thing that fails),
a 14 x 14 x 7 heatsink goes on the Pi's chip once the pHAT gap is measured, each star can take a
20 x 20 x 2 aluminium plate behind it (the model's `star_backing_t` value; set it and reprint only the
clamp bars, whose reach now follows the stack), and the rear lid is already the fan path: it is its
own printed part on four M3 x 12, so a later fan lid is a drop-in swap on the same screws, no other
piece changes. The thermal camera's bay sits at the top edge, 45 degrees from the nearest stars, and
the nearest pocket's edge passes about 1.4 mm of plastic from the bay's corner, so the bay is not far
from the heat, only out of its straight line,
and the full casing away from the Pi on the lid; its real isolation (an insulating sleeve in the bay)
is designed when the module is in hand. Air temperature logging is supplementary only.

**Version 0.4.7 (the fifth and sixth outside reviews, same evening)** is the collision and depth
round. The reviews proved the 3 mm backing plates wrong: the thermal plug's rear lip and the PIR
board both start 10 mm behind the front, a 3 mm plate's back reaches 10.8, and the interference run
confirmed the two overlaps (0.33 and 13.7 cubic millimetres). The plates become 20 x 20 x 2, which
the same run shows clearing both by 0.2 mm, with the clamp feet still pressing them by the intended
0.1; the plates now also appear in the model's assembly mock so the next review can see them. The
clamp screw pilots deepen from 5 to 6 mm, because an M3 x 8 leaves exactly 5 mm past the 3 mm bar
and was bottoming out with no clearance before it clamped. The documented depths now match the
model: the PIR pilots are 5 mm (not 6), and the Pi's standoff pilots are 7 mm usable. And the
thermal isolation is said honestly: the bay sits 45 degrees from the nearest stars with about
1.4 mm of plastic at the closest pass, which is separation from the straight light path, not from
heat; the insulating sleeve is still the real answer, designed when the module arrives.


## Print plans for the Adventurer 5M Pro

Its own page (read 2026-12-14): 220 x 220 x 220 mm build volume, enclosed with HEPA and carbon
filtration, bed to 100 C, nozzle to 280 C, PEI flex plate, and its filament list names ASA and PETG.
Every piece is under 120 mm across, so everything fits with room. One honest note: Prusa's ASA page asks
for a 105 C bed and this bed stops at 100, so print ASA with the door and lid closed, a brim, and watch
the first corners for lifting; FIL X's own page would not load, so take nozzle and bed from the spool
label (ASA commonly runs about 240 to 260 at the nozzle). Times are estimates, not measured.

| Plate | Pieces | Lies on | Supports | Layer | Walls | Infill | About |
|---|---|---|---|---|---|---|---|
| 1, first | fit piece, rimtest, ring, plug, 2 clamp bars, disc dummy | all flat (ring back face down, plug rear flange down, rimtest a flat rim arc since v0.5.0) | none | 0.2 | 3 | 15-20% | ~3.5 h; one plate holds every part the six fit checks below need, so nothing the checks ask for waits on a later plate (the seventh review caught the old loop) |
| 2 | face + rim ring | both flat, no supports | none | 0.2 | 4 | 25% | ~5 h; since v0.5.0 the face prints as two pieces: the recess-floor-up slice lies with its whole front on the bed, and the thin rim ring prints beside it and glues on with the Pro Glue. Seven one-piece attempts died where the recess floor crossed the support field; the split deletes that feature (his card pick, 2026-12-17) |
| 3 | body | front rim down | none | 0.2 | 3 | 15% | ~5 h; brim against warp |
| 4 | lid | outside down | none | 0.2 | 3 | 20% | ~2 h |

All in his black ASA (outdoor future, enclosed printer, air the room). Plates 2 to 4 wait for plate
1's answers.

For the dropped 940 nm build, print the [carrier sample](#the-940-nm-desk-demo) first. Omit both bars
and skip checks 1 and 3 below, which need the stars. Run the shared camera, aperture,
plug, PIR and rim checks before printing a full face.

**For the dropped 850 nm build the plan was to print plate 1 first, whole** (about 3.5 hours; its heart is `fit.stl`, 73 x 107 x 9 mm). The
coupon carries the whole right clamp bar's bosses, both right pockets and the camera bosses; since
v0.4.4 its whole underside is one flat plane, so nothing on it bridges; and since v0.4.5 it holds
the thermal bay as a complete closed rectangle and the PIR hole as a complete circle, so the plug
and the dome are proved against real walls, not open notches. The ring, plug, clamp bars, rimtest
and disc dummy print beside it, so every check below has its parts in one print. Then tell back:

1. Does a star board drop into a pocket and sit flat, and how loose?
2. Do the camera's holes land on the four bosses, and does an M2 screw bite?
3. Does a clamp bar (printed on the same plate) screw onto its three bosses, and do its feet press
   a star down firmly without bending it? Turn the star holes-under-the-bar first.
4. Does the camera's lens barrel pass the centre bore freely, and does the new 3 mm ring drop through
   the disc dummy's hole and sit flat on the floor around the bore?
5. Does the PIR dome click through its hole?
6. Stand the `rimtest` coupon (since v0.5.0 a 30 mm arc of the separate rim ring) beside a 3 mm
   offcut on a flat surface: the arc must stand 0.2 mm proud of the offcut, since the rim is 3.2
   tall for a 3 mm disc that sits just under flush. Flush or lower means the ring printed short.
   The radial fit (`disc_gap`) is proved on the glued face, where the disc must slide in and out
   without force.

Each answer moves one named value (`pocket_gap`, the hole pattern readings, `clamp_reach`, `disc_gap`),
then the full face, body, lid and disc dummy print.

## Camera checks

Use the current housing model’s `fit` and `ring` parts and the
[dimensioned camera section](drawings/drawings.md#camera-section), which was drawn from the NoIR Wide, a module that broke and is
not used. The Eye takes the standard Camera Module 3, whose drawing this page does not use yet. Check the actual standard
module against the printed coupon. Measure from the PCB mounting face to both the holder front
and the barrel tip at near and far focus. Record the printed boss height, square relief depth and
width, guide bore and flare. Check all four bosses touch without screw force. The holder must
clear the shoulder, the barrel must move freely and the ribbon must latch and bend clear of
the PIR, fasteners and LED wires. Check again with the body and lid in place. Stop and revise
the coupon if a screw would have to draw the board down or anything touches the moving lens.

Lock the camera position facing a detailed daylight target with markers near all four corners.
Use the full active sensor with no crop, digital zoom or stabilisation. Keep exposure and focus
fixed for each comparison. Capture bare, then with the coupon and ring dry-fitted, then with
the actual clear window and acrylic disc. Keep the opaque printed dummy out. Compare all four
edges and corners for clipping, shading and lost detail. Repeat at near and far focus, then
repeat after final mounting and curing. A missing acrylic part leaves that comparison pending.


## Not verified

- The camera's 21 x 12.5 mm hole pattern, the Pi Zero's 58 x 23 mm pattern, the PIR's 23 mm dome and
  32 x 24 board with holes 29 mm apart, and the radar's 22 x 16 board are readings, not maker drawings
  read today; the fit piece proves the first four, and the radar's recess is generous on purpose.
- The camera stack, optical centre, usable aperture and field coverage await the [camera checks](#camera-checks).
- The star's solder pad extents are an undimensioned part of its drawing, so "the feet press bare
  board" is a reading until the bench sees a star under its bar (fit check 3).
- No South African shop is confirmed for IR-transmitting black acrylic (Stixo asked), Perspex 962's
  850 nm transmission is unconfirmed, and ordinary black acrylic (Maxlaser, Laser Supplies "MI") shows no
  transmission figures at all, so it may block the LEDs entirely.
- The ReSpeaker pHAT's mounting holes are taken as the Pi's 58 x 23 pattern (its wiki gives no drawing),
  its stack height on the header is not read, and the speaker's size waits on Louis's caliper.
- Whether the Flashforge sheet means ASA on the stock 0.4 nozzle: its filament list groups ASA without
  naming a nozzle. The slicer's own Flashforge ASA profile is the tie-breaker.

Communica's prices and delivery, the adapter's polarity, the LD2410C through the disc and speech reaching the mics are in [the wiring and electrical review](../../electronics/wiring-and-electrical-review.md#not-verified).

Sources: the .scad header; PiShop's 940 nm kit listing; Raspberry Pi camera documentation
(https://www.raspberrypi.com/documentation/accessories/camera.html); Prusa ASA page
(https://help.prusa3d.com/en/article/asa_1809); Prusa PETG guide (https://help.prusa3d.com/article/petg_2059).

---
[Docs index](../../../../docs/README.md) · Related: [the infrared illuminator, not used](../../electronics/ir-driver/README.md), [mechanical parts](parts.md), [electrical parts](../../electronics/parts.md), [wiring and electrical review](../../electronics/wiring-and-electrical-review.md), [the guides](../../guides/README.md), [the drawings](drawings/drawings.md)
