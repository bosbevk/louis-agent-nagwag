# The Nagwag Eye: the whole Eye's wiring on one page, the sensor pins and the electrical review

This is a reference with the how-to steps for the wiring. It starts with the whole Eye on one page: every part, what it
is powered from, how much it draws and its pins on the Pi. Then come the motion sensor's and radar's wiring, the
checks the white light must pass before it is powered, and what is not yet verified. The four-LED desk demo and the notes
on the two infrared lights are kept only as a reference: **the Eye has no infrared light, so buy and build nothing
infrared.** The parts and prices are in
[the electrical parts list](parts.md). The bench-camera start is in
[Connect the bench camera](../guides/connect-the-bench-camera.md). The first, infrared casing's assembly order is kept,
retired, in [its archived assembly guide](../archive/infrared-prototype/assemble-the-eye.md).
The housing, the pipe with a ball, is in [the housing doc](../housing.md), and its mechanical parts are in
[the mechanical parts list](../parts.md). The first, infrared casing's print plans and its fit and camera checks are
kept in [its archived assembly doc](../archive/infrared-prototype/ir-ring-kit-and-assembly.md).

![The wiring and electrical review at a glance: the whole Eye on one page, the PIR and radar pins, the white light's review before power, and the infrared wiring that isn't used](diagrams/wiring-and-electrical-review-overview.svg)

## The whole Eye on one page

