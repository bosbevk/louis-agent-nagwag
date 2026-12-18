# Nagwag Eye assembly for the 940 nm desk demo and 850 nm star ring

**Starting with the 5 mm kit?** Go straight to the [940 nm desk demo](#the-940-nm-desk-demo).
Print one sample, [wire one pocket](#wire-one-pocket) and test it at 5 V before making four.
Leave out the star clamps, driver and dimming circuit.

The exploded view and shopping list below describe the 850 nm star build.

![The Eye pulled apart: disc and lens ring in front, face with its pockets and clamp bars, body, and the lid with the Pi](pictures/exploded.png)

Pages read 2026-12-14 and 2026-12-16. The build in one sentence: Louis's Pi Zero 2 WH and Camera Module 3
NoIR Wide get a proper built-in infrared ring of four high-power 850 nm LEDs around the lens, dimmable from
the Pi, in a printed casing whose LED pockets and black disc keep the IR out of the lens, with a bay held
open for the thermal camera coming next month. Louis picked 4 LEDs on 12 V on the card (2026-12-14), and
later the same day he picked **design B, the black mirror**: a disc of infrared-transmitting black acrylic
over the whole face that hides the LEDs the way Arlo-class cameras do, while the lens, the PIR dome and the
thermal bay stay open through cut-outs. The casing prints and assembles without the disc, so the bench
prototype does not wait for the acrylic (his word, 2026-12-14). **Version 0.4 (2026-12-16) deleted the
baffle collar**: it vignetted the Wide camera's 120-degree view to about 54 degrees, and its bosses missed
the lens's true position (the lens sits 6.15 mm off the hole pattern, per the product brief drawing). In
its place a flush printed **lens ring** glues into a seat under the disc's hole, and a **22 mm clear
acrylic window** glues into the ring's front rebate, so the lens looks through glass-clear acrylic with
nothing standing proud to clip the view, and the module stays sealed at the lens path. The full parts
list, glue included, is in `parts.md` beside this file.

## What is still to buy

RS South Africa shows prices excluding VAT and the including price beside it; PiShop's say "Inc VAT";
Communica's two lines came from its search feed, which shows no VAT words, so they are taken as excluding
and multiplied by 1.15.

| Part and why | Shop and code | Qty | Price inc VAT | Stock words | Link |
|---|---|---|---|---|---|
| OSLON Black 1 PowerStar 850 nm LED on 20x20 star board (the ring) | RS 188-0393, ILH-IN01-85NL-SC201-WIR200 | 4 | R171.59 each, R686.36 | "In Stock", 109 | https://za.rs-online.com/web/p/ir-leds/1880393 |
| Mean Well LDD-300L constant-current driver, 300 mA, PWM dim pin (drives the string) | RS 149-581 | 1 | R97.13 | "In Stock", 89 | https://za.rs-online.com/web/p/led-drivers/0149581 |
| 5 V 2.5 A buck converter, 6.5-27 V in (powers the Pi from the 12 V) | PiShop | 1 | R153.51 | 9 in stock | https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input |
| 12 V 2.55 A plug pack, 5.5x2.1 mm plug (the one supply for everything) | Communica psu-swm-12v-2-55a-smf | 1 | R166.75 (taken) | not read | https://www.communica.co.za/products/psu-swm-12v-2-55a-smf |
| Inline DC socket 2.1 mm with lead (takes the plug pack) | Communica mj077-lead | 1 | R7.36 (taken) | not read | https://www.communica.co.za/products/mj077-lead |

**Parts only: about R1,111 including VAT.** Delivery: PiShop shows it in the cart; RS and Communica not read.

Upgrade line, only if the ring later runs at 500-700 mA: the LDD-500L (R351.04 inc, "Last RS stock" 6) or
LDD-700L (back order to June 2027), plus metal backing for the stars: 2 x 40x40x11 aluminium heatsinks at
PiShop R46.13 each (price from the shop's search list, stock not read) and its 25x25x2 thermal pad pack
R139.90. At 300 mA none of that is needed: the family datasheet says "heatsink required above 700 mA".

**The thermal camera, next month, NOT bought (his word):** Waveshare MLX90640 IR array, 32x24 pixels,
55 x 35 degree view, board 28 x 16 mm with 2.0 mm holes, I2C on the Pi's bus, R1,499.90 inc VAT, 7 in
stock at PiShop (read 2026-12-14):
https://www.pishop.co.za/store/mlx90640-ir-array-thermal-imaging-camera-3224-pixels-55-fov
The casing's bay clears its 55-degree cone; its hole spacing is not on the page, so its bezel (a reprint
of the plug) is drawn when it is in hand. Thermal IR does not pass plastic or glass, so its opening stays
open, unlike the radar's window.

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
printed ASA dummy (`disc.stl`) stands in.

**The audio set (Louis, 2026-12-14, already his):** ReSpeaker 2-Mics Pi pHAT stacked on the Pi, the 8 ohm
5 W speaker on the JST-PH lead, and two quick-connect terminal blocks by the cable entry. The casing holds
space for all of them: two mic holes through the body wall by the pHAT's ends, and the speaker firing
through the bottom vent slots. The speaker's size and the pHAT's exact stack height are not read anywhere,
so the speaker's printed cradle is drawn once Louis measures it with a caliper.

**Not priced:** M2, M2.5 and M3 self-tapping screws, M3 machine screws and nuts (hardware store, or Riaan's
quote), the dome, the acrylic disc and its cutting, foam tape for under the disc, hookup wire beyond the
stars' own 200 mm leads.

**Why not the 940 nm kit he bought:** the 5 mm 940 nm LEDs are low-power indicators (tens of mW), and the
NoIR sensor is noticeably less sensitive at 940 than 850. They stay useful as close-range fill or IR beacons.

### The 940 nm desk demo

Use four [v0.4 carriers](led-carrier.scad) in place of the stars. Leave both clamp bars, backing plates
and their fasteners off. Each carrier has a shallow square base and a raised seat for two emitters. The
base ends 0.4 mm below the face rear so the PIR board and thermal plug can overlap it. See the
[rear view and section](drawings/led-carrier-drawing.png). All dimensions below are in mm.

1. **Measure before printing.** Sort the emitters as described below. The [PiShop kit listing](https://www.pishop.co.za/store/10pcs-5mm-940nm-ir-infrared-diode-emitterreceiver-led-kit)
   gives a nominal 5 mm lens but no dimensioned package drawing. Measure each barrel, flange diameter
   and thickness, lead spacing and height from the flange face that touches the seat to the dome tip.
   Set `led_h` to the tallest of the eight (8.6 assumed). Check every flange is wider than the selected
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
4. **Try both bores off the face.** With the arrow pointing right, the left bore is 4.9 and the right
   is 5.0. Try the same emitter in each from the rear. Pick a light push fit with the flange sitting
   flat and no cracking or play. Set `led_hole_d` for both production holes. If neither works, change
   the diameter and test one `carrier`. Never force the lens or pull on leads.
5. **Build one pair first.** Align both anodes with the arrow. The seat stands 2.2 above the rear
   at the assumed height. Leads emerge behind the flanges. Allow for measured flange thickness, the
   straight length before bending, insulation and wire bend radius. Support each lead with pliers
   away from the package while forming it. Insulate joints individually and route wires rearward
   before turning toward the shell. Keep them clear of screw paths and leave slack for removal.
6. **Check the stack before making the rest.** Both tips should project at most 2.6 past the base
   front and clear the disc by at least 0.4. Check both through the 17 mm opening before fitting the
   disc. Dry-fit the camera and ribbon, PIR, thermal plug, body and populated lid. Confirm no pinching
   or pressure on any lead. Disconnect power and remove the lid and body. Free the cables,
   remove the PIR and thermal plug (their edges trap the bases), then lift out the camera before
   withdrawing carriers. Leave sealant off during trials. Check grip after reinsertion and repeat
   with all four finished pairs. Record measured
   gaps, nozzle, layer height, material and compensation. Repeat the sample after changing these or
   the geometry. Physical fit and optical transmission still need a bench check.

#### Wire one pocket

Keep the LDD driver disconnected throughout the desk demo. The star wiring below is for the other
build. Unplug both supplies before changing connections. Never connect both supplies at once.

Check the pack against the [PiShop kit](https://www.pishop.co.za/store/10pcs-5mm-940nm-ir-infrared-diode-emitterreceiver-led-kit).
It contains five emitters and five receivers. Set the receivers aside. Four pockets need eight
emitters, so allow two matching kits. Confirm the parts and pinout from the supplier before cutting
any leads. Check each emitter with a meter in diode mode and mark its anode (A) and cathode (K).
If identification is uncertain, stop before soldering.

Look from behind with the PIR below the lens. The outer LED sits nearer the wire slot, the inner
one nearer the camera. Turn both anodes towards the slot along the moulded arrow. Solder the feed
to outer A, join outer K to inner A and solder the return to inner K. Sleeve each joint separately.
Label both wires. The arrows in the diagrams show current flow.

![Feed to outer A, insulated outer K to inner A joint, inner K to return](diagrams/ir-pair.svg)

#### Test one isolated pocket at 5 V

Before applying 5 V, confirm the actual emitter can tolerate the full 10 mA bench limit for
the test duration. If that rating is unknown, wait for supplier confirmation.

Use a regulated bench supply set to 5 V with a 10 mA limit. With its output off, connect positive
through R3 (330 Ω ±5%, 0.5 W) to the feed and the return to bench 0 V. Switch on briefly and
inspect both emitters with the NoIR camera facing the pocket. Avoid looking into the emitters.
Compare the bare pair with the actual disc in front at the same exposure and distance. Measure the voltage across R3 and divide by its measured
resistance in ohms to get amperes. Measure resistance before fitting, with power off.

![Bench positive through R3 and two series emitters to bench return](diagrams/ir-5v.svg)

At the listed 1.2–1.4 V per emitter and nominal 330 Ω, expect about 6.7–7.9 mA.
Switch off and investigate if the supply limits current or either emitter stays dark. Disconnect
the bench leads and R3. Repeat for each pocket before joining pairs.

#### Run all eight at 12 V

Confirm the actual emitters’ continuous current and thermal limits with the supplier before this
test. PiShop lists 100 mA without a duty cycle. Hold off on 12 V if the rating is unknown or
cannot cover the branch current at the measured temperature. Use only the nominal 12 V regulated
adapter (11.4–12.6 V) for the assembled demo. Never apply 24 V.

Check the label against the [Communica regulated supply](https://www.communica.co.za/products/psu-swm-12v-2-55a-smf).
Verify 12 V DC with the centre positive relative to the sleeve using a meter. Unplug it and use
continuity to identify the socket terminals. Take both rails beside the buck input. Fit a separate
330 Ω ±5%, 0.5 W resistor in each positive branch. Keep resistors clear of plastic and wiring.

![12 V splits through R1 to P1 then P2 and through R2 to P3 then P4, both returning to the sleeve](diagrams/ir-12v.svg)

1. From behind, run R1 to the upper left feed (P1). Join P1 return to the upper right feed (P2).
2. Run R2 to the lower left feed (P3). Join P3 return to the lower right feed (P4).
3. Connect only P2 and P4 returns to the socket sleeve. Check for shorts and verify both paths
   before plugging in. The LEDs stay on whenever the socket has power.
4. Check each resistor drop as for R3. At 12 V, four emitters leave 6.4–7.2 V across each resistor,
   giving 19.4–21.8 mA per branch at 330 Ω. At the adapter's upper tolerance of 12.6 V,
   four 1.2 V drops leave 7.8 V across 313.5 Ω. That gives about 24.9 mA per branch,
   49.8 mA total and 0.194 W per resistor. Actual forward voltage varies. Disconnect immediately
   if a branch exceeds 25 mA or its component rating, either pair stays dark or parts overheat.
   Check temperatures before closing and again during the enclosed trial.
5. With the camera installed, compare the same nearby target at fixed exposure with the lights
   off and on. Disconnect power before changing the lighting connections. Check for reflections
   and shadows with the actual disc fitted.

## 850 nm star power budget on 12 V

- LED string: 4 LEDs x at most 2.3 V = 9.2 V at 300 mA = 2.8 W; through the driver about 0.25 A at 12 V.
- Pi Zero 2 W + camera + LD2410C + PIR: about 1.2 A peak at 5 V = 6 W; through the buck about 0.55 A at 12 V.
- Total about 0.9 A, so the 2.55 A plug pack has nearly 3x headroom, with room for the thermal camera later.

Four in series is the ceiling on 12 V: the driver is a buck, so its output must stay under its input, and
six LEDs would need about 13 V. For 850 nm stars only, a 24 V plug pack is the path to 6 or 8 LEDs later; the buck takes up to 27 V
in, so nothing else changes.

## Wiring the 850 nm stars

```
                 12 V plug pack
                       |
              inline socket (2.1 mm)
               |                  |
        buck converter        LDD-300L driver
        IN+      IN-          +Vin(red)  -Vin(black)
         |        |                |         |
        OUT 5V   GND          +Vout(yel)  -Vout(blue)
         |        |                |         |
   Pi 5V (pin2) Pi GND (pin6)   LED1+ ... LED4-   (four stars in series,
                                                   + of one to - of the next)
   Pi GND  ----- common ground ----- -Vin(black)

   dimming:  Pi GPIO18 --- 1k resistor --- base of 2N2222
             2N2222 emitter --- ground (-Vin)
             2N2222 collector --- DIM (white) of the LDD
```

The trick in the last block: the LDD's dim pin counts "on" above 3.5 V or left open, "off" below 0.5 V, with
PWM from 100 Hz to 1 kHz (its datasheet). The Pi's pins are 3.3 V, under that 3.5 V line, so the pin is never
driven directly. Instead the 2N2222 he already owns pulls the pin low to switch the ring off, and lets it
float to switch on. That inverts the duty cycle, so in software 20% PWM means 80% brightness; set PWM to
about 500 Hz and invert in code. The AI-engineering tie-in: this is the real hardware behind
`InfraredLightsDriver` and its `LightsLimits` in the Nagwag repo, where the driver's own code, not the agent,
holds the current and heat trips (decision record 0004).

## Heat from the 850 nm stars

At 300 mA each star burns about 0.7 W and the maker only requires a heatsink above 700 mA, so the bare
20x20 aluminium star boards are within spec. The pockets are open at the back into the vented body so air
reaches them. Going brighter later means the metal backing from the upgrade line, and the lights driver's
heat trip values come from a thermistor added then.

## The casing, version 0.1

Seven pieces from one OpenSCAD file, every size a named value with its source in the header. The ring: four
star pockets at 45, 135, 225 and 315 degrees on a 26 mm radius, each LED behind its own 45-degree cone
window. The baffle: there is no shared dome, which is what normally bounces IR into the lens; instead a
slip-in collar tube around the lens stands 6 mm proud, so no straight line runs from an LED window to the
glass. The thermal bay: a 26x20 mm opening above the lens, blanked by a friction plug reprinted when the
module is chosen. The PIR dome gets its own hole below, the radar needs none (mmWave is expected to see
through the plastic, not verified), the Pi rides on standoffs on the back lid with zip-tie slots for the
buck and driver, and the body has a teardrop cable hole and bottom vent slots that double as drains.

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
The ring's bore is a 62-degree cone opening from the lens pupil, wide enough for the whole 120-degree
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
gaps at 0 and 180 degrees; and the star-turning instruction below was corrected. The full dimensioned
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
is designed when the module is in hand next month. During the first sustained night test, log the
Pi's own temperature and, if the sensor is bought, the air near the stars.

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

## How it fits together

![The face's back: the two clamp bars over the four star pockets, the camera between them, the PIR upright below, the radar at the right and the bay above](pictures/face-back.png)

In the order the bench follows (the exploded picture shows the stack front to back). The optics
are bonded first, on the bare face, so the glue fumes air out with no electronics inside (the
eighth review caught the old order, which glued after the boards were in):

1. First the **rim ring** glues onto the face's flat front: a continuous bead of the Pro Glue
   (CA, never acetone once the acrylic disc is in the house, acetone crazes acrylic) on the ring,
   aligned flush with the face's edge by a collar of masking tape wrapped around both. That
   remakes the disc's recess. Then the **disc** (the ASA dummy until the acrylic comes) lies dry in that recess. The
   **lens ring** then drops through the disc's hole onto the recess floor, and the disc centres it:
   glue the ring's back face to the floor (superglue or acetone weld). Lay the glue as a continuous
   bead all the way round, not dots: the recess floor carries support scars, and a gap in the bead
   is a thin light path under the ring; the night test looks for a ghost ring of IR around the
   lens. Then two hours' air for the fumes, before anything else goes in. Since v0.4.4 there is no
   buried seat: the floor is flat and the ring is 3 mm tall. The **22 mm clear window** beds into
   the ring's rebate on a thin ring of clear neutral-cure silicone, never superglue, whose vapour
   frosts a window white. The ring's black wall faces the disc's cut lens edge across a 0.4 mm
   gap. The disc itself stays loose in the recess until the face screws hold it down at step 7.
   The glue-by-joint table is in `parts.md`.
2. For the [desk demo](#the-940-nm-desk-demo), fit the four wired carriers here and skip the bars.
   For 850 nm, the four **LED stars** drop into their pockets from behind, lens first. Hold the bar over its two
   pockets and turn each star so its two 2 mm holes sit under the bar's two feet: the feet sit on short
   diagonal arms, so the bare strip through the holes runs at 45 degrees ACROSS the bar, never along
   it (the strip is tangential, perpendicular to the line from the face's centre; the first write-up
   said vertical, which was wrong). That keeps the feet on bare board, clear of the solder pads. Then
   the two **clamp bars** screw on (three M3 x 8 each: a shared middle boss and two end tabs), one bar
   covering both pockets of its side, its four feet pressing the boards down.
3. The **camera** screws onto its four bosses (M2 x 6), lens into the bore.
4. The **PIR** pushes its dome through from behind and takes two M2 x 6 screws, its board standing
   upright (long side vertical, v0.4.3), so its corners stay clear of the clamp bars. The **radar**'s
   opening is a through hole with no floor of its own and the disc is its window; the disc has been
   lying in the recess since step 1, so the board goes in from the rear, face
   down on the disc's back, held by a small dab of the neutral-cure silicone on each long side wall
   (or a strip of foam wedged behind it). The **thermal plug** pushes into the bay until flush and is held by a
   small dab of the neutral-cure silicone (the Silirub on the parts list) on one long edge, which seals
   the joint and cuts free cleanly with a blade when the thermal module takes this spot next month.
   Friction alone is not its retention: the bay is cut 0.45 loose a side on purpose, so the plug goes
   in and out without a fight.
5. All wires run loose through the open drum to the back: the carrier harness or the stars' own 200 mm leads, the camera's
   200 mm 22-pin cable he bought, the PIR's and radar's jumper wires, and the speaker's JST-PH lead to
   the pHAT.
6. For the desk demo omit the LDD and follow the [12 V branches](#run-all-eight-at-12-v).
   For the star build, the **Pi with the ReSpeaker pHAT on its header, the buck and the LDD driver** mount on the **lid**:
   Pi on its standoffs (M2.5 x 8), the two converters under zip ties through the lid's slots, the two
   terminal blocks stuck beside the cable entry. The **speaker** rests over the bottom vent slots; its
   printed cradle comes once it is measured.
7. The **face screws to the body** with four M3 x 16 through the disc's loose holes into the front of
   four bosses, so the same four screws hold the disc down; the **lid closes the back** with four
   M3 x 12 into the other four, its lip inside the wall. The 12 V lead enters through the teardrop hole
   at the bottom rear before the lid goes on.

Screws, all self-tapping for plastic: 4x M2x6 (camera), 2x M2x6 (PIR), 6x M3x8 (clamp bars, three a
bar), 4x M2.5x8 (Pi), 4x M3x16 (face and disc, black button heads), 4x M3x12 (lid). The priced list
with shops and links is in `parts.md`.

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

**Print plate 1 first, whole** (about 3.5 hours; its heart is `fit.stl`, 73 x 107 x 9 mm). The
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

## Final assembly and night vision with 850 nm stars

1. Flash Raspberry Pi OS, connect the camera with the 22-pin-to-camera cable he bought, and prove a daylight
   picture: `rpicam-still -o day.jpg`.
2. Drop the four stars into the face pockets, lens through the window, wires out the corner slots; screw a
   clamp bar over each.
3. Chain the stars in series with their 200 mm leads; wire the LDD, buck, socket and transistor as above on
   the breadboard first.
4. Smoke test before the camera goes in: power up, GPIO18 low, the ring must light (it is on when the pin
   floats or is low-off inverted; check with a phone camera, which sees 850 nm as purple glow).
5. Screw the camera to its bosses (the ring and window are already glued in from the front), plug in
   the bay, close the body and lid.
6. Night test: `rpicam-still --shutter 100000 --gain 8 -o night.jpg` in a dark room, then the yard. Look for
   a bright ghost ring in the corners: that would be reflection the baffle missed.
7. Then wire GPIO18 into the lights tool's path so the agent's verdict, through the device service's own
   limits, is what switches the ring.

## Not verified

- The camera's 21 x 12.5 mm hole pattern, the Pi Zero's 58 x 23 mm pattern, the PIR's 23 mm dome and
  32 x 24 board with holes 29 mm apart, and the radar's 22 x 16 board are readings, not maker drawings
  read today; the fit piece proves the first four, and the radar's recess is generous on purpose.
- The lens barrel (6.95 mm) and the lens's 6.15 mm offset come from the Camera Module 3 product brief
  drawing (read 2026-12-16), so the v0.4 ring is drawn to the maker's numbers; the first day photo
  still proves the 120-degree view clears the ring's 62-degree cone.
- The star's solder pad extents are an undimensioned part of its drawing, so "the feet press bare
  board" is a reading until the bench sees a star under its bar (fit check 3).
- Communica's two prices and stock, and RS's and Communica's delivery charges.
- Actual adapter polarity. Verify the specified positive centre with a meter before wiring.
- Whether the LD2410C reads through the 3 mm acrylic disc, its window since v0.3: proved on the bench
  with the dummy out and the real disc in; if it fails, a cut-out in the disc over the recess is the
  fallback, at a cost to the clean face.
- No South African shop is confirmed for IR-transmitting black acrylic (Stixo asked), Perspex 962's
  850 nm transmission is unconfirmed, and ordinary black acrylic (Maxlaser, Laser Supplies "MI") shows no
  transmission figures at all, so it may block the LEDs entirely.
- The ReSpeaker pHAT's mounting holes are taken as the Pi's 58 x 23 pattern (its wiki gives no drawing),
  its stack height on the header is not read, the speaker's size waits on Louis's caliper, and whether
  speech reaches the mics well through the two 2.5 mm wall holes is a bench test.
- Whether the Flashforge sheet means ASA on the stock 0.4 nozzle: its filament list groups ASA without
  naming a nozzle. The slicer's own Flashforge ASA profile is the tie-breaker.

Sources: RS product pages and the ILS PowerStar and Mean Well LDD datasheets linked above and in the
.scad header; PiShop product pages; Communica search feed; Raspberry Pi camera documentation
(https://www.raspberrypi.com/documentation/accessories/camera.html); Prusa ASA page
(https://help.prusa3d.com/en/article/asa_1809).
