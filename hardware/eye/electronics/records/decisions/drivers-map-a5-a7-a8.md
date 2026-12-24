# The drivers map's A5, A7 and A8: the electronics engineer's picks

*The electronics engineer, 22 December 2026, Opus 5.5 at high effort, under /design-a-circuit, /buy-the-hardware and
/investigate-a-finding, on three open points of the product manager's draft "Drivers for every part we bought".
Nagwag at `d9e4f7e`. Nothing was drawn, wired, measured, run or bought. Every figure below is from a source read
today or a sum from one, and each sum is marked as one, never as a measurement.*

*Its pins for GPIO6, 8 and 25 in the finished Eye were replaced on 23 December 2026 by [the Eye's shared pins](the-eyes-shared-pins.md): GPIO8 and GPIO25 belong to the motors' switch for good, GPIO6 is kept for the top light's command, and both lights' read-backs go to a second ADS1115 at 0x49.*

Louis asked for a driver for every part he bought, each written for its part. Three of the points that raised are
electrical. A5 asks how the ReSpeaker's LED driver proves that the SPI bus will never use GPIO8, the motors'
heartbeat pin. A7 asks what happens to GPIO24 when the LD2410C radar is fitted, since the finished Eye puts the body's
1-Wire line there. A8 asks what the ReSpeaker's codec can do to the 8 Ω 5 W speaker, what protects the codec, and what
limit its driver must hold. Each part below checks the claims first, then weighs three options and picks one.

## What reaches a boundary

This file changes no code. But A8 sets the limits of the driver that will play the camera's alarm tone (N2.2.1.6),
and A7's refusal sits on the wake inputs (record 0006), so each of those drivers takes its boundary review on its own
push, as the drivers map already says. A5 touches no siren, relay or armed state.

## A5 · How the LEDs' driver proves `spi0-1cs` is set and GPIO8 is free

### What is true today

The Zero 2 W's own device tree (rpi-6.12.y, `bcm2710-rpi-zero-2-w.dts`) gives the SPI bus two chip selects as plain
GPIO lines, `cs-gpios = <&gpio 8 1>, <&gpio 7 1>`, and two spidev devices, 0.0 and 0.1. So with SPI switched on and
no other line, the kernel holds GPIO8 as "chip select 0". The `spi0-1cs` overlay replaces that list with one entry,
and `cs0_pin=7` moves it to GPIO7; it also switches spidev 0.1 off. Pins.md asks for exactly
`dtoverlay=spi0-1cs,cs0_pin=7`, so that part of the map is true.

Two facts I found make the check matter more than the map said, and change where it must live.

The first is that our GPIO code would never notice the kernel holding GPIO8. On a Zero 2 W, dotnet/iot's
`new GpioController()` picks `RaspberryPi3Driver`, which writes the chip's pin registers directly (GpioController.cs,
`GetBestDriverForBoardOnLinux`, read on `main`; that 4.3.0 does the same is not confirmed). It never asks the kernel,
so it gets no "line busy" refusal. If the overlay were missing, the kernel and the heartbeat would both drive GPIO8,
and nothing would say so. Every SPI transfer that uses chip select 0 would then toggle GPIO8, and the motors'
heartbeat-held cut counts edges: SPI traffic could hold the motors' power on while the head's driver isn't running.

The second is that the LEDs have no chip select at all: the three APA102s sit on MOSI and SCLK (GPIO10, 11) and hear
every byte. The kernel's SPI core skips the chip select entirely when a device is opened in `SPI_NO_CS` mode
(spi.c, `spi_set_cs`), the Pi's SPI driver accepts that mode (spi-bcm2835.c, `BCM2835_SPI_MODE_BITS`), and dotnet/iot
opens `/dev/spidev0.0` in that mode when `ChipSelectLine` is -1 (UnixSpiDevice.cs). So the LEDs' driver can write
without ever touching GPIO7 or GPIO8. Opened the ordinary way instead, every LED write would select the thermal
sensor on GPIO7 and send it the LED frames as commands.

Claims checked: "GPIO8 is the motors' heartbeat pin" is **true** for the bench draft (pins.md, the bench column, and
[the bench motor kit](../../bench-motor-kit.md)); in the finished Eye GPIO8 is the top light's command, so the same
check guards that line. "`spi0-1cs` keeps GPIO8 unclaimed" is **true** with `cs0_pin=7`, and only with it: the overlay's
default `cs0_pin` is 8.

