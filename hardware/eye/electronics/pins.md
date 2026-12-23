# The Eye's pins, in one place

This is a reference: every pin of the Eye's Pi Zero 2 W, every address on its I2C bus and every input of its two analogue
readers, for the finished Eye and for the bench today. It is a draft for the electronics reviewer, and nothing here is
built or measured. It replaces the old pin tables, which named the LD2410C radar and the four-LED light.

![The pins at a glance: the 40-pin header, the I2C bus, the two analogue readers' inputs, the mute's read-back and what is still open](diagrams/pins-overview.svg)

Every one of the Pi Zero 2 W's 26 usable GPIO pins, 2 to 27, has a job, and GPIO0 and 1 are left alone, as Raspberry
Pi asks when no HAT memory sits on them. So a new signal gets no pin of its own: it goes on the I2C bus, or on an
input of one of the two analogue readers, which is how the mute's read-back got its place. A heartbeat never moves there.
If another part held up the bus, the motors would lose their power.

## The 40-pin header

The last column is the bench's own plan and says what is wired and what is only planned; the others are the finished design. On the bench, header pins 2 and 9 feed the PIR and the radar, and pins 25 and 34 are kept for the motors' grounds. Pin 1 feeds the angle reader and pin 17 the two motor probes, both at 3.3 V. They differ on GPIO24: the finished Eye puts the body's 1-Wire line there, but on the bench GPIO24 carries the LD2410C's OUT, so the body probe waits until the LD2450 takes the LD2410C's place. GPIO23's PIR has no external pull-down: the Pi's internal pull-up holds it high, so a cut wire reads as detected. GPIO8 and GPIO25 are the same on the bench and in the finished Eye: they belong to the motors' switch.

