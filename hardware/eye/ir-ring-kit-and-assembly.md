# Nagwag Eye assembly for the 940 nm desk demo and 850 nm star ring

## Start here: connect the bench camera

Start in daylight on a clean, non-conductive surface. Set out the Pi Zero 2 WH, a microSD
card with Raspberry Pi OS installed, the Camera Module 3 NoIR Wide, the 200 mm Standard–Mini
camera ribbon and a dedicated 5 V, 2.5 A micro-USB supply. Leave the infrared lights unplugged.
You can take a first picture before printing the case.

[Download the picture guide with parts and numbered connections](drawings/Eye-one-supply-wiring-guide.pdf).

![The wall adapter cable goes into PWR IN. The wide ribbon end plugs into the camera and the narrow end into the Pi](drawings/bench-camera-plugs.png)

1. **Unplug the Pi.** Turn the board so the long double row of pins is at the top and the three
   metal sockets are along the bottom, as drawn. Slide the prepared microSD card into the slot
   on the short left edge. If the card is blank, [install Raspberry Pi OS](https://www.raspberrypi.com/documentation/computers/getting-started.html)
   first. Set up remote access if you will control the Pi from another computer.
2. **Wide ribbon end → camera.** Turn the lens away from you. Find the long narrow socket on
   the back. Ease both ends of its locking strip out evenly until it stops. Leave it attached.
   Slide the wide end straight in with **15 metal contacts facing the camera board**. Push
   the strip back evenly to lock it.
3. **Narrow ribbon end → Pi.** Find the thin socket on the short right edge opposite the card.
   This is the camera connector, labelled CSI in the picture. Open its locking strip. Slide
   the narrow end straight in with **22 metal contacts facing away from the locking strip**.
   Close the strip. Leave a gentle curve in the ribbon. If either end sits crooked, reopen the
   strip and reseat it before applying power.
4. **Pi supply → PWR IN.** Of the two matching small sockets along the bottom, use the one on
   the **right**, nearest the camera ribbon. Leave the USB accessory socket empty. Plug the
   micro-USB lead into PWR IN and switch on the Pi supply.
5. **Check the picture.** In a terminal on the Pi, run `rpicam-hello --list-cameras`.
   If it lists the camera, run `rpicam-still -o test.jpg` and open `test.jpg`. If no camera
   appears, shut down the Pi, wait for shutdown to finish and unplug it before checking both
   ribbon ends. Do the same before removing the camera. Open the strips before pulling the ribbon.

See [Raspberry Pi’s illustrated setup](https://www.raspberrypi.com/quickstart/raspberry-pi-camera-module-3/)
for the latches and [The MagPi 139, page 57](https://www.roc-ham.net/wp-content/uploads/2024/03/MagPi139.pdf#page=57)
for the Pi ports.

**Add only the lights next.** Use one 940 nm emitter in each of the four holders.
[Follow the wire-by-wire picture](#wire-four-ir-leds-from-the-pis-5-v-pins).
Start with the top two emitters and leave the sensors unplugged for this test.


**Leave the other connectors empty.** The ReSpeaker microphone board and speaker need a connector
and load check. The motion sensors and future temperature sensors need their pins and voltages
verified. Keep the 850 nm stars, LDD driver and buck voltage converter disconnected and the
integrated enclosure unpowered pending [electrical review](#electrical-review-before-integration).

## Housing and star parts for dry fitting

The exploded view and shopping list below describe the 850 nm star build.

![The Eye pulled apart: disc and lens ring in front, face with its pockets and clamp bars, body, and the lid with the Pi](pictures/exploded.png)

**850 nm is for unpowered fit checks only.** Hold purchases for the powered design pending the
[electrical review](#electrical-review-before-integration). On 2026-12-14 Louis chose
**design B, the black mirror**: a disc of infrared-transmitting black acrylic
over the whole face that hides the LEDs the way Arlo-class cameras do, while the lens, the PIR dome and the
thermal bay stay open through cut-outs. The casing prints and assembles without the disc, so the bench
prototype does not wait for the acrylic (his word, 2026-12-14). **Version 0.4 (2026-12-16) deleted the
baffle collar**: it vignetted the Wide camera's 120-degree view to about 54 degrees, and its bosses missed
the lens's true position (the lens sits 6.15 mm off the hole pattern, per the product brief drawing). In
its place a flush printed **lens ring** glues into a seat under the disc's hole, and a **22 mm clear
acrylic window** glues into the ring's front rebate, so the lens looks through glass-clear acrylic with
a recessed front. Check the view and seal on the bench. The full parts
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
| 12 V 2.55 A plug pack, 5.5x2.1 mm plug (candidate for the unpowered 850 nm design review) | Communica psu-swm-12v-2-55a-smf | 1 | R166.75 (taken) | not read | https://www.communica.co.za/products/psu-swm-12v-2-55a-smf |
| Inline DC socket 2.1 mm with lead (takes the plug pack) | Communica mj077-lead | 1 | R7.36 (taken) | not read | https://www.communica.co.za/products/mj077-lead |

**Parts only: about R1,111 including VAT.** Delivery: PiShop shows it in the cart; RS and Communica not read.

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
printed ASA dummy (`disc.stl`) checks fit only. Remove it for optical and radar tests.

**Audio still to buy.** The 2026-12-16 order screenshot excludes the [four audio items](parts.md#audio-still-to-buy-prices-read-2026-12-16).
The layout reserves room for the ReSpeaker 2-Mics Pi pHAT on the Pi, an 8 ohm 5 W speaker over
the bottom vents, a JST-PH lead and two quick-connect terminal blocks by the cable entry. Two
mic holes line up with the planned pHAT position. Verify the speaker connector and pinout before
wiring. Measure the pHAT stack and speaker before drawing the cradle.

**Not priced:** M2, M2.5 and M3 self-tapping screws, M3 machine screws and nuts (hardware store, or Riaan's
quote), the dome, the acrylic disc and its cutting, foam tape for under the disc, hookup wire beyond the
stars' own 200 mm leads.

**Why not the 940 nm kit he bought:** the 5 mm 940 nm LEDs are low-power indicators (tens of mW), and the
NoIR sensor is noticeably less sensitive at 940 than 850. They stay useful as close-range fill or IR beacons.

### The 940 nm desk demo

[Print the parts and wire-by-wire diagrams](drawings/Eye-one-supply-wiring-guide.pdf).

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
5. **Fit one emitter per carrier.** Point the anode toward the arrow. The seat stands 2.2 above the rear
   at the assumed height. Leads emerge behind the flange. Allow for measured flange thickness, the
   straight length before bending, insulation and wire bend radius. Support each lead with pliers
   away from the package while forming it. Insulate joints individually and route wires rearward
   before turning toward the shell. Keep them clear of screw paths and leave slack for removal.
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

#### Wire four IR LEDs from the Pi's 5 V pins

![Top view of the Pi Zero 2 WH with all 40 physical pin positions numbered and pins 2, 4, 6, 9, 16 and 18 highlighted](drawings/pi-header-pin-numbers.png)

Use the Pi's one 5 V micro-USB adapter at **PWR IN**. The camera takes its power through the ribbon.
The four 940 nm emitters use two wires from the Pi's 40-pin connector. This is the proposed
bench arrangement. Confirm the actual emitter polarity and continuous rating before applying power.
The matching [PiShop kit](https://www.pishop.co.za/store/10pcs-5mm-940nm-ir-infrared-diode-emitterreceiver-led-kit)
contains receivers as well as emitters. Set the receivers aside. The listing does not specify whether
the 100 mA rating is continuous. Use verified emitters.

![Rear view of the plate with the PIR below the camera, the four LED holders in their pockets, and R1 and R2 inline in the loose wiring to the Pi on the lid](drawings/rear-faceplate-led-wires.png)

R1 and R2 sit inline in the insulated wire harness beside the plate. There are no resistor mounting holes. Leave enough slack to lift the lid and keep the wires away from the lens and screw paths.

![Physical pin 4 feeds two separate resistors, one to the upper pair and one to the lower pair. Both pairs return to physical pin 6](drawings/four-led-physical-wiring.png)

With the Pi unplugged, hold it with the microSD slot on the left and the USB sockets at the bottom.
On the top row of the 40-pin header, counting from the left, the **second pin is physical pin 4
(+5 V)** and the **third is physical pin 6 (ground)**. Use insulated female jumper sockets.
Check the [official Pi pin diagram](https://pip-assets.raspberrypi.com/categories/584-raspberry-pi-zero-2-w/documents/RP-008360-DS-1-raspberry-pi-zero-2-w-reduced-schematics.pdf#page=1)
before attaching them. Leave the HAT, sensors and any other power supply unplugged.

Look at the back of the face with the motion sensor hole below the lens. The upper left holder is P1
and the upper right is P2. The lower left is P3 and the lower right is P4. Find each LED's positive
leg (anode) and negative leg (cathode) with its documentation and a diode tester before trimming.

1. **Top pair first.** Run the wire from physical pin 4 to either leg of a 330 Ω ±5%, 0.5 W
   resistor. Join the resistor's other leg to P1 positive. Join P1 negative to P2 positive.
   Join P2 negative to the wire from physical pin 6.
2. **Check the top pair.** Insulate every joint and check for shorts with the power unplugged.
   Verify the Pi has spare supply current with the camera running. At 5.1 V the pair should draw
   about 7–8 mA. Measure the resistance before fitting it with power off. To check current, measure the voltage across the fitted resistor and divide by that resistance.
   Never put a meter in current mode directly across pins 4 and 6. Use the NoIR camera to see both
   emitters. Switch off if the current exceeds the verified parts limit, anything gets hot, or the
   Pi resets. Keep the emitters pointed away from eyes.
3. **Add the bottom pair after the top pair passes.** Unplug the Pi. Split the pin 4 wire using an
   insulated join. Run the new branch through a **second** 330 Ω resistor to P3 positive.
   Join P3 negative to P4 positive. Join P4 negative to the pin 6 return using an insulated join.
   Check current again with both branches. Expect about 14–16 mA total at 5.1 V.
   The lights come on whenever the Pi has power. The branches share only pin 4 and pin 6. Keep their middle joins separate.

#### PIR and radar pin plan

This is a proposed later bench connection. Leave both sensors unplugged during the LED test.
Have the actual board markings, supply specifications, and output voltage checked before attaching
either signal to the Pi. The radar manual has conflicting signal positions. Use verified labels on
the actual board instead of counting pins or trusting wire colour. Leave radar TX and RX disconnected
and insulated separately.

![Rear view showing the PIR below the lens, radar to its right and both 1 kΩ resistors inline in the proposed OUT wires near the Pi on the lid](drawings/rear-faceplate-sensor-wires.png)

A 1 kΩ resistor is a small cylinder with a wire leg at each end. One leg joins the sensor OUT wire. The other joins the wire that goes to the Pi. Either end can face the sensor. Insulate both joins. The resistor stays in the lead, clear of screw paths.

![Sensor VCC wires go to physical pin 2, ground wires to pin 9, and the verified outputs go through separate resistors to pins 16 and 18](drawings/sensor-physical-wiring.png)

| Board label | Pi physical pin | Where the wire goes |
| --- | --- | --- |
| PIR VCC and radar VCC | 2 (+5 V) | Two wires from an insulated split |
| PIR GND and radar GND | 9 (ground) | Two wires from an insulated split |
| PIR OUT | 16 (GPIO23) | Through its own 1 kΩ resistor |
| Radar OUT | 18 (GPIO24) | Through its own 1 kΩ resistor |

**Make both splits on a solderless breadboard.** Use three holes on the A–E side of one row
for each split. With the breadboard disconnected from everything, use a multimeter in continuity
mode. A12, B12 and C12 should connect to one another. A17, B17 and C17 should also connect to
one another. There must be no continuity between the two rows. Keep the Pi unplugged while
fitting the wires.

- **5 V row.** Pi pin 2 to A12. B12 to PIR VCC. C12 to radar VCC.
- **Ground row.** Pi pin 9 to A17. B17 to PIR GND. C17 to radar GND.

Use six female-to-male jumpers if the devices have matching male headers. The female ends fit
over the pins and the male ends go into the breadboard. If a sensor has bare solder holes,
fit the proper header first. Keep both OUT leads disconnected during this power check.

![Three jumper leads connect in row 12 for 5 V and three in row 17 for ground](drawings/sensor-power-breadboard-split.png)

Before connection, have a technician check each OUT with an oscilloscope at startup, idle, detection and shutdown. A meter can miss spikes. Confirm 3.3 V logic compatibility and check that the sensor cannot feed current back into an unpowered Pi. A 1 kΩ resistor does not convert voltage. Leave any unverified OUT disconnected. Verify that the
Pi pins are configured as inputs and that the one supply can handle simultaneous startup with the camera.
The firmware does not yet assign these inputs. GPIO18, at physical pin 12, remains reserved for audio.

## Electrical review before integration

**Keep the 850 nm stars and integrated assembly unpowered.** Use the enclosure for dry fitting
only. Leave the LDD input, output and control pins disconnected and individually insulated.
Do not hot-plug LEDs. Release requires an independently reviewed circuit and test plan covering
the following checks before any powered trials, followed by recorded results before use.

- **Driver and voltage.** [RS 149-581](https://za.rs-online.com/web/p/led-drivers/0149581) is the
  pinned LDD-300L. Use the [Mean Well pin drawing](https://www.meanwell.com.cn/upload/pdf/LDD-L/LDD-L-SPEC-CN.PDF)
  for the actual part. Lead colours for the wired W variant do not apply. Allowing 3 V driver
  headroom at 11.4 V leaves 8.4 V before cable losses. Four estimated 2.3 V drops need 9.2 V,
  or 12.2 V at the driver input before losses. Verify maximum cold forward voltage at the intended
  current against minimum loaded input. The proposed string has no demonstrated regulation margin.
- **Control.** Reserve GPIO18 for the [ReSpeaker](https://wiki.seeedstudio.com/ReSpeaker_2_Mics_Pi_HAT/)
  I²S bit clock. Check the [schematic](https://cdn.robotshop.com/media/S/See/RB-See-944/pdf/seeedstudio-respeaker-2-mics-pi-hat-schematics.pdf)
  against the actual board revision and enabled overlays. Open DIM enables the LDD. Require
  driver-local default-off control, an independent normally-off supply inhibit, fault feedback
  and overtemperature shutdown. Prove shutdown during startup, reset, crashes, broken wires,
  Pi power loss and sensor faults. Software alone cannot guarantee darkness.
- **Heat and exposure.** Follow [ILS V8, page 11](https://i-led.co.uk/PDFs/IR/ILH-Ix01-xxxx-SC2x1-WIR200-V8-datasheet.pdf).
  Provide a metal heatsink and thermal interface material for each module. The small backing plates
  establish fit only. Measure each specified Tc point to stability in the closed enclosure under
  worst-case load and ambient conditions. Free-air readings and a nearby air probe cannot establish
  case temperature. Verify thermal limits and shutdown. Assess infrared exposure through the actual
  optics and during servicing. Approve shielding and exposure controls before energising.
- **Power and interfaces.** The [Pi Zero 2 W brief](https://pip-assets.raspberrypi.com/categories/584-raspberry-pi-zero-2-w/documents/RP-008359-DS-1-raspberry-pi-zero-2-w-product-brief.pdf)
  recommends 5 V at 2.5 A, matching the proposed buck rating. Measure rail voltage and current
  at simultaneous camera, processor, sensor and audio peaks, including startup. Verify converter
  derating, wiring, strain relief, supply isolation, backfeed prevention, polarity and short-circuit
  protection. Leave PIR and [radar](https://www.hlktech.net/index.php?id=65) outputs disconnected until
  the exact revisions, pinouts, supply voltages, output levels and GPIO compatibility are verified.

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

## How it fits together

![The face's back: the two clamp bars over the four star pockets, the camera between them, the PIR upright below, the radar at the right and the bay above](pictures/face-back.png)

In the order the bench follows (the exploded picture shows the stack front to back). The optics
are bonded first, on the bare face, so the glue fumes air out with no electronics inside (the
eighth review caught the old order, which glued after the boards were in):

1. Dry-fit the **rim**, disc, lens ring and window before bonding. Mark the lens ring position
   against the camera axis. Check the daylight view as described in the [camera checks](#camera-checks).
   Remove the camera, electronics, dummy and all acrylic before gluing the printed joints. Align
   the rim flush around the face with masking tape. Bond the rim and the back of the 3 mm lens
   ring to the flat face with separate continuous beads of CA, keeping glue outside the bores.
   Let both joints cure fully per the adhesive instructions and air until fumes have cleared.
   Keep acetone away from acrylic. Bed the 22 mm clear window on a thin continuous bead of
   clear neutral-cure silicone at the outer edge of its rebate. Keep the central 18 mm clear.
   Let the silicone cure before refitting the loose acrylic disc or electronics. See the joint
   table in [parts](parts.md).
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
5. Dry-route the carrier harness or the stars’ 200 mm leads and the 200 mm camera ribbon
   through the drum. Reserve space for the PIR and radar jumpers and the speaker lead.
   Leave those three accessories disconnected until their pinouts and voltage levels are verified.
6. Dry-fit only. Omit the LDD for the desk demo. Keep all power wiring disconnected.
   For the star build, the **Pi with the ReSpeaker pHAT on its header, the buck and the LDD driver** mount on the **lid**:
   Pi on its standoffs (M2.5 x 8), the two converters under zip ties through the lid's slots, the two
   terminal blocks stuck beside the cable entry. The **speaker** rests over the bottom vent slots; its
   printed cradle comes once it is measured.
7. The **face screws to the body** with four M3 x 16 through the disc's loose holes into the front of
   four bosses, so the same four screws hold the disc down; the **lid closes the back** with four
   M3 x 12 into the other four, its lip inside the wall. For the unpowered 850 nm fit check, check the future lead clearance at the bottom rear teardrop.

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

For the 940 nm build, print the [carrier sample](#the-940-nm-desk-demo) first. Omit both bars
and defer checks 1 and 3 below until the 850 nm stars arrive. Run the shared camera, aperture,
plug, PIR and rim checks before printing a full face.

**For the 850 nm build print plate 1 first, whole** (about 3.5 hours; its heart is `fit.stl`, 73 x 107 x 9 mm). The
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
[dimensioned camera section](drawings/drawings.md#camera-section). Check the actual NoIR Wide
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