*Replaced by [the Eye's shared pins](the-eyes-shared-pins.md): in the finished Eye too, GPIO8 is the motors' heartbeat and not the top light's command. The check stays, and now
guards the motors.*

### The three options

**(a) Read the kernel's applied device tree at start.** The pattern is a precondition check that fails fast,
the way our drivers already prove themselves through `IQualifies`. Before the first write, the driver reads
`/proc/device-tree/soc/spi@7e204000/`: `status` must be `okay`, and `cs-gpios` must be exactly one entry of three
big-endian 32-bit cells (12 bytes) whose pin cell is 7; and `/dev/spidev0.1` must not exist. Anything else is a fault
named for what was found (SPI off, two chip selects, the chip select on another pin), and the LEDs are not written.
For: it reads what the kernel actually applied, whatever config.txt says, and it is the only one of the three that
works with `RaspberryPi3Driver`, which can't see claims; it needs plain file reads and no new package. Against: it
leans on a kernel path, so the bench confirms the node's name once (the label `spi0` is on `spi@7e204000` in
`bcm270x.dtsi`), and it proves only that SPI doesn't hold GPIO8, not that no other overlay does.

**(b) Read `config.txt` for the line.** The pattern is checking the configuration source. For: the simplest code.
Against: the text is not what the kernel applied. A `[section]` filter, a typo, a later `dtparam=spi=on`, or an
overlay that failed to load all pass the check, and it says nothing about GPIO8.

**(c) Ask the GPIO character device who holds each line.** The pattern is asking the owner of the resource: the
kernel's line-info call on `/dev/gpiochip0` returns each line's consumer, so GPIO8 must have none and GPIO7 must be
held as `spi0 CS0` (the name the SPI core gives it, spi.c). For: it would catch any claim on GPIO8, from any overlay.
Against: System.Device.Gpio 4.3.0's Pi driver doesn't expose line info, so it means our own ioctl calls, written and
tested as `Nagwag.Storage`'s LibC is, which is more new code than the question needs.

### The pick: (a), run by every user of the SPI bus and of GPIO8

The device tree read is the kernel's own answer, costs a few file reads, and works with the GPIO driver we have.
Two things go with it. The LEDs' driver opens the bus with `ChipSelectLine = -1`, so `SPI_NO_CS`, and a test on the
fake SPI port holds that it never asks for a chip select. And because the danger to GPIO8 comes from any chip-select
transfer, not from the LEDs, the same check belongs in the start of the thermal sensor's driver and the head's
heartbeat driver too; where that shared check lives is the software architect's. The rest that (a) doesn't cover,
another overlay claiming GPIO8, is caught by the head's own start check, which proves the cut opens when the
heartbeat stops.

**The bench proof.** Once, with the service stopped, `gpioinfo gpiochip0` (it only reads) shows line 7 used as
`spi0 CS0` and line 8 unused, and `ls /dev/spidev0.*` shows only 0.0. Then the driver is started with the overlay
line removed, and it must refuse with "two chip selects" and leave the LEDs unwritten. The pass mark is both. Neither
has been run.

## A7 · GPIO24 with the LD2410C fitted

### What is true today

Pins.md's header table and the sentence above it say it plainly: the finished Eye puts the body's 1-Wire line on
GPIO24, and on the bench GPIO24 carries the LD2410C's OUT through 1 kΩ, with the Pi's internal pull-up, so "the body
1-Wire cannot go here until the radar is gone". So the map's premise is **true**. Two more facts settle the choice.
The LD2450, the radar the housing holds, has no OUT line at all (its manual, section 4.2), so the clash exists only
when the LD2410C is fitted, which is the bench alone. And the bench doesn't need a body probe: its motors' case probes
are on GPIO4's line already.

If both were wired, nothing would be damaged: the 1 kΩ in series keeps the current under 3.3 mA. But both would read
wrong. The radar's OUT holds the 1-Wire line high or low, so the probe never answers and reads as unreadable, which
counts as too warm, and the radar's driver sees the 1-Wire master's reset pulses as presence. Neither failure is
silent or unsafe, but both are false. And as in A5, our GPIO driver can't see the kernel's `w1-gpio` holding GPIO24,
so no "line busy" refusal will come by itself.

### The three options

