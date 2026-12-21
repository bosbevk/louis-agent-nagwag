# Eye infrared illuminator, revision B.2

> **A record only.** Louis dropped infrared on 21 December 2026. Nothing on this page is to be bought or built.
> The page is kept because the white light that takes its place starts from the same
> ideas: a watchdog, a current limit and a heat limit. That light is in [the parts list](../parts.md#the-white-light).

This reference shows the Eye's infrared night light as it was drawn: forty 940 nm LEDs in
four aimed groups, four simple current sources, and a cutoff that keeps every LED dark unless the device's own
safety loop keeps asking for light. Every part of it comes from a South African shop's own stock. It is a draft, not
built, powered or measured, and it was to stay unpowered until [its review](../wiring-and-electrical-review.md#electrical-review-before-integration) was done.
After the circuit, this page says what the software must do for the cutoff to hold, which Pi it was designed for,
the parts to buy, the checks the bench must make, and then the earlier carrier, revision A, which is held because no
South African shop stocks its parts.

![Revision B.2: a protected 24 V entry, two switches in series, four current sources and four LED groups; the carrier is held](diagrams/driver-overview.svg)

## Why it stays dark

Power reaches the LEDs only through two P-channel MOSFETs in series on the positive side, and each one is off unless
something actively holds it on. The [schematic](illuminator/schematic.pdf) calls the first one Q1. It passes power
only while a small latch is set. The latch sets on a rising edge of the command, and only while a watchdog is alive.
The watchdog stays alive only while heartbeat edges keep arriving. It drops about 7.7 seconds after the last edge
(nominal, set by R5 and the five film capacitors C5 and C9 to C12), at power-up, or at once when the inhibit line
goes low. When it drops, the latch clears and stays clear until a fresh command edge, so a heartbeat that comes back
never relights the LEDs by itself.

The second switch, Q3, passes power only while the request is high and the watchdog is alive at the same time,
because the two small transistors that pull its gate down, Q4 and Q5, sit in series. Q4 follows the request, and Q5
follows the watchdog's own output. So if Q1 or its latch fails on, a hang still darkens the LEDs within the
watchdog's time, through Q3. Each MOSFET has a resistor from its gate to its source that holds it off when nothing
drives it, so with no 5 V, no Pi or a broken wire, both are off. Either switch on its own leaves every LED
unpowered.

The command, the heartbeat and the inhibit each come in through 2.7 kΩ with 10 kΩ to ground, so a Pi that is
booting, stopped or unplugged reads as "dark". A Pi pin left as an input with its own pull-up switched on reads as
"dark" too, by calculation: the Eye's Pi Zero 2 W pulls up through 50 to 65 kΩ, which puts at most about 0.53 V on
the logic's input, under the 0.8 V that a 74HCT reads as low for sure. The software still never leaves those three
lines as inputs (*What the software must do*, below). The latch's signal is called EN_LATCH, and it has nothing to do
with the farm's armed state, which only the siren's board owns
([decision record 0010](../../../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md)).

## What protects the switches

A plug pack that fails high could otherwise overstress both gates at once, since both see half the supply. Two parts
stop that. A 15 V zener from each gate to its source (D2 and D3) holds the gate inside the MOSFETs' ±20 V whatever
the supply does. A TVS diode across the supply (D5, a 1.5KE30CA) breaks down near 30 V and holds the rail there.
Even at its rated clamp of 41.4 V, each LM317 sees about 28 V between input and output with its string lit, inside
TI's 40 V.

While D5 clamps, the rail sits near 30 V, and a lit string stays lit at its set current, because each LM317 keeps
regulating. The rail goes low only once D5 fails short or F1 opens. What happens on a pack that can deliver 2.5 A
isn't certain: D5 may carry enough current to blow the 1 A fuse, or it may overheat and fail short first, and a
shorted D5 holds the rail at zero until the fuse opens or the pack is unplugged. Which comes first is not known, and
it isn't tested on purpose, since a deliberate fuse-blow would stress D5 beyond anything the bench needs to learn.
The bench ramps a supply held to 50 mA instead (*What the bench must check*). The pack's normal output must stay below
the TVS's 25.6 V stand-off voltage, which the bench checks before the TVS is fitted.

The Pi's 5 V wire is guarded too. If it breaks while the Pi still drives its lines high, those lines could feed the
logic through its inputs' protection diodes and half-turn-on the small transistors. A 220 Ω resistor across the
5 V rail (R28) soaks up what the three 2.7 kΩ inputs can feed, and should hold the rail near 0.5 V in that case by
calculation, below the 0.8 V where onsemi says a 2N7000 can start to conduct. It costs about 23 mA from the Pi's
5 V in normal use. The 2.7 kΩ inputs also keep each edge near 0.25 µs by calculation, inside the 500 ns the logic
allows, and they limit the current into the board's own logic if 24 V reaches its side of the harness.

The latch's read-back is guarded the same way. Without a guard, if the 5 V wire were open and the software wrongly
drove GPIO25 high as an output, R12 would lift the latch's output to about 1 V. Through R3 that could turn on Q2, and
so Q1, a little or fully, depending on the 2N7000's threshold. A 1N4148 (D6) in series with R12, its anode at the
latch, blocks that path. The latch's own high still reaches the Pi through the diode, at about 2.6 V across 10 kΩ
over 15 kΩ, above the 2.0 V a Pi reads as high.

## What protects the Pi

R6, R8 and R10 protect the board's logic, not the Pi. The Pi's pins sit at the far end of the harness, so if 24 V or
an LED string ever touched a harness wire, it would land straight on a Pi GPIO that works at 3.3 V. Resistance at the
Pi's end can't fix that: to keep the inputs reading correctly it would have to stay under a few kilohms, and from
24 V a few kilohms still pushes several milliamps into the Pi's pin.

So the protection is keeping the wires apart. J2 sits alone on one edge of the protoboard as a 2.54 mm pin header,
while the pack's terminal block (J1) and the four LED strings (J3) sit at the opposite edge. The eleven harness
wires run to the Pi in their own heat-shrink sleeve, never bundled or tied with the 24 V or LED wires. The one Pi-side
wire that must reach the LED groups is the DS18B20 probe's. Only its own sheath stands between it and the strings,
so the bench checks that sheath unpowered.

## How the light is made

Each of the four groups is one string of ten Kingbright L-53F3BT LEDs, fed by its own LM317 wired as a current
source. TI's sheet gives the current as 1.25 V over the resistor between the regulator's output and its adjust pin,
so 39 Ω holds each string at about 32 mA. A 47 Ω resistor gives about 27 mA instead, if the LEDs run too warm in the
housing. Kingbright's sheet gives each LED a 940 nm peak, a beam 30° across at half its intensity (15° either side of
its centre line), 1.2 V typical and 1.6 V at most at 20 mA, within ±0.1 V, and limits of 50 mA and 80 mW at 25 °C. Its
curve of voltage against current shows about 1.23 V at 32 mA. The sums here keep a slightly higher 1.3 V per LED
typical, and 1.75 V at worst: the 1.6 V maximum, its 0.1 V tolerance, and about 0.05 V more for the step from 20 to
32 mA. At worst a string of ten then needs about 17.5 V, plus up to 1.3 V across the resistor and the 3 V the LM317
needs between input and output, 21.8 V in all.

The pack's voltage loses a little on its way there. D1, in series with the supply, drops at most 0.39 V at 1 A by
onsemi's [1N5822 sheet](https://www.onsemi.com/pdf/datasheet/1n5820-d.pdf), and less at the 0.13 A the strings draw. Q1
and Q3 together drop about 0.03 V, at the 0.117 Ω Infineon gives the IRF9540N, and the current sensor's shunt about
0.01 V. That leaves about 1.8 V to spare at 24.0 V and about 0.6 V with the pack 5% low (22.8 V). At 10% low (21.6 V)
it is about 0.6 V short, and the strings simply dim. Each group is aimed at its own part of the camera's view, and the
faceplate's holders set those angles.

At 32 mA each LED takes about 42 mW typical (1.3 V) and about 56 mW at worst (1.75 V). The LEDs take about 1.7 W
together, and each LM317 between 0.3 and 0.4 W in free air. That is far less heat than the stars of revision A needed,
and no heatsink is drawn. It is also far less light. The sheet gives 30 mW/sr typical at 50 mA, with a minimum of 7,
and the real reach is a bench result, never a promise of this page.

## How it connects

J1 is a two-way screw terminal block rated 16 A and 300 V. The pack's plug is cut off and its two wires are landed in
the block, the positive measured with a meter before the first power-up. No South African shop's listing for a
2.1 mm socket states a voltage rating, and the one maker's sheet found for a similar inline socket, Multicomp's
MJ-077N, rates it 12 V. The terminal block is rated well past 24 V, and it also takes the question of the plug's
exact size away. J3 carries the four strings to the faceplate, a positive and a return for each. J2 is the 11-wire
harness to the Pi.

J4 is the INA219 breakout. It is soldered straight onto six pins cut from the same header strip as J2, with no
socket, so the LED return passes through no extra contact. PiShop's page doesn't give the breakout's pin order, so
it is read off the board itself and wired to J4's six signals.

| J2 | Pi pin | Signal | What it does |
| --- | --- | --- | --- |
| 1 | 4 | 5 V | logic supply |
| 2 | 14 | GND | the one shared ground |
| 3 | 17 | 3V3 | current and temperature sensors |
| 4, 5 | 3, 5 | SDA, SCL | the INA219 current sensor |
| 6 | 7 | GPIO4 | the DS18B20 at the LED groups |
| 7 | 13 | GPIO27 | command: its rising edge sets the latch, its level drives the request |
| 8 | 15 | GPIO22 | heartbeat edges |
| 9 | 22 | GPIO25 | reads the latch back, through D6 and 10 kΩ over 15 kΩ |
| 10 | 37 | GPIO26 | inhibit: low clears the watchdog |
| 11 | 31 | GPIO6 | reads Q1's output back, through 100 kΩ over 10 kΩ and a 10 kΩ series resistor |

The INA219 measures in the LEDs' return, so it never sees more than a few millivolts. The pack's return, the TVS, the
INA219's low side and the Pi's ground meet at one point on the board, and the LED returns reach that point only
through the sensor's shunt.

## What the software must do for the cutoff to hold

The heartbeat input reaches only the watchdog's trigger pin, and any rising edge there keeps it alive. The hardware
can't tell where an edge came from. The cutoff therefore protects the LEDs from a stopped service only if every
heartbeat edge is made by a pass of the safety loop that has just finished, and by nothing else. That rules out a
timer of its own, a background task, a kernel LED trigger, PWM, a GPIO clock and a `config.txt` line on GPIO22, and
it rules out a `config.txt` line holding GPIO27 high. This is
[decision record 0004](../../../../docs/adr/0004-a-devices-limits-live-in-the-device.md)'s rule: the lights' heartbeat
edge is made only by a completed pass of the driver's safety loop, never by anything that can outlive the loop.

A pass counts as completed only when it read the board, trusted what it read, and found nothing to trip. That is how
the driver's own loop already marks a pass: `LightsMonitor` stamps a pass completed only after a reading it trusts,
and a pass whose read fails or can't be trusted loses monitoring and stops before that stamp. So the edge is made at
the end of the pass, after its inspection, never at the start or after a loss of monitoring or a trip. A dead
current sensor then stops the heartbeat by itself, and the watchdog drops the lights within 6 to 10 s, even if the
inhibit the driver asserts on a loss of monitoring never reached the board.

The driver keeps its pins in fixed roles. It always drives the command (GPIO27), the heartbeat (GPIO22) and the
inhibit (GPIO26) as outputs, low unless it means otherwise, and never leaves them as inputs, with or without a pull.
It only ever reads the two read-backs, GPIO25 and GPIO6, as inputs and never drives them, and it reads both with the
Pi's pull switched off. The board's own resistors pull each read-back low. The Pi's pull-up would hold GPIO25 near
0.76 V with the latch clear on a Zero 2 W, close to its 0.9 V limit and past a Pi 4's or Pi 5's 0.8 V. A false
"latch set" would hide Q1 failing on. The pull-down is no better on GPIO6, where it drags Q1's "on" reading under
the Pi's high level. GPIO25 may use the pull-down, but never the pull-up.

It checks what it reads back. When Q1's read-back (GPIO6) is high while the latch's read-back (GPIO25) is low, Q1 or
its chain has failed on, and the driver refuses to light. Current flowing with the latch set and the command low
means Q3's chain has failed on. To turn the light off, the driver drops both the command and the inhibit, then checks
that the current falls to zero. It can also drop the inhibit before each lighting, and now and then while lit, and
expect both read-backs to fall.

On the INA219, the bus-voltage register reads about 0 V, so the Calibration register is written at every start and
whenever a read finds it at zero, PGA /4 is used, and an overflow counts as over the limit. Lit, the four strings
draw about 128 mA (about 107 mA with 47 Ω), and dark draws 0 A. One open string reads about 32 mA low, and lit with
too little current against the read-backs is a fault.

## Which Pi it was designed for

The inputs were worked out for the Eye's Pi Zero 2 W, the Pi in [the Eye's parts list](../parts.md). Raspberry Pi's
[hardware page](https://www.raspberrypi.com/documentation/computers/raspberry-pi.html) gives each Pi's pull-up range
and its lowest output-high voltage, and the table shows what the board then sees on the command, heartbeat and
inhibit, by calculation, against a 74HCT's 0.8 V low and 2.0 V high. A change of Pi reopens this table and the
inputs' resistors.

| Pi (chip) | Pull-up | Pulled-up input reads | Lowest output high | Driven-high input reads |
| --- | --- | --- | --- | --- |
| Zero 2 W (RP3A0), the target | 50 to 65 kΩ | 0.53 V at most | 3.0 V at 2 mA | 2.36 V |
| Pi 5 (RP1) | 37 to 86 kΩ | 0.66 V at most | 2.9 V | 2.28 V |
| Pi 4 (BCM2711) | 33 to 73 kΩ | 0.72 V at most, almost no margin | 2.6 V at 4 mA | about 2.05 V, almost no margin |

The output-high figures are the page's minimums under load. These pins carry only about 0.26 mA, so a real pin should
sit nearer 3.3 V, which the bench measures.

The two read-backs run the other way, from the board to the Pi, and the Pi's own pull can spoil them. RB, the latch's
read-back on GPIO25, comes through D6 and 10 kΩ over 15 kΩ. SWRB, Q1's read-back on GPIO6, comes through 100 kΩ over
10 kΩ and then 10 kΩ in series. The table shows, by calculation, what each reads against the Pi's own low and high
limits, which is why the software reads both with the pull switched off.

| Pi | RB, latch clear, Pi pull-up on | SWRB, Q1 off, Pi pull-up on | RB, latch set, no pull | SWRB, Q1 on, no pull | SWRB, Q1 on, Pi pull-down on |
| --- | --- | --- | --- | --- | --- |
| Zero 2 W (low under 0.9 V, high over 1.6 V) | 0.76 V, low but close | 0.91 V, unsure | about 2.6 V, high | 2.18 V, high | 1.58 V, unsure |
| Pi 5 (low under 0.8 V, high over 2.0 V) | 0.95 V, unsure | 1.12 V, unsure | about 2.6 V, high | 2.18 V, high but close | 1.41 V, unsure |
| Pi 4 (low under 0.8 V, high over 2.0 V) | 1.03 V, unsure | 1.21 V, unsure | about 2.6 V, high | 2.18 V, high but close | 1.38 V, unsure |

SWRB's 2.18 V assumes the pack at 24.0 V, and it falls to about 2.07 V with the pack 5% low.

## Which parts set the limits

The LEDs follow Kingbright's [L-53F3BT sheet](https://kyohritsu.com/eclib/OTHER/DATASHEET/LED/l53f3bt.pdf),
DSAA5211 V.10 of 30 January 2008, which gives its limits at 25 °C only and has no curve for lowering the current when
it is hotter. The current sources follow
TI's [LM317 sheet](https://www.ti.com/lit/ds/symlink/lm317.pdf), SLVS044Z of April 2025: 3 to 40 V between input and
output, a 1.2 to 1.3 V reference and 50 to 100 µA from the adjust pin. The two switches are IRF9540 P-MOSFETs. Their
±20 V gate limit comes from Infineon's sheet for the IRF9540N, and the brand Communica supplies is read at the
counter. The gate zeners are BZX79C15 types (13.8 to 15.6 V from a distributor's copy; the maker's sheet is read with
the part). The TVS's 25.6 V stand-off, 30 V breakdown, 41.4 V clamp, 1500 W rating and DO-201 axial package are from
Communica's listing, which names no maker. The watchdog is a 74HCT4538, the latch a 74HCT74 and the request buffer a
74HCT32. The 24 V pack is Communica's own, and its page states no protections or tolerance. That stays open until its
label or sheet is read.

## The parts to buy

> **Nothing here is to be bought.** Louis dropped infrared on 21 December 2026, so this list and its total are a record. The
> white light takes a few of the same small parts, and [its own list](../parts.md#the-white-light) counts them.

This list was a proposal for Louis, never an order. Each line names the schematic references it fills, so it can be
counted against the netlist. Prices include VAT and were read on Communica's and PiShop's own data on 20 and
21 December 2026, every line listed as available. Delivery isn't published by either shop and comes on top.

| References | Part | Shop and code | Qty | Inc VAT |
| --- | --- | --- | --- | --- |
| D10 to D49 | Kingbright L-53F3BT, 940 nm (40 and 4 spare) | Communica [l-53f3bt](https://www.communica.co.za/products/l-53f3bt) | 44 | R159.39 |
| U6 to U9 | LM317T (4 and 1 spare) | Communica [lm317t](https://www.communica.co.za/products/lm317t) | 5 | R49.74 |
| Q1, Q3 | IRF9540 (2 and 1 spare) | Communica [irf9540](https://www.communica.co.za/products/irf9540) | 3 | R77.63 |
| Q2, Q4, Q5 | 2N7000 (3 and 1 spare) | Communica [2n7000](https://www.communica.co.za/products/2n7000) | 4 | R9.66 |
| D2, D3 | BZX79C15V zener (2 and 1 spare) | Communica [bzx79c15v](https://www.communica.co.za/products/bzx79c15v) | 3 | R1.90 |
| D5 | 1,5KE 30CA TVS (1 and 1 spare; P6KE 30CA is the fallback) | Communica [1-5ke-30ca](https://www.communica.co.za/products/1-5ke-30ca) | 2 | R12.08 |
| C5, C9 to C12 | 2.2 µF 100 V polyester (5 and 1 spare) | Communica [2-2uf-100vpb22-emb](https://www.communica.co.za/products/2-2uf-100vpb22-emb) | 6 | R77.28 |
| U1 | 74HCT4538E | Communica [74hct4538e](https://www.communica.co.za/products/74hct4538e) | 1 | R8.49 |
| U2 | 74HCT74E | Communica [74hct74e](https://www.communica.co.za/products/74hct74e) | 1 | R6.84 |
| U3 | 74HCT32E | Communica [74hct32e](https://www.communica.co.za/products/74hct32e) | 1 | R9.78 |
| U1 | 16-pin IC socket | Communica [std16p-icsoc](https://www.communica.co.za/products/std16p-icsoc) | 1 | R2.42 |
| U2, U3 | 14-pin IC sockets | Communica [std14p-icsoc](https://www.communica.co.za/products/std14p-icsoc) | 2 | R4.95 |
| D1 | 1N5822 | Communica [1n5822](https://www.communica.co.za/products/1n5822) | 1 | R4.26 |
| D4 | 1N4007 | Communica [1n4007f](https://www.communica.co.za/products/1n4007f) | 1 | R0.46 |
| D6 | 1N4148 (1 and 1 spare) | Communica [1n4148](https://www.communica.co.za/products/1n4148) | 2 | R1.15 |
| C2, C3, C6, C7, C8 | 100 nF X7R (5 and 1 spare) | Communica [x7r0104k52t](https://www.communica.co.za/products/x7r0104k52t) | 6 | R12.77 |
| C1 | 100 µF 63 V | Communica [100uf-63vr](https://www.communica.co.za/products/100uf-63vr) | 1 | R2.74 |
| C4 | 10 µF 63 V | Communica [10uf-63vr](https://www.communica.co.za/products/10uf-63vr) | 1 | R0.69 |
| R1 to R13, R15 to R28, spares | MFR25F 1% resistors, listed below | Communica MFR25F, for example [mfr25f-2k7](https://www.communica.co.za/products/mfr25f-2k7) | 31 | R12.48 |
| F1 | 1 A 5 × 20 mm quick-blow fuse (1 and 1 spare) | Communica [1a-5x20-f-b](https://www.communica.co.za/products/1a-5x20-f-b) | 2 | R4.83 |
| F1 | In-line 20 mm fuse holder | Communica [fuse-i-l-20mm](https://www.communica.co.za/products/fuse-i-l-20mm) | 1 | R17.76 |
| J1 | Two-way PCB screw terminal, 5.08 mm, 16 A 300 V | Communica [czm5-08-2e](https://www.communica.co.za/products/czm5-08-2e) | 1 | R3.80 |
| J2, J4 | 40-way 2.54 mm single-row pin header, cut to 11 and 6 | Communica [708401](https://www.communica.co.za/products/708401) | 1 | R6.90 |
| The pack | 24 V 2.5 A pack, its plug cut off for J1 | Communica [psu-swmdt-24v-2-5a](https://www.communica.co.za/products/psu-swmdt-24v-2-5a) | 1 | R322.00 |
| The board | Double-sided protoboard, 9 × 15 cm | Communica [bmt-d-s-protoboard-9x15cm](https://www.communica.co.za/products/bmt-d-s-protoboard-9x15cm) | 1 | R27.00 |
| J4 | INA219 current sensor breakout | PiShop [INA219 breakout](https://www.pishop.co.za/store/ina219-i2c-interface-high-side-dc-current-sensor-breakout-power) | 1 | R28.90 |
| U5, R14 | Waterproof DS18B20 probe, with its 4.7 kΩ resistor | PiShop [DS18B20 probe](https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras) | 1 | R34.90 |
| Bench | Dummy load: 330 Ω 1 W, 5% | Communica [cfr100j-330r](https://www.communica.co.za/products/cfr100j-330r) | 4 | R4.14 |
| | **Total, before delivery** | | | **R904.94** |

The bench also needs three tools, which aren't in the list or its total: a supply from 0 to 40 V whose current limit
can be set to 50 mA, an oscilloscope, and a multimeter.

The 31 resistors are three 2.7 kΩ (R6, R8, R10), ten 10 kΩ (R1, R2, R7, R9, R11, R12, R16, R17, R18, R21), four
100 kΩ (R4, R15, R20, R27), four 220 Ω (R3, R19, R26, R28), one 1 MΩ (R5), one 15 kΩ (R13), four 39 Ω (R22 to R25)
and four 47 Ω kept as spares for the lower current. The J2 harness and the J3 wires use the jumper sockets, wire and
heat-shrink the Eye already has, which [the parts list](../parts.md) names.

## What the bench must check

KiCad 10.0.9 reports no electrical-rule errors on either schematic, and no design-rule, connection or parity errors
on the carrier board. That is a drawing check, never a measurement. Fit, heat, light and every voltage worked out
above remain unmeasured.

Before anything is powered, the reviewer checks this revision, a qualified electronics professional looks at the
cutoff, the heat and the optical exposure, and the first power-up drives a dummy load of four 330 Ω 1 W resistors in
place of the strings. That load must show no output at boot or when the request is lost, and the 24 V gone from the
LEDs within the watchdog's time of the last heartbeat, even with the request held high or with Q1 shorted. The checks
below come first, in this order.

| When | Check | Passes when |
| --- | --- | --- |
| Unpowered | The pack's label, and its no-load voltage at its plug | near 24 V, centre positive, under 25.6 V, before D5 is fitted |
| Unpowered | The pack's plug cut off, its positive wire found with the meter and landed in J1's terminal that goes to F1 | both screws tight, no stray strand, the wires hold a firm tug |
| Unpowered | The 1.5KE30CA's, the 1N5822's and J1's pins in the protoboard's holes | each passes through and solders; otherwise the hole is opened or the part stands on its leads |
| Unpowered | The INA219 breakout's printed pin names against J4's six signals | wired to match, soldered with no socket |
| Unpowered | Pin order of the LM317s, the 2N7000s, the zeners' bands and the 74HCT74 (TI's page 3) | as drawn; each zener's band at its MOSFET's source |
| Unpowered | Each LED's direction in its string, with a diode tester (the cathode is the shorter lead, on the flat side) | every LED conducts the same way, as drawn; one fitted backwards could see more than its 5 V reverse limit |
| Unpowered | The INA219's shunt | its value is written down (0.1 Ω assumed) |
| Unpowered | +24V, +24V_SW and +24V_LED to each of J2's eleven pins | open |
| Unpowered | REQ_S to GND | open (Q5 not shorted) |
| Unpowered | The DS18B20's sheath to its own leads and to every LED lead | open |
| Dummy load | Power-up with the Pi off | +24V_SW and +24V_LED at 0 V |
| Dummy load | The pack switched on at the wall with the Pi off, a scope on +24V_LED | it stays under 10 V, below the roughly 12 V a string needs to light; any blip written down |
| Dummy load | Lighting it | 30.4 to 33.7 mA per string; Q1's and Q3's gates about −12 V from their sources |
| Dummy load | Heartbeat stopped, run cold and again warm | dark within 6 to 10 s |
| Dummy load | Heartbeat back | dark until a new command edge |
| Dummy load | Inhibit low | dark at once |
| Dummy load | Request held high, heartbeat stopped | dark within the watchdog's time |
| Dummy load | Q1 shorted: command low, then command high with the heartbeat stopped, then inhibit low with command high | Q1's read-back high with the latch's low; dark each time; REQ_S well above GND in the last |
| Dummy load | Each of GPIO27, GPIO22 and GPIO26 as an input with its pull-up on | its logic input under 0.8 V, dark |
| Dummy load | CMD_L and INH_L edges on a scope | under 500 ns from 10 to 90% |
| Dummy load | 5 V wire open, GPIO22, 25, 26 and 27 driven high | +5V under 0.8 V, EN_G under 0.1 V, Q1 off (its output at 0 V), dark |
| Dummy load | Latch set, the Pi reading GPIO25 with no pull | RB about 2.6 V, reads high |
| Dummy load | Latch clear, GPIO25 read with the Pi's pull-up on | reads low (about 0.76 V on the Zero 2 W) |
| Dummy load | Q1 on, GPIO6 read with no pull | reads high (about 2.2 V) |
| Dummy load | The Pi's ground wire, J2.2, opened: first with the light dark, then lit | nothing lights; a lit light goes dark within the watchdog's time; the Pi still runs afterwards |
| J3 open, before D5 is fitted | Bench supply limited to 50 mA in place of the pack, the light commanded on, ramped from 24 to 40 V | both gates within 20 V of their sources (the zeners hold them near 15 V); back at 24 V, the heartbeat stopped, dark |
| J3 open, D5 fitted | The same supply, still limited to 50 mA, ramped until it reaches its limit, held for no more than 5 s | the rail held near 30 V by D5, both gates within 20 V; D5 still reads as a diode afterwards. No test blows the fuse on purpose |
| Dummy load | Pi brown-out | dark, and the INA219's Calibration reads 0 afterwards |
| Dummy load | Lit, then every read made to fail (the INA219's SDA lifted at J4), a scope on GPIO22 | no heartbeat edge after the first failed pass, and dark at once by the inhibit. Run again with J2.10's socket moved, Pi unplugged, from GPIO26 to the Pi's 3V3 pin 1, so the inhibit can't act: dark within 6 to 10 s by the watchdog alone |
| LEDs | Each string's voltage at 32 mA, and the pack's at full load | written down against the 1.8 V of headroom worked out above |
| LEDs | A meter in series once, against the INA219 | they agree |
| LEDs | One group of ten lit and filmed before the other thirty are soldered | the controlled optical test decides whether 940 nm is bright enough |
| LEDs | An LED temperature limit written down before the next check, from Kingbright's own answer or by the qualified professional, since the sheet gives no current or power limit above 25 °C | the limit and who gave it are on record |
| LEDs | Thirty minutes lit in the housing | the LEDs stay under that limit, or the 47 Ω resistors (about 27 mA) go in and it is run again; LED and LM317 temperatures, and the DS18B20's reading, then set the heat trip |

## Revision A, the carrier, held

Revision A is a 44 × 18 mm [carrier board](carrier.pdf) with its own [schematic](schematic.pdf): four ILS
ILH-IO01-94SL-SC201-WIR200 stars (940 nm, ±40°, 2.65 to 3.2 V) in series on a Mean Well LDD-500L at 500 mA, and a
normally closed Panasonic AQY412SX that shorts the driver's DIM input to its negative input until a request opens it.
It keeps its 24 V return, logic return and LED return apart. Its stars, driver and switch are sold in South Africa
only from overseas warehouses, and the AQY412SX is surface-mount, its rows 6.0 mm apart, so it wouldn't sit on
protoboard anyway. The files stay so the design can come back if its parts can be bought.

[Docs index](../../../../docs/README.md) · Related: [Eye wiring](../wiring-and-electrical-review.md) · [Electrical parts](../parts.md)
