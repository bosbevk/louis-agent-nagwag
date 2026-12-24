# Board sizes, two lights, and what to buy now and last

A proposal from the electronics engineer, 2026-12-21. Nothing is ordered, drawn or measured. Prices include VAT and
leave out delivery.

*Its pins for GPIO6, 8, 24 and 25 were replaced on 23 December 2026 by [the Eye's shared pins](the-eyes-shared-pins.md): GPIO8 and GPIO25 belong to the motors' switch for good, GPIO6 is kept for the top light's command, and both lights' read-backs go to a second ADS1115 at 0x49. GPIO24 is kept for the body's 1-Wire line.*

## Board sizes for the mechanical engineer

| | Light board | Power board | Sensors' board | Air sensor's board |
|---|---|---|---|---|
| Size | **90 × 70 mm** | **80 × 50 mm** | **70 × 50 mm** | **12 × 10 mm** |
| Height above the board | 20 mm | 18 mm | 15 mm | 6 mm |
| Room under the board | 4 mm | 4 mm | 4 mm | 2 mm |
| Holes, 3.2 mm for M3 | four, 82 × 62 mm apart | four, 72 × 42 mm apart | four, 62 × 42 mm apart | none, held in a clip |
| Wires leave by | screw terminals on one long edge, the Pi's pins on the other | screw terminals on both long edges | screw terminals on one long edge, the Pi's pins on the other | three wires on one short edge |

- **These sizes are worked out from the parts' own sizes, not from a layout.** Allow 5 mm more each way until the
  circuit is drawn and reviewed.
- **All boards are 1.6 mm perforated board,** cut from two 90 × 150 mm sheets. The holes are drilled 4 mm in from the
  edges. Keep 3.5 mm around each hole free of parts.
- **The light board is bigger than the draft's 98 × 31 mm.** It won't fit above the Pi on the back lid as drawn: its
  70 mm and the Pi's 30 mm need more than the 94 mm inside. A 110 × 58 mm board holds the same parts, but then each
  light needs its own sheet.
- **The power board takes the place of the draft's power tray.** The motors' angle reader moves from that tray to the
  sensors' board.
- **The sensors' board keeps the 70 × 50 × 15 mm the draft assumed.**
- **The top light needs a second light board later, the same size.** Leave a place for it, or put it in the top
  light's own housing.
- **The screws face the open back,** so a wire comes off with a screwdriver. Nothing is soldered into the housing.

**The heat sensor needs a place again.** It stays in the design, but draft 0.3's ball has none. By a rough sum the
camera, the light and its 65 × 30.5 mm board don't fit side by side in an 88 mm ball.

## Why not a board for each resistor

About 60 small parts would need about 60 boards, 60 holders and more than 120 extra wires. Every wire is one more thing
that can come loose, and the latch and the watchdog need short wires so noise doesn't trip them. Shared boards still do
what Louis asked: no small part hangs on a wire, and every board has a holder and a place.

**It is three boards and not one,** because the 24 V and the switching must stay away from the sensors' quiet wires. The
air sensor gets its own tiny board, since it has to sit beside the camera.

## What sits on each board

The values start from the infrared circuit in `ir-driver`. The drawing settles them.

**Light board, one for each light**

| Part | For |
|---|---|
| LDD-700H driver, with a free spot for a 2N3906 | gives the LED a steady 700 mA. The spot is for a BuckPuck, whose off pin works the other way round. |
| 74HCT4538 watchdog, 1 MΩ, five 2.2 µF | goes dark when the heartbeat stops |
| 74HCT74 latch, 1N4148 diodes | stays dark until a new command |
| IRF9540 switch, two 15 V zeners, four 2N7000 | cuts the 24 V, and holds the driver's off pin low |
| 2.7 kΩ × 3, 10 kΩ × 10, 100 kΩ × 4, 220 Ω × 4, 15 kΩ | input resistors, pull-downs that mean "dark", and the read-backs |
| INA219 current sensor, in the driver's minus wire | shows whether the light is really on |
| 100 nF × 5, 10 µF | steady the chips' supply |
| Terminals | 24 V in, LED, 60 °C switch |

**Power board, shared by everything on 24 V**

| Part | For |
|---|---|
| 1N5822 diode, 1.5KE30CA clamp, 100 µF | swapped wires, and spikes from the pack |
| Three fuses on the board: 1 A, 1 A, 2 A | ball light, top light, motors. A short in one leaves the others working. |
| 5 V 2.5 A converter, two 470 µF | feeds the motors and carries their jerks |
| 330 Ω × 2, 10 kΩ × 2 | the motors' two signal wires |
| Terminals | 24 V in, 24 V out twice, two motors, and two pins from the Pi |

**Sensors' board, 5 V and 3.3 V only**

| Part | For |
|---|---|
| 1 kΩ and 100 kΩ | the motion sensor's output, held low if its wire comes loose |
| 1 kΩ × 2 | the tracking radar's two data wires |
| 4.7 kΩ | the one pull-up for both temperature sensors. If the bought probe has its own, one is left off. |
| ADS1115, 1 kΩ × 2, 100 nF × 2 | reads the motors' angles and smooths them |
| 100 nF × 3, 10 µF | steady the supply |
| Room for one more 10-way terminal | the heat sensor's wires, later |

**Air sensor's board:** the bare DS18B20 and its three wires.

## The two lights

- **In the ball, now:** the 3 W star behind the 45° lens.
- **On top, last:** the 10 W LED at 700 mA behind the 44 mm lens. It was too big for the ball, and on top there is
  room. It lights straight ahead and doesn't turn with the ball.

| | Ball light | Top light |
|---|---|---|
| Shows a person to, ahead / edge | 7.6 / 3.5 m | 16 / 7.4 m |
| Shows a face to, ahead / edge | 2.4 / 1.1 m | 5.0 / 2.3 m |
| Heat | 2.0 W, 2.1 W at worst | 6.8 W |
| Can stay on | in a closed plastic ball 9 min at 25 °C and 7.5 at 30 °C; all the time with draft 0.3's metal back, by calculation | not known until its metal is designed |
| Safe to stare at from | 0.6 m, or 0.75 m if it is as bright as the shop's other figure | 1.25 m |

**Until the top light comes, the Eye sees less than planned:** a face to about 2.4 m, against 4.1 m with four LEDs. The
top light's reach is a sum, and its lens has never been tried on this LED.

### Buy the supply once

**Buy the 24 V 1.5 A pack now, and let both lights and the motors share the power board.** Together they need about
21 W of its 36 W.

| | Shared, 24 V now (pick) | Apart, 12 V now and 24 V later |
|---|---|---|
| Pack and plug adapter now | R200.80 | R79.80 |
| Pack and plug adapter later | nothing | R200.80 |
| A second set of input protection later | nothing | about R37 |
| **In the end** | **R200.80** | **about R317** |

Sharing costs R121 more now and saves about R116 in the end. If the top light were never bought, 12 V would have been
cheaper. If the shared pack fails, both lights go dark.

**The light boards themselves aren't shared,** because one stuck chip would then remove the protection from both lights.

### Each light goes dark by itself

*Three pins in this table are replaced, by [the Eye's shared pins](the-eyes-shared-pins.md). The top light's command is GPIO6, not GPIO8. The ball light's read-backs aren't on
GPIO25 and GPIO6: both lights' read-backs go to the second ADS1115, at 0x49. The warning below that GPIO8 may start high now goes for
GPIO6, and [the pins page](../../pins.md#what-the-lights-drawings-must-hold) has the pull-down it needs.*

| | Ball light | Top light |
|---|---|---|
| Command | GPIO27 | GPIO8 |
| Its own latch, read back | GPIO25 | a spare input of the ADS1115 |
| Its own 24 V switch, read back | GPIO6 | the other spare input of the ADS1115 |
| Its own watchdog chip | yes | yes |
| Its own 60 °C switch, which clears its latch | in the ball | on top |
| Its own current sensor | address 0x41 | address 0x44 |
| Its own temperature sensor, on GPIO4 | yes | yes |
| Its own fuse | 1 A | 1 A |

- **Two lines are shared:** the heartbeat on GPIO22 and the inhibit on GPIO26. Losing either one darkens both lights.
- **The heat sensor keeps its pins:** GPIO5, 7, 9, 10, 11 and 16, and address 0x40.
- **GPIO8 may start high when the Pi starts.** The board's own pull-down has to hold it low, and the latch ignores a
  command that was already on. The bench must show both.
- **GPIO8 is also the usual select pin of the data line the heat sensor uses.** The Pi's settings must release it first.
- **The ball light also stops** when the air at the camera reaches 48 °C.
- **Every test in `parts.md`'s table is done for each light.**

### The driver, with one left

| Driver at Rabtron | Price | Stock | Fits |
|---|---|---|---|
| **LDD-700H** | R120.75 | 1 | both lights; takes 56 V |
| BuckPuck 3023-D-E-700 | R232.02 | 1 | 700 mA, but takes 32 V at most |
| BuckPuck 3021-D-E-350 | R304.75 | 10 | the ball light at half current, so roughly three quarters of the reach; also 32 V at most |

**The ball light takes the LDD-700H.** If it is gone, a BuckPuck is the way back, but not yet on 24 V: our clamp could
let 41 V through, and that has to be solved in the drawing first. The top light waits for new LDD-700H stock or for the
same fix. Rabtron is closed until 4 January 2027.

## Buy now

| Part | Shop | Qty | Price | Stock |
|---|---|---|---|---|
| [3 W white star](https://www.rabtron.co.za/high-power-leds/4508-3w-high-power-led-white-160180lm.html) (1 spare) | Rabtron | 2 | R70.00 | 102 |
| [45° lens](https://www.rabtron.co.za/high-power-led-lenses-optics/7383-high-power-led-lens-45-deg.html) (1 spare) | Rabtron | 2 | R23.00 | 66 |
| [LDD-700H](https://www.rabtron.co.za/700ma-led-drivers/10662-led-driver-mean-well-ldd-700h.html) | Rabtron | 1 | R120.75 | 1 |
| [24 V 1.5 A pack](https://www.pishop.co.za/store/power-supply-power-adapter-24v--15a-dc-jack-output-od-55mm-id-21mm-available-in-eu-plug), R189.90, and a plug adapter, R10.90 | PiShop | 1 each | R200.80 | 4; adapter not read |
| [60 °C switch](https://www.communica.co.za/products/ksd-60) | Communica | 1 | R36.22 | as in `parts.md` |
| [INA219](https://www.pishop.co.za/store/ina219-i2c-interface-high-side-dc-current-sensor-breakout-power) | PiShop | 1 | R28.90 | 13 |
| DS18B20: [probe](https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras) R34.90, [bare](https://www.pishop.co.za/store/ds18b20-temperature-sensor-to-92) R21.90 | PiShop | 1 each | R56.80 | 54 and 643 |
| The small parts in `parts.md`, with one board sheet | Communica | | R275.56 | as in `parts.md` |
| **The ball light** | | | **R812.03** | |
| Extra parts for the boards, below | | | R162.52 | |
| Camera, R495.90, and sound, R460.09 | | | R955.99 | as in `parts.md` |
| **Needed** | | | **R1,930.54** | |
| Two motors R284.00, angle reader R48.90, 5 V converter R162.90 | | | R495.80 | 4, 40 and 9 |
| [Tracking radar, LD2450](https://make.net.za/product/hi-link-ld2450-24ghz-radar-sensor/) | Make Electronics | 1 | R174.00 | 1 |
| **Buy now, with the motors, in total** | | | **R2,600.34** | |

**The extra parts for the boards**

| Part | Shop | Qty | Price |
|---|---|---|---|
| [Second board sheet, 90 × 150 mm](https://www.communica.co.za/products/bmt-d-s-protoboard-9x15cm) | Communica | 1 | R27.00 |
| [Screw terminal, 10-way, 2.54 mm](https://www.pishop.co.za/store/254mm-pitch-pcb-screw-terminal-block-connector-10p-terminals-150v-6a-for-26-18awg-cable--copy) | PiShop, 21 in stock | 2 | R51.80 |
| [Screw terminal, 2-way, 5.08 mm](https://www.communica.co.za/products/czm5-08-2e) | Communica | 5 | R18.95 |
| [Screw terminal, 3-way, 5.08 mm](https://www.communica.co.za/products/czm5-08-3e) | Communica | 2 | R12.08 |
| [Fuse holder for a board](https://www.communica.co.za/products/cq200pt) | Communica | 3 | R34.14 |
| [2 A fuse](https://www.communica.co.za/products/2a-5x20-f-b) (1 spare) | Communica | 2 | R4.84 |
| [470 µF 16 V](https://www.communica.co.za/products/470uf-16vr) | Communica | 2 | R3.10 |
| [100 nF](https://www.communica.co.za/products/x7r0104k52t) | Communica | 6 | R12.78 |
| [10 µF 63 V](https://www.communica.co.za/products/10uf-63vr) | Communica | 1 | R0.69 |
| [MFR25F resistors](https://www.communica.co.za/products/mfr25f-1k0) | Communica | 20 | R8.00 |
| [40-way pin header](https://www.communica.co.za/products/708401) | Communica | 1 | R6.90 |
| The in-line fuse holder in `parts.md`, no longer needed | Communica | -1 | -R17.76 |
| **Total** | | | **R162.52** |

## Buy last

| Part | Shop | Qty | Price | Stock |
|---|---|---|---|---|
| [10 W LED, 9 to 12 V](https://www.communica.co.za/products/bdd-rect-power-led-white-10w-12v) (1 spare) | Communica | 2 | R98.00 | available, no count |
| [44 mm lens kit](https://www.communica.co.za/products/acm-44mm-high-powr-led-reflector) | Communica | 1 | R119.00 | available, no count |
| LDD-700H | Rabtron | 1 | R120.75 | none left after the ball light |
| 60 °C switch, INA219, DS18B20 probe | as above | 1 each | R100.02 | as above |
| Small parts for its light board, without what the power board already has | Communica | | R215.16 | as in `parts.md` |
| **The top light, without its metal and housing** | | | **R652.93** | |
| [Heat sensor, 80 × 62](https://www.pishop.co.za/store/long-wave-ir-thermal-imaging-camera-module-8062-pixels) | PiShop | 1 | R1,670.52 | 4, from `parts.md` |
| Its 10-way screw terminal | PiShop | 1 | R25.90 | 21 |
| **The heat sensor** | | | **R1,696.42** | |
| **Buy last, in total** | | | **R2,349.35** | |

**Everything, now and last, comes to R4,949.69.** The heat sensor's price and stock are the ones `parts.md` read
earlier today.

## The tracking radar

**Pick: the Hi-Link LD2450, and it takes the place of the LD2410C in the Eye.** Nothing in its manual makes it the wrong
part. The Eye needs only a direction, and it gives one ten times a second.

**Before ordering:**

- **The shop lists the module alone, with no cable.** Ask for a 4-wire cable for its 1.5 mm socket.
- **The shop closes on 22 December at 12:30** and opens again on 6 January.

| | LD2450 | RD-03D, second source |
|---|---|---|
| Price and stock today | R174.00, 1 at [Make Electronics](https://make.net.za/product/hi-link-ld2450-24ghz-radar-sensor/) | R220.00 with VAT, not available at [Communica](https://www.communica.co.za/products/bdd-rd-03d-24ghz-radar-sensor) |
| Sees | 6 m, 60° each side, 35° up and down | 8 m in the open, 60° each side, 30° up and down |
| Draws | 5 V, 120 mA; supply over 200 mA | 5 V, 92 mA; supply over 200 mA |
| Data | 256000 baud, 3.3 V | 256000 baud, 3.3 V |
| Size | 15 × 44 mm | 15 × 44 mm |
| Socket | 4 pins, 1.5 mm apart | 4 pins, 1.25 mm apart |

**With both in stock I would still take the LD2450,** because we have its full serial protocol. We couldn't open the
RD-03D's, so whether one driver reads both isn't known. One holder may suit both, but the cable differs.

**Why it replaces the LD2410C**

- **The Pi's header has one serial port,** on GPIO14 and 15, and the LD2450 speaks only over serial.
- **The LD2410C on its output wire alone isn't enough.** Our driver checks its health from its serial data, and
  [record 0017](https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md)
  counts a reading only while that check works.
- **Both makers warn against 24 GHz radars close together,** and the body is only 132 mm wide.
- **What we lose** is the LD2410C's own reading of a person who stands still. The motion sensor stays, so two sensors can still wake the Eye.
- **The other way** keeps both, with the LD2450 on the Pi's USB port. That adds about R102: an
  [FT232RL adapter](https://www.pishop.co.za/store/geekcreit-ft232rl-ftdi-usb-to-ttl-serial-converter-adapter-module)
  R41.89, a [USB adapter](https://www.pishop.co.za/store/pi-zero-usb-adaptor-white-usb-otg-host-cable) R19.90 and a cable R40.25.

**Wiring:** 5 V, ground, its TX to GPIO15 and its RX to GPIO14, each through 1 kΩ on the sensors' board. GPIO24 comes
free, so one of the top light's read-backs can go there. *Replaced by [the Eye's shared pins](the-eyes-shared-pins.md): it goes to the body's 1-Wire line.*

**Turn its Bluetooth off first.** It is on when it leaves the factory. The protocol has a command for it, and the setting
stays after a power cut.

**For the mechanical engineer**

- **It sits still in the body,** facing forward, not in the ball. The makers say 1.5 to 2 m high.
- **It needs no hole.** In front goes flat plastic with no metal or metallic paint, 3.0 to 4.4 mm thick. The draft's 4 mm
  front suits it. The radar sits 12.4 mm or 18.6 mm behind the plastic, within 1.2 mm.
- **It feels movement behind it too.** Hi-Link suggests a metal plate at its back, which also hides the motors.
- **Holes:** the manual's text gives none, and its drawing couldn't be opened here. Hold it by its edges and measure it.

**What it can and can't tell**

- **Someone standing still** may drop out. It is made to follow movement. No target means "nothing seen", never "nobody there".
- **A cat, a dog or a moving tree** can be a target too. The manual names animals and moving plants as trouble. The camera and the AI decide what it is.
- **Rain** isn't in the manual, and the shop calls it mainly an indoor sensor. The bench has to try it outside.
- **The ball turning nearby** may show as a target. Anything closer than about 0.5 m is ignored, to be tuned.
- **It gives no height,** so it says how far to turn and not how far to nod.
- **Three targets** means up to three places at once. The head turns to the nearest one first. If the AI sees no person
  there, it tries the next. Which goes first is a setting.

**Sonar stays out.** Ours give one distance and no outline, reach a clothed person to about 2 m by our guess, and click
at 40 kHz, which [dogs and cats hear](https://www.lsu.edu/deafness/HearingRange.html).

## Not confirmed

- **Every board size,** until the circuit is drawn, laid out and reviewed.
- **The bought modules' hole spacing** and the pack's plug.
- **The top light's lens** on its LED, its cooling, and its two read-backs through the ADS1115, which are slower than a pin.
- **The radar's cable,** its behaviour outdoors, and which way round it must sit.
- **The microphone board's address** on the shared line, so that nothing else uses it.
- **Eye safety.** The distances are sums. A qualified person has to assess both lights, also when they are on together.
