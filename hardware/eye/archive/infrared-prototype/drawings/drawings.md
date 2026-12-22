# Nagwag Eye engineering drawings

![The Eye drawings at a glance: the camera section, the six sheets and the 940 nm carrier drawing, not used](../diagrams/drawings-overview.svg)

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here. The star pockets, clamp bars, backing plates and the 940 nm carrier on these sheets are records only.

This is a reference: the dimensioned drawings of the first Eye casing, with their tolerances and checks. A new housing is being designed, so the first housing's shape is a reference too: no size or shape of the new housing follows from these sheets. The casing, its print plans and its fit checks are in [the casing doc](../ir-ring-kit-and-assembly.md).

## Camera section

Use the [v0.5.1 section](camera-section.svg) for all camera dimensions. It supersedes the
camera details in sheets 1 to 6. Reprint both the fit coupon and ring from
[the housing model](../nagwag-eye-proto.scad). Select `part = "camera_check"` and render to
check the default clearances and export both pieces together, narrow end of the ring down.
The flare slopes at 45° and widens towards the bed. The holder relief opens towards the rear
without a bridge. Inspect the first layer for excess material at the exit and throat.

The [board drawing, page 4](https://pip-assets.raspberrypi.com/categories/786-raspberry-pi-camera-module-3/documents/RP-008151-DS-1-camera-module-3-product-brief.pdf#page=4)
places the optical axis 14.4 mm from the lower edge. The 23.862 mm board therefore centres
at y −2.469 mm while the mounting holes centre at y −6.15 mm. The
[NoIR Wide assembly drawing](https://pip-assets.raspberrypi.com/categories/1207-design-files/documents/RP-009994-DS-1-camera-module-3-sensor-assembly-noir-widefov-datasheet.pdf)
(the broken module, not used; the standard Camera Module 3 the Eye now takes has a drawing of its own that these sheets do not use yet)
gives 7.08 ±0.20 mm at infinity and 7.15 ±0.20 mm at 10 cm. Subtracting the 4.07 ±0.15 mm
holder leaves nominal projections of 3.01 and 3.08 mm. With an estimated infinity tip at
z 3.7 the holder starts at z 6.71. The new shoulder at z 6.2 leaves 0.51 mm nominal,
or 0.16 mm after allowing 0.35 mm for the two component tolerances. Mounting height and
printer errors still need measuring. The support below the holder is schematic. With the
PCB fixed, focusing can move the tip. Check both ends of its travel.

For the 120 ±3° diagonal field, the model uses a 61.5° half-angle, an assumed apex 1.53 mm
behind the estimated tip and 0.2 mm further axial allowance. It adds 0.9 mm for combined
decentring and 0.2 mm for radial print error. These are design allowances. Measure the
combined offsets, including ring placement, before trusting them. For a plane at z, the
required radius in mm is `(5.43 − z) × tan(61.5°) + 1.1` in the region ahead of the lens.

| Plane | Required radius | Available radius |
|---|---:|---:|
| Guide at z 3.9 | 3.92 | 4.80 |
| Face exit at z 3.2 | 5.21 | 5.50 |
| Ring throat at z 3.2 | 5.21 | 6.00 |
| Window seat at z 2.4 | 6.68 | 7.50 |
| Window front at z 0.4 | 10.36 | 11.00 before window shift |
| Front rim at z 0.2 | 10.73 | 11.40 |

The ring flares at 62°. A 22 mm window can shift 0.4 mm in its rebate. Keep adhesive
outside the central 18 mm at the seat and off the front face. The model checks straight
rays and ignores refraction. The true entrance pupil, ribbon routing and optical performance
need the [mounted camera comparison](../ir-ring-kit-and-assembly.md#camera-checks).

## Earlier v0.4.4 sheets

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
| Lens ring in the disc's hole | ring 25 in hole 25.8 | 0.4 a side | dry-align, remove disc before gluing |
| Clear window in the ring's rebate | 22 in 22.8, 2 thick in 2.2 | 0.4 a side, 0.2 under flush | glued, neutral-cure silicone |
| Lens barrel in its bore | 6.95 in 9.6 | 1.325 a side | free pass |
| Lens holder in its pocket | 10.8 in 13.4 | 1.3 a side | drop-in |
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

These historical fit checks cover geometry only. Keep the stars unpowered for fit checks.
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

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

The [v0.5 drawing](led-carrier-drawing.png) shows the single centred 940 nm emitter from
[the carrier model](../led-carrier.scad). Read the rear view with the arrow pointing out from
the camera. The 20.4 mm base fits a 20.6 mm pocket with two ribs per side. Only the 16 × 8 mm
seat rises above the face. A centred 5 mm lens leaves 6 mm radial clearance at the 17 mm opening. The section shows the nominal 0.4 mm gap to the disc for an 8.6 mm LED.
The package and leads are schematic. Follow the [sample checks](../ir-ring-kit-and-assembly.md#the-940-nm-desk-demo)
before printing the set.

---
[Docs index](../../../../../docs/README.md) · Related: [the first casing, a reference](../ir-ring-kit-and-assembly.md), [mechanical parts](../parts.md)
