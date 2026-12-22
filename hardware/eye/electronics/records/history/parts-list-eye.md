# The Eye's electrical parts, the whole list

A proposal for Louis, never an order. Read on 21 December 2026 unless a line says otherwise. All prices include VAT and
leave out delivery. "Have" comes only from the repository's own record of his orders or from his words. The printed
parts, filament, screws, seals, window, glue and the LEDs' metal plate are in the mechanical engineer's list, not here.

| Group | Total inc VAT |
|---|---|
| 1. Already his | R0 |
| 2. The camera, needed | R495.90 |
| 3. The white light, needed | R1,072.73 |
| 4. The sound, needed | R460.09 |
| **Needed** | **R2,028.72** |
| 5. The heat sensor, optional | R1,670.52 |
| 6. The motors, optional | R495.80 |
| **Optional** | **R2,166.32** |
| **Everything** | **R4,195.04** |

## 1. Already his

| Part | Its job | Qty | Where that is known from |
|---|---|---|---|
| Raspberry Pi Zero 2 WH with acrylic kit | the Eye's computer | 1 | parts list, order of 2026-12-14 |
| 64 GB SD card | the Pi's disk | 1 | parts list, same order |
| 5 V micro-USB supply | feeds the Pi, sensors and sound | 1 | parts list; 2.5 A by the bench-camera guide, his own label not confirmed |
| Camera cable, 200 mm, 22-pin to 15-pin | camera to Pi | 1 | parts list; his words: connector and clip are fine |
| HC-SR501 motion sensor | wakes the agent | 1 | parts list |
| LD2410C radar | wakes the agent | 1 | parts list |
| 1 kΩ resistors | one in each sensor's output wire | 2 | parts list |
| Jumper sockets, breadboard, wire, heat-shrink | all the wiring | | parts list; how many and how thick is not confirmed |
| Camera Module 3 NoIR Wide | broken, not used | 1 | his words, 2026-12-21 |
| Two 940 nm LED kits, two 330 Ω resistors | not used, infrared is dropped | | parts list |

## 2. The camera, needed: R495.90

| Part | Its job | Qty | Price inc VAT | Stock | Link |
|---|---|---|---|---|---|
| Raspberry Pi Camera Module 3, standard, "76°"  | the picture | 1 | R495.90 | 261 at PiShop | https://www.pishop.co.za/store/raspberry-pi-camera-module-3-standard-76-lens |
| Spare 200 mm cable, only if he wants one, in no total | camera to Pi | 1 | R18.89 | 53 at PiShop | https://www.pishop.co.za/store/raspberry-pi-5-camera-adapter-cable-200mm |

## 3. The white light, needed: R1,072.73

Not drawn yet, so the small parts can change. By calculation it shows a person to about 13 m and a face to about 4 m
straight ahead, taking the shop's lower brightness of 160 lumens; the same page also says 230. Rabtron is closed until 4 January 2027. Communica says "available" and
never how many.

| Part | Its job | Qty | Price inc VAT | Stock | Link |
|---|---|---|---|---|---|
| 3 W white LED star, WW-E201WL1-W4, 160 to 250 lumens by the shop's two figures | the light (4 and 1 spare) | 5 | R175.00 | 102 at Rabtron | https://www.rabtron.co.za/high-power-leds/4508-3w-high-power-led-white-160180lm.html |
| 45° lens with holder, WSD-LS111445 | aims the light (4 and 1 spare) | 5 | R57.50 | 66 at Rabtron | https://www.rabtron.co.za/high-power-led-lenses-optics/7383-high-power-led-lens-45-deg.html |
| Mean Well LDD-700H | the LED driver, holds 700 mA | 1 | R120.75 | 1 at Rabtron | https://www.rabtron.co.za/700ma-led-drivers/10662-led-driver-mean-well-ldd-700h.html |
| 24 V 2.5 A pack | feeds the light, and the motors later | 1 | R322.00 | available, 2026-12-20 | https://www.communica.co.za/products/psu-swmdt-24v-2-5a |
| KSD-60 thermal switch | cuts the light at 60 °C with no software, and clears the latch so it stays dark | 1 | R36.22 | available | https://www.communica.co.za/products/ksd-60 |
| DS18B20 probe | tells the software the plate's temperature | 1 | R34.90 | 54 at PiShop | https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras |
| DS18B20, bare | tells the software how warm the air at the camera is | 1 | R21.90 | 643 at PiShop | https://www.pishop.co.za/store/ds18b20-temperature-sensor-to-92 |
| INA219 board | measures the light's current, in the driver's minus wire | 1 | R28.90 | 13 at PiShop | https://www.pishop.co.za/store/ina219-i2c-interface-high-side-dc-current-sensor-breakout-power |
| The small parts below | the cutoff and its protection | | R275.56 | available, 2026-12-20 and 21 | Communica |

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

