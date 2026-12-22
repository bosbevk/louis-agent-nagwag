## Electrical review before integration

The Eye's night light is [the infrared illuminator](ir-driver/README.md), revision B.2: forty 940 nm LEDs in four
groups on LM317 current sources, behind two switches in series that a watchdog, a latch and an inhibit line hold
dark unless the safety loop keeps asking for light. It stays unpowered until this review is done. The electronics
reviewer checks the circuit, and a qualified electronics professional looks at the cutoff, the heat and the optical
exposure. Then the bench works through the checks on
[the illuminator's page](ir-driver/README.md#what-the-bench-must-check), on a dummy load first, and records each
result before the light is used. That page holds the circuit, its limits, what the software must do and its parts.

The illuminator answers the old review's demand for darkness in hardware, since software alone can't guarantee it.
Its outputs are off by default. Its supply is switched by a normally-off pair of switches with an inhibit of their
own. It reads its switches and its latch back as fault feedback, and its temperature probe and current sensor give
the software what an overtemperature shutdown needs. Its bench checks are set out to show it dark through start-up, a
stopped heartbeat, a broken wire, the Pi's power lost and an overvoltage. The software's own part, and the heat trip, are
settled by those checks and the driver, not by this page.

The Pi's pins have to be shared out with care. The illuminator's harness takes physical pin 4 for its 5 V and pin 14
for ground, so the desk demo's four LEDs come off pins 4 and 6 before it is fitted. Its signals are GPIO4, 6, 22, 25,
26 and 27 and the I2C pins 3 and 5. None of them is GPIO18, which stays reserved for the
[ReSpeaker](https://wiki.seeedstudio.com/ReSpeaker_2_Mics_Pi_HAT/)'s I²S bit clock. Check its
[schematic](https://cdn.robotshop.com/media/S/See/RB-See-944/pdf/seeedstudio-respeaker-2-mics-pi-hat-schematics.pdf)
against the actual board revision and enabled overlays. None of them is GPIO23 or GPIO24 either, the PIR's and the
radar's in the plan above.

Heat and exposure are measured, never assumed. The
[DS18B20 probe on the parts list](parts.md#temperature-sensor-price-read-2026-12-16) reads the air near the LED groups
and is a supplementary measurement only. LED and LM317 temperatures are measured to stability in the closed
enclosure, at worst-case load and ambient, before the heat trip is set. Infrared exposure is assessed through the
actual optics and during servicing, and shielding and exposure controls are approved before the light is energised.

Power is checked at the Pi too. The
[Pi Zero 2 W brief](https://pip-assets.raspberrypi.com/categories/584-raspberry-pi-zero-2-w/documents/RP-008359-DS-1-raspberry-pi-zero-2-w-product-brief.pdf)
recommends 5 V at 2.5 A. The illuminator's logic now draws from the Pi's 5 V as well, about 23 mA through its bleed
resistor plus its three chips. So measure the rail's voltage and current at simultaneous camera, processor, sensor,
audio and illuminator peaks, start-up included. Check the wiring, strain relief, supply isolation, backfeed,
polarity and short-circuit protection. Leave the PIR and [radar](https://www.hlktech.net/index.php?id=65) outputs
disconnected until their exact revisions, pinouts, supply voltages, output levels and GPIO compatibility are
verified.

### The held 850 nm ring

The earlier design, a ring of four 850 nm OSLON stars on a Mean Well LDD-300L, is held, because its stars and driver
were to come from RS, which [record 0001](../../../docs/adr/0001-three-standing-rules.md) no longer allows (see
[the parts list](parts.md)). Keep its stars and any integrated assembly unpowered, and use the enclosure for dry
fitting only. Leave the LDD's input, output and control pins disconnected and individually insulated, and don't
hot-plug its LEDs.

What its review had found stays true of it, if it ever comes back. [RS 149-581](https://za.rs-online.com/web/p/led-drivers/0149581)
was the pinned LDD-300L, read against the
[Mean Well pin drawing](https://www.meanwell.com.cn/upload/pdf/LDD-L/LDD-L-SPEC-CN.PDF) for the actual part; the lead
colours of the wired W variant don't apply. Allowing the driver 3 V of headroom at 11.4 V left 8.4 V before cable
losses, while four estimated 2.3 V drops need 9.2 V, or 12.2 V at the driver's input before losses. So the string had
no demonstrated regulation margin, and its maximum cold forward voltage at the intended current had to be checked
against the minimum loaded input. An open DIM pin turns the LDD on. Its stars need a metal heatsink and thermal
interface material each, as [ILS V8, page 11](https://i-led.co.uk/PDFs/IR/ILH-Ix01-xxxx-SC2x1-WIR200-V8-datasheet.pdf)
asks, with each specified Tc point measured to stability in the closed enclosure. The small backing plates establish
fit only, and free-air readings or a nearby air probe can't establish case temperature.

## Not verified

- Whether the LD2410C reads through the 3 mm acrylic disc, its window since v0.3: proved on the bench
  with the dummy out and the real disc in. What the casing does if it fails is in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md).
- Whether speech reaches the mics well through the two 2.5 mm wall holes is a bench test.

Delivery charges and the pack's polarity are in [the parts list](parts.md#not-priced-or-not-verified). Everything the
illuminator still has to show is in [its bench checks](ir-driver/README.md#what-the-bench-must-check).

The hole patterns, the camera stack, the star pad extents, the acrylic's transmission and shop, the ReSpeaker's mounting holes and stack height, the speaker's size and the ASA nozzle are in [the mechanical assembly doc](../ir-ring-kit-and-assembly.md#not-verified).

Sources: [the infrared illuminator](ir-driver/README.md) and the data sheets it links; RS product pages and the ILS PowerStar and Mean Well LDD datasheets linked above, for the held ring; the Mean Well LDD-L spec, the ReSpeaker wiki and schematic, the Raspberry Pi Zero 2 W brief and reduced schematics, and the HLK radar page, all linked above; PiShop product pages (the DS18B20 probe's included); Communica search feed.

[Docs index](../../../docs/README.md) · Related: [the infrared illuminator](ir-driver/README.md), [electrical parts](parts.md), [mechanical assembly](../ir-ring-kit-and-assembly.md), [the guides](../guides/README.md)
