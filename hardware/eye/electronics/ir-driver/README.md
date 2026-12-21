# Eye infrared illuminator, revision B.1

This reference shows the electronics reviewer the Eye's night light as it can be built today: forty 940 nm LEDs in
four aimed groups, four simple current sources, and a cutoff that keeps every LED dark unless the device's own
safety loop keeps asking for light. Every part of it comes from a South African shop's own stock. It is a draft, not
yet built, powered or measured, so keep it unpowered until
[the review before integration](../wiring-and-electrical-review.md#electrical-review-before-integration) is done.
After the circuit, this page says what the software must do for the cutoff to hold, and then describes the earlier
carrier, revision A, which is held because no South African shop stocks its parts.

![Revision B.1: a protected 24 V entry, two switches in series, four current sources and four LED groups; the carrier is held](diagrams/driver-overview.svg)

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
unpowered. The command, the heartbeat and the inhibit each come in through 2.7 kΩ with 10 kΩ to ground, so a Pi
that is booting, stopped or unplugged reads as "dark". A Pi pin left as an input with its own pull-up switched on
reads as "dark" too, by calculation: the Eye's Pi Zero 2 W pulls up through 50 to 65 kΩ, which puts at most about
0.53 V on the logic's input, under the 0.8 V that a 74HCT reads as low for sure. The software still never leaves
those three lines as inputs (*What the software must do*, below). The latch's signal is called EN_LATCH, and it has nothing to do with the farm's armed state, which only the siren's board
owns.

## What protects the switches

A plug pack that fails high could otherwise overstress both gates at once, since both see half the supply. Two parts
stop that. A 15 V zener from each gate to its source (D2 and D3) holds the gate inside the MOSFETs' ±20 V whatever
the supply does. A TVS diode across the supply (D5, a 1.5KE30CA) breaks down near 30 V, so an overvoltage pulls enough
current to blow the 1 A fuse before the gates, the LM317s or C1 are overstressed. Even at its rated clamp of 41.4 V,
each LM317 sees about 28 V between input and output with its string lit, inside TI's 40 V. The pack's normal output
must stay below the TVS's 25.6 V stand-off voltage, which is a check at the bench before the TVS is fitted.

The Pi's 5 V wire is guarded too. If it breaks while the Pi still drives its lines high, those lines could feed the
logic through its inputs' protection diodes and half-turn-on the small transistors. A 220 Ω resistor across the
5 V rail (R28) soaks up what the three 2.7 kΩ inputs can feed, and should hold the rail near 0.5 V in that case by
calculation, below the 0.8 V where onsemi says a 2N7000 can start to conduct. It costs about 23 mA from the Pi's
5 V in normal use. The 2.7 kΩ inputs also limit the current if a 24 V wire ever touches one of the Pi's lines,
to about 9 mA, and by calculation they keep each edge near 0.25 µs, inside the 500 ns the logic allows.

## How the light is made

Each of the four groups is one string of ten Kingbright L-53F3BT LEDs, fed by its own LM317 wired as a current
source. TI's sheet gives the current as 1.25 V over the resistor between the regulator's output and its adjust pin,
so 39 Ω holds each string at about 32 mA. A 47 Ω resistor gives about 27 mA instead, if the LEDs run too warm in the
housing. Kingbright's sheet gives each LED a 940 nm peak, half its intensity at 30° from its centre line, 1.2 V
typical and 1.6 V at most at 20 mA, and limits of 50 mA and 80 mW at 25 °C. Each string needs up to about 17 V, plus
1.3 V across the resistor and the 3 V the LM317 needs between input and output. That leaves about 2.3 V to spare at
24.0 V, about 1 V with the pack 5% low, and none at 10% low, where the strings simply dim. Each group is aimed at its
own part of the camera's view, and the faceplate's holders set those angles.

At 32 mA each LED takes about 42 mW, and at worst about 57 mW. The LEDs take about 1.7 W together, and each LM317
between 0.3 and 0.4 W in free air. That is far less heat than the stars of revision A needed, and no heatsink is
drawn. It is also far less light. The sheet gives 30 mW/sr typical at 50 mA, with a minimum of 7, and the real reach
is a bench result, never a promise of this page.

## How it connects

J1 takes the 24 V pack, J3 carries the four strings to the faceplate (a positive and a return for each), and J2 is
the 11-wire harness to the Pi.

| J2 | Pi pin | Signal | What it does |
| --- | --- | --- | --- |
| 1 | 4 | 5 V | logic supply |
| 2 | 14 | GND | the one shared ground |
| 3 | 17 | 3V3 | current and temperature sensors |
| 4, 5 | 3, 5 | SDA, SCL | the INA219 current sensor |
| 6 | 7 | GPIO4 | the DS18B20 at the LED groups |
| 7 | 13 | GPIO27 | command: its rising edge sets the latch, its level drives the request |
| 8 | 15 | GPIO22 | heartbeat edges |
| 9 | 22 | GPIO25 | reads the latch back |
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
it rules out a `config.txt` line holding GPIO27 high. Whether this becomes a rule in decision record 0004 is
Louis's to decide.

The driver has duties of its own as well. It always drives the command (GPIO27), the heartbeat (GPIO22) and the
inhibit (GPIO26) as outputs, low unless it means otherwise, and never leaves them as inputs, with or without a
pull. The board reads a pulled-up input as "dark" only with the Pi Zero 2 W's 50 kΩ or more. A Pi 4's pull-up can be
as low as 33 kΩ, which leaves almost no margin. When Q1's read-back (GPIO6) is high while the latch's read-back (GPIO25)
is low, Q1 or its chain has failed on, and the driver refuses to light. Current flowing with the latch set and the
command low means Q3's chain has failed on. To turn the light off, the driver drops both the command and the
inhibit, then checks that the current falls to zero. It can also drop the inhibit before each lighting, and now and
then while lit, and expect both read-backs to fall.

On the INA219, the bus-voltage register reads about 0 V, so the Calibration register is written at every start and
whenever a read finds it at zero, PGA /4 is used, and an overflow counts as over the limit. Lit, the four strings
draw about 128 mA (about 107 mA with 47 Ω), and dark draws 0 A. One open string reads about 32 mA low, and lit with
too little current against the read-backs is a fault.

## Which parts set the limits

The LEDs follow Kingbright's [L-53F3BT sheet](https://kyohritsu.com/eclib/OTHER/DATASHEET/LED/l53f3bt.pdf),
DSAA5211 V.10 of 30 January 2008, whose derating curve is a picture that couldn't be read. The current sources follow
TI's [LM317 sheet](https://www.ti.com/lit/ds/symlink/lm317.pdf), SLVS044Z of April 2025: 3 to 40 V between input and
output, a 1.2 to 1.3 V reference and 50 to 100 µA from the adjust pin. The two switches are IRF9540 P-MOSFETs. Their
±20 V gate limit comes from Infineon's sheet for the IRF9540N, and the brand Communica supplies is read at the
counter. The gate zeners are BZX79C15 types (13.8 to 15.6 V from a distributor's copy; the maker's sheet is read with
the part). The TVS's 25.6 V stand-off, 30 V breakdown and 41.4 V clamp are from Communica's page. The watchdog is a
74HCT4538, the latch a 74HCT74 and the request buffer a 74HCT32. The 24 V pack is Communica's own, and its page states
no protections or tolerance. That stays open until its label or sheet is read.

## Revision A, the carrier, held

Revision A is a 44 × 18 mm [carrier board](carrier.pdf) with its own [schematic](schematic.pdf): four ILS
ILH-IO01-94SL-SC201-WIR200 stars (940 nm, ±40°, 2.65 to 3.2 V) in series on a Mean Well LDD-500L at 500 mA, and a
normally closed Panasonic AQY412SX that shorts the driver's DIM input to its negative input until a request opens it.
It keeps its 24 V return, logic return and LED return apart. Its stars, driver and switch are sold in South Africa
only from overseas warehouses, and the AQY412SX is surface-mount, its rows 6.0 mm apart, so it wouldn't sit on
protoboard anyway. The files stay so the design can come back if its parts can be bought.

## What has been checked

KiCad 10.0.9 reports no electrical-rule errors on either schematic, and no design-rule, connection or parity errors
on the carrier board. That is a drawing check, never a measurement. Fit, heat and light all remain unmeasured.

Before anything is powered, the reviewer checks this revision, a qualified electronics professional looks at the
cutoff, the heat and the optical exposure, and the first power-up drives a dummy load. That load must show no output
at boot or when the request is lost, and the 24 V gone from the LEDs within the watchdog's time of the last heartbeat,
even with the request held high or with Q1 shorted.

[Docs index](../../../../docs/README.md) · Related: [Eye wiring](../wiring-and-electrical-review.md) · [Electrical parts](../parts.md)