This is a pin and power plan, not a drawn circuit. The Pi, the motion sensor and the LD2410C radar are already
here, and the camera, the sound, the motors, their angle reader and converter, the LD2450 radar and the 24 V pack are
[ordered](order-list.md#ordered-for-the-bench). The rest is only proposed, in [the order list](order-list.md). Pins are
given as GPIO numbers. "Not found" means no maker's figure was found, so it is measured on the bench.

The second column says where a part belongs: on the bench as [the pins](pins.md#the-40-pin-header) plan it today, in the finished
Eye, or both.

| Part | Bench or finished Eye | Powered from | Most it draws | Pins on the Pi |
| --- | --- | --- | --- | --- |
| Pi Zero 2 W | both | its own 5 V micro-USB pack | the maker asks for a 5 V 2.5 A supply; the label on Louis's reads 5.1 V, 2.5 A (his reading, 23 December 2026) | |
| Camera Module 3, standard | both | the Pi, through the ribbon | 250 mA typical, by [Raspberry Pi's hardware page](https://www.raspberrypi.com/documentation/computers/raspberry-pi.html), which names no version; its most isn't given | the camera socket |
| HC-SR501 motion sensor | both | the Pi's 5 V | 65 mA as the worst case. [Its sheet](records/datasheets.md#the-motion-sensor-and-the-radars) contradicts itself: 65 mA on one page, under 0.05 mA at rest on the next | GPIO23 |
| LD2410C radar | **bench only** | the Pi's 5 V | 79 mA on average, by its manual, from a supply that can give over 200 mA | GPIO24 for its output; GPIO14 and 15 planned for its serial line, of which [only TX is joined, once checked](#pir-and-radar-pin-plan) |
| LD2450 radar, in the LD2410C's place | **finished Eye** | the Pi's 5 V | 120 mA on average, by its manual, from a supply that can give over 200 mA | GPIO14 and 15 for its serial line. It has no output wire |
| Thermal camera, 80 by 62 | finished Eye | the Pi's 5 V | 61 mA | GPIO7, 9, 10 and 11 for its data, GPIO2 and 3, address 0x40, reset on GPIO16, ready on GPIO5 |
| Microphone board and speaker | finished Eye; on the bench not wired yet | the Pi's 5 V | not found | GPIO18 to 21 for sound, GPIO2 and 3, address 0x1A if it is version 1, its button on GPIO17, its own lamps on GPIO10 and 11 |
| Mute switch, 8011PCB-SH | finished Eye | the Pi's 3.3 V, through 10 kΩ | 0.33 mA, by calculation | none: [its read-back](pins.md#the-mutes-read-back) goes to the first analogue reader, 0x48 |
| Ball light, one 3 W white LED on its driver | finished Eye | the 24 V pack | not worked out again for one LED | command on GPIO27, heartbeat on GPIO22, inhibit on GPIO26; its two read-backs on the second analogue reader |
| Ball light's current sensor, in the driver's minus wire | finished Eye | the Pi's 3.3 V | about 1 mA | GPIO2 and 3, address 0x41 |
| Second analogue reader, for both lights' read-backs | finished Eye, with the ball light | the Pi's 3.3 V, [never 5 V](pins.md#what-the-lights-drawings-must-hold) | under 1 mA | GPIO2 and 3, address 0x49 |
| Two temperature probes, one on the LED plate and one beside the camera | finished Eye | the Pi's 3.3 V | at most 1.5 mA each | GPIO4, shared, each by its own number |
| Body temperature probe, beside the turning motor | finished Eye, once the LD2410C is gone | the Pi's 3.3 V | at most 1.5 mA | GPIO24 |
| Two temperature probes, one on each motor's case | both; [their place in the finished Eye](pins.md#what-is-still-open-on-these-pins) isn't drawn | the Pi's 3.3 V | at most 1.5 mA each | GPIO4; the turning motor's moves to GPIO24 once the LD2410C is gone |
| Two motors | both | the 24 V pack, through their own 5 V converter | 0.8 A each when stuck at 4.8 V, about 1.76 A for both at 5 V | GPIO12 and 13 |
| Motor angle reader, the first analogue reader | both | the Pi's 3.3 V | under 1 mA | GPIO2 and 3, address 0x48 |
| [Motors' switch](motor-switch/README.md) | both; not drawn for the finished Eye yet | the motors' 5 V converter, and the 24 V through 10 kΩ | about 0.04 A, by calculation | GPIO8 for its heartbeat, GPIO25 for its sense |
| Top light | finished Eye, the last thing added | the 24 V pack | not worked out: it isn't drawn | command on GPIO6; the ball light's heartbeat and inhibit, GPIO22 and 26; its two read-backs on the second analogue reader |
| Top light's current sensor | finished Eye, with the top light | the Pi's 3.3 V | about 1 mA | GPIO2 and 3, address 0x44 |

**No two parts want the same pin at the same time**, except where sharing is meant to work. GPIO24 changes hands: the LD2410C has it
on the bench, and the body's temperature line in the finished Eye. GPIO2 and 3 are one shared line where each
part answers to its own address: 0x1A for the microphone board if it is version 1 (version 2 answers at 0x18), 0x40 for the thermal
camera, 0x41 and 0x44 for the lights' current sensors, 0x48 for the angle reader and 0x49 for the second reader. No GPIO pin
stays free. GPIO8 and GPIO25 belong to the motors' switch, on the bench and in the finished Eye,
and GPIO6 is kept for the top light's command, later, as [the pins](pins.md) show.

Two things are still to be checked. The microphone board's own little lamps sit on the thermal camera's data line and
may flicker while it is read. And that board offers GPIO12 and 13 on a spare plug, so nothing goes into that plug once
the motors use them.

**Two supplies, one ground.** The Pi keeps its own 5 V pack. The 24 V pack feeds only the light and the motors.
The replaced four-LED light took about 0.45 A and two stuck motors take about 0.5 A, together about 0.95 A, under the
ordered pack's 1.5 A. The motors' figure is 1.76 A at 5 V through a converter about 80% efficient. TI's LM2596 sheet gives
that 80% as typical, at 12 V in and 3 A, not at our 24 V. One LED on the same driver takes less than four. Their grounds meet at one point, and no
5 V from the converter ever joins the Pi's 5 V. The Pi's own pack has to carry the camera, the sound, the thermal camera,
the motion sensor and the radar at once, and that sum isn't known until the bench measures it at start-up and at its busiest.

**The white light's circuit isn't drawn yet.** It stays unpowered until it has passed
[the electrical review](#electrical-review-before-integration).

The [picture guide with parts and numbered connections](Eye-one-supply-wiring-guide.pdf) goes with the sensor pins below. Use only its camera, power and sensor pages. Its LED pages show the infrared desk demo, which isn't used.

## The 940 nm desk demo

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

[Print the parts and wire-by-wire diagrams](Eye-one-supply-wiring-guide.pdf).

Lead handling: point the anode toward the arrow. Support each lead with pliers away from the package while forming it. Insulate joints individually and route wires rearward before turning toward the shell. Keep them clear of screw paths and leave slack for removal.

The carrier prints, the emitter bore and the fit checks for the desk demo are in [the mechanical assembly doc](../archive/infrared-prototype/ir-ring-kit-and-assembly.md); the wiring and its electrical checks follow here.

## Wire four IR LEDs from the Pi's 5 V pins

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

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

This is a proposed later bench connection. It doesn't need the infrared desk demo above.
Have the actual board markings, supply specifications, and output voltage checked before attaching
either signal to the Pi. The radar manual has conflicting signal positions. Use verified labels on
the actual board instead of trusting wire colour. TX is the end pin furthest from VCC, by the printed label.

**On the bench, only the radar's TX is joined.** It goes to GPIO15 (pin 10) through its own 1 kΩ, and only after its level
reads 3.0 to 3.6 V on the radar's side. With no meter it is joined only on Louis's word, on the bench Pi alone, and
recorded as "TX level not measured". The radar's RX and the Pi's pin 8 (GPIO14) stay empty, because our software never
writes to the radar. [Connect the motion sensor and the radar](connect-the-pir-and-radar.md) has the steps, in order.

![Rear view showing the PIR below the lens, radar to its right and both 1 kΩ resistors inline in the proposed OUT wires near the Pi on the lid](rear-faceplate-sensor-wires.png)

A 1 kΩ resistor is a small cylinder with a wire leg at each end. One leg joins the sensor OUT wire. The other joins the wire that goes to the Pi. Either end can face the sensor. Insulate both joins. The resistor stays in the lead, clear of screw paths.

![Sensor VCC wires go to physical pin 2, ground wires to pin 9, and the verified outputs go through separate resistors to pins 16 and 18](sensor-physical-wiring.png)

| Board label | Pi physical pin | Where the wire goes |
| --- | --- | --- |
| PIR VCC and radar VCC | 2 (+5 V) | Two wires from an insulated split |
| PIR GND and radar GND | 9 (ground) | Two wires from an insulated split |
| PIR OUT | 16 (GPIO23) | Through its own 1 kΩ resistor |
| Radar OUT | 18 (GPIO24) | Through its own 1 kΩ resistor |
| Radar TX | 10 (GPIO15) | Through its own 1 kΩ resistor, last of all |
| Radar RX | none | Left empty |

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

For the finished Eye, have a technician check each OUT and TX with an oscilloscope at startup, idle, detection and
shutdown, since a meter can miss spikes. **That check isn't done.** On the bench, each OUT and TX is read with a meter, at
3.6 V at most, before it meets the Pi. A 1 kΩ resistor doesn't convert voltage; it only limits a fault's current. Both
sensors take their 5 V from the Pi, so pulling the Pi's plug turns them off too. Verify that the one supply can handle
simultaneous startup with the camera. The device service opens GPIO23 and GPIO24 as inputs with the Pi's pull-up, so a cut
wire reads as detected. GPIO18, at physical pin 12, remains reserved for audio.

## Electrical review before integration

The white light stays unpowered until this review is done. Its circuit isn't drawn yet, so these are the checks waiting
for it. What the drawing must hold, and how the bench shows each point, is in
[the white light's own section](parts.md#what-drives-it).

**The circuit first.** The electronics reviewer checks the drawing, and a qualified electronics professional looks at the
cutoff, the heat and the brightness for people's eyes. Then the bench works on a dummy load before any LED, and writes
each result down. It shows the light dark through start-up, a stopped heartbeat, a broken wire, the Pi's power lost, an
overvoltage and a plate at 60 °C, and dark still after each of those ends, until a new command.

**The pins.** The light uses GPIO4, 22, 26 and 27, and GPIO2 and 3 for its current sensor and its read-backs. None of them is GPIO18,
which stays reserved for the [ReSpeaker](https://wiki.seeedstudio.com/ReSpeaker_2_Mics_Pi_HAT/)'s I²S bit clock. Check
its [schematic](https://cdn.robotshop.com/media/S/See/RB-See-944/pdf/seeedstudio-respeaker-2-mics-pi-hat-schematics.pdf)
against the actual board revision and enabled overlays. None of them is GPIO23 or GPIO24 either, the PIR's and the
radar's in the plan above.

**Heat and brightness are measured, never assumed.** One [DS18B20 probe](parts.md#temperature-sensor-price-read-2026-12-16)
reads the LEDs' metal plate, and a second reads the air at the camera, whose
[limit is 50 °C](https://datasheets.raspberrypi.com/camera/camera-module-3-product-brief.pdf). Neither reads an LED
itself. So the LED, driver, plate and camera temperatures are measured until they settle, in the closed housing, at the
heaviest load and the hottest air, before the two stops are set. The light's exposure is assessed through the actual
lenses and windows and during servicing, and shielding and exposure controls are approved before the light is energised.

**The Pi's power.** The
[Pi Zero 2 W brief](https://pip-assets.raspberrypi.com/categories/584-raspberry-pi-zero-2-w/documents/RP-008359-DS-1-raspberry-pi-zero-2-w-product-brief.pdf)
recommends 5 V at 2.5 A, and the light's logic takes a little from the Pi's 5 V too. So measure the rail's voltage and
current at simultaneous camera, processor, sensor, audio and light peaks, start-up included. Check the wiring, strain
relief, supply isolation, backfeed, polarity and short-circuit protection.

**The sensors.** Before the finished Eye is built, the PIR's and [radar's](https://www.hlktech.net/index.php?id=65) exact
revisions, pinouts, supply voltages, output levels and GPIO compatibility are verified. The bench goes by
[the pin plan above](#pir-and-radar-pin-plan).

### The infrared illuminator

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

[The infrared illuminator](ir-driver/README.md), revision B.2, is a drawing of forty 940 nm LEDs in four groups on LM317
current sources, behind two switches in series that a watchdog, a latch and an inhibit line hold dark unless the safety
loop keeps asking for light. It was never powered. Its page holds the circuit, its limits, what the software must do and
[its bench checks](ir-driver/README.md#what-the-bench-must-check).

It gives darkness in hardware, since software alone can't guarantee it. Its outputs are off by default. Its supply is
switched by a normally-off pair of switches with an inhibit of their own. It reads its switches and its latch back as
fault feedback, and its temperature probe and current sensor give the software what an overtemperature shutdown needs.
Its harness takes physical pin 4 for its 5 V and pin 14 for ground, with signals on GPIO4, 6, 22, 25, 26 and 27 and the
I2C pins 3 and 5. Its probe reads the air near the LED groups, and its logic draws about 23 mA from the Pi's 5 V through
its bleed resistor, plus its three chips.

### The held 850 nm ring

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

The earlier design, a ring of four 850 nm OSLON stars on a Mean Well LDD-300L, isn't used, because the Eye has
no infrared light. Its parts are in [the parts list](parts.md#the-held-850-nm-parts). Keep its stars and any integrated assembly unpowered, and use the enclosure for dry
fitting only. Leave the LDD's input, output and control pins disconnected and individually insulated, and don't
hot-plug its LEDs.

What its review found: [RS 149-581](https://za.rs-online.com/web/p/led-drivers/0149581)
was the pinned LDD-300L, read against the
[Mean Well pin drawing](https://www.meanwell.com.cn/upload/pdf/LDD-L/LDD-L-SPEC-CN.PDF) for the actual part; the lead
colours of the wired W variant don't apply. Allowing the driver 3 V of headroom at 11.4 V left 8.4 V before cable
losses, while four estimated 2.3 V drops need 9.2 V, or 12.2 V at the driver's input before losses. So the string had
no demonstrated regulation margin, and its maximum cold forward voltage at the intended current had to be checked
against the minimum loaded input. An open DIM pin turns the LDD on. Its stars need a metal heatsink and thermal
interface material each, as [ILS V8, page 11](https://i-led.co.uk/PDFs/IR/ILH-Ix01-xxxx-SC2x1-WIR200-V8-datasheet.pdf)
asks, with each specified Tc point measured to stability in the closed enclosure. The small backing plates establish
fit only, and free-air readings or a nearby air probe can't establish case temperature.

## Not verified

- Whether the LD2410C reads through the 3 mm acrylic disc, the first casing's window since v0.3: proved on the bench
  with the dummy out and the real disc in. What that casing does if it fails is in [its archived assembly doc](../archive/infrared-prototype/ir-ring-kit-and-assembly.md).
- Whether speech reaches the mics well through the two 2.5 mm wall holes is a bench test.

Delivery charges and the pack's polarity are in [the parts list](parts.md#not-priced-or-not-verified). The pins and
draws marked above as not found, and everything about the white light, are open until the bench has measured them.

For the first casing, the hole patterns, the camera stack, the star pad extents, the acrylic's transmission and shop, the ReSpeaker's mounting holes and stack height, the speaker's size and the ASA nozzle are in [its archived assembly doc](../archive/infrared-prototype/ir-ring-kit-and-assembly.md#not-verified).

Sources for the one-page table: the shop and maker pages linked in [the parts list](parts.md); Waveshare's and Seeed's pages for their boards' pins; TI's sheets for the INA219 (SBOS448G) and the ADS1115 (SBAS444E). The temperature probes' 1.5 mA is the most their sheet gives, read from an old copy, as [the data sheets page](records/datasheets.md#the-temperature-probes-the-thermal-board-and-the-screw-terminals) says. For the rest: [the infrared illuminator](ir-driver/README.md) and the data sheets it links; RS product pages and the ILS PowerStar and Mean Well LDD datasheets linked above, for the held ring; the Mean Well LDD-L spec, the ReSpeaker wiki and schematic, the Raspberry Pi Zero 2 W brief and reduced schematics, and the HLK radar page, all linked above; PiShop product pages (the DS18B20 probe's included); Communica search feed.

[Docs index](../../../docs/README.md) · Related: [electrical parts](parts.md), [the unused infrared illuminator](ir-driver/README.md), [the housing](../housing.md), [the first casing's archived assembly](../archive/infrared-prototype/ir-ring-kit-and-assembly.md), [the guides](../guides/README.md)
