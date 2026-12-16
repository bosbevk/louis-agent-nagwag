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
| Thermal plug in its bay | 25.5 x 19.5 in 26.4 x 20.4 | 0.45 a side | friction, lead-in 0.8 |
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

Screw engagement: M2 pilots 1.7 x 6 (camera, PIR), M2.5 pilots 2.05 x 7.2 (Pi), M3 pilots 2.5 x 5
(clamps), 2.5 x 14 (face and lid into the body's bosses).

## The interference report

28 pairwise checks, each the boolean intersection of two placed parts exported and measured
(2026-12-16, after the v0.4.4 fixes): 27 empty, and one intended overlap, the clamp feet pressing
the four stars, 12.8 mm3 in total, which is the 0.1 preload. The checks include the pairs the old
matrix lacked: disc against the LED domes, the camera, the stars and the ring. The probe file is the
model itself included with the parts placed as assembled, so it cannot drift from the STLs.

## Printability

| Piece | Lies on the bed | Unsupported geometry | Supports |
|---|---|---|---|
| fit piece | recess floor down, flat | none: the underside is one plane since v0.4.4 (the buried seat that shredded on 16 Dec is gone) | none |
| face | front down | the 3.2 disc recess floats on the thin rim | tree, build plate only; scar hides under the disc |
| body | front rim down | cable teardrop self-supports; vents are vertical | none |
| lid | flat side down | none | none |
| ring | back (narrow) down | cone widens upward, 45-degree chamfers | none |
| clamp bar x2 | bar face down, feet up | none | none |
| plug | front down | lead-in chamfer at the bed | none |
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
correction. Re-measure on the next fit piece before trusting any friction fit.
