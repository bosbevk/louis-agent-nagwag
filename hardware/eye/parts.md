# The Nagwag Eye prototype: every part, screws and glue included

The build in one sentence: the Eye's printed casing (version 0.4.3) holds the camera, four 850 nm LED
stars behind a black acrylic disc, the PIR, the radar, a bay for the thermal camera, and the Pi with
its audio on the lid. This list is everything that goes into or onto the casing: what Louis already
has, and what is still to buy, with each price read on the shop's own page on the date beside it.
Nothing here is ordered; Louis buys.

**Hold the 850 nm power parts.** This is a mechanical inventory. Keep the stars, LDD and integrated
assembly unpowered pending the [electrical review](ir-ring-kit-and-assembly.md#electrical-review-before-integration).

## Already his (PiShop order and Takealot, 2026-12-14)

- Pi Zero 2 WH with the acrylic kit and 64 GB card
- Camera Module 3 NoIR Wide, with the 200 mm 22-pin cable
- HC-SR501 PIR, LD2410C radar
- Two 940 nm 5 mm LED kits (eight emitters for the [desk demo](ir-ring-kit-and-assembly.md#the-940-nm-desk-demo), two spare),
  2N2222 x10, 330R/1k/10k resistors, breadboard, jumpers
- Check the desk resistors before use. Two 330 Ω ±5%, 0.5 W parts suffice if the isolated
  test resistor R3 becomes R1 after testing. Allow three to keep R3 separate.
- Flashforge Adventurer 5M Pro, 1 kg black ASA, 1 kg black PETG

## Electronics still to buy (prices read 2026-12-14)

RS shows prices excluding VAT with the including price beside; PiShop says "Inc VAT"; Communica's
feed shows no VAT words, so those are taken as excluding and multiplied by 1.15.

| Part and why | Shop | Qty | Price inc VAT | Stock words then | Link |
|---|---|---|---|---|---|
| OSLON Black 1 PowerStar 850 nm star, 20x20 board (the ring) | RS 188-0393 | 4 | R171.59 each, R686.36 | "In Stock", 109 | https://za.rs-online.com/web/p/ir-leds/1880393 |
| Mean Well LDD-300L driver, 300 mA, PWM dim pin | RS 149-581 | 1 | R97.13 | "In Stock", 89 | https://za.rs-online.com/web/p/led-drivers/0149581 |
| 5 V 2.5 A buck converter, 6.5-27 V in (Pi from the 12 V) | PiShop | 1 | R153.51 | 9 in stock | https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input |
| 12 V 2.55 A plug pack, 5.5x2.1 plug (standalone 940 nm harness, candidate only for 850 nm) | Communica | 1 | R166.75 (taken) | not read | https://www.communica.co.za/products/psu-swm-12v-2-55a-smf |
| Inline DC socket 2.1 mm with lead | Communica | 1 | R7.36 (taken) | not read | https://www.communica.co.za/products/mj077-lead |

## Audio still to buy (prices read 2026-12-16)

His order screenshot (2026-12-16) shows none of the audio made it into the PiShop order, so the four
audio parts move here from "already his".

| Part and why | Shop | Qty | Price inc VAT | Stock words today | Link |
|---|---|---|---|---|---|
| ReSpeaker 2-Mics Pi pHAT (the two microphones, stacks on the Pi Zero) | PiShop | 1 | R357.90 | "5 In Stock" | https://www.pishop.co.za/store/respeaker-2-mics-pi-phat_0 |
| 8 ohm 5 W speaker set, 100 x 45 x 21 | PiShop | 1 | R79.90 | "7 In Stock" | https://www.pishop.co.za/store/8%CF%89-5w-speaker |
| JST-PH 2-pin jumper cable, 200 mm (speaker into the pHAT's JST socket) | PiShop | 1 | R10.90 | not shown | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=JST |
| 2-pin plug-in screw terminal blocks, 5.08 mm (pack of 5; the two quick-connects) | PiShop | 1 pack | R11.39 | not shown | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=terminal+block |

**Audio still to buy: about R460 including VAT.** Not verified: the speaker's page says it suits a
"4PIN speaker header" on Waveshare boards and does not name its connector, and the pHAT's socket is
JST-PH; the JST lead covers that only if the speaker's wires can be joined to it with the terminal
blocks, which is our judgement, not a page's. RS also lists the pHAT (174-3272, R274.76 inc VAT) but
on back order to late January 2027, named so nobody waits on it.

**Electronics still to buy: about R1,111 including VAT**, delivery not included (PiShop shows it in
the cart; RS and Communica not read). The thermal camera (Waveshare MLX90640, R1,499.90 at PiShop,
read 2026-12-14) comes next month on his word and is not in the total.

## Cooling (passive, Louis's pick 2026-12-16; prices read 2026-12-16)

| Part and why | Shop | Qty | Price inc VAT | Stock words today | Link |
|---|---|---|---|---|---|
| Raspberry Pi CPU heatsink 14 x 14 x 7, self-adhesive (the Pi Zero 2's chip; its own spec list names the Zero) | PiShop | 1 (R5.90, take 2) | R5.90 each | "2136 In Stock" | https://www.pishop.co.za/store/raspberry-pi-cpu-heatsink-7mm |
| Aluminium flat bar 20 x 2 mm, one short length, hacksaw it into four 20 x 20 x 2 plates (heat spreading behind each star) | Local hardware store | 1 bar | not read online | walk in | see note |
| Waterproof DS18B20 temperature sensor with resistor, 6 x 30 steel probe on a 91 cm lead (the air near the stars, supplementary measurement only) | PiShop | 1 | R34.90 | "54 In Stock" | https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras |

Two honest notes. First, the heatsink: measure from the TOP OF THE PROCESSOR PACKAGE to the lowest
thing under the stacked ReSpeaker pHAT before buying it. The 8.5 mm header gap is a reading, not a
fact, and the processor's own height and the adhesive pad come off that gap too, so the 7 mm sink
plus the package is probably a squeeze or worse; if the measured room is under about 8 mm, a
shorter sink (or none, the Zero 2 throttles itself safely) is the answer. Second, the flat bar: no Malmesbury shelf price
is online; RS sells a 1 m bar (136-8738, "In Stock") at R2,191.99 inc VAT, which is silly money for
this, so buy the bar at the hardware store with the screws. The plates are 2 mm, not 3: a 3 mm
plate's back reaches the thermal plug's rear lip and the PIR board, both at 10 mm, by 0.8 mm, while
a 2 mm plate stops 0.2 mm short of them (proved in the model's interference run, 2026-12-16). If
the store only has 20 x 3 bar, file or grind the four small plates down. ILS makes a finned
heatsink for exactly our PowerStar (RS 780-5893, R292.64 inc VAT each, "In Stock" 27) but it is
50 dia x 20 tall and cannot fit inside the face's pockets, so it is named here only so nobody
orders it. A powered design needs a verified metal heatsink, thermal interface material, case
temperature monitoring and protective controls. These are still unspecified and unpriced.

## Screws (24 with clamp bars, 18 without)

All drive into printed pilot holes. The design calls for self-tapping screws for plastic; a plain
machine screw of the same size also cuts its own thread in ASA at these pilot sizes, which is our
judgement, not a page's.

| Size | Qty | Holds | Pilot in the print |
|---|---|---|---|
| M2 x 6 | 4 | camera board to its bosses | 1.7 mm |
| M2 x 6 | 2 | PIR board, upright, to the face | 1.7 mm |
| M2.5 x 8 | 4 | Pi Zero to the lid standoffs | 2.05 mm |
| M3 x 8 | 6 | the two clamp bars, three each | 2.5 mm |
| M3 x 12 | 4 | lid to the body's rear pilots | 2.5 mm |
| M3 x 16, black button head | 4 | face and disc to the body, the visible four | 2.5 mm |

Where (read 2026-12-16): PiShop sells loose machine screws including VAT but not these exact sizes
or any self-tapper: M2.5x6 R0.90 (https://www.pishop.co.za/store/machine-screw-cheese-head-slot-m25x6-stst-304),
M3x16 R0.81 (https://www.pishop.co.za/store/machine-screw-cheese-head-slot-m3x16), M3x10 R0.82,
M2.5x16 R0.70, M2x4 R0.70. Communica showed an M3x8 countersunk at R1.01 excluding VAT and no M2 or
M2.5. So the practical buy is a hardware store in Malmesbury (a mixed box of small self-tappers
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

To buy: **Soudal Silirub No.5 Clear 300 ml, BUCO, R117.51** (page says "Neutral cure formula"; VAT
not stated, taken as including; read 2026-12-16):
https://www.buco.co.za/products/soudal-silirub-no-5-clear-300ml
Superglue: **Checkers Pro Glue instant super glue 5 g, his link, fine for the ring only**:
https://www.checkers.co.za/product/pro-glue-instant-super-glue-5g-10274189EA
Checkers had no silicone confirmed neutral-cure on 2026-12-16; Bostik Home Silicone Clear is acetoxy
by Bostik's own page ("a clear, one-part acetoxy silicone") and is not used near the boards.

## Cut acrylic (two pieces, from the DXF files beside this list)

| Piece | File | Size | Sheet |
|---|---|---|---|
| The black-mirror disc | `disc.dxf` | 116 dia from 3 mm sheet, 8 contours | IR-transmitting black acrylic; no SA shop confirmed to stock the IR grade yet (Stixo asked), a clear disc proves the geometry meanwhile |
| The lens window | `window.dxf` | 22 dia from 2 mm clear sheet | Ordinary clear acrylic (cast or extruded both fine here) |

Cutting, near Malmesbury (read 2026-12-16): CK Signs Design and Laser, Rozenburg Farm, laser-cuts
perspex with no minimum order, WhatsApp 062 177 8936, info@cksigns.co.za, https://cksigns.co.za
(sheet supply and price are not on the site, ask); fallback Swartland CNC, 1a Belofte Land, router
cuts acrylic, 079 244 5812, quotes@swartlandcnc.co.za; else Stixo Cape Town (Perspex distributor,
capetown@stixo.co.za). Not priced: the sheet and the cutting, quote first.

## Not priced or not verified

- Delivery for RS and Communica; the acrylic sheet and its cutting; the hardware-store screws.
- Prices dated 2026-12-14 are two days old; read the page again before ordering.
- Hookup wire past the stars' own 200 mm leads, and foam for the radar: oddments, not priced.
- Check the specified positive centre on the actual plug pack with a meter before wiring.
