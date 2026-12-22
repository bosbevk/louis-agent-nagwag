# The Nagwag Eye prototype: the casing's mechanical parts, screws and glue

![The mechanical parts list at a glance: the printer and filament, cooling, screws, glue and the cut acrylic](diagrams/parts-overview.svg)

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here. Every infrared part on
> this page (the 850 nm stars' aluminium plates, the clamp-bar screws and the infrared-transmitting disc) is a record
> only. The Eye's light is [the white light](../../electronics/parts.md#the-white-light).

This is a reference: the parts that go into or onto the first printed casing (version 0.4.3), which holds the
camera, a black acrylic disc, the PIR, the radar, a bay for the thermal camera, and the Pi with its audio on the lid.
That casing was drawn for a ring of four 850 nm LED stars. A new housing is being designed, so the first housing's
shape is a reference too: it records what was drawn and, where a section says so, tried on the bench, and no size or shape of the new housing follows
from it. The page lists the first casing's mechanical parts: the printer and filament Louis already has, the passive
cooling, the screws, the glue and the cut acrylic, with each price read on the shop's own page on the date beside it.
Nothing here is ordered; Louis buys, and this page is not a list to buy the new housing from.

**The electrical parts are on their own page.** The Pi, the standard Camera Module 3, the white light, the sensors and
the audio are in [the electrical parts list](../../electronics/parts.md). The 850 nm stars, their driver and supply, and
[the infrared illuminator](../../electronics/ir-driver/README.md), are marked there as not used.

**How the white light mounts is not designed yet.** The cooling and screw rows below were worked out for the star
ring: the 20 x 20 x 2 aluminium plates sat behind the stars and the two clamp bars took six of the M3 x 8 screws. The
Eye has no stars. One ordinary white light is planned in the moving ball and a strong light on top of the body comes
last; neither is built, and where the LEDs, their driver and the heat they give off sit in the new housing hasn't been
designed. Don't buy plates or extra screws for it.

## Already his (the printer and filament)

- Flashforge Adventurer 5M Pro, 1 kg black ASA, 1 kg black PETG

## Cooling (passive, Louis's pick 2026-12-16; prices read 2026-12-16)

| Part and why | Shop | Qty | Price inc VAT | Stock words today | Link |
|---|---|---|---|---|---|
| Raspberry Pi CPU heatsink 14 x 14 x 7, self-adhesive (the Pi Zero 2's chip; its own spec list names the Zero) | PiShop | 1 (R5.90, take 2 was the plan) | R5.90 each | "2136 In Stock" | https://www.pishop.co.za/store/raspberry-pi-cpu-heatsink-7mm |
| Not used (the star ring is dropped): aluminium flat bar 20 x 2 mm, one short length, hacksaw it into four 20 x 20 x 2 plates (heat spreading behind each star) | Local hardware store | 1 bar | not read online | walk in | see note |

The plates and the RS rows below belonged to the star ring, which is not used, so the RS prices stay only as a record.
RS South Africa is a shop Nagwag may buy from, for a part that ships from South Africa
([decision record 0001](../../../../docs/adr/0001-three-standing-rules.md), amended on 21 December 2026).

Two honest notes. First, the heatsink: measure from the TOP OF THE PROCESSOR PACKAGE to the lowest
thing under the stacked ReSpeaker pHAT before buying it. The 8.5 mm header gap is a reading, not a
fact, and the processor's own height and the adhesive pad come off that gap too, so the 7 mm sink
plus the package is probably a squeeze or worse; if the measured room is under about 8 mm, a
shorter sink (or none, the Zero 2 throttles itself safely) is the answer. Second, the flat bar: no Malmesbury shelf price
is online; RS sells a 1 m bar (136-8738, "In Stock") at R2,191.99 inc VAT, which is silly money for
this, so the plan was to buy the bar at the hardware store with the screws. The plates are 2 mm, not 3: a 3 mm
plate's back reaches the thermal plug's rear lip and the PIR board, both at 10 mm, by 0.8 mm, while
a 2 mm plate stops 0.2 mm short of them (proved in the model's interference run, 2026-12-16). If
the store only has 20 x 3 bar, file or grind the four small plates down. ILS makes a finned
heatsink for exactly our PowerStar (RS 780-5893, R292.64 inc VAT each, "In Stock" 27) but it is
50 dia x 20 tall and cannot fit inside the face's pockets, so it is named here only so nobody
orders it. What a powered design needs (a verified metal heatsink, thermal interface material and protective
controls) is in [the electrical review](../../electronics/wiring-and-electrical-review.md#electrical-review-before-integration).
For the electronics engineer: the thermal assumptions here (the heatsink room and the 2 mm plates) are the
casing's, and neither is a substitute for the case-temperature check in that review.

## Screws (24 with clamp bars, 18 without)

All drive into printed pilot holes. The design calls for self-tapping screws for plastic; a plain
machine screw of the same size also cuts its own thread in ASA at these pilot sizes, which is our
judgement, not a page's.

| Size | Qty | Holds | Pilot in the print |
|---|---|---|---|
| M2 x 6 | 4 | camera board to its bosses | 1.7 mm |
| M2 x 6 | 2 | PIR board, upright, to the face | 1.7 mm |
| M2.5 x 8 | 4 | Pi Zero to the lid standoffs | 2.05 mm |
| M3 x 8 | 6 | the two clamp bars, three each (not used: the star ring is dropped) | 2.5 mm |
| M3 x 12 | 4 | lid to the body's rear pilots | 2.5 mm |
| M3 x 16, black button head | 4 | face and disc to the body, the visible four | 2.5 mm |

Where (read 2026-12-16): PiShop sells loose machine screws including VAT but not these exact sizes
or any self-tapper: M2.5x6 R0.90 (https://www.pishop.co.za/store/machine-screw-cheese-head-slot-m25x6-stst-304),
M3x16 R0.81 (https://www.pishop.co.za/store/machine-screw-cheese-head-slot-m3x16), M3x10 R0.82,
M2.5x16 R0.70, M2x4 R0.70. Communica showed an M3x8 countersunk at R1.01 excluding VAT and no M2 or
M2.5. So the plan was a hardware store in Malmesbury (a mixed box of small self-tappers
covers all of this for well under R100, our estimate, no page read), with PiShop's loose machine
screws the mail-order fallback. The Pi kit's acrylic case may include M2.5 screws: not verified,
look in the box first.

## Glue (which, and where)

| Joint | Glue | Why |
|---|---|---|
| Rim ring onto the face's front (ASA to ASA, v0.5.0) | Superglue (the Pro Glue), a continuous bead on the 632 mm2 ring face | Prusa's tensile table puts CA strongest on ASA; never acetone on or near the acrylic disc, acetone crazes acrylic (eplastics chemical chart). Align with a masking-tape collar around the edge |
| Lens ring onto the recess floor (ASA to ASA) | Superglue in a continuous bead all round | Prusa's gluing guide: ASA welds with acetone; CA is the strongest off-the-shelf on ASA. A full bead, not dots: a gap is a light path under the ring. Remove acrylic and electronics first. Let the adhesive cure fully and fumes clear before fitting the window |
| 22 mm clear window into the ring | Clear NEUTRAL-CURE silicone, a thin ring | Superglue vapour frosts a window white (Permabond on CA blooming); acetoxy silicone's acetic acid corrodes electronics (Intertronics), so neutral cure only |
| Disc edge and the casing's seams, later outdoor seal | The same neutral-cure silicone | One tube covers both jobs |

The first casing's plan was to buy: **Soudal Silirub No.5 Clear 300 ml, BUCO, R117.51** (page says "Neutral cure formula"; VAT
not stated, taken as including; read 2026-12-16):
https://www.buco.co.za/products/soudal-silirub-no-5-clear-300ml
Superglue: **Checkers Pro Glue instant super glue 5 g, his link, fine for the ring only**:
https://www.checkers.co.za/product/pro-glue-instant-super-glue-5g-10274189EA
Checkers had no silicone confirmed neutral-cure on 2026-12-16; Bostik Home Silicone Clear is acetoxy
by Bostik's own page ("a clear, one-part acetoxy silicone") and is not used near the boards.

## Cut acrylic (two pieces, from the DXF files beside this list; the first housing only)

| Piece | File | Size | Sheet |
|---|---|---|---|
| The black-mirror disc | `disc.dxf` | 116 dia from 3 mm sheet, 8 contours | Not used: IR-transmitting black acrylic, for the dropped infrared ring; buy none. The first housing's plan was a printed ASA dummy and a clear disc to prove the geometry, not confirmed as done |
| The lens window | `window.dxf` | 22 dia from 2 mm clear sheet | Ordinary clear acrylic (cast or extruded both fine here) |

Cutting, near Malmesbury (read 2026-12-16): CK Signs Design and Laser, Rozenburg Farm, laser-cuts
perspex with no minimum order, WhatsApp 062 177 8936, info@cksigns.co.za, https://cksigns.co.za
(sheet supply and price are not on the site, ask); fallback Swartland CNC, 1a Belofte Land, router
cuts acrylic, 079 244 5812, quotes@swartlandcnc.co.za; else Stixo Cape Town (Perspex distributor,
capetown@stixo.co.za). Not priced: the sheet and the cutting, quote first.


## Not priced or not verified

- The acrylic sheet and its cutting; the hardware-store screws.
- Foam for the radar: an oddment, not priced.

The electrical items not priced or not verified (delivery, hookup wire, the adapter's polarity) are in [the electrical parts list](../../electronics/parts.md#not-priced-or-not-verified).

---
[Docs index](../../../../docs/README.md) · Related: [the infrared illuminator, not used](../../electronics/ir-driver/README.md), [electrical parts](../../electronics/parts.md), [the casing and its checks](ir-ring-kit-and-assembly.md), [the guides](../../guides/README.md)
