# Nagwag Eye v0.4.4: the engineering drawing set

Drawn 2026-12-16 from `nagwag-eye-proto.scad` (every number on a sheet is read out of the model's
named values, never retyped by hand), after the second outside review. Louis reviews this set before
any further print.

The sheets:

1. [Front elevation](sheet-1-front.png): every opening the visitor-side shows, with positions.
2. [Rear elevation](sheet-2-rear.png): pockets, bosses, pilots, clamp positions.
3. [Section A-A](sheet-3-section-aa.png), the vertical plane through the lens: camera stack, ring,
   disc, window, PIR and the thermal plug.
4. [Section B-B](sheet-4-section-bb.png), the 45-degree diagonal: LED seating, dome-to-disc
   clearance, clamp engagement, with a magnified detail of the 0.4 clearance.
5. [Side elevation](sheet-5-side.png): the assembled stack and the wall's openings.
6. [Exploded assembly](sheet-6-exploded.png): how every component fits together.

## The tolerance table

Every mating pair, its designed clearance, and what it is for. A printed hole comes out undersized
(Hubs' design guide), so the bench measures the printed piece against the "designed" column and the
difference goes into the slicer's X-Y hole compensation (OrcaSlicer's precision settings), never into
these numbers.

| Mating pair | Sizes | Designed clearance | Kind |
|---|---|---|---|
| Thermal plug in its bay | 25.5 x 19.5 in 26.4 x 20.4 | 0.45 a side | slides in, lead-in 0.8, held by a silicone dab |
| Acrylic disc in its recess | 116 in 116.6, 3 thick in 3.2 | 0.3 a side, 0.2 under flush | drop-in, held by 4 screws |
| Lens ring in the disc's hole | ring 25 in hole 25.8 | 0.4 a side | glued to the floor, disc is the jig |
| Clear window in the ring's rebate | 22 in 22.8, 2 thick in 2.2 | 0.4 a side, 0.2 under flush | glued, neutral-cure silicone |
| Lens barrel in its bore | 6.95 in 7.35 | 0.2 a side | free pass |
| Lens holder in its pocket | 10.8 in 11.4 | 0.3 a side | drop-in |
| LED star in its pocket | 20 in 20.6 | 0.3 a side | drop-in, clamped |
| Camera board over its bosses | holes 21 x 12.5, M2 pilots 1.7 | screw-set | 4x M2 x 6, 6 mm pilots |
| Star dome to the disc's rear | tip at 3.6, disc rear at 3.2 | 0.4 axial | v0.4.4 fix of finding 1 |
| Clamp foot onto the star | reach 3.3, board rear at 7.8 below 11 | 0.1 preload | intended contact |
| Lid lip in the body | shell - 2 x wall - 0.3 a side | 0.3 a side | drop-in |
| PIR dome in its hole | 23 in 23.4 | 0.2 a side | free pass |

Screw engagement: M2 pilots 1.7 x 6 (camera) and 1.7 x 5 (PIR), M2.5 pilots 2.05 x 7 usable (Pi; the
cut runs 7.2 but its last 0.2 is above the standoff top), M3 pilots 2.5 x 6 (clamps: an M3 x 8 leaves
5 mm past the 3 mm bar, so the old 5 mm pilot bottomed the screw with no clearance; 1 mm spare now),
2.5 x 14 (face and lid into the body's bosses).

## The interference report

28 pairwise checks, each the boolean intersection of two placed parts exported and measured
(2026-12-16, after the v0.4.4 fixes): 27 empty, and one intended overlap, the clamp feet pressing
the four stars, 12.8 mm3 in total, which is the 0.1 preload. The checks include the pairs the old
matrix lacked: disc against the LED domes, the camera, the stars and the ring. The probe file is the
model itself included with the parts placed as assembled, so it cannot drift from the STLs.

The backing plates (v0.4.7, 2026-12-16) add five pairs, run with `star_backing_t = 2`: plates
against the thermal plug, the PIR board, the face and the body are all empty, and plates against
the clamp feet show the intended 12.8 mm3 press (the 0.1 preload moves from the stars to the
plates when they are fitted, since the clamp reach follows the stack). The same five pairs run at
3 mm prove the fifth review's finding: 0.33 mm3 into the plug's rear lip and 13.7 mm3 into the PIR
board, which is why the plates are 2 mm and the reserve is never 3.

## Printability

| Piece | Lies on the bed | Unsupported geometry | Supports |
|---|---|---|---|
| fit piece | recess floor down, flat | the underside is one plane since v0.4.4; the 45-degree cone walls are at the edge of what ASA prints clean (Polymaker: ASA curls at 45 degrees, and the 16 Dec bench saw it) | tree or grid, build plate only, so the slicer holds the cone walls; scars land inside the cones, harmless on a coupon |
| face | front (recess floor) flat on the bed | none: v0.5.0 splits the rim off, so the whole front is one plane; the cones narrow upward at 45 degrees and open into their pockets, no ceiling | none |
| rim | front down (its bed chamfer at the plate) | none: a flat Ø116.6 to Ø120 ring, 3.2 tall, glued onto the face's front with CA | none |
| body | front rim down | cable teardrop self-supports; vents are vertical | none |
| lid | flat side down | none | none |
| ring | back (narrow) down | cone widens upward, 45-degree chamfers | none |
| clamp bar x2 | bar face down, feet up | none | none |
| plug | rear flange down | none: the body stands on the flange, the lead-in chamfer is at the top; front down would hang the flange 2 mm over air (eighth review) | none |
| disc dummy | flat | none | none |

What still lives only on the bench: the plug and ring bound on the 16 Dec print even with 0.45 and
0.2 a side, so the printer is cutting tight. Calibrate against the CAD numbers, never part against
part, or the designed clearance gets fed into the printer as if it were an error. With calipers,
compare each printed size with its own drawing number: the bay opening against 26.4 wide and 20.4
tall, the plug against 25.5 by 19.5, the PIR hole against 23.4. Measure width and height separately,
because the two axes can err differently. Treat the compensation as a per-edge offset and start with
HALF of each total shortfall: a bay that measures 26.2 against 26.4 is 0.2 under in total, so start
with +0.10 in Orca's X-Y hole compensation; a plug that measures 25.7 against 25.5 gets -0.10 in X-Y
contour compensation (both under Quality, Precision). One honest note: Orca's own precision page
only says a hole will "expand or contract in the XY plane by the configured value" and does not say
whether that value is per edge or per diameter, so prove it once: enter the half value, reprint only
the coupon, and if the hole grew by only half of what it needed, double the entry. Entering the full
shortfall first risks doubling the correction. A perfect printer measures zero on both and gets no
correction. Re-measure on the next fit piece before trusting the corrected sizes. The plug is not held
by friction: after compensation it slides in and a dab of neutral-cure silicone on one long edge holds
and seals it, cut free later.

## The LED carrier

`led-carrier-drawing.png` is the 940 nm desk-demo carrier from `led-carrier.scad`: a rear view with the
20.4 body in the 20.6 pocket, the two 4.9 holes on an 8.0 pitch, the ribs, the rear groove and the polarity
notch, and a section in the pocket showing the 6.0 thickness against the pocket floor at 6.2, the rear narrowed to a
Ø19 cylinder past the pocket mouth (the PIR board and the plug's lip start there), and the dome's 2.6 of
room. The carrier's one caliper value is the LED's height, flange underside to dome tip (`led_h`,
drawn at the typical 8.6); the fit coupon proves the 4.9 hole against a 5.0 fallback before the four
carriers print.