| GPIO | Header pin | Used by | Notes | Bench today |
|---|---|---|---|---|
| 0, 1 | 27, 28 | nothing | kept for a HAT memory; the ReSpeaker leaves them unconnected | nothing |
| 2, 3 | 3, 5 | the I2C bus | every part on its own address, in the table below | planned, not wired: the angle reader (0x48) |
| 4 | 7 | 1-Wire, the ball's line | the plate probe and the air probe, 4.7 kΩ to 3.3 V on the sensors' board | planned, not wired: 1-Wire, both motors' case probes, one 4.7 kΩ to 3.3 V |
| 5 | 29 | the thermal sensor's ready line | | nothing |
| 6 | 31 | the top light's command, later | pulled high as the Pi starts, so the light's board holds it low | nothing |
| 7 | 26 | the thermal sensor's chip select | the only chip select, once `spi0-1cs` moves it here | nothing |
| 8 | 24 | the heartbeat of [the motors' switch](motor-switch/README.md) | needs SPI off or `spi0-1cs`, see below | planned, not wired: the same |
| 9, 10, 11 | 21, 19, 23 | the thermal sensor's SPI | the ReSpeaker's three LEDs also listen on 10 and 11 | nothing |
| 12 | 32 | the turning motor's pulses | also on the ReSpeaker's Grove port; plug nothing there | planned, not wired: the turning motor's pulses |
| 13 | 33 | the nodding motor's pulses | the same Grove port | planned, not wired: the nodding motor's pulses |
| 14, 15 | 8, 10 | the radar's serial line | through 1 kΩ each | 15: the LD2410C's TX through its own 1 kΩ, not wired until [its level is checked](connect-the-pir-and-radar.md). 14: empty, and so is the radar's RX |
| 16 | 36 | the thermal sensor's reset | | nothing |
| 17 | 11 | the ReSpeaker's own button | taken; see below | nothing |
| 18 to 21 | 12, 35, 38, 40 | the sound, I2S | 20 carries the microphones' data into the Pi | nothing |
| 22 | 15 | both lights' heartbeat | losing it darkens both | nothing |
| 23 | 16 | the PIR | 1 kΩ in series, the SoC's internal pull-up to 3.3 V, no external pull (pick of 21 December 2026) | the PIR's OUT, the same, so a cut wire reads as detected |
| 24 | 18 | 1-Wire, the body's line, once the LD2410C is gone | the body probe, on its own 12 × 10 board beside the turning motor, by a 150 mm lead to an XH 3-way on the sensors' board; its own 4.7 kΩ on the sensors' board | the LD2410C OUT, 1 kΩ in series, internal pull-up; the body 1-Wire cannot go here until the radar is gone |
| 25 | 22 | the motors' switch's sense line | the switched 5 V, halved; the Pi's pull is down | planned, not wired: the same |
| 26 | 37 | both lights' inhibit | losing it darkens both | nothing |
| 27 | 13 | the ball light's command | | nothing |

The configuration lines the pins need are `dtoverlay=w1-gpio,gpiopin=4`, `dtoverlay=w1-gpio,gpiopin=24`,
`dtoverlay=spi0-1cs,cs0_pin=7` and the sound card's own overlay. The SPI one matters: with SPI on, the kernel claims
both GPIO8 and GPIO7 as chip selects, and the overlay README's `spi0-1cs` keeps only one, which frees GPIO8 for the
heartbeat of the motors' switch. The thermal sensor's driver then finds it as the first chip select rather than the second, which its software must
expect.

**On the bench, SPI stays off while the motors' switch is on GPIO8.** SPI's own chip select would tap the switch and hold
the motors on. `pinctrl` can't show it, because the kernel sets that pin as a plain output. The three commands that do are
the first step of [the switch's page](motor-switch/README.md#build-it-in-this-order).

The sound board's lights and the thermal sensor both need SPI. Whichever comes first, `dtoverlay=spi0-1cs,cs0_pin=7` goes
in before SPI is turned on, and the first step of the switch's page then expects one chip select, on GPIO7.

## GPIO17 is really taken

This is read from version 1's schematic, the WM8960 board (v1.0, 16 August 2017). Which version PiShop sends isn't known
until it is checked, as below. That board's header symbol routes pin 11, GPIO17, to the net GPIO17, which goes to the
board's push button K1 and its resistor R4. Seeed's wiki says the same in words: "a User Button, connected to GPIO17". So the pin already has a button and a resistor on
it, and anything else wired to it would read a press as its own signal. It stays the button's, and nothing of ours
uses it. R4, 10 kΩ, pulls GPIO17 up to 3.3 V and the button joins it to ground, so a press reads low (Seeed's Eagle
source).

Seeed also sells a version 2 with another codec, the TLV320AIC3104. On the bench `i2cdetect -y 1` tells them apart:
0x1A is version 1, 0x18 is version 2. If it is version 2, stop: the WM8960 sheet and the speaker's volume limits don't
fit it.

## The I2C bus

| Address | Part | Board |
|---|---|---|
| 0x1A | the ReSpeaker's codec, WM8960 | the ReSpeaker; WM8960 Rev 4.2, page 63, gives 0011010 ([the data sheets](records/datasheets.md)) |
| 0x40 | the thermal sensor | its own board, in the ball |
| 0x41 | the ball light's current sensor, INA219 | the light board |
| 0x44 | the top light's current sensor, INA219, later | the top light's board |
| 0x48 | the angle reader, ADS1115, ADDR to ground | the sensors' board |
| 0x49 | the lights' read-backs, a second ADS1115, ADDR to VDD, with the ball light | the sensors' board |

TI's table 7-2 gives 0x48 for ADDR to ground and 0x49 for ADDR to VDD. Every board here may bring its own pull-ups
to the bus beside the Pi's own 1.8 kΩ. If more than three boards bring 10 kΩ pairs, the bus's low level needs more
than the 3 mA standard I2C allows, so count them when the boards arrive and leave one board's off if needed. That
count is unverified.

## The angle reader's four inputs

| Input | Reads | Gain (full-scale range) |
|---|---|---|
| AIN0 | the turning motor's angle | set with the motors' drawing |
| AIN1 | the nodding motor's angle | set with the motors' drawing |
| AIN2 | the mute switch, three levels | ±4.096 V |
| AIN3 | spare | |

The mute took the third input, as the systems architect picked.

**The second reader, at 0x49, comes with the ball light.** It isn't bought. It reads both lights' read-backs, each on an input
of its own:

| Input | Reads |
|---|---|
| AIN0 | the ball light's latch |
| AIN1 | the ball light's 24 V switch |
| AIN2 | the top light's latch, later |
| AIN3 | the top light's 24 V switch, later |

The ranges and resistors come with the lights' drawings. These are slow checks, and no light needs them to go dark: its
watchdog, latch, heat switch and inhibit use no bus. A read-back that can't be read is a fault, and the light stays dark. The
ADS1115 sets its gain for each reading, so each input keeps its own range.

*Decided in:* [who gets the Eye's shared pins](records/decisions/the-eyes-shared-pins.md), 23 December 2026.

## The mute's read-back

The mute switch is the 8011PCB-SH, a T8011 by its maker's sheet: two poles, on-none-on, silver contacts. One pole
cuts the microphones, the other is this read-back. The four-wire XH run from the switch's board on the back wall
carries the two poles, two wires each.

On the sensors' board, a 10 kΩ resistor pulls the line up to 3.3 V, and the line reaches AIN2 through 1 kΩ, with
100 nF from AIN2 to ground. On the switch's board, at the far end of the line, 4.7 kΩ runs from the line to the
pole's common, 15 kΩ runs from the common to ground, and the pole's "mute off" throw also goes to ground. Mute off,
the pole shorts the 15 kΩ, and the line sees 4.7 kΩ to ground. Mute on, the pole is open, and the line sees 19.7 kΩ.
The resistors at the switch's end are what make a broken wire show, as an alarm zone's end-of-line resistor does.

| State | Line to ground | Nominal | With 1% resistors and the rail at 3.3 V ±5% |
|---|---|---|---|
| A wire shorted | 0 | 0 V | 0 V |
| Mute off | 4.7 kΩ | 1.06 V | 0.99 to 1.12 V |
| Mute on | 19.7 kΩ | 2.19 V | 2.07 to 2.31 V |
| A wire cut, or the line touching 3.3 V | open | 3.3 V | 3.14 to 3.47 V |

So the bands are: below 0.55 V a short, 0.55 to 1.65 V off, 1.65 to 2.75 V on, and above 2.75 V a cut wire. The
nearest edge is 0.39 V from any band, against an ADC step of 125 µV. The two short and cut bands are unknown, which
counts as muted. Three things fall the safe way. A dirty or open contact on the read-back pole reads as on, so muted:
in the off state the contact may reach about 5 kΩ before it leaves the off band, which covers silver's low-level
film. A flip between off and on passes through no unknown band, because both sit in the middle. And a wire breaking
passes through on before it reads unknown. Whether a read must see off twice before the device believes it is the
audio driver's choice, not mine.

Checked against TI's ADS1115 sheet, SBAS444E, revised December 2024: the inputs may sit from ground to VDD in use and
from ground minus 0.3 V to VDD plus 0.3 V at most; the full-scale range is ±4.096 V with a 125 µV step; and TI writes
exactly this case, VDD at 3.3 V with ±4.096 V, where codes above 3.3 V are simply never used. The ADS1115 runs on the
same 3.3 V, so the line can never rise above its supply. Its common-mode input impedance at that range is 6 MΩ, which
against the line's 7.7 kΩ at most moves a reading by about 0.13%. The ADS1115 has its own reference, so the levels
move with the 3.3 V rail, which the band edges allow for. At most 0.33 mA flows. The 1 kΩ keeps a fault's current
far below the sheet's 10 mA, and with the 100 nF it smooths the line in under a millisecond, far inside the 100 ms read.

## What is still open on these pins

- How the first pole cuts the microphones isn't drawn. The microphones sit on the ReSpeaker itself, fed through its
  ferrites L2 and L8, so cutting their supply means rework on the ReSpeaker's small parts. Cutting GPIO20, the data
  line into the Pi, on the sensors' board needs no rework but runs a 3 MHz line out to the switch and back. This needs
  its own drawing and the reviewer before the switch's board is made.
- The ReSpeaker's three LEDs listen on the thermal sensor's SPI lines and have no chip select, so they could light from
  the thermal sensor's traffic. The software sends zeros as its dummy bytes and writes the LEDs dark at start; the bench
  shows whether they stay dark.
- The motors' switch is drawn only for the bench. The finished Eye's power board has no place for it yet, and its plug to
  the sensors' board has no wires for the heartbeat and the sense. Don't give them another XH 3-way plug: two are there
  already and could be swapped.
- Until the LD2450 comes, both motors' probes stay on GPIO4. The ball light's two probes would then share that line, and the
  kernel holds it for a whole reading of each probe. N7.4 checks that the motors' readings still come in time.
- The I2C pull-up count, and the 11 mm standoff over the tall header, wait for the boards to arrive. With the second reader,
  six boards could end up on the bus.
- Two w1-gpio lines on the Pi Zero 2 W's own kernel wait for the bench.
- The two 1-Wire plugs on the sensors' board are both XH 3-way, the ball's line from the joint and the body probe's
  lead, so both ends of each are marked. Swapped, each probe turns up on the other line, its ID is not where the
  driver expects it, and it counts as unreadable, which counts as too warm: safe, but the turning stops.

The body probe sits on its own small board, in a clip on the plate beside the turning motor, and its lead plugs into a
3-way socket on the sensors' board's lower edge, as [the housing](../housing.md) draws it.

The PIR's three wires have no way off it in the housing yet. It goes in with its pins up, and the turning gear passes
0.73 mm behind a straight plug 14 mm long on those pins, so the wires can't bend there. With the pins down, the plug
runs into the turning plate. The wires need a low way off, and that has to be settled before the PIR is fitted in the
housing. The bench stand isn't affected. Look at the real board before tightening the two M2 screws on it too, since on
one photo a screw head comes within about 0.1 mm of a small resistor. These figures come from the model and a photo,
and nothing has been measured.

## Sources

TI's ADS1115 data sheet, SBAS444E, December 2024: absolute maximum ratings, recommended operating conditions, table
7-1 (full-scale range and step), table 7-2 (address), the input impedance table and section 7.3.3. Seeed's ReSpeaker
2-Mics Pi HAT schematic v1.0 and its wiki. Salecom's T80-T toggle switch sheet, through Communica's listing of the
8011PCB-SH, read 22 December 2026 (DPDT on-on, R30.50 without VAT, available). The Raspberry Pi kernel's overlay
README, rpi-6.12.y, for `spi0-1cs` and `w1-gpio`. The BCM2835 peripherals manual, its table of default pulls, for GPIO6, 8 and 25,
read 23 December 2026. The DS18B20 sheet from the last round.

---

[Docs index](../../../docs/README.md) · Related: [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md), [the electrical parts list](parts.md), [the order list](order-list.md), [the wiring and electrical review](wiring-and-electrical-review.md)
