# The Nagwag Eye prototype: the electrical parts list

This is a reference: the Eye's electrical parts, what Louis already has and what is still to buy, with each price read
on the shop's own page on the date beside it. Nothing here is ordered; Louis buys. The page starts with what he
has, then the infrared light, the audio and the temperature probe still to buy, then the earlier 850 nm parts that
are held, then the thermal camera still to come, and ends with what isn't priced or verified. The casing's mechanical parts (printer and filament, cooling,
screws, glue, cut acrylic) are in [the mechanical parts list](../parts.md), the wiring and the electrical review are
in [the wiring and electrical review](wiring-and-electrical-review.md), and the step-by-step how-tos are in
[the guides](../guides/README.md).

![The electrical parts at a glance: what is already his, the infrared light's own list, the audio still to buy, the held 850 nm parts and what is not priced or verified](diagrams/parts-overview.svg)

## Already his (PiShop order and Takealot, 2026-12-14)

| What he has | Notes |
| --- | --- |
| Pi Zero 2 WH with the acrylic kit and 64 GB card | the Eye's Pi, and the Pi the infrared light's inputs were worked out for |
| Camera Module 3 NoIR Wide, with the 200 mm 22-pin cable | |
| HC-SR501 PIR, LD2410C radar | |
| Two 940 nm 5 mm LED kits | use four verified emitters, one per holder; keep the receivers and spare emitters aside |
| Two 330 Ω ±5%, 0.5 W resistors for the lights, and two 1 kΩ resistors | the 1 kΩ pair is for the later, verified sensor outputs |
| The one Pi 5 V micro-USB supply, insulated jumper sockets, breadboard, wire and heat-shrink | |

The printer (Flashforge Adventurer 5M Pro) and the filament (1 kg black ASA, 1 kg black PETG) he already has are in
[the mechanical parts list](../parts.md).

The 940 nm kit's 5 mm LEDs are low-power indicators, tens of mW each, and the NoIR sensor is noticeably less
sensitive at 940 than at 850 nm. So they light the desk demo, and stay useful as close-range fill or IR beacons, but
they are not the night light.

## The infrared light

The Eye's night light is [the infrared illuminator](ir-driver/README.md): forty Kingbright L-53F3BT 940 nm LEDs in
four aimed groups, four LM317 current sources, and a hardware cutoff that keeps them dark unless the safety loop
keeps asking for light. Its own page holds its full parts list, each line with the schematic references it fills and
its link, every part from a `.co.za` shop that ships from South Africa. On 20 and 21 December 2026 it came to
R904.94 including VAT before delivery, plus the bench's supply, oscilloscope and multimeter. That list is the one to
buy from, so its lines aren't repeated here.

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
| Waterproof DS18B20 temperature sensor with resistor, 6 x 30 steel probe on a 91 cm lead (the air near the LED groups, supplementary measurement only) | PiShop | 1 | R34.90 | "54 In Stock" | https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras |

This is the same probe as U5 in the infrared light's parts list, and it is counted there, so it is bought once.

The housing items (the IR-transmitting disc, the screws, glue and foam) are in [the mechanical parts list](../parts.md).
The dome is not in that list: it is left for now, and [the mechanical assembly doc](../ir-ring-kit-and-assembly.md)
says why and how a bought one would be seated.

## The held 850 nm parts

Before the illuminator, the Eye's light was to be a ring of four 850 nm OSLON stars on a Mean Well LDD-300L, run
from a 12 V plug pack that also fed the Pi through a buck converter. That design is held. Its stars and driver were
priced at RS South Africa, and since 20 December 2026 record 0001 lets a part come only from a shop on a `.co.za`
domain that ships from South Africa, which rules RS out
([decision record 0001](../../../docs/adr/0001-three-standing-rules.md)). The 12 V pack, its socket and the buck
converter belonged to that same design, so they are held with it. Nothing below is to be bought. Keep any of these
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

## The thermal camera, next month

It is not bought (his word), and it is in no total. It is a Waveshare MLX90640 IR
array: 32x24 pixels, a 55 x 35 degree view, on a 28 x 16 mm board with 2.0 mm holes, on the Pi's I2C bus. PiShop had
it at R1,499.90 inc VAT, 7 in stock, on 2026-12-14:
https://www.pishop.co.za/store/mlx90640-ir-array-thermal-imaging-camera-3224-pixels-55-fov. Its hole spacing is not on
the page. How the casing takes it is in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md).

## Not priced or not verified

Communica doesn't publish its delivery charge, and PiShop shows its own only in the cart. The prices dated 2026-12-14
and 2026-12-16 are days old, so read each page again before ordering. Hookup wire past the parts' own leads is an
oddment and isn't priced. The 24 V pack's polarity is checked with a meter before its wires go into the illuminator's
terminal, which is a row in [the illuminator's bench checks](ir-driver/README.md#what-the-bench-must-check).

The acrylic sheet and its cutting, the hardware-store screws and the radar's foam are in
[the mechanical parts list](../parts.md).

Sources: PiShop product pages (the DS18B20 probe's included), Communica's search feed, and, for the held parts, RS
product pages and the ILS PowerStar and Mean Well LDD datasheets linked in
[the electrical review](wiring-and-electrical-review.md#electrical-review-before-integration).

---

[Docs index](../../../docs/README.md) · Related: [the infrared illuminator](ir-driver/README.md), [mechanical parts](../parts.md), [the wiring and electrical review](wiring-and-electrical-review.md), [the guides](../guides/README.md)
