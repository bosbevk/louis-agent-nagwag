# The Nagwag Eye prototype: the electrical parts list

This is a reference: the Eye's electrical parts, what Louis already has and what is still to buy, with each price read
on the shop's own page on the date beside it. Nothing here is ordered; Louis buys. The page starts with what he has
and what is still to buy, with one total. Then it takes the new camera, the white light, the heat sensor, the motors,
the audio and the temperature probe one at a time, and says what each holder has to fit. The infrared parts come after
that, as a record only: **Louis dropped infrared on 21 December 2026, so nothing infrared is to be bought or built.**
The casing's mechanical parts (printer and filament, cooling, screws, glue, cut acrylic) are in
[the mechanical parts list](../parts.md), the wiring and the electrical review are in
[the wiring and electrical review](wiring-and-electrical-review.md), and the step-by-step how-tos are in
[the guides](../guides/README.md).

![The electrical parts at a glance: what is already his, the camera picked, the white light, heat sensor and motors proposed, the audio still to buy, and the infrared parts kept only as a record](diagrams/parts-overview.svg)

## Already his (PiShop order and Takealot, 2026-12-14)

| What he has | Notes |
| --- | --- |
| Pi Zero 2 WH with the acrylic kit and 64 GB card | the Eye's Pi |
| Camera Module 3 NoIR Wide, with the 200 mm 22-pin cable | broken (Louis, 2026-12-21), and [the new camera](#the-replacement-camera) takes its place; the cable is kept |
| HC-SR501 PIR, LD2410C radar | |
| Two 940 nm 5 mm LED kits | infrared, so no longer used |
| Two 330 Ω ±5%, 0.5 W resistors, and two 1 kΩ resistors | the 330 Ω pair was for the infrared desk demo; the 1 kΩ pair is for the later, verified sensor outputs |
| The one Pi 5 V micro-USB supply, insulated jumper sockets, breadboard, wire and heat-shrink | |

The printer (Flashforge Adventurer 5M Pro) and the filament (1 kg black ASA, 1 kg black PETG) he already has are in
[the mechanical parts list](../parts.md).

## Still to buy, all of it

This is a proposal, never an order. Louis picked the camera, and the audio was already on his list. The white light, the
heat sensor and the motors are the electronics engineer's proposals. Everything here comes from a `.co.za` shop. The
printed parts, filament, screws, seals and window are the mechanical engineer's, in
[the mechanical parts list](../parts.md), so they are in no sum here.

| Needed | Price inc VAT |
|---|---|
| [The camera](#the-replacement-camera), picked | R495.90 |
| [The white light](#the-white-light), with its 24 V pack and temperature probe | R1,037.37 |
| [The sound](#audio-still-to-buy-prices-read-2026-12-16) | R460.09 |
| **Needed, before delivery** | **R1,993.36** |

| Optional | Price inc VAT |
|---|---|
| [The heat sensor](#seeing-heat) | R1,670.52 |
| [The motors](#turning-the-camera), their angle reader and 5 V converter; they also need the white light's 24 V pack | R495.80 |
| **Optional, before delivery** | **R2,166.32** |

Everything together comes to **R4,159.68** before delivery. It can be bought in stages. The camera alone gets the bench
going again. The light comes next, because without it the new camera sees nothing at night.

## The replacement camera

The old camera broke on 21 December 2026, when it was being unscrewed. **Louis picked the standard Camera Module 3 in
its place the same day**, and he orders it himself. Both prices were read on PiShop's own pages that day.

| Part and why | Shop | Qty | Price inc VAT | Stock words, 2026-12-21 | Link |
|---|---|---|---|---|---|
| Raspberry Pi Camera Module 3, standard lens (picked) | PiShop | 1 | R495.90 | "261 In Stock" | https://www.pishop.co.za/store/raspberry-pi-camera-module-3-standard-76-lens |
| Camera cable for the Zero, 200 mm, 22-pin to 15-pin (a spare, his choice, in no total) | PiShop | 1 | R18.89 | "53 In Stock" | https://www.pishop.co.za/store/raspberry-pi-5-camera-adapter-cable-200mm |

The shop calls it the 76° camera, which is corner to corner. It sees 66° across and 41° up and down, where the Wide saw
102° by 67°. Its board, its four holes and its lens centre are the same in Raspberry Pi's drawings of the
[standard](https://datasheets.raspberrypi.com/camera/camera-module-3-standard-mechanical-drawing.pdf) and the
[Wide](https://datasheets.raspberrypi.com/camera/camera-module-3-wide-mechanical-drawing.pdf). Its lens is 1.3 mm
shorter, so how it sits behind the window is still to be checked. It has an infrared filter, so it can't see by infrared
light at all. At night it needs light that people can see too.

## The white light

The Eye's own white light is its only light, so it has to do two jobs: show that somebody is there, and show who. The
proposal is **four 3 W white LEDs, each behind a 45° lens**, all on one ready-made driver. That is four LEDs where the
infrared light had forty.

By calculation, the camera should tell that a person is there out to about 15 m straight ahead and 11 m at the edges of
its picture. It should show a face to about 5 m ahead and 3 m at the edges, if the person stands still or moves slowly.
At 2 m the person is lit very brightly. All of this is worked out, not measured, and the bench has the last word.

| | Bare 5 W LED | Two 3 W with lenses | **Four 3 W with lenses** |
|---|---|---|---|
| Light on a person at 2 m, straight ahead | about 28 lux | about 89 lux | **about 178 lux** |
| At 5 m | about 4.5 lux | about 14 lux | **about 28 lux** |
| At 10 m | about 1.1 lux | about 3.6 lux | **about 7 lux** |
| Someone is there, ahead and at the edge of the picture | 6 m, just under 6 m | 11 m, 8 m | **15 m, 11 m** |
| A face, ahead and at the edge | 2 m, under 2 m | 3.4 m, 2.4 m | **4.9 m, 3.4 m** |
| Power it takes | about 4 W | about 5 W | **about 10 W** |
| Heat it leaves in the housing | about 3 W | about 3.3 W | **about 6.5 W** |

The reach uses two yardsticks. A CCTV guide asks for at least
[3 lux](https://i-pro.com/products_and_solutions/en/node/120911) to detect people, and a lighting maker asks for
[30 lux on the face](https://dwwindsor.com/articles/how-tos/how-to-light-for-cctv-and-facial-recognition) to recognise
one. The camera itself has enough pixels at those distances: about 340 for each metre at 10 m, where
[250 is the level for identifying a stranger](https://whitepapers.axis.com/en/pixel-density-based-on-iec-62676-4-2014).
So light sets the limit, not the lens. The sums take the shop's lowest figure of 230 lumens for each LED and loses 30% of
it in the lens, the window and the warm LED. The four LEDs lean out in pairs, 16° left and 16° right, to fill the
camera's 66°. A camera that turns would need them fanned wider, and then the middle drops to about 11 m for a person and
3.4 m for a face.

**More reach costs heat quickly.** Light fades with the square of the distance, so twice the reach takes four times the
LEDs, the power and the heat. Reaching 30 m would need about sixteen of these LEDs and about 40 W, which no small closed
housing gets rid of.

**It can only burn in bursts.** The camera's own limit is 50 °C. By calculation, a closed plastic housing of 120 by
60 mm warms by about 5 °C for every watt left on inside it, and the Pi uses some of that room already. On a 25 °C night
that allows the light about a third of the time, and on a 30 °C night about a fifth. A minute for each event is fine and
all night isn't. The LEDs need a metal plate of roughly 100 g, best with its back to the outside air.

### What drives it

There were two ways to do it, compared as if nothing had been drawn yet. One keeps the infrared circuit's whole
protection and hangs the new LEDs on it. The other is a simpler circuit made for this light.

| | Keep the infrared circuit's protection | **A simpler new circuit** |
|---|---|---|
| Goes dark when the software hangs | watchdog, latch, two switches in series | **watchdog on one switch, and the driver's own off pin on the command** |
| Limits the current | the LED driver | **the LED driver** |
| Limits heat with no software | needs the 60 °C switch added | **a 60 °C switch on the LED plate, in the light's own supply** |
| Logic chips | three | **one** |
| Light comes back by itself after a hang | no, it waits for a new command | **only if the software still holds its command on** |
| Parts, with the same LEDs, pack and 60 °C switch | R1,085.28 | **R1,037.37** |

**The simpler one is the pick.** The price hardly differs. What it saves is chips, wires to the Pi and things that can
go wrong. A light stuck on is the fault to fear, and with infrared nobody would see it. White
light stuck on is seen at once, and the 60 °C switch cuts it when the plate gets hot, whether or not any software runs. It keeps [decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md):
the driver and its hardware guard against heat and current, and the watchdog's heartbeat still comes only from a
completed pass of the safety loop. It isn't drawn yet, and nothing is built before the drawing is reviewed.

| Part and why | Shop | Qty | Price inc VAT | Stock words, 2026-12-21 | Link |
|---|---|---|---|---|---|
| 3 W white LED on a star board, WW-E201WL1-W4, 230 to 250 lumens at 700 mA, 3.0 to 3.4 V (4 and 1 spare) | Rabtron | 5 | R35.00 each, R175.00 | 102 | https://www.rabtron.co.za/high-power-leds/4508-3w-high-power-led-white-160180lm.html |
| 45° lens in a black holder, WSD-LS111445 (4 and 1 spare) | Rabtron | 5 | R11.50 each, R57.50 | 66 | https://www.rabtron.co.za/high-power-led-lenses-optics/7383-high-power-led-lens-45-deg.html |
| Mean Well LDD-700H LED driver, 700 mA | Rabtron | 1 | R120.75 | 1 | https://www.rabtron.co.za/700ma-led-drivers/10662-led-driver-mean-well-ldd-700h.html |
| 60 °C thermal switch, opens at 60 °C and closes again at 45 °C, KSD-60 | Communica | 1 | R36.22 | available | https://www.communica.co.za/products/ksd-60 |
| 24 V 2.5 A pack | Communica | 1 | R322.00 | available, 2026-12-20 | https://www.communica.co.za/products/psu-swmdt-24v-2-5a |
| DS18B20 probe and INA219 current sensor | PiShop | 1 each | R34.90 and R28.90 | 54 and 13 | [probe](https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras), [current sensor](https://www.pishop.co.za/store/ina219-i2c-interface-high-side-dc-current-sensor-breakout-power) |
| The small parts, in the next table | Communica | | R262.10 | available, 2026-12-20 and 21 | |
| **Total, before delivery** | | | **R1,037.37** | | |

| Part | Its job | Qty | Price inc VAT | Link |
|---|---|---|---|---|
| 74HCT4538E, with a 16-pin socket | the watchdog that makes it dark when the heartbeat stops | 1 each | R8.49 and R2.42 | [chip](https://www.communica.co.za/products/74hct4538e), [socket](https://www.communica.co.za/products/std16p-icsoc) |
| IRF9540 MOSFET | the switch in the light's supply (1 and 1 spare) | 2 | R51.75 | [irf9540](https://www.communica.co.za/products/irf9540) |
| 2N7000 transistor | works the switch and the driver's off pin (3 and 1 spare) | 4 | R9.66 | [2n7000](https://www.communica.co.za/products/2n7000) |
| BZX79C15V zener | guards the switch's gate (2 and 1 spare) | 3 | R1.90 | [bzx79c15v](https://www.communica.co.za/products/bzx79c15v) |
| 1,5KE 30CA surge clamp | takes a spike on the 24 V (1 and 1 spare) | 2 | R12.08 | [1-5ke-30ca](https://www.communica.co.za/products/1-5ke-30ca) |
| 1N5822 diode | guards against a swapped plus and minus | 1 | R4.26 | [1n5822](https://www.communica.co.za/products/1n5822) |
| 1N4148 diode | read-back (1 and 1 spare) | 2 | R1.15 | [1n4148](https://www.communica.co.za/products/1n4148) |
| 2.2 µF 100 V film capacitor | sets the watchdog's time (5 and 1 spare) | 6 | R77.28 | [2-2uf-100vpb22-emb](https://www.communica.co.za/products/2-2uf-100vpb22-emb) |
| 100 nF capacitor | steadies each chip's supply (5 and 1 spare) | 6 | R12.77 | [x7r0104k52t](https://www.communica.co.za/products/x7r0104k52t) |
| 100 µF 63 V and 10 µF 63 V capacitors | steady the 24 V and the 5 V | 1 each | R2.74 and R0.69 | [100uf](https://www.communica.co.za/products/100uf-63vr), [10uf](https://www.communica.co.za/products/10uf-63vr) |
| MFR25F 1% resistors | pull-downs, dividers and gate resistors; the values come with the drawing | 31 | R12.48 | [mfr25f](https://www.communica.co.za/products/mfr25f-2k7) |
| 1 A fuse, 5 × 20 mm, and its in-line holder | opens on a short (1 and 1 spare) | 2 and 1 | R4.83 and R17.76 | [fuse](https://www.communica.co.za/products/1a-5x20-f-b), [holder](https://www.communica.co.za/products/fuse-i-l-20mm) |
| Screw terminal, two-way, 5.08 mm | where the 24 V pack's wires land | 1 | R3.80 | [czm5-08-2e](https://www.communica.co.za/products/czm5-08-2e) |
| 40-way pin header | cut up for the Pi's wires and the sensor board | 1 | R6.90 | [708401](https://www.communica.co.za/products/708401) |
| Protoboard, 9 × 15 cm | carries the circuit; it can be cut down | 1 | R27.00 | [bmt-d-s-protoboard-9x15cm](https://www.communica.co.za/products/bmt-d-s-protoboard-9x15cm) |
| 330 Ω 1 W resistor | the bench's dummy load, before any LED | 4 | R4.14 | [cfr100j-330r](https://www.communica.co.za/products/cfr100j-330r) |
| **These small parts together** | | | **R262.10** | |

The small parts can still change when the circuit is drawn. **Rabtron is closed until 4 January 2027**, and it had one
driver left. If that one goes, the light waits for new stock, because no other shop we could read lists it.

[Mean Well's sheet](https://www.meanwell.com/Upload/PDF/LDD-H/LDD-H-SPEC.PDF) lets the driver take 9 to 56 V and asks
for 3 V more going in than the LEDs need. Four LEDs in a row need 12 to 13.6 V, so the 24 V pack has room to spare,
while a 12 V pack could only run two. The driver's off pin counts as on when nothing is connected to it, so the circuit
has to pull it low by itself. The LEDs' minus side must not touch the pack's minus, so the current sensor moves to the
driver's input.

**What it can't do.** Everyone can see it, so it gives the Eye away and can dazzle someone at 2 m. Rain, dust and moths
close to the lens will glow, so the light needs its own clear windows and a wall between them and the camera. The
planned black disc would block it. No maker's sheet was found for the LEDs, so the 700 mA is the shop's word. If a
proper sheet matters more than price, Rabtron's
[Luxeon Rebel star](https://www.rabtron.co.za/high-power-leds/6771-rebel-star-luxeon-mcpcb-200-lm.html) at R75.33 is the
one to look at. Eye safety hasn't been assessed, and a qualified person has to do that before the light is lit near
people.

**What the bench must show:** a still and a walking person at 2, 5, 10 and 15 m; the plate, LED, driver and camera
temperatures in the closed housing; the light going dark on a stopped heartbeat, an unplugged Pi and a hot plate; and
what rain does to the picture.

## Seeing heat

A heat sensor sees a warm person in full darkness without any light. It can't show a face, so it helps the white light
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

**The pick is the 80 by 62.** For R170.62 more, a person is still a shape at 10 m and not two or three warm dots, and
that comes closer to the white light's reach. The smaller one is the way back if only the first 5 m matter, or if the
sensor has to be tiny.

Stacked on the Pi, its board would take GPIO23 and GPIO24, which the motion sensor and the radar already use. So it
isn't stacked. It is wired with loose leads, and only its two lines move: reset to GPIO16 and data-ready to GPIO5. The
sensors stay where they are. Its address, 0x40, is also the current sensor's, so the current sensor is set to 0x41.

**It should turn with the camera**, so both look at the same thing. It sees 45° where the camera sees 66°, so to search the
whole front the head looks left, middle and right. It needs the head to carry its opening along. A
sensor turning behind a fixed hole loses its view. Glass and acrylic block this kind of heat completely, so its opening
is bare or a germanium window. Whether thin polythene would do is not known.

What it costs beyond the money: the software's heat grid is fixed at 32 by 24 today, the maker's own code is Python and
ours is C#, and the housing's opening for it was drawn for the smaller board. On a hot evening a person can be as warm
as the wall behind them, and then no heat sensor sees them well. The bench tries it at 2, 5, 10 and 15 m, on a cool
night and a hot one.

## Turning the camera

The narrower camera can look left, middle and right on two small motors, one for turning and one for nodding. This is
for later. The pick is **two DFRobot 9 g metal servos that report their own angle**, because the software has to know
where the camera points and has to say so when it doesn't. An ordinary hobby servo can't tell it that.

| Part and why | Shop | Qty | Price inc VAT | Stock words, 2026-12-21 | Link |
|---|---|---|---|---|---|
| DFRobot 9 g metal servo, 180°, with angle feedback (SER0047) | DIYElectronics | 2 | R142.00 each, R284.00 | 4 | https://www.diyelectronics.co.za/store/servos/3219-dfrobot-9g-metal-servo-with-analog-feedback-180-15kg.html |
| ADS1115 board, which reads both angles for the Pi | PiShop | 1 | R48.90 | 40 | https://www.pishop.co.za/store/4-channels-ads1115-adc-module |
| 5 V 2.5 A converter, so the motors run from the 24 V pack and not from the Pi | PiShop | 1 | R162.90 | 9 | https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input |
| **Total, before delivery** | | | **R495.80** | | |

[Its sheet](https://static.chipdip.ru/lib/350/DOC011350844.pdf) gives 1.3 kg·cm at 4.8 V, 0.8 A when it is stuck, a
0 to 3.3 V signal for its angle, and a working range of -10 to 50 °C. Two stuck motors pull 1.6 A, which is why they get
their own converter. That converter takes 27 V at most, close to what a high 24 V pack gives, so the pack is measured
first. The Pi steers the motors straight from GPIO12 and GPIO13.

The other two ways were an ordinary servo such as the
[MG90S](https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=MG90S) (R66.90), which is cheaper but
doesn't know its angle, and Waveshare's
[SC15](https://www.pishop.co.za/store/sc15-17kg-large-torque-programmable-serial-bus-servo) (R373.22, 5 in stock), which
reports its angle, load and speed but is strong far beyond need, needs a separate adapter and costs more than twice as
much. A single ball-shaped motor that turns every way wasn't found as a product, only as research and home-made
projects. A ball-shaped head with these two motors inside looks the same from outside.

## Telling left from right

The motion sensor and the radar only wake the agent, and the agent finds the side by looking. So no tracking radar, no
second motion sensor and no sonar is on any list. A radar that tracks people, such as Hi-Link's LD2450, gives each
person's place to 6 m and could come back as an idea, but no `.co.za` shop we could read had one that ships from South
Africa.

## Audio still to buy (prices read 2026-12-16)

His order screenshot (2026-12-16) shows none of the audio made it into the PiShop order, so the four audio parts
moved here from "already his".

| Part and why | Shop | Qty | Price inc VAT | Stock words today | Link |
|---|---|---|---|---|---|
| ReSpeaker 2-Mics Pi pHAT (the two microphones, stacks on the Pi Zero) | PiShop | 1 | R357.90 | "5 In Stock" | https://www.pishop.co.za/store/respeaker-2-mics-pi-phat_0 |
| 8 ohm 5 W speaker set, 100 x 45 x 21 | PiShop | 1 | R79.90 | "7 In Stock" | https://www.pishop.co.za/store/8%CF%89-5w-speaker |
| JST-PH 2-pin jumper cable, 200 mm (speaker into the pHAT's JST socket) | PiShop | 1 | R10.90 | not shown | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=JST |
| 2-pin plug-in screw terminal blocks, 5.08 mm (pack of 5; the two quick-connects) | PiShop | 1 pack | R11.39 | not shown | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=terminal+block |

The audio still to buy comes to about R460 including VAT. One thing isn't verified. The speaker's page says it suits
a "4PIN speaker header" on Waveshare boards and doesn't name its connector, while the pHAT's socket is JST-PH. The
JST lead covers that only if the speaker's wires can be joined to it with the terminal blocks, which is our
judgement, not a page's. So verify the speaker's connector and pinout before wiring. RS also lists the pHAT
(174-3272, R274.76 inc VAT), but on back order to late January 2027, and RS is no longer a shop Nagwag buys from (see
*The held 850 nm parts*, below). How the casing holds the pHAT and the speaker is in
[the mechanical assembly doc](../ir-ring-kit-and-assembly.md).

## Temperature sensor (price read 2026-12-16)

| Part and why | Shop | Qty | Price inc VAT | Stock words today | Link |
|---|---|---|---|---|---|
| Waterproof DS18B20 temperature sensor with resistor, 6 x 30 steel probe on a 91 cm lead (on the white LEDs' metal plate) | PiShop | 1 | R34.90 | "54 In Stock" | https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras |

This probe tells the software how warm the white light's plate is. It is counted once, in
[the white light](#the-white-light)'s list.

The housing items (the disc, the screws, glue and foam) are in [the mechanical parts list](../parts.md).
The dome is not in that list: it is left for now, and [the mechanical assembly doc](../ir-ring-kit-and-assembly.md)
says why and how a bought one would be seated.

## What each holder has to fit

Every part gets a holder for the bench and a fitting in the housing. This is what the mechanical engineer needs for
each one. A size that no source gives is measured on the part itself.

| Part | Size | Holes | Where the wires go | Source |
|---|---|---|---|---|
| Camera Module 3 | 25 by 23.862 mm | four of 2.2 mm, 21 by 12.5 mm apart | ribbon at the top edge, on the back | Raspberry Pi's drawing |
| White LED star | not given | six edge notches | solder pads on the front, plus and minus on opposite sides | Rabtron's picture |
| 45° lens | 22 mm across, 14.5 mm tall | none | | Rabtron's page |
| LDD-700H driver | 31.8 by 20.3 by 12.2 mm | none, it solders to the board by its pins | pins underneath | Mean Well's sheet |
| KSD-60 thermal switch | 30 by 15.8 by 11.9 mm | a fixed bracket, spacing not given | two flat tabs; its face sits on the LED plate | Communica's page |
| Thermal Camera HAT | 65 by 30.5 mm, lens 14.53 mm and 11.38 mm from the corner | four, 58 by 23.5 mm apart | 40-pin header along one long edge | [Waveshare's drawing](https://www.waveshare.com/w/upload/9/94/Thermal_Camera_HAT_Dimension.jpg) |
| SER0047 servo | 22.9 by 12.2 by 32.5 mm | spacing not given | lead at one end | DFRobot's sheet |
| 5 V converter | 25 by 15 by 6.3 mm | none given | | PiShop's page |
| ADS1115 board | not given | not given | | |

## The infrared light

> **A record only.** Louis dropped infrared on 21 December 2026. Nothing in this section is to be bought or built.

The Eye's night light was to be [the infrared illuminator](ir-driver/README.md): forty Kingbright L-53F3BT 940 nm LEDs in
four aimed groups, four LM317 current sources, and a hardware cutoff that kept them dark unless the safety loop
kept asking for light. Its own page holds its full parts list, each line with the schematic references it fills and
its link, every part from a `.co.za` shop that ships from South Africa. On 20 and 21 December 2026 it came to
R904.94 including VAT before delivery, plus the bench's supply, oscilloscope and multimeter. That sum
is in no total now. The same board could have carried 850 nm LEDs instead, which was a proposal under
[The 850 nm LEDs for the illuminator](#the-850-nm-leds-for-the-illuminator).

## The 850 nm LEDs for the illuminator

> **A record only.** Louis dropped infrared on 21 December 2026. Nothing in this section is to be bought or built.

The night light could have been 850 nm, with parts from a `.co.za` shop. Communica lists Kingbright's L-7113SF7BT,
a 5 mm 850 nm LED in the same package as the 940 nm L-53F3BT the [illuminator](ir-driver/README.md) is drawn with. By
the two data sheets it can take that LED's place with no other part on the board changed. The switches, the watchdog,
the current sources, the resistors and the 24 V pack all stay.

This was a proposal, never an order. The swap still has to be drawn: the LEDs' value, the title and one note on the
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

> **A record only.** Louis dropped infrared on 21 December 2026. Nothing in this section is to be bought or built.

Before the illuminator, the Eye's light was to be a ring of four 850 nm OSLON stars on a Mean Well LDD-300L, run
from a 12 V plug pack that also fed the Pi through a buck converter. That design was held, and it is now dropped with the rest of infrared. Its stars and driver were
priced at RS South Africa, and since 20 December 2026 record 0001 lets a part come only from a shop on a `.co.za`
domain that ships from South Africa, which rules RS out
([decision record 0001](../../../docs/adr/0001-three-standing-rules.md)). The 12 V pack, its socket and the buck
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

On 2026-12-14 these parts came to about R1,111 including VAT, before delivery; that sum is in no total now. RS
showed prices excluding VAT with the including price beside, PiShop says "Inc VAT", and Communica's feed shows no VAT
words, so its prices were taken as excluding and multiplied by 1.15.

## Not priced or not verified

Communica doesn't publish its delivery charge, and PiShop shows its own only in the cart. The prices dated 2026-12-14
and 2026-12-16 are days old, so read each page again before ordering. Hookup wire past the parts' own leads is an
oddment and isn't priced. The 24 V pack's polarity is checked with a meter before its wires go into any
terminal. Communica's feed says only that a part is available, never how many there are.

The acrylic sheet and its cutting, the hardware-store screws and the radar's foam are in
[the mechanical parts list](../parts.md).

Sources, all read on 21 December 2026 unless a line says otherwise: PiShop, DIYElectronics and Rabtron product pages;
Communica's search feed; and the makers' sheets linked in each section. For the infrared record: the data sheets and pages
linked in the 850 nm section, RS product pages, and the ILS PowerStar and Mean Well LDD data sheets linked in
[the electrical review](wiring-and-electrical-review.md#the-held-850-nm-ring).

---

[Docs index](../../../docs/README.md) · Related: [mechanical parts](../parts.md), [the wiring and electrical review](wiring-and-electrical-review.md), [the dropped infrared illuminator](ir-driver/README.md), [the guides](../guides/README.md)