**(a) The pins stay, and the composition refuses the two together.** The pattern is mutually exclusive settings
checked at start, the way options validation refuses a bad configuration before the program runs. The composition
that names which radar is fitted (N7.11.1's step 7) refuses the LD2410C whenever the body's 1-Wire probe is named.
And the LD2410C's driver, at its start, walks the applied device tree for a `w1-gpio` node whose `gpios` pin cell is
24 (the overlay sets `gpios` and `reg` from `gpiopin`), and refuses with its reason if it finds one, since a config.txt
line alone would claim the pin even with the probe unnamed. For: no wire moves, the finished Eye's pins stay as drawn,
and it matches the "one radar fitted at a time" the plan already holds. Against: two checks to write and test.

**(b) Move the LD2410C's OUT to a pin the bench doesn't use**, such as GPIO25 or GPIO27, which the bench leaves empty.
The pattern is giving each signal its own pin. For: no clash on the bench. Against: those pins belong to the ball
light's read-back and command in the finished Eye, so the clash only moves to them, the presence code's pin and its
tests change, and the bench drifts further from the Eye. *GPIO25 is the motors' switch's sense now, by [the Eye's shared pins](the-eyes-shared-pins.md), so it isn't free on the bench either.*

**(c) Put the body probe on GPIO4's line**, one 1-Wire bus for every probe, found by its ID, freeing GPIO24 for good.
The pattern is a shared bus. For: no refusal needed. Against: one fault on that line, a broken wire through the ball's
moving joint, would take every probe at once, the plate's, the air's and the body's, which /design-a-circuit step 5
asks us to avoid, and the separate line pins.md drew is there for that.

### The pick: (a)

The pins stay where pins.md has them, and nothing in pins.md changes. The refusal is two checks, one in the
composition's settings and one in the LD2410C driver's start, each with its own test on a fake device tree. It is for
the software architect to place beside N7.5.4's split, and its boundary review goes with N7.11.1's step 7.

## A8 · The WM8960's speaker output, its heat shutdown and the driver's limits

### Which board PiShop sells

PiShop's listing, read today ("ReSpeaker 2-Mics Pi pHAT", R357.90 including VAT, "Availability: 3 In Stock"), says
"The board is developed based on WM8960", gives the speaker out as "providing 1W into 8Ω loads", and links Seeed's v1
wiki and the `seeed-voicecard` driver. So the listing describes the WM8960 board, v1. It prints no version number,
and Seeed's v2 page uses another codec family (its card is `tlv320aic3x`), so what ships can't be proved from the
page. Seeed's own page on telling the two apart only shows the difference in a picture I couldn't read. The check at
arrival stays as the map has it: the version printed on the board, and the codec answering at 0x1A.

### What the speaker gets

Wolfson's WM8960 sheet (Production Data Rev 4.2, August 2013) gives the class D speaker drivers as 1 W per channel
into 8 Ω bridge-tied, at 0.032% distortion with the speaker supply at 5 V (page 8), 87% efficient at 1 W (page 1).
The speaker supply may run from 2.7 to 5.5 V and must never pass 7 V (page 5). On the v1 board, Seeed's Eagle source
puts both speaker supply pins on the board's 5 V net, which is the Pi's 5 V pins and the board's own micro USB socket,
with nothing between them. Only the right channel is wired out: SPK_RP and SPK_RN go through two 120 Ω ferrite beads
(L6, L7) to the JST 2.0 socket J2, and the left channel goes nowhere.

So the speaker can't be overdriven by this codec. At its rated point it gets about 1 W, a fifth of its 5 W. Even
driven past every limit into a clipped square wave, 5 V across 8 Ω is 3.1 W (a sum), still under 5 W, as long as the
speaker's impedance never falls below 5 Ω, which PiShop's page doesn't state. So the volume ceiling protects other
things: the Pi's 5 V rail, a clean tone, the codec's heat, and the two ferrite beads, whose rating the schematic
doesn't give.

### The heat shutdown, and why the driver can't see it

The sheet (pages 46 and 47, table 31) has a thermal shutdown, on by default (TSDEN and TSENSEN both 1), that switches off the
speaker and headphone amplifiers if the die reaches about 150 °C. It says nothing about how it recovers, and gives no
thermal resistance, so the die's temperature at 1 W can't be worked out. The kernel's driver keeps both bits at their
defaults (its register defaults, 0x17 = 0x1C0 and 0x30 = 0x0002) and offers no mixer control to change them, so
nothing in user space can turn the shutdown off.

Nothing can read it either, for two reasons. The chip's only flag for it, "Temperature ok", can come out only on its
ADCLRC/GPIO1 pin (table 32), and on this board that pin is tied to DACLRC and through R13, 10 Ω, to the Pi's GPIO19,
the sound's frame clock. Set as an output it would fight the Pi's own clock, so it must never be. And the chip's
control port is write-only: a read request makes it go idle (page 63). The kernel answers every mixer read from its
own cache (`REGCACHE_MAPLE`, only the reset register volatile). So "set the mixer and read it back", as the map's
N7.12.1 step 4 says, proves what the kernel holds, never what the chip holds. That is worth saying in that step.

So the heat shutdown is a protection that clears itself, can't be seen and silences the alarm while it acts. Under
/design-a-circuit step 5 that is a reason to keep the chip far from it, not to lean on it.

### The three options for the limit

**(a) A ceiling at the sheet's rated 1 W, for any waveform, held in code; the longest play a bound in code whose number
comes from the alarm's documented requirement.** The pattern is derating to the maker's rated point. The ceiling,
in the kernel's own control names (wm8960.c): "Speaker DC Volume" and "Speaker AC Volume" at most 2 (×1.40),
"Speaker Playback Volume" at most 118 (−3 dB, from +6 dB at 127 in 1 dB steps), "Playback Volume" at most 255 (0 dB),
and "Right Speaker" alone. The boost ceiling comes from the sheet's own rule that the peak, AVDD × boost, must stay
under the speaker supply (page 5, note 5): 3.3 V × 1.40 is 4.62 V, under 4.75 V, the 5 V rail 5% low, while ×1.52
would be 5.02 V and clip. The volume ceiling is my sum: a full-scale square wave, 1.41 V peak at the DAC's 1 V rms full
scale (AVDD/3.3, page 8), × 0.71 (−3 dB) × 1.40 × 2 for the bridge comes to 2.80 V rms across the speaker, about
0.98 W into 8 Ω. A sine at full scale then gives about 0.5 W. At the ceiling the speaker draws about 1.15 W from 5 V,
about 230 mA, on the Pi's own 5 V pins. For: every number is sourced or summed from the sheet, it holds for the worst
waveform an alarm tone can be, and nothing in it is a setting. Against: about 3 dB quieter for a sine than (c) would
allow.

**(b) A ceiling at half that, 0.5 W for any waveform.** The pattern is the same derating, with more margin. For: more
room from the shutdown and the beads. Against: a quieter alarm, and nothing read today says 1 W is unsafe for the
chip, so the margin buys nothing a source asks for.

**(c) No ceiling below the chip's own**, leaning on clipping at the rail and the heat shutdown. Against: the
shutdown clears itself and can't be seen, a clipped tone draws up to about 0.7 A from the Pi's 5 V (a sum), and record
0004 says a protection is held in code, never left to chance or a setting.

### The pick: (a)

The driver holds the ceiling above as constants, writes it at start and refuses any request above it. For the
longest play, the WM8960 sheet gives no time limit at 1 W, so the hardware sets no number, and I won't invent one. The
driver still holds a bound in code, and N2.2.1's plan already says its number waits for a documented requirement
before the real alarm is commissioned; until then a test sets it. What the hardware needs is proof that continuous
play at the ceiling doesn't trip the invisible shutdown, so the bench proof below includes a soak.

**The bench proof.** First, the board's version and 0x1A, as the map's step 1. Then a full-scale 1 kHz square tone at
the ceiling, played without a break for 30 minutes or the longest-play bound once it is chosen, whichever is longer,
with the tone heard at 1 m throughout. A gap in the sound means the shutdown acted, and that fails it. The level
across the speaker is measured once, which needs a true-RMS meter and a small low-pass filter in front of it, since
a class D output is a fast square wave a plain meter misreads. Which meter Louis has I don't know, so that measurement
is left open. The pass mark is no gap, and 2.83 V rms or less. None of it has been run.

## Found on the way

The board's micro USB socket and the Pi's 5 V pins are one net with no diode (the Eagle source's `VDD_5V`), so a USB
supply plugged into the ReSpeaker while the converter feeds the Pi puts two supplies in parallel. The wiring review
should say never to plug it in the Eye.

The button on GPIO17 is settled by the Eagle source: R4, 10 kΩ, pulls GPIO17 up to 3.3 V, and the button K1 joins it
to ground, so a press reads low. Pins.md still calls the resistor's value and direction unverified, and can be
corrected the next time it is touched.

The LEDs run from the board's 5 V (R7, 0 Ω, to the 5 V net; the 3.3 V option R9 isn't fitted), while their data comes
from the Pi at 3.3 V through 10 Ω. Whether an APA102 at 5 V reads 3.3 V as high I haven't checked: its sheet wasn't
read. If it doesn't, the LEDs may light at random instead of dark, which the bench's "dark after boot" shows.

Two handles on `/dev/spidev0.0` share one mode, because spidev keeps the mode on the device, not the handle (spidev.c),
and dotnet/iot sets it once when it opens (UnixSpiDevice.cs). So the LEDs (no chip select) and the thermal sensor
(chip select on GPIO7) can't both hold the bus open at once, or the last to open sets the mode for both. The thermal
sensor isn't bought, so this waits, but one owner of the bus is a point for the software architect, like A3 for the
angle reader.

## Left open

Which ReSpeaker version arrives, until it is on the bench. The speaker's lowest impedance and the ferrite beads'
current rating, neither stated. How the WM8960's heat shutdown recovers. The meter for the level across the speaker.
The longest-play number, which is the alarm's requirement and not the hardware's. Where the shared SPI check and the
bus's one owner live, which is the software architect's. That System.Device.Gpio 4.3.0 picks `RaspberryPi3Driver` on
a Zero 2 W as `main` does. The 5 V budget with the speaker's 230 mA added, for the wiring review.

## Sources

Read on 22 December 2026:

- Wolfson WM8960, Production Data Rev 4.2, August 2013, https://cdn.sparkfun.com/assets/a/3/a/7/4/WM8960_datasheet_v4.2.pdf :
  pages 1, 5, 8, 38, 39, 42, 46 and 47 (tables 25, 28, 31 and 32) and 63.
- Seeed ReSpeaker 2-Mics Pi HAT v1.0, schematic PDF and its Eagle source, dated 16 August 2017,
  https://files.seeedstudio.com/wiki/MIC_HATv1.0_for_raspberrypi/src/ReSpeaker%202-Mics%20Pi%20HAT_SCH.pdf and
  https://files.seeedstudio.com/wiki/MIC_HATv1.0_for_raspberrypi/src/ReSpeaker%202-Mics%20Pi%20HAT_SCH.zip ; the nets
  were read from the Eagle file, since the PDF's picture was too small to trace.
- Seeed's wikis: https://wiki.seeedstudio.com/ReSpeaker_2_Mics_Pi_HAT/ ,
  https://wiki.seeedstudio.com/ReSpeaker_2_Mics_Pi_HAT_Raspberry/ ,
  https://wiki.seeedstudio.com/respeaker_2_mics_pi_hat_raspberry_v2/ and
  https://wiki.seeedstudio.com/how-to-distinguish-respeaker_2-mics_pi_hat-hardware-revisions/ .
- PiShop, https://www.pishop.co.za/store/respeaker-2-mics-pi-phat_0 (price, stock and description as quoted above).
- Raspberry Pi's kernel, branch rpi-6.12.y, https://github.com/raspberrypi/linux/tree/rpi-6.12.y : the overlays README
  (`spi0-1cs`, `spi0-2cs`, `w1-gpio`, `wm8960-soundcard`), `spi0-1cs-overlay.dts`, `spi0-2cs-overlay.dts`,
  `w1-gpio-overlay.dts`, `bcm2710-rpi-zero-2-w.dts`, `bcm283x.dtsi`, `bcm270x.dtsi`, `drivers/spi/spi.c`,
  `drivers/spi/spi-bcm2835.c`, `drivers/spi/spidev.c` and `sound/soc/codecs/wm8960.c`.
- dotnet/iot, branch `main`, https://github.com/dotnet/iot : `GpioController.cs`, `SpiConnectionSettings.cs` and
  `UnixSpiDevice.cs`, under `src/System.Device.Gpio/System/Device/`.
- In this repository: [the pins](../../pins.md), [the data sheets](../datasheets.md), [the bench motor
  kit](../../bench-motor-kit.md), `src/Nagwag.Devices.Drivers/Presence/Hardware/Gpio/GpioLines.cs` and
  `Directory.Packages.props`; and N2.2.1's plan in the planning repository, for the alarm's longest sounding time.

---

[Docs index](../../../../../docs/README.md) · Related: [the pins](../../pins.md), [the data sheets](../datasheets.md), [the bench motor kit](../../bench-motor-kit.md)
