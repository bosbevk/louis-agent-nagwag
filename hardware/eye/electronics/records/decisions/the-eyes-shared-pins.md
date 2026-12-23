# Who gets the Eye's shared pins, the electronics engineer's pick

*The electronics engineer, 23 December 2026, Opus 5.6 at high effort, under /investigate-a-finding, with /design-a-circuit and
/buy-the-hardware.*

**Nothing here is drawn, bought, built or measured.** Nothing in it reaches the siren, a relay or the armed state. It does set the
pins of two protections, the motors' switch and the lights' read-backs, so the electronics reviewer read it on 23 December 2026.
[His review][review]: "the pick is sound, and N7.4 may be drawn on this pin map", under conditions. They are in the table of
[what each step must do](#what-each-step-must-do), with their values in
[the pins page](../../pins.md#what-the-lights-drawings-must-hold).

The finding: some header pins of the Pi had two users. The bench's motors' switch taps GPIO8 and reads GPIO25, while the finished
Eye's page gave GPIO8 to the top light's command and GPIO25 to the ball light's latch.

## The pick

1. **The bench has no clash.** Its wiring stays as planned, as long as SPI stays off.
2. **The motors' switch keeps GPIO8, its heartbeat, and GPIO25, its sense, for good,** on the bench and in the finished Eye. The
   lights aren't drawn yet, so they move:
   - The ball light's two read-backs go to a second ADS1115 at 0x49. That frees GPIO25 and GPIO6.
   - The top light's command takes GPIO6.
3. **N7.4, the light's circuit, holds to this before its drawing goes to review.**

This replaces part of four earlier files, and each says so at its top. [n7.7-s2-s4.md](n7.7-s2-s4.md)'s R2 put the switch's sense on the second ADS1115 and left the
finished Eye's heartbeat open. [two-lights-and-boards.md](two-lights-and-boards.md) gave GPIO8 to the top light's command and
GPIO25 and GPIO6 to the ball light's read-backs. [drivers-map-a5-a7-a8.md](drivers-map-a5-a7-a8.md) names GPIO8 as the top light's in the
finished Eye. Its check that SPI doesn't hold GPIO8 still stands, now for the motors. [n7.5.2-e1.md](n7.5.2-e1.md) left the
finished Eye's heartbeat open too, and lists GPIO6 and GPIO25 as the light's.

## Three options

**A, the pick. Both of the switch's lines keep real pins, and the light's read-backs move.** *Pattern: a dead man's switch on its own
wire, with the slow checks on the shared bus.*

- **For:** no planned bench wire moves, and only undrawn circuits change. The sense is the fast one: the driver times it at each
  start, and a person judges 0.40 to 0.85 s from it. The light's watchdog takes 6 to 10 s, so its read-backs can wait some
  milliseconds. The light already leans on I2C for its current sensor, and a pass that can't be trusted makes no heartbeat. What
  turns it off (its watchdog, its latch, its 60 °C switch and the inhibit on GPIO26) uses no bus. Each read-back gets an input of its
  own, so the top light's trick of four levels on one input goes away.
- **Against:** one more module, R48.90, with ten joints to solder, and one more board on the I2C bus. If that reader dies, both
  lights go dark, which is the safe way. Once SPI is on, GPIO8 needs `spi0-1cs,cs0_pin=7` for good.

**B. The heartbeat goes through an I2C pin expander, the MCP23017, and the sense to the second ADS1115.** *Pattern: port expansion on a
shared bus.*

- **For:** it needs no header pin. A hung bus or a dead program makes no edges, so the switch opens. It isn't unsafe in itself.
- **Against:** any part that hangs the bus cuts the motors. Linux waits 1 s by default for a stuck transfer, and the switch's
  shortest time is 0.35 s. The loop's own thread would be stuck in that wait. It also puts a chip with its own memory between the
  loop and the protection, so the switch must be proved again.

**C. Share GPIO22, the lights' heartbeat, and put the sense on the second ADS1115.** *Pattern: one shared dead man's line.*

- **For:** no pin and no expander.
- **Against:** it breaks [decision record 0004](../../../../../docs/adr/0004-a-devices-limits-live-in-the-device.md#exceptions), which wants
  the edges from a completed pass of the head's driver's own loop. The lights' loop would keep the motors powered after the head's
  loop hangs.

**A variant of A, turned down: swapping GPIO6 and GPIO8.** SPI could then never reach the heartbeat, and it would cost one setting, one
wire and a new proof. I didn't pick it, but left it to the reviewer, and he advises against it. It would put the heartbeat on header
pin 31, beside pin 33 and opposite pin 32, the two motors' pulse pins. The Pi's hardware goes on making those pulses after the program
has died. So one slipped plug or one bridge of solder could feed the heartbeat with nobody driving, which is the very thing the switch
must catch. GPIO8 is header pin 24, and its neighbours there go quiet when the program that uses them stops. So GPIO8 stays, and
N7.7.2's check refuses to run the motors while SPI holds it.

## Does the light still need its latch's read-back?

**Yes, but not a pin.** Dropping infrared dropped the LEDs and not the rule: record 0004 still says that a cleared protection never
relights by itself, and that is the latch's job. The read-back finds a latch that is stuck on.

It is a slow check, for two reasons. The lights' port in our code, `ILightsHardware`, reads one output back and names no latch. And the
24 V switch's read-back probably shows most stuck latches when the inhibit is pulled. The white light's circuit isn't drawn, so N7.4's
drawing may still show that the latch's read-back can go.

## What each step must do

| Step | What it must do |
|---|---|
| **N7.7.2**, before a motor first runs | The driver refuses to start while the main SPI bus holds GPIO8. The refusal is written, in `GpioHeartbeatLine`, but no program makes it yet, so until then only the commands of [the switch's page](../../motor-switch/README.md#build-it-in-this-order) guard the pin. It is shown by turning SPI on without the overlay: the driver must refuse |
| **N7.7.5**, once, on the two real probes | Tries each at 10 bits, since some copies of the DS18B20 stay at 12. **The 24 V is out and the service is stopped.** Each probe is set to 10 bits and saved with `echo save > eeprom_cmd`, loses its power for 10 s, and must still say 10. An error on setting it means a copy that stays at 12. Then each is put back to 12 bits, saved and read again, since the bench runs at 12. **Never save by writing `0` to `w1_slave`:** the kernel then waits 750 ms again. The typed lines are in [the embedded engineer's pick][probes], in the private planning repository |
| **N7.4**, before its review and before a light's wire meets the Pi | Both read-backs on 0x49, and GPIO25 left alone. Its drawing holds [the read-backs' values](../../pins.md#what-the-lights-drawings-must-hold): 150 kΩ over 10 kΩ for the 24 V, 10 kΩ over 10 kΩ for the latch, both on the light's board, 10 kΩ in series at the reader's end, and a reader fed from 3.3 V. Its two probes, on the light's plate and in the air by the camera, follow [the motors' rule for a genuine DS18B20+](n7.7-genuine-probes.md) before either is bought, since each one's reading protects a part (added 24 December 2026). They measure at 10 bits, and its own time limits are set anew, since today's were the infrared light's |
| **N7.7.3**, before the power board is drawn or its tray printed | The switch drawn for the finished Eye, with its place, its wires and its plug, and the heartbeat's track kept away from both pulse tracks. **The circuit itself gives no power when the 24 V comes back with GPIO8 left high,** since nobody reads the pin there first ([why](n7.7-h1-switch.md#gpio8-high-when-the-24-v-comes-back), added 24 December 2026). The motors' probes at [10 bits, saved and checked at each start](../../pins.md#the-1-wire-lines-and-their-probes), and where they sit |
| The first of N7.12.3 and N7.8, which turn SPI on | The overlay goes in first. Step 1 of [the switch's page](../../motor-switch/README.md#build-it-in-this-order) then expects one chip select, on GPIO7, and not `disabled` |
| **N7.10** | The top light's command on GPIO6, and a pull-down of 4.7 kΩ, never more than 10 kΩ, at its board's end of the wire, since the Pi pulls that pin high as it starts |
| **N7.11** | GPIO24 changes from the LD2410C's OUT to the body's 1-Wire, and the turning motor's probe moves to it |

## The claims checked

| Claim | Verdict |
|---|---|
| GPIO25 has two users | true, once the light joins the motors |
| GPIO8 has two users | true, once the top light comes |
| GPIO24 has two users | true on paper only. The body's 1-Wire isn't fitted while the LD2410C is there |
| "Only GPIO8 stays free", as the wiring review said | false since the motors' switch |
| GPIO6 behaves like GPIO8 at power-up | true: the BCM2835 manual pulls both high by default |

## Not confirmed

- **Where the switch goes in the finished Eye.** The power board is drawn at 80 × 60 mm without it. Its plug to the sensors' board
  has five wires. I take those to be two pulses, two angles and ground, though no page says so. The switch needs two more, and its
  heartbeat should run beside a ground.
- **The I2C pull-ups.** Six boards could end up on the bus. [The pins page](../../pins.md#the-i2c-bus) now allows four 10 kΩ pairs, and
  [a meter check](../../pins.md#when-the-boards-arrive) settles what the real boards bring.
- **Four probes at 10 bits.** At 12 bits they don't fit on one line, by the kernel's source and by sums: a motor's reading could wait
  up to 2.3 s, and the head allows 1.5 s. The embedded engineer picked [10 bits, saved in each probe][probes], and two lines once
  GPIO24 is free. Whether PiShop's probes take 10 bits and keep them, and the real times, are the bench's to show.
- **The motors' own probes in the finished Eye.** Record 0004's bench exception asks for one on each motor's case. Their lines are
  settled now, the nodding motor's on GPIO4 and the turning motor's on GPIO24. Where they sit isn't drawn. That is N7.7.3's.

## Sources, read 23 December 2026

- TI ADS1115, SBAS444E, December 2024: https://www.ti.com/lit/ds/symlink/ads1115.pdf . 8 to 860 readings a second, inputs at most
  0.3 V above the supply, and 0x49 with ADDR to VDD.
- Microchip MCP23017, DS20001952D, for option B: its pins start as inputs.
- The BCM2835 peripherals manual, its table of default pulls: https://datasheets.raspberrypi.com/bcm2835/bcm2835-peripherals.pdf
- Raspberry Pi's kernel, rpi-6.12.y: the Zero 2 W's device tree, the overlays README, `i2c-bcm2835.c`, `i2c-core-base.c` for the 1 s, and
  `w1_therm.c`.
- The switch's times are from [n7.7-h1-switch.md](n7.7-h1-switch.md), which rests on TI's SCHS123E. That sheet wasn't opened again.
- PiShop's ADS1115 page: R48.90, 39 in stock. The line is in [the order list](../../order-list.md#order-later-and-what-each-waits-for).
- **Not read:** Raspberry Pi's documentation page on the header, which answered 403.

---

[Docs index](../../../../../docs/README.md) · Related: [the pins](../../pins.md), [the motors' switch](../../motor-switch/README.md), [the wiring and electrical review](../../wiring-and-electrical-review.md), [the records](../README.md)

[review]: https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/reviews/electronics/the-eyes-shared-pins-review-1.md
[probes]: https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/picks/embedded-engineer/n7.7.2-four-probes-and-the-watchdogs-words.md
