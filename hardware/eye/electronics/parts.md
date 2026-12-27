# The Nagwag Eye prototype: the electrical parts list

This is a reference: the Eye's electrical parts, what each is for and what it measures, with each price read
on the shop's own page on the date beside it. What is already ordered is in
[the order list](order-list.md#ordered-for-the-bench); Louis buys. The page starts with what he has. Then it takes the
new camera, the white light (whose four-LED list is replaced and not to be bought), the thermal sensor, the motors, the
tracking radar, the audio and the temperature probes one at a time, and says what each holder has to fit. Which driver in
our software runs each part is in [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md). The
infrared parts come last, as a reference only: **the Eye has no infrared light, so buy and build nothing infrared.**
The casing's mechanical parts (printer and filament, cooling, screws, glue, cut acrylic) are in
[the mechanical parts list](../parts.md), the wiring and the electrical review are in
[the wiring and electrical review](wiring-and-electrical-review.md), and the step-by-step how-tos are in
[the guides](../guides/README.md). The pins are in [the pins file](pins.md), the longer order list is [the order list](order-list.md) and the bench motors are in [the bench motor kit](bench-motor-kit.md).

![The electrical parts at a glance: what is already his, the camera on order, the other parts on order, the parts still only proposed, and the infrared parts that aren't used](diagrams/parts-overview.svg)

## Already his (PiShop order and Takealot, 2026-12-14)

| What he has | Notes |
| --- | --- |
| Pi Zero 2 WH with the acrylic kit and 64 GB card | the Eye's Pi |
| Camera Module 3 NoIR Wide, with the 200 mm 22-pin cable | broken, and [the new camera](#the-replacement-camera) takes its place; the cable is kept |
| A spare camera ribbon, still in its packaging (Louis, 23 December 2026) | the second ribbon, beside the one kept from the broken camera. Its kind isn't read off the packaging yet: the Pi Zero needs a Standard–Mini, 22 pins at the Pi's end |
| HC-SR501 PIR, LD2410C radar | the PIR in the bench run of 20 December 2026; a second HC-SR501 is ordered ([the order list](order-list.md#ordered-for-the-bench)) |
| Two 940 nm 5 mm LED kits | infrared, not used |
| Two 330 Ω ±5%, 0.5 W resistors, and two 1 kΩ resistors | the 330 Ω pair is the spare way for [the radar's TX](connect-the-pir-and-radar.md); the 1 kΩ pair sits in the PIR's and radar's OUT wires |
| 10 kΩ and more 1 kΩ resistors | how many isn't recorded; each is checked by meter or colour bands before use |
| The one Pi 5 V micro-USB supply, insulated jumper sockets, breadboard, wire and heat-shrink | the supply's label reads 5.1 V, 2.5 A (read by Louis, 23 December 2026) |

The printer (Flashforge Adventurer 5M Pro) and the filament (1 kg black ASA, 1 kg black PETG) he already has are in
[the mechanical parts list](../parts.md).

## Still to buy, all of it

What is still to buy, with its prices and totals, is only in [the order list](order-list.md).
A part may come from a shop on a `.co.za`, `.net.za` or `.org.za` domain, from Takealot or from RS South Africa, and
only when it ships from South Africa ([decision record 0001](../../../docs/adr/0001-three-standing-rules.md)). The new
housing's printed parts, filament, screws, seals and window are the mechanical engineer's, in
[the mechanical parts list](../parts.md), which is the pipe with a ball's own proposal. None of its parts is counted in
any sum here. The first, infrared casing's list is kept only as [a record](../archive/infrared-prototype/parts.md) and
tells nobody to buy.

## The replacement camera

The Eye's camera is **the standard Camera Module 3**, in place of the broken NoIR Wide. It is
ordered and hasn't arrived yet (Louis, 23 December 2026). Both prices were read on PiShop's own pages on 21 December 2026.

| Part and why | Shop | Qty | Price inc VAT | Stock words, 2026-12-21 | Link |
|---|---|---|---|---|---|
| Raspberry Pi Camera Module 3, standard lens | PiShop | 1 | R495.90 | "261 In Stock" | https://www.pishop.co.za/store/raspberry-pi-camera-module-3-standard-76-lens |
| Camera cable for the Zero, 200 mm, 22-pin to 15-pin (a spare, in no total; **one spare ribbon is in hand**, its kind not read yet) | PiShop | 1 | R18.89 | "53 In Stock" | https://www.pishop.co.za/store/raspberry-pi-5-camera-adapter-cable-200mm |

The shop calls it the 76° camera, which is corner to corner. It sees 66° across and 41° up and down, where the Wide saw
102° by 67°. Its board, its four holes and its lens centre are the same in Raspberry Pi's drawings of the
[standard](https://datasheets.raspberrypi.com/camera/camera-module-3-standard-mechanical-drawing.pdf) and the
[Wide](https://datasheets.raspberrypi.com/camera/camera-module-3-wide-mechanical-drawing.pdf). Its lens is 1.3 mm
shorter, so how it sits behind the window is still to be checked. It has an infrared filter, so it can't see by infrared
light at all. At night it needs light that people can see too.

## The white light

> **Replaced, not to be bought.** On 21 December 2026 Louis decided: "just have a normal light in the ball and keep the
> spotlight on top for last". So the plan is now one ordinary 3 W white LED in the moving ball, and a strong light on
> top of the body comes last. Neither is built. The four-LED proposal below, with its driver, its parts and every
> price, is kept only as the earlier record of the sums. Buy nothing from it. The new parts and prices
> are in [the order list](order-list.md#order-later-and-what-each-waits-for). The circuit isn't drawn yet.

The earlier proposal made the white light the Eye's only light, so it had to do two jobs: show that somebody is there,
and show who. It was **four 3 W white LEDs, each behind a 45° lens**, all on one ready-made driver. That is four LEDs
where the infrared light had forty.

By calculation, the camera should tell that a person is there out to about 13 m straight ahead and 9 m at the edges of
its picture. It should show a face to about 4 m ahead and just under 3 m at the edges, if the person stands still or
moves slowly. At 2 m the person is lit very brightly. All of this is worked out, not measured, and the bench has the
last word.

| | Bare 5 W LED | Two 3 W with lenses | **Four 3 W with lenses** |
|---|---|---|---|
| Light on a person at 2 m, straight ahead | about 26 lux | about 62 lux | **about 124 lux** |
| At 5 m | about 4 lux | about 10 lux | **about 20 lux** |
| At 10 m | about 1 lux | about 2.5 lux | **about 5 lux** |
| Someone is there, ahead and at the edge of the picture | 6 m, 5 m | 9 m, 6 m | **13 m, 9 m** |
| A face, ahead and at the edge | under 2 m both | 2.9 m, 2 m | **4.1 m, 2.9 m** |
| Power it takes | about 4 W | about 5 W | **about 10 W** |
| Heat it leaves in the housing | about 3 W | about 4.5 W | **about 9 W** |

The shop gives two brightnesses for the same 3 W LED: 230 to 250 lumens in its description, and 160 to 180 in the page's
title. No maker's sheet settles it, so every sum here starts from the lowest, 160 lumens. If 230 is the true one, a
person shows at about 15 m and a face at about 5 m. The bare 5 W LED is taken at its shop's lowest, 400 lumens. Of the
light, 30% is taken as lost in the lens, the window and the warm LED, which is our assumption.

The reach uses two yardsticks, and neither was made for this camera. For a person it is 3 lux, which is
[one camera maker's](https://i-pro.com/products_and_solutions/en/surveillance/faq-list/en120911) lowest light for its own
cameras' built-in motion detection. It says nothing about ours, so it is only a starting point. For a face it is a
lighting maker's [30 lux on the face](https://dwwindsor.com/articles/how-tos/how-to-light-for-cctv-and-facial-recognition).
The camera has enough pixels at those distances: about 340 for each metre at 10 m, where
[250 is the level for identifying a stranger](https://whitepapers.axis.com/en/pixel-density-based-on-iec-62676-4-2014).
So light sets the limit, not the lens.

The four LEDs lean out in pairs, 16° left and 16° right, to fill the camera's 66°. A camera that turns behind a fixed
light would need them fanned at about 17° and 51° to each side, and then the middle drops to about 9 m for a person and
2.8 m for a face.

**More reach costs heat quickly.** Light fades with the square of the distance, so twice the reach takes four times the
LEDs, the power and the heat. Reaching 30 m would need about twenty-two of these LEDs and about 55 W, which no small
closed housing gets rid of.

**It can only burn in bursts, and on a hot night not at all.** Raspberry Pi's [brief for the
camera](https://datasheets.raspberrypi.com/camera/camera-module-3-product-brief.pdf) allows 0 to 50 °C. By
calculation, a closed plastic housing of 120 by 60 mm warms by about 5 °C for every watt left on inside it, and the
Pi alone uses about 13 °C of that room if it draws 2.5 W, which is assumed. That is a sum made for the old housing, not
a measurement. So the light is stopped when the air at the camera reaches 48 °C.

| Outside | How much of the time the light can be on |
|---|---|
| 25 °C | about a fifth |
| 30 °C | about a tenth |
| 35 °C and warmer | not at all |

From about 36 °C outside, the Pi's own heat takes the camera to its 50 °C with the light off. That needs a cooler
housing, not a dimmer light. A minute for each event fits a mild night, and a hot one allows less. The LEDs need a metal
plate of roughly 100 g, best with its back to the outside air.

**A second probe watches the camera.** The probe and the 60 °C switch on the LED plate can't tell how warm the air at
the camera is. So a bare DS18B20 sits beside the camera, on the same wire to the Pi as the plate's probe, which takes
no new pin. The light's driver in our software puts the light out at 48 °C there, and lets a new command light it
once that probe is under 45 °C. Both numbers are starting points for the bench. The camera chip may report a
temperature of its own, but only while it takes pictures and with no stated accuracy, so it is a cross-check at most.

### What drives it

There are two ways to do it, compared as if nothing had been drawn yet. One keeps the infrared circuit's whole
protection and hangs the new LEDs on it. The other is a simpler circuit made for this light.

| | Keep the infrared circuit's protection | **A simpler new circuit** |
|---|---|---|
| Goes dark when the software hangs | watchdog, latch, two switches in series | **watchdog, latch, one switch and the driver's own off pin** |
| Stays dark after a hang | the latch, until a new command | **the latch, until a new command** |
| Limits the current | the LED driver | **the LED driver** |
| Limits heat with no software | needs the 60 °C switch added, and a way for it to clear the latch | **a 60 °C switch on the LED plate, which also clears the latch** |
| Logic chips | three | **two** |
| Parts, with the same LEDs, pack, probes and 60 °C switch | about R1,108 | **R1,072.73** |

**The simpler one is proposed.** The price hardly differs, and it saves a chip, a power switch and the wiring between
them. It uses the off pin the LED driver already has as its second way to go dark.

**The light must stay dark until a new command.** The 60 °C switch closes again by itself at 45 °C, and a heartbeat can
come back after a hang. Without a latch, either one would relight the LEDs while an old command was still held on.
[Decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md) doesn't allow that: clearing a
protection never restarts anything by itself. So the drawing has to hold these:

| The drawing must | Shown on the bench by |
|---|---|
| Set the latch only on a new rising edge of the command, and only while the heartbeat is alive and the 60 °C switch is closed | holding the command on through a start: the light stays dark |
| Clear the latch when the heartbeat stops, the inhibit goes low, the 60 °C switch opens, or the 5 V or the 24 V is lost | doing each one with the command held on, then undoing it: the light stays dark until a new command |
| Hold both the switch and the driver's off pin dark whenever the latch is clear | forcing the switch on by hand: the off pin alone keeps it dark |
| Let the watchdog hold the off pin dark by itself too, whatever the latch says | forcing the latch on by hand, then stopping the heartbeat |
| Go dark on an open wire or an unplugged Pi | pulling each wire in turn |
| Make the heartbeat only from a completed pass of the safety loop | stopping the loop while the service runs on |

A latch in the hardware does this with no software running. A latch in our C# driver alone wouldn't hold if the service
had stopped, and a one-time heat fuse never relights but says nothing about a hang and ends the light for good. The
driver still keeps its own record of a trip, as it does for the lights today. One double fault stays open: a latch stuck
on together with a plate too hot would let the light come and go with the 60 °C switch. The latch's read-back, on the
second analogue reader, is how the software sees that and pulls the inhibit.

None of this is drawn yet, so nothing here shows that the light keeps record 0004. The drawing and the bench have to.

| Part and why | Shop | Qty | Price inc VAT | Stock words, 2026-12-21 | Link |
|---|---|---|---|---|---|
| 3 W white LED on a star board, WW-E201WL1-W4, 160 to 250 lumens at 700 mA by the shop's two figures, 3.0 to 3.4 V (4 and 1 spare) | Rabtron | 5 | R35.00 each, R175.00 | 102 | https://www.rabtron.co.za/high-power-leds/4508-3w-high-power-led-white-160180lm.html |
| 45° lens in a black holder, WSD-LS111445 (4 and 1 spare) | Rabtron | 5 | R11.50 each, R57.50 | 66 | https://www.rabtron.co.za/high-power-led-lenses-optics/7383-high-power-led-lens-45-deg.html |
| Mean Well LDD-700H LED driver, 700 mA | Rabtron | 1 | R120.75 | 1 | https://www.rabtron.co.za/700ma-led-drivers/10662-led-driver-mean-well-ldd-700h.html |
| 60 °C thermal switch, opens at 60 °C and closes again at 45 °C, KSD-60 | Communica | 1 | R36.22 | available | https://www.communica.co.za/products/ksd-60 |
| 24 V 2.5 A pack | Communica | 1 | R322.00 | available, 2026-12-20 | https://www.communica.co.za/products/psu-swmdt-24v-2-5a |
| DS18B20 probe for the LED plate, and INA219 current sensor | PiShop | 1 each | R34.90 and R28.90 | 54 and 13 | [probe](https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras), [current sensor](https://www.pishop.co.za/store/ina219-i2c-interface-high-side-dc-current-sensor-breakout-power) |
| DS18B20, bare, for the air at the camera | PiShop | 1 | R21.90 | 643 | https://www.pishop.co.za/store/ds18b20-temperature-sensor-to-92 |
| The small parts, in the next table | Communica | | R275.56 | available, 2026-12-20 and 21 | |
| **Total, before delivery** | | | **R1,072.73** | | |

| Part | Its job | Qty | Price inc VAT | Link |
|---|---|---|---|---|
| 74HCT4538E, with a 16-pin socket | the watchdog that makes it dark when the heartbeat stops | 1 each | R8.49 and R2.42 | [chip](https://www.communica.co.za/products/74hct4538e), [socket](https://www.communica.co.za/products/std16p-icsoc) |
| 74HCT74E, with a 14-pin socket | the latch that keeps it dark until a new command | 1 each | R6.84 and R2.47 | [chip](https://www.communica.co.za/products/74hct74e), [socket](https://www.communica.co.za/products/std14p-icsoc) |
| IRF9540 MOSFET | the switch in the light's supply (1 and 1 spare) | 2 | R51.75 | [irf9540](https://www.communica.co.za/products/irf9540) |
| 2N7000 transistor | works the switch and the driver's off pin (4 and 1 spare) | 5 | R12.08 | [2n7000](https://www.communica.co.za/products/2n7000) |
| BZX79C15V zener | guards the switch's gate (2 and 1 spare) | 3 | R1.90 | [bzx79c15v](https://www.communica.co.za/products/bzx79c15v) |
| 1,5KE 30CA surge clamp | takes a spike on the 24 V (1 and 1 spare) | 2 | R12.08 | [1-5ke-30ca](https://www.communica.co.za/products/1-5ke-30ca) |
| 1N5822 diode | guards against a swapped plus and minus | 1 | R4.26 | [1n5822](https://www.communica.co.za/products/1n5822) |
| 1N4148 diode | the latch's read-back, and what may clear the latch (4 and 1 spare) | 5 | R2.88 | [1n4148](https://www.communica.co.za/products/1n4148) |
| 2.2 µF 100 V film capacitor | sets the watchdog's time (5 and 1 spare) | 6 | R77.28 | [2-2uf-100vpb22-emb](https://www.communica.co.za/products/2-2uf-100vpb22-emb) |
| 100 nF capacitor | steadies each chip's supply (5 and 1 spare) | 6 | R12.77 | [x7r0104k52t](https://www.communica.co.za/products/x7r0104k52t) |
| 100 µF 63 V and 10 µF 63 V capacitors | steady the 24 V and the 5 V | 1 each | R2.74 and R0.69 | [100uf](https://www.communica.co.za/products/100uf-63vr), [10uf](https://www.communica.co.za/products/10uf-63vr) |
| MFR25F 1% resistors | pull-downs, dividers and gate resistors; the values come with the drawing | 31 | R12.48 | [mfr25f](https://www.communica.co.za/products/mfr25f-2k7) |
| 1 A fuse, 5 × 20 mm, and its in-line holder | opens on a short (1 and 1 spare) | 2 and 1 | R4.83 and R17.76 | [fuse](https://www.communica.co.za/products/1a-5x20-f-b), [holder](https://www.communica.co.za/products/fuse-i-l-20mm) |
| Screw terminal, two-way, 5.08 mm | where the 24 V pack's wires land | 1 | R3.80 | [czm5-08-2e](https://www.communica.co.za/products/czm5-08-2e) |
| 40-way pin header | cut up for the Pi's wires and the sensor board | 1 | R6.90 | [708401](https://www.communica.co.za/products/708401) |
| Protoboard, 9 × 15 cm | carries the circuit; it can be cut down | 1 | R27.00 | [bmt-d-s-protoboard-9x15cm](https://www.communica.co.za/products/bmt-d-s-protoboard-9x15cm) |
| 330 Ω 1 W resistor | the bench's dummy load, before any LED | 4 | R4.14 | [cfr100j-330r](https://www.communica.co.za/products/cfr100j-330r) |
| **These small parts together** | | | **R275.56** | |

The small parts can still change when the circuit is drawn. **Rabtron is closed until 4 January 2027**, and it had one
driver left. If that one goes, the light waits for new stock, because no other shop we could read lists it.

[Mean Well's sheet](https://www.meanwell.com/Upload/PDF/LDD-H/LDD-H-SPEC.PDF) lets the driver take 9 to 56 V and asks
for 3 V more going in than the LEDs need. Four LEDs in a row need 12 to 13.6 V, so the 24 V pack has room to spare,
while a 12 V pack could only run two. The driver's off pin counts as on when nothing is connected to it, so the circuit
has to pull it low by itself. The LEDs' minus side must not touch the pack's minus.

**The current sensor goes in the driver's minus wire**, between the driver's input minus and the pack's minus.
[TI's sheet for the INA219](https://www.ti.com/lit/ds/symlink/ina219.pdf) (SBOS448G) allows at most 26 V on its two sensing
pins. In the plus wire it would sit at the pack's 24 V, and the surge clamp only starts to act at about 30 V and can let
41.4 V through, so nothing would protect it there. In the minus wire it sees about 0.05 V. Nothing else may join the
driver's input minus to the pack's minus, or current would pass the sensor by.

**What it can't do.** Everyone can see it, so it gives the Eye away and can dazzle someone at 2 m. Rain, dust and moths
close to the lens will glow, so the light needs its own clear windows and a wall between them and the camera. The
planned black disc would block it. No maker's sheet was found for the LEDs, so the 700 mA is the shop's word. If a
proper sheet matters more than price, Rabtron's
[Luxeon Rebel star](https://www.rabtron.co.za/high-power-leds/6771-rebel-star-luxeon-mcpcb-200-lm.html) at R75.33 is the
one to look at. Eye safety hasn't been assessed, and a qualified person has to do that before the light is lit near
people.

**What the bench must show:** on a dummy load first, then a still and a walking person at 2, 5, 10 and 15 m; the
plate, LED, driver and camera temperatures in the closed housing, with the air at the camera beside them; every row of
the drawing's table above; and what rain does to the picture.

## The thermal sensor

A thermal sensor, in the ball, sees a warm person in full darkness without any light. It can't show a face, so it helps the white light
and doesn't replace it. It isn't bought.

| | **80 by 62 pixels** | 32 by 24 pixels |
|---|---|---|
| Part | [Waveshare Thermal Camera HAT](https://www.pishop.co.za/store/long-wave-ir-thermal-imaging-camera-module-8062-pixels) | [Waveshare MLX90640, 55°](https://www.pishop.co.za/store/mlx90640-ir-array-thermal-imaging-camera-3224-pixels-55-fov) |
| PiShop, 2026-12-21 | **R1,670.52, 4 in stock** | R1,499.90, 4 in stock |
| What it sees | 45° by 45° | 55° by 35° |
| A person at 5 m, in pixels, tall by wide | **about 27 by 10** | about 13 by 3 |
| At 10 m | **about 13 by 5** | about 7 by 2 |
| Smallest difference it can feel | 0.15 °C | 0.25 °C on average at one picture a second |
| Power | 5 V, 61 mA | 3.3 or 5 V, under 23 mA |
| Board | 65 by 30.5 mm | 28 by 16 mm |

**The 80 by 62 is our pick, not bought, and Louis hasn't confirmed it.** For R170.62 more, a person is still a
shape at 10 m and not two or three warm dots, and that comes closer to the white light's reach. The smaller one is the
way back if only the first 5 m matter, or if the sensor has to be tiny.

Stacked on the Pi, its board would take GPIO23 and GPIO24, which the motion sensor and the radar already use. So it
isn't stacked. It is wired with loose leads, and only its two lines move: reset to GPIO16 and data-ready to GPIO5. The
sensors stay where they are. Its address, 0x40, is also the current sensor's, so the current sensor is set to 0x41. The board's own
link, H1, can also put it on 0x41, so [it is checked at 0x40](pins.md#when-the-boards-arrive) when the board arrives.

**It should turn with the camera**, so both look at the same thing. It sees 45° where the camera sees 66°, so to search the
whole front the head looks left, middle and right. It needs the head to carry its opening along. A
sensor turning behind a fixed hole loses its view. Glass and acrylic block this kind of heat completely, so its opening
is bare or a germanium window. Whether thin polythene would do is not known.

What it costs beyond the money: the software's heat grid is fixed at 32 by 24 today, the maker's own code is Python and
ours is C#, and the housing's opening for it was drawn for the smaller board. On a hot evening a person can be as warm
as the wall behind them, and then no thermal sensor sees them well. The bench tries it at 2, 5, 10 and 15 m, on a cool
night and a hot one.

## Turning the camera

The narrower camera can look left, middle and right on two small motors, one for turning and one for nodding. They are
ordered: **two DFRobot 9 g metal servos that report their own angle**, because the software has to know
where the camera points and has to say so when it doesn't. An ordinary hobby servo can't tell it that.

| Part and why | Shop | Qty | Price inc VAT | Stock words, 2026-12-21 | Link |
|---|---|---|---|---|---|
| DFRobot 9 g metal servo, 180°, with angle feedback (SER0047) | DIYElectronics | 2 | R142.00 each, R284.00 | ordered, shipped 22 December 2026 | https://www.diyelectronics.co.za/store/servos/3219-dfrobot-9g-metal-servo-with-analog-feedback-180-15kg.html |
| ADS1115 board, which reads both angles for the Pi | PiShop | 1 | R48.90 | ordered | https://www.pishop.co.za/store/4-channels-ads1115-adc-module |
| LM2596S adjustable converter with display, set to 5 V, so the motors run from the 24 V pack and not from the Pi | Takealot | 1 | R128.00 | ordered | https://www.takealot.com/x/PLID97549182 |
| **Total, before delivery** | | | **R460.90** | | |

[Its sheet](https://static.chipdip.ru/lib/350/DOC011350844.pdf) gives 1.3 kg·cm at 4.8 V, 0.8 A when it is stuck, a
0 to 3.3 V signal for its angle, and a working range of -10 to 50 °C. The sheet doesn't say whether that range is the
motor's case or the air around it. The two MG90S motors, ordered but never driven by our software, are rated 0 to 55 °C, by TowerPro's page as
[the housing](../housing.md#the-turning-motor-the-mg90s-on-the-bench) quotes it. So the SER0047's 50 °C is the lower
of the two, and it is the figure the housing's heat checks hold. Two stuck motors pull about 1.76 A at 5 V, which is why they get
their own converter. It leaves the factory at about 20 V, so it is set to 5 V with nothing on its output, and checked
with a meter, before the 470 µF capacitor or a motor is joined ([the bench motor kit](bench-motor-kit.md)). The Pi
steers the motors straight from GPIO12 and GPIO13.

The other two ways were an ordinary servo such as the
[MG90S](https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=MG90S) (R66.90), which is cheaper but
doesn't know its angle, and Waveshare's
[SC15](https://www.pishop.co.za/store/sc15-17kg-large-torque-programmable-serial-bus-servo) (R373.22, 5 in stock), which
reports its angle, load and speed but is strong far beyond need, needs a separate adapter and costs more than twice as
much. A single ball-shaped motor that turns every way wasn't found as a product, only as research and home-made
projects. A ball-shaped head with these two motors inside looks the same from outside.

## Telling left from right

One radar does two jobs here. Hi-Link's LD2450, a radar that tracks people, wakes the Eye beside the motion sensor and
says where to point the camera. By its maker's manual it gives the place of what it follows, to 6 m. That place says
where to look and never who is there, and a radar that sees nothing never means that nobody is there. It takes the place
of the LD2410C he already has, so the Eye never carries two radars. The Eye uses one
motion sensor. A second, the same part, is ordered as well. No sonar is on any list.

The LD2450 is ordered from Takealot, with delivery expected on 28 December 2026
([the order list](order-list.md#ordered-for-the-bench)), and nothing of it is built. It is work item N7.11 in
[the work log](../../../docs/work-log.md), which starts after the bench demo of 28 February.

*Decided in:* [decision record 0017](../../../docs/adr/0017-the-camera-keeps-its-own-operating-state.md), as amended on
21 December 2026.

## Audio (prices read 2026-12-16)

The ReSpeaker, the speaker and the JST lead are ordered ([the order list](order-list.md#ordered-for-the-bench)). The
screw terminal isn't.

| Part and why | Shop | Qty | Price inc VAT | Stock words | Link |
|---|---|---|---|---|---|
| ReSpeaker 2-Mics Pi HAT, which PiShop titles "Pi pHAT" (the two microphones, stacks on the Pi Zero) | PiShop | 1 | R357.90 | ordered | https://www.pishop.co.za/store/respeaker-2-mics-pi-phat_0 |
| 8 ohm 5 W speaker set, 100 x 45 x 21 | PiShop | 1 | R79.90 | ordered | https://www.pishop.co.za/store/8%CF%89-5w-speaker |
| JST-PH 2-pin jumper cable, 200 mm (speaker into the ReSpeaker's JST socket) | PiShop | 1 | R10.90 | ordered | https://www.pishop.co.za/store/jst-ph-2-pin-jumper-cable---200mm-longopposite-direction |
| Screw terminal, 2-way, 5.08 mm, CZM5,08-2E, to join the lead to the speaker | Communica | 1 + 1 spare | R7.59 | still to buy; available, read in the shop's product data on 23 December 2026 | https://www.communica.co.za/products/czm5-08-2e |

**The speaker's plug doesn't fit the ReSpeaker.** The maker's photos show the speaker as two boxes whose four wires end in
one 4-pin plug, though [its page](https://www.waveshare.com/8ohm-5w-speaker.htm) says "x1". The ReSpeaker's speaker socket
has 2 pins. So the JST lead is cut: its plug goes into the ReSpeaker, and its two bare wires join one box's red and black in
a 2-way screw terminal. Try the plug in the ReSpeaker before you cut, since Seeed calls the socket only "JST 2.0". The
speaker plug's pin order isn't published, so follow the wires from the box.

Do this with the Pi's plug out. Cut that box's red and black free of the 4-pin plug too, and tape each of the other box's
wire ends by itself. Before joining, measure across the one box's red and black with the meter on ohms: about 6 to 9 ohm.
Under 6, don't join it, and ask. Over 9, check the joints and ask. The 6 to 9 is our own mark for an 8 ohm speaker, not a sheet's.

**Joining each wire in the screw terminal.** The screw is made for 22 to 14 AWG wire, by Communica's page, and a plug of this kind takes
only wire of 30 to 24 AWG, by distributors' listings. So one of these wires alone is too thin for it. Fold each bared end back on itself,
and put the lead's wire and the box's wire of the same colour under one screw, red with red and black with black. Give each
wire a firm tug. Then measure across the two screws: 6 to 9 ohm again. Tape over the pins underneath, since they carry the speaker's
signal. **Whether the screw grips wires this thin is the one point not proved.** If a wire pulls out, stop and say so.

One terminal does the whole joint, so the second is a spare. It doesn't unplug, and it needn't, because the lead's own plug at
the ReSpeaker does.

**The Eye uses one box, and the second stays off.** Both together would be 4 ohm, and the sound chip's 1 W is given for
8 ohm. Neither speaker wire ever goes to ground. How many boxes come, and how thin their wires are,
is seen when they arrive: no page gives the wires' thickness.

RS also lists the ReSpeaker (174-3272, R274.76 inc VAT), but on back order to late January 2027. Where the pipe holds the
speaker is in [the housing](../housing.md). How the first, infrared casing held the ReSpeaker and the speaker is kept in
[its archived assembly doc](../archive/infrared-prototype/ir-ring-kit-and-assembly.md).

## Temperature sensor (price read 2026-12-16)

| Part and why | Shop | Qty | Price inc VAT | Stock words, 2026-12-16 | Link |
|---|---|---|---|---|---|
| Waterproof DS18B20 temperature sensor with resistor, 6 x 30 steel probe on a 91 cm lead (one on the white light's metal plate, once N7.4 has settled that its chip can be trusted) | PiShop | 1 | R34.90 each | "54 In Stock" | https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras |

The steel probe goes on the white light's plate, to tell the software how warm it is, and two bare ones read the air at the
camera and by the turning motor. The motors' cases on the bench get two more, which
[decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md#exceptions) requires, and **those two are not the
steel kind.** Many probes sold as a DS18B20 are copies, and some can say "cool" when they aren't, so the motors take only the maker's
own three-legged DS18B20+. [The shopping rule](order-list.md#the-motors-two-probes-only-the-makers-own) says how to know one, and no
shop with a proven one is confirmed yet. PiShop's bare one names no maker, so it isn't for the motors. None of these probes is bought:
the two steel ones once meant for the motors were not ordered, 24 December 2026.

The first casing's housing items (the disc, the screws, glue and foam) are kept in
[its archived parts list](../archive/infrared-prototype/parts.md), and the pipe's own are in
[the mechanical parts list](../parts.md). The first casing's dome was left out, and
[its archived assembly doc](../archive/infrared-prototype/ir-ring-kit-and-assembly.md) says why and how a bought one
would have been seated.

## What each holder has to fit

Every part gets a holder for the bench and a fitting in the housing. This is what the mechanical engineer needs for
each one. A size that no source gives is measured on the part itself. The white LED star, the two DS18B20 rows, the
45° lens, the LDD-700H driver and the KSD-60 switch are the white light's. They stay in the new one-LED plan, and
[the order list](order-list.md#order-later-and-what-each-waits-for) says what each waits for before it is bought.

| Part | Size | Holes | Where the wires go | Source |
|---|---|---|---|---|
| Camera Module 3 | 25 by 23.862 mm | four of 2.2 mm, 21 by 12.5 mm apart | ribbon at the top edge, on the back | Raspberry Pi's drawing |
| White LED star | not given | six edge notches | solder pads on the front, plus and minus on opposite sides | Rabtron's picture |
| DS18B20 probe, on the LED plate | 6 by 30 mm steel tip, 91 cm lead | none | lead at one end | PiShop's page |
| DS18B20, bare | a TO-92 case, size not given | none; held in the air beside the camera, off the LED plate | three legs | PiShop's page |
| 45° lens | 22 mm across, 14.5 mm tall | none | | Rabtron's page |
| LDD-700H driver | 31.8 by 20.3 by 12.2 mm | none, it solders to the board by its pins | pins underneath | Mean Well's sheet |
| KSD-60 thermal switch | 30 by 15.8 by 11.9 mm | a fixed bracket, spacing not given | two flat tabs; its face sits on the LED plate | Communica's page |
| Thermal Camera HAT | 65 by 30.5 mm, lens 14.53 mm and 11.38 mm from the corner | four, 58 by 23.5 mm apart | 40-pin header along one long edge | [Waveshare's drawing](https://www.waveshare.com/w/upload/9/94/Thermal_Camera_HAT_Dimension.jpg) |
| SER0047 servo | 22.9 by 12.2 by 32.5 mm | spacing not given | lead at one end | DFRobot's sheet |
| LM2596S converter, for the motors | not given, measure it | not given | a screw terminal at each end | Takealot's photos |
| ADS1115 board | not given | not given | | |

The HC-SR501 has metal that may carry power close to its two mounting holes, judged from photos of one board and not
measured: a bare metal screw head may be 3.3 mm across at most, with no ordinary washer. [What to check before it gets
power](connect-the-pir-and-radar.md#before-you-start-the-pirs-screws-jumper-and-dials) says where, and how sure each
point is.

## The infrared light

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

This is the design of [the infrared illuminator](ir-driver/README.md): forty Kingbright L-53F3BT 940 nm LEDs in
four aimed groups, four LM317 current sources, and a hardware cutoff that kept them dark unless the safety loop
kept asking for light. Its own page holds its full parts list, each line with the schematic references it fills and
its link, every part from a `.co.za` shop that ships from South Africa. On 20 and 21 December 2026 it came to
R904.94 including VAT before delivery, plus the bench's supply, oscilloscope and multimeter. That sum
is in no total here. The same board could have carried 850 nm LEDs instead, an idea set out under
[The 850 nm LEDs for the illuminator](#the-850-nm-leds-for-the-illuminator).

## The 850 nm LEDs for the illuminator

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

The night light could have been 850 nm, with parts from a `.co.za` shop. Communica lists Kingbright's L-7113SF7BT,
a 5 mm 850 nm LED in the same package as the 940 nm L-53F3BT the [illuminator](ir-driver/README.md) is drawn with. By
the two data sheets it can take that LED's place with no other part on the board changed. The switches, the watchdog,
the current sources, the resistors and the 24 V pack all stay.

This is an idea, never an order. The swap still has to be drawn: the LEDs' value, the title and one note on the
schematic change, and so does the illuminator's own page. The electronics reviewer checks that before anything is
built from it.

| References | Part | Shop and code | Stock words, 2026-12-21 | Qty | Price inc VAT |
|---|---|---|---|---|---|
| D10 to D49 | Kingbright L-7113SF7BT, 850 nm (40 and 4 spare), in place of the L-53F3BT | Communica [l-7113sf7bt](https://www.communica.co.za/products/l-7113sf7bt) | available, no quantity given | 44 | R11.385 each (R9.90 before VAT), R500.94 |
| All the others | The rest of [the illuminator's list](ir-driver/README.md#the-parts-to-buy), without its R159.39 of 940 nm LEDs | Communica and PiShop | as on that page, read 2026-12-20 and 21 | | R745.55 |
| | **Total, before delivery** | | | | **R1,246.49** |

That is R341.55 more than with the 940 nm LEDs. The LED's price came from Communica's own search feed, which shows no
VAT words, so it was taken as excluding VAT like the shop's other prices. The product page itself refused to open that
day (too many requests). Read it again before buying, and ask the shop whether it has 44, since the feed gives no
count. Communica's [FAQ](https://www.communica.co.za/pages/faq) says its orders go out from its Samrand branch.

The listing never says 850 nm, and it gives the angle as 130° in one place and 20° in another. The wavelength and the
20° come from Kingbright's sheet, DSAE2823, and there are two versions of it. The listing links
[V.6](http://archive.communica.co.za/Content/Catalog/Documents/D2206376449.pdf) of 4 September 2007. The newest one
found is
[V.11B](https://www.kingbright.com/attachments/file/psearch/000/00/20160808bak/L-7113SF7BT%28Ver.11B%29.pdf) of
17 October 2014. They agree on everything in this table but the light, and nobody has said which one the shop's stock
matches.

| | L-7113SF7BT, 850 nm | L-53F3BT, 940 nm |
|---|---|---|
| Forward voltage at 20 mA | 1.4 V typical, 1.6 V at most | 1.2 V typical, 1.6 V at most |
| Forward voltage at 32 mA, read off the curve | about 1.43 V | about 1.23 V |
| Steady current and power, at most, at 25 °C | 50 mA, 80 mW | 50 mA, 80 mW |
| Pulse, 10 µs at 1/100 duty | 1 A | 1.2 A |
| Reverse voltage, at most | 5 V | 5 V |
| Light on its centre line at 20 mA, V.11B | 30 mW/sr typical, 12 at least | 20 mW/sr typical, 4 at least |
| The same, V.6 | 40 mW/sr typical, 10 at least | |
| Light on its centre line at 50 mA, V.11B | 90 mW/sr typical, 40 at least | 30 mW/sr typical, 7 at least |
| The same, V.6 | 100 mW/sr typical, 50 at least | |
| Beam, full angle at half intensity | 20° | 30° |
| Package | 5 mm, 8.6 mm tall, 5.9 mm flange, leads 2.54 mm apart, each ±0.25 mm | the same |

**The electrical sums hold.** Ten in a string need about 14.3 V typical. The worst case stays the 17.5 V the
illuminator's page already allows for, because both parts share the 1.6 V maximum. Each LED takes about 46 mW typical
and 56 mW at worst, and the total heat is the same as before.

**Heat needs a limit before it needs a test.** Neither sheet gives a current or power limit above 25 °C, and the
housing will be warmer than that. So an LED temperature limit is set first, from Kingbright's own answer or by the
qualified professional, and only then does the test in the housing mean anything. If the LEDs run too warm, the 47 Ω
resistors already on the list bring each string down to about 27 mA.

**How much more light is an estimate, not a measurement.** By V.11B, a typical 850 nm LED at 32 mA should be about 1.5
to 2.3 times as strong on its centre line as a typical 940 nm one. No published curve was found for the camera's
sensor. Other makers' infrared sensors see 850 nm about 1.5 times as well
([58% against 40%](https://solicomp.de/en/products_ams/cmos-imaging-sensors/area-scan-sensors/mira130/) for one), so 1.5
to 1.8 times is assumed here. Together that is roughly 2 to 4 times the signal in the middle of the beam. A weak LED can
fall well short of it, since the sheet's minimums come to only about 23 mW/sr at 32 mA, half of typical. And nobody has
confirmed how much 850 nm light the black disc lets through.

**The beam is narrower too.** At 5 m it lights a patch about 1.8 m across, where the 940 nm one lights 2.7 m. Spread
over the whole picture, the gain shrinks to somewhere between none and 1.8 times. The
[camera sees 102° by 67°](https://www.raspberrypi.com/documentation/accessories/camera.html), so ten LEDs all pointing
the same way would leave dark gaps between the four groups. The holders aren't designed yet, and they have to fan each
group out. They also have to leave each lead straight for its first 3 mm, because Kingbright allows no bend closer to
the lens than that.

**It can be seen.** An 850 nm LED shows
[a faint red glow](https://support.reolink.com/hc/en-us/articles/360011452574-What-s-IR-Illumination) in the dark, where
940 nm shows little or none, so somebody outside could spot the Eye.

**The sums show no safe margin for people's eyes.** [Vishay's note on IEC
62471](https://www.vishay.com/docs/81935/eyesafe.pdf) gives a limit of 4 W/sr, and that holds only for an eye 0.2 m
away. All forty LEDs aimed at one spot come to about 2.5 W/sr by V.6, the stronger sheet, on a mild day. LEDs get
brighter in the cold. At 0 °C, with the sheet's ±15% and the current at the top of its range, the sum is about 3.7 to
3.9 W/sr, and near -10 °C it passes 4. V.11B gives about 2.8 to 3.3 W/sr at 0 °C. Even these start from typical LEDs,
so none of them is a true maximum. A qualified person checks the exposure, as
[the electrical review](wiring-and-electrical-review.md#electrical-review-before-integration) asks, before any of these
LEDs is lit.

**One group is worth trying before forty are bought.** Twelve LEDs, ten and two spare, cost R136.62. One string of
850 nm beside one of 940 nm on the same board, filmed by the Eye's own camera through the real black disc, answers what
the sums can't: the real gain, the gaps and the glow. The trial waits for the same things the full light does: the
changed drawing reviewed, the dummy load passed, and that exposure check done.

Two other ways don't fit. High-power 850 nm emitters weren't found in stock at any `.co.za` shop that could be read.
The one listed, [Rabtron's
WW-E101IR3W](https://www.rabtron.co.za/high-power-leds/9186-3w-ir-infra-red-power-led-850nm.html) at R49.00 including
VAT, is out of stock, and it would need a new current source and a heatsink.

The other is a ready-made lamp, Communica's
[IR ILLUMIN 20M60DEG 12V](https://www.communica.co.za/products/ir-illumin-20m60deg-12v). The shop's search feed lists it
as available, with six 1 W 850 nm LEDs, at R343.00 before VAT, so R394.45 with it.
[Its sheet](http://archive.communica.co.za/Content/Catalog/Documents/D0430869123.pdf) gives no wavelength, maker, LED
current or light output to set a limit from. It also says the lamp switches itself on below 10 lux, so with power on,
its own light sensor decides and not the Eye. And at 114 x 86 x 86 mm it doesn't go inside the casing.

## The held 850 nm parts

> **Not used:** the Eye has no infrared light. Kept as a reference; buy and build nothing here.

Before the illuminator, the Eye's light was to be a ring of four 850 nm OSLON stars on a Mean Well LDD-300L, run
from a 12 V plug pack that also fed the Pi through a buck converter. That design isn't used, because the Eye has no
infrared light. Its stars and driver were priced at RS South Africa. The 12 V pack, its socket and the buck
converter belonged to that same design, so they are held with it. Keep any of these
parts already to hand, and the integrated assembly, unpowered until
[the electrical review](wiring-and-electrical-review.md#electrical-review-before-integration).

| Part and why | Shop | Qty | Price inc VAT, read 2026-12-14 | Stock words then | Link |
|---|---|---|---|---|---|
| OSLON Black 1 PowerStar 850 nm star, 20x20 board (the ring); maker code ILH-IN01-85NL-SC201-WIR200 | RS 188-0393 | 4 | R171.59 each, R686.36 | "In Stock", 109 | https://za.rs-online.com/web/p/ir-leds/1880393 |
| Mean Well LDD-300L constant-current driver, 300 mA, PWM dim pin (drives the string) | RS 149-581 | 1 | R97.13 | "In Stock", 89 | https://za.rs-online.com/web/p/led-drivers/0149581 |
| 5 V 2.5 A buck converter, 6.5-27 V in (powers the Pi from the 12 V) | PiShop | 1 | R153.51 | 9 in stock | https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input |
| 12 V 2.55 A plug pack, 5.5x2.1 mm plug; Communica psu-swm-12v-2-55a-smf | Communica | 1 | R166.75 (taken) | not read | https://www.communica.co.za/products/psu-swm-12v-2-55a-smf |
| Inline DC socket 2.1 mm with lead (takes the plug pack); Communica mj077-lead | Communica | 1 | R7.36 (taken) | not read | https://www.communica.co.za/products/mj077-lead |

On 2026-12-14 these parts came to about R1,111 including VAT, before delivery; that sum is in no total here. RS
showed prices excluding VAT with the including price beside, PiShop says "Inc VAT", and Communica's feed shows no VAT
words, so its prices were taken as excluding and multiplied by 1.15.

## Not priced or not verified

Communica doesn't publish its delivery charge, and PiShop shows its own only in the cart. The prices dated 2026-12-14
and 2026-12-16 are days old, so read each page again before ordering. Hookup wire past the parts' own leads is an
oddment and isn't priced. The 24 V pack's polarity is checked with a meter before its wires go into any
terminal. Both leads are clipped on before the pack goes into the wall, as in
[the bench motor kit's stage 1](bench-motor-kit.md#stage-1-the-supply-alone-with-todays-parts), so no hand holds a tip. Communica's feed says only that a part is available, never how many there are.

The acrylic sheet and its cutting, the hardware-store screws and the radar's foam are in
[the mechanical parts list](../parts.md).

Sources, all read on 21 December 2026 unless a line says otherwise: PiShop, DIYElectronics and Rabtron product pages;
Communica's search feed; and the makers' sheets linked in each section. For the infrared parts: the data sheets and pages
linked in the 850 nm section, RS product pages, and the ILS PowerStar and Mean Well LDD data sheets linked in
[the electrical review](wiring-and-electrical-review.md#the-held-850-nm-ring).

---

[Docs index](../../../docs/README.md) · Related: [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md), [the pins](pins.md), [the order list](order-list.md), [the bench motor kit](bench-motor-kit.md), [mechanical parts](../parts.md), [the wiring and electrical review](wiring-and-electrical-review.md), [the unused infrared illuminator](ir-driver/README.md), [the guides](../guides/README.md)
