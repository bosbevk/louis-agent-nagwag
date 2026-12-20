# The Nagwag Eye: wiring for the 940 nm desk demo, and the electrical review of the 850 nm ring

This is a reference with the how-to steps for the wiring: the 940 nm desk demo, the four-LED wiring, the PIR and radar pin plan, the electrical review the 850 nm star ring must pass before it is powered, and what is not yet verified. The electrical parts list is in [parts.md](parts.md). The bench-camera start and the assembly order are in [Connect the bench camera](../guides/connect-the-bench-camera.md) and [Assemble the Eye](../guides/assemble-the-eye.md). The casing, its print plans and its fit and camera checks are in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md), and the mechanical parts are in [the mechanical parts list](../parts.md).

![The wiring and electrical review at a glance: the four-LED wiring, the PIR and radar pins and the review before the 850 nm ring is powered](diagrams/wiring-and-electrical-review-overview.svg)

The [picture guide with parts and numbered connections](Eye-one-supply-wiring-guide.pdf) goes with this file.

## The 940 nm desk demo

[Print the parts and wire-by-wire diagrams](Eye-one-supply-wiring-guide.pdf).

Lead handling: point the anode toward the arrow. Support each lead with pliers away from the package while forming it. Insulate joints individually and route wires rearward before turning toward the shell. Keep them clear of screw paths and leave slack for removal.

The carrier prints, the emitter bore and the fit checks for the desk demo are in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md); the wiring and its electrical checks follow here.

## Wire four IR LEDs from the Pi's 5 V pins

![Top view of the Pi Zero 2 WH with all 40 physical pin positions numbered and pins 2, 4, 6, 9, 16 and 18 highlighted](pi-header-pin-numbers.png)

Use the Pi's one 5 V micro-USB adapter at **PWR IN**. The camera takes its power through the ribbon.
The four 940 nm emitters use two wires from the Pi's 40-pin connector. This is the proposed
bench arrangement. Confirm the actual emitter polarity and continuous rating before applying power.
The matching [PiShop kit](https://www.pishop.co.za/store/10pcs-5mm-940nm-ir-infrared-diode-emitterreceiver-led-kit)
contains receivers as well as emitters. Set the receivers aside. The listing does not specify whether
the 100 mA rating is continuous. Use verified emitters.

![Rear view of the plate with the PIR below the camera, the four LED holders in their pockets, and R1 and R2 inline in the loose wiring to the Pi on the lid](rear-faceplate-led-wires.png)

R1 and R2 sit inline in the insulated wire harness beside the plate. There are no resistor mounting holes. Leave enough slack to lift the lid and keep the wires away from the lens and screw paths.

![Physical pin 4 feeds two separate resistors, one to the upper pair and one to the lower pair. Both pairs return to physical pin 6](four-led-physical-wiring.png)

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

## PIR and radar pin plan

This is a proposed later bench connection. Leave both sensors unplugged during the LED test.
Have the actual board markings, supply specifications, and output voltage checked before attaching
either signal to the Pi. The radar manual has conflicting signal positions. Use verified labels on
the actual board instead of counting pins or trusting wire colour. Leave radar TX and RX disconnected
and insulated separately.

![Rear view showing the PIR below the lens, radar to its right and both 1 kΩ resistors inline in the proposed OUT wires near the Pi on the lid](rear-faceplate-sensor-wires.png)

A 1 kΩ resistor is a small cylinder with a wire leg at each end. One leg joins the sensor OUT wire. The other joins the wire that goes to the Pi. Either end can face the sensor. Insulate both joins. The resistor stays in the lead, clear of screw paths.

![Sensor VCC wires go to physical pin 2, ground wires to pin 9, and the verified outputs go through separate resistors to pins 16 and 18](sensor-physical-wiring.png)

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

![Three jumper leads connect in row 12 for 5 V and three in row 17 for ground](sensor-power-breadboard-split.png)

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
  case temperature; the [DS18B20 probe on the parts list](parts.md#temperature-sensor-price-read-2026-12-16)
  reads the air near the stars and is a supplementary measurement only. Verify thermal limits and shutdown. Assess infrared exposure through the actual
  optics and during servicing. Approve shielding and exposure controls before energising.
- **Power and interfaces.** The [Pi Zero 2 W brief](https://pip-assets.raspberrypi.com/categories/584-raspberry-pi-zero-2-w/documents/RP-008359-DS-1-raspberry-pi-zero-2-w-product-brief.pdf)
  recommends 5 V at 2.5 A, matching the proposed buck rating. Measure rail voltage and current
  at simultaneous camera, processor, sensor and audio peaks, including startup. Verify converter
  derating, wiring, strain relief, supply isolation, backfeed prevention, polarity and short-circuit
  protection. Leave PIR and [radar](https://www.hlktech.net/index.php?id=65) outputs disconnected until
  the exact revisions, pinouts, supply voltages, output levels and GPIO compatibility are verified.

## Not verified

- Whether the LD2410C reads through the 3 mm acrylic disc, its window since v0.3: proved on the bench
  with the dummy out and the real disc in. What the casing does if it fails is in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md).
- Whether speech reaches the mics well through the two 2.5 mm wall holes is a bench test.

Communica's prices and stock, the RS and Communica delivery charges and the adapter's polarity are in [the parts list](parts.md#not-priced-or-not-verified).

The hole patterns, the camera stack, the star pad extents, the acrylic's transmission and shop, the ReSpeaker's mounting holes and stack height, the speaker's size and the ASA nozzle are in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md#not-verified).

Sources: RS product pages and the ILS PowerStar and Mean Well LDD datasheets linked above; the Mean Well LDD-L spec, the ReSpeaker wiki and schematic, the Raspberry Pi Zero 2 W brief and reduced schematics, and the HLK radar page, all linked above; PiShop product pages (the DS18B20 probe's included); Communica search feed.

[Docs index](../../../docs/README.md) · Related: [electrical parts](parts.md), [mechanical assembly](../ir-ring-kit-and-assembly.md), [the guides](../guides/README.md)
