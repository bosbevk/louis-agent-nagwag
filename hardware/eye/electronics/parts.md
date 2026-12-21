# The Nagwag Eye prototype: the electrical parts list

This is a reference: the Eye's electrical parts, what Louis already has and what is still to buy, with each price read
on the shop's own page on the date beside it. Nothing here is ordered; Louis buys. The page starts with what he
has, then the infrared light, the audio and the temperature probe still to buy, then the 850 nm LEDs that could replace
the light's 940 nm ones, then the earlier 850 nm parts that are held, then the thermal camera still to come, and ends
with what isn't priced or verified. The casing's mechanical parts (printer and filament, cooling, screws, glue, cut
acrylic) are in [the mechanical parts list](../parts.md), the wiring and the electrical review are
in [the wiring and electrical review](wiring-and-electrical-review.md), and the step-by-step how-tos are in
[the guides](../guides/README.md).

![The electrical parts at a glance: what is already his, the infrared light's own list, the audio still to buy, the 850 nm LEDs proposed for the light, the held 850 nm parts and what is not priced or verified](diagrams/parts-overview.svg)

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
buy from, so its lines aren't repeated here. The same board could carry 850 nm LEDs instead, a proposal under
[The 850 nm LEDs for the illuminator](#the-850-nm-leds-for-the-illuminator).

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

## The 850 nm LEDs for the illuminator

The night light can be 850 nm after all, with parts from a `.co.za` shop. Communica lists Kingbright's L-7113SF7BT,
a 5 mm 850 nm LED in the same package as the 940 nm L-53F3BT the [illuminator](ir-driver/README.md) is drawn with. By
the two data sheets it can take that LED's place with no other part on the board changed. The switches, the watchdog,
the current sources, the resistors and the 24 V pack all stay.

This is a proposal, never an order. The swap still has to be drawn: the LEDs' value, the title and one note on the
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

Sources: PiShop product pages (the DS18B20 probe's included), Communica's search feed, the data sheets and pages linked
in the 850 nm section, and, for the held parts, RS product pages and the ILS PowerStar and Mean Well LDD datasheets
linked in
[the electrical review](wiring-and-electrical-review.md#electrical-review-before-integration).

---

[Docs index](../../../docs/README.md) · Related: [the infrared illuminator](ir-driver/README.md), [mechanical parts](../parts.md), [the wiring and electrical review](wiring-and-electrical-review.md), [the guides](../guides/README.md)
