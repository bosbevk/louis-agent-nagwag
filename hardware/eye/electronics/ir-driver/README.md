# Eye infrared illuminator, revision B

This reference shows the electronics reviewer the Eye's night light as it can be built today: forty 940 nm LEDs in
four aimed groups, four simple current sources, and a cutoff that keeps every LED dark unless the device's own
safety loop keeps asking for light. Every part of it comes from a South African shop's own stock. It is a draft, not
yet built, powered or measured, so keep it unpowered until
[the review before integration](../wiring-and-electrical-review.md#electrical-review-before-integration) is done.
The second half of this page describes the earlier carrier, revision A, which is held because no South African shop
stocks its parts.

![Revision B: a 24 V entry, two switches in series, four current sources and four LED groups; the carrier is held](diagrams/driver-overview.svg)

## Why it stays dark

Power reaches the LEDs only through two P-channel MOSFETs in series on the positive side, and each one is off unless
something actively holds it on. The [schematic](illuminator/schematic.pdf) calls the first one Q1. It passes power
only while a small latch is set. The latch sets on a rising edge of the command, and only while a watchdog is alive.
The watchdog stays alive only while the safety loop keeps sending heartbeat edges. It drops about 7.7 seconds after
the last edge (nominal, set by R5 and the five film capacitors C5 and C9 to C12), at power-up, or at once when the
inhibit line goes low. When it drops, the latch clears and stays clear until a fresh command edge, so a heartbeat
that comes back never relights the LEDs by itself.

The second switch, Q3, passes power only while the request is high. Each switch has a resistor from its gate to its
source that holds it off when nothing drives it, so with no 5 V, no Pi or a broken wire, both are off. Either switch
on its own leaves every LED unpowered. Every line from the Pi has a pull-down, so a Pi that is booting, stopped or
unplugged reads as "dark". The latch's signal is called EN_LATCH, and it has nothing to do with the farm's armed
state, which only the siren's board owns.

## How the light is made

Each of the four groups is one string of ten Kingbright L-53F3BT LEDs, fed by its own LM317 wired as a current
source. TI's sheet gives the current as 1.25 V over the resistor between the regulator's output and its adjust pin,
so 39 Ω holds each string at about 32 mA. Kingbright's sheet gives each LED a 940 nm peak, half its intensity at 30°
from its centre line, 1.2 V typical and 1.6 V at most at 20 mA, and limits of 50 mA and 80 mW. Each string therefore
needs at most about 17 V, plus 1.3 V across the resistor and the 3 V the LM317 needs between input and output, which
leaves about a volt to spare from the 24 V pack after the input diode. Each group is aimed at its own part of the
camera's view, and the faceplate's holders set those angles.

At 32 mA each LED takes about 45 mW, the LEDs about 1.7 W together, and each LM317 between 0.3 and 0.4 W in free
air. That is far less heat than the stars of revision A needed, and no heatsink is drawn. It is also far less light.
The sheet gives 30 mW/sr typical at 50 mA, with a minimum of 7, and the real reach is a bench result, never a
promise of this page.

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

The INA219 measures in the LEDs' return, so it never sees more than a few millivolts. The pack's return, the
INA219's low side and the Pi's ground meet at one point on the board, and the LED returns reach that point only
through the sensor's shunt.

## Which parts set the limits

The LEDs follow Kingbright's [L-53F3BT sheet](https://kyohritsu.com/eclib/OTHER/DATASHEET/LED/l53f3bt.pdf),
DSAA5211 V.10 of 30 January 2008. The current sources follow TI's
[LM317 sheet](https://www.ti.com/lit/ds/symlink/lm317.pdf), SLVS044Z of April 2025: 3 to 40 V between input and
output, a 1.2 to 1.3 V reference and 50 to 100 µA from the adjust pin. The two switches are IRF9540 P-MOSFETs with
their gates held inside ±20 V by a 10 kΩ divider, so the pack must stay under 40 V. Those are Infineon's limits for the
IRF9540N; the brand Communica supplies is read at the counter. The watchdog is a 74HCT4538, the latch a 74HCT74 and
the request buffer a 74HCT32. The 24 V pack is Communica's own, and its page states no protections or tolerance.
That stays open until its label or sheet is read.

## Revision A, the carrier, held

Revision A is a 44 × 18 mm [carrier board](carrier.pdf) with its own [schematic](schematic.pdf): four ILS
ILH-IO01-94SL-SC201-WIR200 stars (940 nm, ±40°, 2.65 to 3.2 V) in series on a Mean Well LDD-500L at 500 mA, and a
normally closed Panasonic AQY412SX that shorts the driver's DIM input to its negative input until a request opens it.
It keeps its 24 V return, logic return and LED return apart. Its stars, driver and switch are sold in South Africa
only from overseas warehouses, and the AQY412SX is surface-mount, its rows 6.0 mm apart, so it would not sit on
protoboard anyway. The files stay so the design can come back if its parts can be bought.

## What has been checked

KiCad 10.0.9 reports no electrical-rule errors on either schematic, and no design-rule, connection or parity errors
on the carrier board. That is a drawing check, never a measurement. Fit, heat and light all remain unmeasured.

Before anything is powered, the reviewer checks this revision, a qualified electronics professional looks at the
cutoff, the heat and the optical exposure, and the first power-up drives a dummy load. That load must show no output
at boot or when the request is lost, and the 24 V gone from the LEDs within the watchdog's time of the last
heartbeat, even with the request held high.

[Docs index](../../../../docs/README.md) · Related: [Eye wiring](../wiring-and-electrical-review.md) · [Electrical parts](../parts.md)
