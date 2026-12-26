# The Eye's pins, in one place

This is a reference: every pin of the Eye's Pi Zero 2 W, every address on its I2C bus and every input of its two analogue
readers, for the finished Eye and for the bench today. The electronics reviewer read the shared pins on 23 December 2026.
[His review][review] finds the plan sound, so the ball light's circuit, N7.4, may be drawn on it, under
[the conditions below](#what-the-lights-drawings-must-hold). Nothing here is built or measured. This page replaces the old pin
tables, which named the LD2410C radar and the four-LED light.

![The pins at a glance: the 40-pin header, the two buses, the two analogue readers, what the lights' drawings must hold, the checks when the boards arrive and what is still open](diagrams/pins-overview.svg)

Only GPIO2 to 27 can be used, and every one of those 26 has a job. **GPIO0 and 1 are never ours.** Raspberry Pi keeps them for the
memory chip of a HAT, which is a board that sits on the Pi's header. It allows only that chip and its two pull-up resistors there. The
Pi also looks for the chip on both pins at every start, before any program of ours runs, so a part wired there would see those pulses.
Our software refuses any pin outside 2 to 27: in the settings of the PIR and the radar, on the real pins, and on the pretend ones.

So a new signal gets no pin of its own: it goes on the I2C bus, or on an
input of one of the two analogue readers, which is how the mute's read-back got its place. A heartbeat never moves there.
If another part held up the bus, the motors would lose their power.

## The 40-pin header

The last column is the bench's own plan and says what is wired and what is only planned; the others are the finished design. On the bench, header pins 2 and 9 feed the PIR and the radar, and pins 25 and 34 are kept for the motors' grounds. Pin 1 feeds the angle reader and pin 17 the two motor probes, both at 3.3 V. They differ on GPIO24: the finished Eye puts the body's 1-Wire line there, but on the bench GPIO24 carries the LD2410C's OUT, so the body probe waits until the LD2450 takes the LD2410C's place. GPIO23's PIR has no external pull-down: the Pi's internal pull-up holds it high, so a cut wire reads as detected. GPIO8 and GPIO25 are the same on the bench and in the finished Eye: they belong to the motors' switch.

| GPIO | Header pin | Used by | Notes | Bench today |
|---|---|---|---|---|
| 0, 1 | 27, 28 | nothing, ever | kept by Raspberry Pi for a HAT's memory chip, and pulsed at every start; version 1 of the ReSpeaker leaves both unconnected | nothing |
| 2, 3 | 3, 5 | the I2C bus | every part on its own address, in the table below | planned, not wired: the angle reader (0x48) |
| 4 | 7 | 1-Wire, the ball's line | the plate probe, the air probe and the nodding motor's, [at 10 bits](#the-1-wire-lines-and-their-probes), 4.7 kΩ to 3.3 V on the sensors' board; until GPIO24 is free, the turning motor's too | planned, not wired: 1-Wire, both motors' case probes, one 4.7 kΩ to 3.3 V |
| 5 | 29 | the thermal sensor's ready line | | nothing |
| 6 | 31 | the top light's command, later | pulled high as the Pi starts, so [4.7 kΩ on the light's board](#what-the-lights-drawings-must-hold) holds it low | nothing |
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
| 24 | 18 | 1-Wire, the body's line, once the LD2410C is gone | the body probe, on its own 12 × 10 board beside the turning motor, by a 150 mm lead to an XH 3-way on the sensors' board; its own 4.7 kΩ on the sensors' board. The turning motor's probe joins it here | the LD2410C OUT, 1 kΩ in series, internal pull-up; the body 1-Wire cannot go here until the radar is gone |
| 25 | 22 | the motors' switch's sense line | the switched 5 V, halved; the Pi's pull is down | planned, not wired: the same |
| 26 | 37 | both lights' inhibit | losing it darkens both | nothing |
| 27 | 13 | the ball light's command | | nothing |

## The lines the Pi's settings need

This is the whole list. Each line goes in `/boot/firmware/config.txt`, but for the console's, which comes out of
`/boot/firmware/cmdline.txt`.

| Line | What it is for | On the bench | In the finished Eye |
|---|---|---|---|
| `dtparam=i2c_arm=on` | the I2C bus on GPIO2 and 3. Our software also needs the kernel's `i2c-dev`, named in `/etc/modules`; `sudo raspi-config nonint do_i2c 0` does both | yes, with the angle reader | yes |
| `dtoverlay=w1-gpio,gpiopin=4` | 1-Wire, the ball's line | yes, with the motors' probes | yes |
| `dtoverlay=w1-gpio,gpiopin=24` | 1-Wire, the body's line | **no. It stays out as long as the LD2410C is on GPIO24**, or two parts would drive one pin | yes, once the LD2410C is gone |
| `dtoverlay=pwm-2chan,pin=12,func=4,pin2=13,func2=4` | the two motors' pulses | yes, with the motors | yes |
| `dtparam=audio=off` | keeps the Pi's own sound off the pulses' hardware | yes, with the line above | yes |
| `enable_uart=1` | the radar's serial line on GPIO14 and 15 | yes | yes |
| `console=serial0,115200`, **taken out** of `cmdline.txt` | keeps the Pi's login prompt off the radar's line | yes | yes |
| `dtoverlay=spi0-1cs,cs0_pin=7` | SPI for the thermal sensor, with its chip select on GPIO7 and none on GPIO8 | **no. SPI stays off** | yes, before anything that uses SPI |
| the sound card's own overlay | the ReSpeaker | not picked yet | not picked yet: it depends on [which version comes](#when-the-boards-arrive) |

The SPI line matters most. With plain SPI on, the kernel claims both GPIO8 and GPIO7 as chip selects, and `spi0-1cs` keeps only
one, which frees GPIO8 for the heartbeat of the motors' switch. **Never write it without `cs0_pin=7`,** because the one it
keeps is GPIO8 unless that says otherwise. The overlay turns SPI on by itself, so no `dtparam=spi=on` goes beside it. The thermal
sensor's driver then finds it as the first chip select rather than the second, which its software must expect.

**On the bench, SPI stays off while the motors' switch is on GPIO8.** SPI's own chip select would tap the switch and hold
the motors on. The commands in the first step of [the switch's page](motor-switch/README.md#build-it-in-this-order) check that
nothing else has the pin. The first three are the ones for SPI, because the kernel sets its chip select as a plain output, and `pinctrl`
can't tell that from any other. **Typed by hand, those commands are all that guards the pin today.** Our own guard is written,
`GpioHeartbeatLine`. It refuses every tap while the main SPI bus holds its pin, or when nobody can say, and the head's driver then
sends no motor a pulse. But it has run only over a fake board, and no program makes it yet. N7.7.2 is to join it before a motor
first runs.

**Our guard reads only the main SPI bus.** The Pi has two more. Both are off unless a line in `config.txt` turns one on, and neither
uses GPIO8 unless that line names it. The guard would miss that, and it would miss a screen on the Pi's parallel pins. The commands
show both: the third names any bus that holds GPIO8, and the fourth shows the screen.

When the kernel's list names one pin only, the guard counts GPIO7 as held too, since the kernel takes it for a second chip. The
finished Eye's `spi0-1cs,cs0_pin=7` stays fine for a heartbeat on GPIO8.

**The commands stay the first step after that too.** The guard stops only our own taps, so it can't stop SPI's from holding the
switch closed. And what SPI holds is read only once, so SPI turned on later goes unseen.

The sound board's lights and the thermal sensor both need SPI. Whichever comes first, `dtoverlay=spi0-1cs,cs0_pin=7` goes
in before anything uses SPI, and the first step of the switch's page then expects one chip select, on GPIO7.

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

TI's table 7-2 gives 0x48 for ADDR to ground and 0x49 for ADDR to VDD.

**At most four boards may bring a 10 kΩ pair of pull-ups to this bus. If there are five, take one pair off.** The Pi has 1.8 kΩ of its
own on each line, and every pair beside it makes the line harder to pull low. A standard part promises that for 3 mA, at 0.4 V.
Four pairs ask for about 2.8 mA and five for about 3.1 mA, by calculation at 3.3 V. A board with 4.7 kΩ counts as two.

Not every board brings them. Waveshare's schematic shows none on the thermal board, and Seeed's shows one 10 kΩ pair on version 1
of the ReSpeaker. Nobody knows yet what the two ADS1115 and the two INA219 boards bring. If each has a pair there would be five, but
only once the top light is fitted. [The meter settles it](#when-the-boards-arrive).

One gap no count can close: the ReSpeaker's codec promises its low level for only 1 mA, and the Pi's own pull-ups already ask
for about 1.6 mA. So the bench shows whether the codec answers cleanly.

## The 1-Wire lines and their probes

**In the finished Eye every probe measures at 10 bits, saved in the probe itself and checked at each start.** The kernel holds the
line while a probe measures, and that is 750 ms at the 12 bits a probe comes with. The head reads both motors' probes every 2 s, and
gives each reading 1.5 s. With the light's two probes on the same line, four readings would take about 3.1 s, and one motor's reading
could wait up to 2.3 s. The motors would hold often, or always. That is the safe way to fail, but no use.

At 10 bits the kernel waits 190 ms. Four readings then take about 0.84 s, and the slowest about 0.63 s. All these times are sums, not
measured. The steps are 0.25 °C, small beside the 45 °C at which the motors hold. The setting must be saved in the probe: one that
lost its power would otherwise wake at 12 bits, while the kernel still waits only 190 ms.

**The bench stays at 12 bits,** since only the two motors' probes are there, and they fit.

**Once the LD2450 frees GPIO24, there are two lines.** The turning motor's probe moves to GPIO24, beside the body's, and the nodding
motor's stays on GPIO4 with the light's two. That way one dead line no longer blinds every probe.

It is proved when all four probes and both loops have run on the bench for 30 minutes, with every motor's reading under 1.5 s and none
unreadable. Until then the light and the motors don't run together. The kernel's own notes say that some copies of the DS18B20 stay
at 12 bits, and nobody knows about PiShop's, so N7.7.5 tries it on the two real ones.

*Decided in:* [the embedded engineer's pick][probes], 23 December 2026.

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

The ranges come with the lights' drawings, and the resistors are in the next part. These are slow checks, and no light needs them to go
dark: its watchdog, latch, heat switch and inhibit use no bus. A read-back that can't be read is a fault, and the light stays dark. The
ADS1115 sets its gain for each reading, so each input keeps its own range.

*Decided in:* [who gets the Eye's shared pins](records/decisions/the-eyes-shared-pins.md), 23 December 2026.

## What the lights' drawings must hold

These are the review's conditions. The ball light is N7.4's to draw and the top light N7.10's. The voltages are sums at the worst
case, not measured.

**The read-backs, for both lights.** TI allows an input at most 0.3 V above the reader's own supply. With the 3.3 V a little low,
that is 3.43 V. And when the Pi is off while the 24 V is still on, any voltage at all is too much for the dead chip. Then only a
resistor protects it, by keeping the current far under the 10 mA TI allows.

| What the drawing holds | Value | Why |
|---|---|---|
| The 24 V switch's read-back | 150 kΩ over 10 kΩ | 1.5 V at 24 V, and 2.6 V at the 41.4 V the spike guard lets through. The infrared light's old 100 kΩ over 10 kΩ would give 3.76 V there, which is too much |
| The latch's read-back | 10 kΩ over 10 kΩ | about 2.5 V |
| In series with each wire, at the reader's end | 10 kΩ | a wire that touches 24 V pushes only about 2 mA. With 1 kΩ it would be over 20 mA |
| Where the dividers sit | on the light's own board | so 24 V never runs in the cable |
| The reader's supply | the Pi's 3.3 V, **never 5 V** | if its board has pull-ups to its supply, 5 V would reach the Pi's I2C pins |
| "Off" and "clear" | a level above zero, as [the mute](#the-mutes-read-back) has, or each read-back proved at every lighting | a cut wire reads 0 V, which looks like "off", and in the dark that would hide a latch stuck on |

It is proved when the drawing shows these worst cases, and then by a meter on each input with the pack on, once with the Pi on and
once with it off.

**The top light's command, on GPIO6.** The Pi pulls that pin high as it starts, through 50 to 65 kΩ, and a 74HCT chip reads low for
sure only up to 0.8 V. So the drawing holds a pull-down of **4.7 kΩ, and never more than 10 kΩ, at the light board's end of the wire**, so
that a cut wire is dark too.

| Pull-down | The input as the Pi starts, at worst | |
|---|---|---|
| 100 kΩ | about 2.3 V | reads as "on" |
| 15 kΩ | 0.80 V | nothing to spare |
| 10 kΩ | 0.58 V | passes |
| 4.7 kΩ | 0.30 V | passes with room |

The latch also stays as it is: it sets only on a new rising edge, and only while the heartbeat is alive. It is proved on a dummy load:
the Pi starts ten times with the 24 V on, the light stays dark, and the input stays under 0.8 V.

**The motors' switch, when N7.7.3 draws it for the finished Eye.** On a soldered board, the heartbeat's track keeps away from both
motors' pulse tracks. The Pi goes on making those pulses after our program has died, so a bridge between them could feed the
heartbeat with nobody driving.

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

## When the boards arrive

Four things are checked as the boards come. None of them is done yet.

1. **The ReSpeaker's version.** `i2cdetect -y 1` shows 0x1A for version 1 and 0x18 for version 2, as
   [above](#gpio17-is-really-taken).
2. **The thermal board's link, H1, sits at 0x40.** It picks 0x40 or 0x41, and 0x41 is the ball light's current sensor. In the
   maker's photo it is a tiny soldered part, on the 0x40 side. If yours sits on the 0x41 side, leave the board off and say so.
3. **The marking on each analogue reader's chip.** PiShop's page for the ADS1115 also says "we can only get 12-bit resolution", which
   isn't what an ADS1115 gives. So read the chip's marking and send a photo.
4. **The pull-ups, with every board on the bus and all power out:** the Pi's plug, the 24 V pack and every other supply. Set the
   meter to ohms and measure from header pin 3, SDA, to pin 1, 3.3 V. Then from pin 5, SCL, to pin 1. **Each passes at 1.00 kΩ or more.**
   Four pairs read about 1.05 kΩ and five about 0.95 kΩ. Under 1.00 kΩ, take one board's pair off and measure again. Do this again
   whenever a board joins the bus.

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
- Where the motors' own probes sit in the finished Eye, and how their leads reach the sensors' board, isn't drawn. That is
  N7.7.3's, with each probe's 10 bits and the check at each start. If the light's two probes join GPIO4 first, N7.4 sets all four.
- The 11 mm standoff over the tall header waits for the boards to arrive, as [the four checks](#when-the-boards-arrive) do.
- Two w1-gpio lines on the Pi Zero 2 W's own kernel wait for the bench.
- The two 1-Wire plugs on the sensors' board are both XH 3-way, the ball's line from the joint and the body probe's
  lead, so both ends of each are marked. By the kernel's source a swap would lose no probe, since it lists every probe in one
  folder whichever line it is on. That holds only if both plugs carry their three wires in the same order, so the drawing does that.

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
2-Mics Pi HAT schematic v1.0 and its wiki. Raspberry Pi's HAT+ specification, RP-008281-DS, release 2 of 17 December 2026, read 24
December 2026, and [its older HAT design guide](https://raw.githubusercontent.com/raspberrypi/hats/master/designguide.md), read 26
December 2026, both for GPIO0 and 1. Salecom's T80-T toggle switch sheet, through Communica's listing of the
8011PCB-SH, read 22 December 2026 (DPDT on-on, R30.50 without VAT, available). The Raspberry Pi kernel's overlay
README, rpi-6.12.y, for `spi0-1cs`, `w1-gpio`, `i2c_arm`, `audio` and `spi`, and `spi0-1cs`'s own source, both read 23 December 2026.
The same README for `spi1` and `spi2`, with `bcm283x.dtsi`, `spi.c` and the `dpi18` overlay, for the two other SPI buses and the
parallel screen, read 24 December 2026.
Raspberry Pi's `raspi-config` script, for what `do_i2c` changes, the same day. The BCM2835 peripherals manual, its table of default
pulls, for GPIO6, 8 and 25, read 23 December 2026. Raspberry Pi's white paper on I2C, release 2 of 8 June 2026, for the 1.8 kΩ.
Waveshare's Thermal Camera HAT schematic, the DS18B20's sheet and the WM8960's, as [the data sheets](records/datasheets.md) list them.
PiShop's page for the ADS1115, read 23 December 2026. [The electronics reviewer's review][review] and
[the embedded engineer's pick][probes], both of 23 December 2026.

---

[Docs index](../../../docs/README.md) · Related: [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md), [the electrical parts list](parts.md), [the order list](order-list.md), [the wiring and electrical review](wiring-and-electrical-review.md)

[review]: https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/reviews/electronics/the-eyes-shared-pins-review-1.md
[probes]: https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/picks/embedded-engineer/n7.7.2-four-probes-and-the-watchdogs-words.md