## 4. The sound, needed: R460.09

| Part | Its job | Qty | Price inc VAT | Stock | Link |
|---|---|---|---|---|---|
| ReSpeaker 2-Mics Pi HAT | two microphones and the speaker's amplifier | 1 | R357.90 | 5 at PiShop | https://www.pishop.co.za/store/respeaker-2-mics-pi-phat_0 |
| 8 ohm 5 W speaker set | the voice | 1 | R79.90 | 7 at PiShop | https://www.pishop.co.za/store/8%CF%89-5w-speaker |
| JST-PH 2-pin cable, 200 mm | speaker to microphone board; that it fits is not confirmed | 1 | R10.90, 2026-12-16 | not confirmed | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=JST |
| 2-pin plug-in screw terminals, 5.08 mm | the quick-connects | 1 pack of 5 | R11.39, 2026-12-16 | not confirmed | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=terminal+block |

## 5. The heat sensor, optional: R1,670.52

| Part | Its job | Qty | Price inc VAT | Stock | Link |
|---|---|---|---|---|---|
| Waveshare Thermal Camera HAT, 80 by 62 | finds a warm person, cat or dog in the dark | 1 | R1,670.52 | 4 at PiShop | https://www.pishop.co.za/store/long-wave-ir-thermal-imaging-camera-module-8062-pixels |

It needs about ten loose jumper wires to the Pi. If his run out, PiShop's
[40 female-to-female, 300 mm](https://www.pishop.co.za/store/female-to-female-jumper-wire-cable-line-multicolor-300mm)
are R29.90, stock not confirmed, in no total.

## 6. The motors, optional: R495.80

| Part | Its job | Qty | Price inc VAT | Stock | Link |
|---|---|---|---|---|---|
| DFRobot 9 g metal servo, 180°, with angle feedback (SER0047) | one turns, one nods | 2 | R284.00 | 4 at DIYElectronics | https://www.diyelectronics.co.za/store/servos/3219-dfrobot-9g-metal-servo-with-analog-feedback-180-15kg.html |
| ADS1115 board | reads both angles for the Pi | 1 | R48.90 | 40 at PiShop | https://www.pishop.co.za/store/4-channels-ads1115-adc-module |
| 5 V 2.5 A converter | feeds the motors from the 24 V pack | 1 | R162.90 | 9 at PiShop | https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input |

## Power and pins

| Part | Powered from | Most it draws | Pins on the Pi |
| --- | --- | --- | --- |
| Pi Zero 2 W | its own 5 V micro-USB pack | the maker asks for a 5 V 2.5 A supply | |
| Camera Module 3, standard | the Pi, through the ribbon | not found | the camera socket |
| HC-SR501 motion sensor | the Pi's 5 V | under 0.05 mA, by the shop | GPIO23 |
| LD2410C radar | the Pi's 5 V | about 80 mA on average, by the shop | GPIO24 for its output; GPIO14 and 15 planned for its serial line, which stays disconnected until its labels and level are verified |
| Thermal camera, 80 by 62 | the Pi's 5 V | 61 mA | GPIO7, 9, 10 and 11 for its data, GPIO2 and 3, reset on GPIO16, ready on GPIO5 |
| Microphone board and speaker | the Pi's 5 V | not found | GPIO18 to 21 for sound, GPIO2 and 3, its button on GPIO17, its own lamps on GPIO10 and 11 |
| White light, four LEDs on their driver | the 24 V pack | about 0.45 A at 24 V, 10 to 11 W | command on GPIO27, heartbeat on GPIO22, inhibit on GPIO26, the switch's read-back on GPIO6, the latch's read-back on GPIO25 |
| Current sensor, in the light driver's minus wire | the Pi's 3.3 V | about 1 mA | GPIO2 and 3, address 0x41 |
| Two temperature probes, one on the LED plate and one beside the camera | the Pi's 3.3 V | about 1.5 mA each | GPIO4, shared, each by its own number |
| Two motors | the 24 V pack, through their own 5 V converter | 0.8 A each when stuck, 1.6 A at 5 V | GPIO12 and 13 |
| Motor angle reader | the Pi's 3.3 V | under 1 mA | GPIO2 and 3, address 0x48 |

GPIO2 and 3 are one shared line, each part on its own address. Only GPIO8 stays free. No other two parts share a
pin, but the microphone board's own lamps sit on the thermal camera's data line and may flicker.

## Not confirmed

- Delivery for every shop.
- What the camera, the microphone board and the speaker draw, and so the Pi supply's busiest sum. The bench measures it.
- The speaker's plug, the LED star's maker sheet, and hole spacings for the servo, the thermal switch and the small boards.
- Bench tools he has: a 0 to 40 V bench supply, an oscilloscope and a multimeter are needed for the light's checks.
