# The Nagwag Eye prototype: the electrical parts list

![The electrical parts at a glance: what is already his, what is still to buy and what is not priced or verified](diagrams/parts-overview.svg)

This is a reference: the Eye's electrical parts, what Louis already has and what is still to buy, with each price read on the shop's own page on the date beside it. Nothing here is ordered; Louis buys. The casing's mechanical parts (printer and filament, cooling, screws, glue, cut acrylic) are in [the mechanical parts list](../parts.md), the wiring and the electrical review are in [the wiring and electrical review](wiring-and-electrical-review.md), and the step-by-step how-tos are in [the guides](../guides/README.md).

**Hold the 850 nm power parts.** This is an inventory. Keep the stars, LDD and integrated assembly unpowered pending the [electrical review](wiring-and-electrical-review.md#electrical-review-before-integration).

## Already his (PiShop order and Takealot, 2026-12-14)

- Pi Zero 2 WH with the acrylic kit and 64 GB card
- Camera Module 3 NoIR Wide, with the 200 mm 22-pin cable
- HC-SR501 PIR, LD2410C radar
- Two 940 nm 5 mm LED kits. Use four verified emitters, one per holder. Keep the receivers and spare emitters aside.
- Two 330 Ω ±5%, 0.5 W resistors for the lights. Two 1 kΩ resistors for the later, verified sensor outputs.
- The one Pi 5 V micro-USB supply, insulated jumper sockets, breadboard, wire and heat-shrink.

The printer (Flashforge Adventurer 5M Pro) and the filament (1 kg black ASA, 1 kg black PETG) he already has are in [the mechanical parts list](../parts.md).

## Electronics still to buy (prices read 2026-12-14)

RS shows prices excluding VAT with the including price beside; PiShop says "Inc VAT"; Communica's
feed shows no VAT words, so those are taken as excluding and multiplied by 1.15.

| Part and why | Shop | Qty | Price inc VAT | Stock words then | Link |
|---|---|---|---|---|---|
| OSLON Black 1 PowerStar 850 nm star, 20x20 board (the ring); maker code ILH-IN01-85NL-SC201-WIR200 | RS 188-0393 | 4 | R171.59 each, R686.36 | "In Stock", 109 | https://za.rs-online.com/web/p/ir-leds/1880393 |
| Mean Well LDD-300L constant-current driver, 300 mA, PWM dim pin (drives the string) | RS 149-581 | 1 | R97.13 | "In Stock", 89 | https://za.rs-online.com/web/p/led-drivers/0149581 |
| 5 V 2.5 A buck converter, 6.5-27 V in (powers the Pi from the 12 V) | PiShop | 1 | R153.51 | 9 in stock | https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input |
| 12 V 2.55 A plug pack, 5.5x2.1 mm plug (candidate for the unpowered 850 nm design review); Communica psu-swm-12v-2-55a-smf | Communica | 1 | R166.75 (taken) | not read | https://www.communica.co.za/products/psu-swm-12v-2-55a-smf |
| Inline DC socket 2.1 mm with lead (takes the plug pack); Communica mj077-lead | Communica | 1 | R7.36 (taken) | not read | https://www.communica.co.za/products/mj077-lead |

**Parts only: about R1,111 including VAT.** Delivery: PiShop shows it in the cart; RS and Communica not read.

**The thermal camera, next month, NOT bought (his word, and not in the total):** Waveshare MLX90640 IR array, 32x24 pixels,
55 x 35 degree view, board 28 x 16 mm with 2.0 mm holes, I2C on the Pi's bus, R1,499.90 inc VAT, 7 in
stock at PiShop (read 2026-12-14):
https://www.pishop.co.za/store/mlx90640-ir-array-thermal-imaging-camera-3224-pixels-55-fov
Its hole spacing is not on the page. How the casing takes it is in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md).

**Why not the 940 nm kit he bought:** the 5 mm 940 nm LEDs are low-power indicators (tens of mW), and the
NoIR sensor is noticeably less sensitive at 940 than 850. They stay useful as close-range fill or IR beacons.

## Audio still to buy (prices read 2026-12-16)

His order screenshot (2026-12-16) shows none of the audio made it into the PiShop order, so the four
audio parts move here from "already his".

| Part and why | Shop | Qty | Price inc VAT | Stock words today | Link |
|---|---|---|---|---|---|
| ReSpeaker 2-Mics Pi pHAT (the two microphones, stacks on the Pi Zero) | PiShop | 1 | R357.90 | "5 In Stock" | https://www.pishop.co.za/store/respeaker-2-mics-pi-phat_0 |
| 8 ohm 5 W speaker set, 100 x 45 x 21 | PiShop | 1 | R79.90 | "7 In Stock" | https://www.pishop.co.za/store/8%CF%89-5w-speaker |
| JST-PH 2-pin jumper cable, 200 mm (speaker into the pHAT's JST socket) | PiShop | 1 | R10.90 | not shown | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=JST |
| 2-pin plug-in screw terminal blocks, 5.08 mm (pack of 5; the two quick-connects) | PiShop | 1 pack | R11.39 | not shown | https://www.pishop.co.za/store/index.php?rt=product%2Fsearch&keyword=terminal+block |

**Audio still to buy: about R460 including VAT.** Not verified: the speaker's page says it suits a
"4PIN speaker header" on Waveshare boards and does not name its connector, and the pHAT's socket is
JST-PH; the JST lead covers that only if the speaker's wires can be joined to it with the terminal
blocks, which is our judgement, not a page's. RS also lists the pHAT (174-3272, R274.76 inc VAT) but
on back order to late January 2027, named so nobody waits on it. Verify the speaker connector and pinout before wiring. How the casing holds the pHAT and the speaker is in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md).

## Temperature sensor (price read 2026-12-16)

| Part and why | Shop | Qty | Price inc VAT | Stock words today | Link |
|---|---|---|---|---|---|
| Waterproof DS18B20 temperature sensor with resistor, 6 x 30 steel probe on a 91 cm lead (the air near the stars, supplementary measurement only) | PiShop | 1 | R34.90 | "54 In Stock" | https://www.pishop.co.za/store/waterproof-ds18b20-digital-temperature-sensor---extras |

This sensor is not in the totals above.

The housing items (the IR-transmitting disc, the screws, glue and foam) are in [the mechanical parts list](../parts.md). The dome is not in that list: it is left for now, and [the mechanical assembly doc](../ir-ring-kit-and-assembly.md) says why and how a bought one would be seated.

## Not priced or not verified

- Delivery for RS and Communica (PiShop shows it in the cart).
- Prices dated 2026-12-14 are two days old; read the page again before ordering.
- Communica's two prices and stock.
- Hookup wire past the stars' own 200 mm leads: an oddment, not priced.
- Actual adapter polarity. Check the specified positive centre on the actual plug pack with a meter before wiring.

The acrylic sheet and its cutting, the hardware-store screws and the radar's foam are in [the mechanical parts list](../parts.md).

Sources: RS product pages and the ILS PowerStar and Mean Well LDD datasheets linked in [the electrical review](wiring-and-electrical-review.md#electrical-review-before-integration); PiShop product pages (including the DS18B20 sensor's); Communica search feed.

---

[Docs index](../../../docs/README.md) · Related: [mechanical parts](../parts.md), [the wiring and electrical review](wiring-and-electrical-review.md), [the guides](../guides/README.md)
