# The data sheets the Eye's electronics rest on

This is a reference. For every maker's document the electronics work was checked against, it names the document,
its maker and revision, where it was read and when, and the figures the work relies on, in our own words with the
section or page to find them. The makers' documents themselves are not copied here. Open the source to check a figure
before anything rests on it, and read a plot as a picture on the maker's page, never from extracted text.

![The data sheets at a glance: the sensors and radars, the Pi and its bus, the motors, and the infrared parts that are not used](diagrams/datasheets-overview.svg)

Page numbers count the PDF's pages from its cover as page 1. Where a source wasn't written down at the time, the entry
says "not recorded", and the maker's own site is the place to look for the document by its title.

## The motion sensor and the radars

**Hi-Link HLK-LD2410C, User Manual V1.00, revised 7 November 2022.** Source: a mirror,
https://www.sudo.is/docs/esphome/components/ld2410/HLK-LD2410C_manual_v1.00.pdf. The maker's folder is linked from
https://www.hlktech.net/index.php?id=1095, but its file list couldn't be read. Read 22 December 2026.
- The five pins, in section 4.2, Table 1 (pages 7 and 8):
  - 1, serial transmit;
  - 2, serial receive;
  - 3, OUT, high while someone is present and low when no one is;
  - 4, ground;
  - 5, supply, 5 to 12 V, with 5 V advised.
  - The pin holes are 2.54 mm apart and 0.9 mm across (page 7).
- Its supply is 5 V and must be able to give more than 200 mA, and both OUT and the serial line work at 3.3 V
  (section 5.1, page 8): "The module IO output level is 3.3V."
- The serial line runs at 256000 baud by default, with one stop bit and no parity (section 5.1, page 8).
- It covers up to ±60° (page 4).
- It draws 79 mA on average, sees from 0.75 to 6 m in 0.75 m steps, and works from −40 to 85 °C (section 7, Table 2,
  page 17).

**Hi-Link HLK-LD2450, Instruction Manual V1.00, modified 10 May 2023.** Source: a reseller's copy,
https://www.elemon.com.ar/images/productos/hojas-de-datos/radar-modulos/hlk-ld2450.pdf. Read 22 December 2026.
- It has four pins (section 4.2, Table 1, page 9): 5 V, ground, serial transmit and serial receive. There is no OUT
  line. The table's layout doesn't survive text extraction, so the order is read on the page or the board's own print.
- Its supply is 5 V, able to give more than 200 mA, its lines work at 3.3 V, and its serial line runs at 256000 baud
  by default (section 5.1, page 10).
- It looks ±60° to the sides and ±35° up and down (page 5), and tracks up to three targets (page 10).
- It draws 120 mA on average, reaches 6 m and reports 10 times a second (section 8, Table 4, page 17).

**HC-SR501 motion sensor, Rapid Electronics' sheet 74-1108 v2.** Source: https://static.rapidonline.com/pdf/74-1108_v2.pdf.
Read 22 December 2026.
- Its output is 3.3 V high and 0 V low (page 1).
- Its supply is 5 to 20 V on page 1 but 4.5 to 20 V on page 2. The sheet contradicts itself on draw too: 65 mA on
  page 1 and under 50 µA at rest on page 2, so the work uses 65 mA as the worst case.
- Its jumper sets the trigger: L doesn't retrigger, H does (page 1, and items 4 and 5 on page 2).
- After its output falls it ignores motion for a set time, 2.5 s by default (item 7, page 2).

**HC-SR501 motion sensor, Handson Technology's user guide.** Source: not recorded. It is likely
https://handsontec.com/dataspecs/sensor/PIR%20SR501%20Motion%20Sensor.pdf. Read 20 December 2026.
- Supply 5 to 20 V, a delay adjustable from about 0.3 to 5 minutes, and the same L and H trigger jumper (page 1).

## The Pi, its sound board and the bus

**Raspberry Pi's documentation, "Raspberry Pi hardware".** Source:
https://www.raspberrypi.com/documentation/computers/raspberry-pi.html. Read 22 December 2026. It is a web page, so it
has sections, not pages.
- For the BCM2835, 2836, 2837 and RP3A0 family, which the Zero 2 W belongs to: a pin reads low at 0.9 V or less and
  high at 1.6 V or more, and each pull resistor is 50 to 65 kΩ (the GPIO voltage table).
- The pins work at 3.3 V and must never see 5 V.
- One pin may give up to 16 mA, and all of them together 50 mA.
- The Zero 2 W's recommended supply is 2 A, and it draws about 350 mA typically with nothing fitted (the power supply
  table).

**Raspberry Pi's kernel device tree overlays README, branch rpi-6.12.y.** Source:
https://raw.githubusercontent.com/raspberrypi/linux/rpi-6.12.y/arch/arm/boot/dts/overlays/README. Read 22 December
2026. A text file, found by each overlay's name.
- `pwm-2chan`:
  - The first PWM channel can sit on GPIO12 or GPIO18, and the second on GPIO13 or GPIO19. On GPIO12 and 13 the
    function number is 4.
  - The board's analogue audio uses both channels, so audio and PWM need care together.
  - The PWM clock must already be enabled and set up by other means.
- `disable-bt` gives back the full UART on GPIO14 and 15. `miniuart-bt` does the same but moves Bluetooth to the slower
  mini UART.

**Broadcom BCM2835 ARM Peripherals, 2012.** Source: not recorded. Raspberry Pi's documentation hosts it. Read
20 December 2026.
- A pin's pull-up or pull-down is set through the pull registers, GPPUD and the two GPPUDCLK clocks (section 6,
  pages 90 and 91).

**Seeed ReSpeaker 2-Mics Pi HAT, schematic v1.0, dated 16 August 2017.** Source: not recorded at download. It is
likely the copy linked from [the wiring review](../wiring-and-electrical-review.md),
https://cdn.robotshop.com/media/S/See/RB-See-944/pdf/seeedstudio-respeaker-2-mics-pi-hat-schematics.pdf. Downloaded
20 December 2026, read as text on 22 December. It is one sheet, and a schematic's text comes out in pieces.
- GPIO12 and GPIO13 go only to its Grove digital socket.
- GPIO17 goes to its button.
- GPIO10 and 11 drive its three LEDs.
- GPIO18 to 21 carry its sound.
- Whether a pull resistor sits on GPIO12 or 13 needs the drawing itself, which wasn't read as a picture.
- Seeed's wiki, https://wiki.seeedstudio.com/ReSpeaker_2_Mics_Pi_HAT/, read the same day, says the same in words.

**Wolfson WM8960, Production Data Rev 4.2, August 2013.** Source:
https://cdn.sparkfun.com/assets/a/3/a/7/4/WM8960_datasheet_v4.2.pdf. Read 22 December 2026.
- The codec answers on I²C at address 0x1A, written 0011010 in binary (control interface, page 63). The page shows
  it shifted as the write byte, 0x34.

**Texas Instruments INA219, SBOS448G, revised December 2015.** Source: https://www.ti.com/lit/ds/symlink/ina219.pdf.
Read 22 December 2026.
- It measures a bus from 0 to 26 V (page 1) and runs from a 3 to 5.5 V supply (page 3).
- Its two address pins give 16 addresses from 0x40 to 0x4F (Table 1, page 14):
  - both to ground gives 0x40;
  - A0 to the supply gives 0x41;
  - A1 to the supply gives 0x44;
  - both to the supply gives 0x45.

**Texas Instruments ADS1115, SBAS444E, revised December 2024.** Source: not recorded (ti.com). Read 22 December
2026 for [the pins](../pins.md), which names the tables it used.
- Its inputs may sit from ground to its supply in use, and at most 0.3 V beyond either.
- On its ±4.096 V range one step is 125 µV.
- Its address pin to ground gives 0x48, and to the supply 0x49 (Table 7-2).

## The motors

**DFRobot SER0047, the 9 g metal servo with angle feedback, product page.** Source:
https://www.dfrobot.com/product-1971.html. Read 22 December 2026. It is a web page, with no revision.
- Supply 4.8 to 6 V.
- About 40 mA at rest, about 200 mA moving freely at 4.8 V, and up to about 800 mA stuck at 4.8 V (1,100 mA at 6 V).
- Pulses from 500 to 2,500 µs, with 1,500 µs in the middle.
- Its angle wire gives 0 to 3.3 V.
- It works from −10 to 50 °C, and doesn't say whether that is the case or the air.
- It warns that holding it blocked damages it for good.

Read again on 22 December 2026, the same figures, with the SKU SER0047 on the page.

**TowerPro MG90S, the 9 g metal servo with no angle wire, product page.** Source:
https://towerpro.com.tw/product/mg90s-3/. Read 22 December 2026. It is a web page, with no revision.
- It runs at 4.8 V.
- It turns with 1.8 kg·cm stuck at 4.8 V and 2.2 kg·cm at 6.6 V.
- It works from 0 to 55 °C.
- It names no position output and gives no current at rest, so the bench motor kit never lets Nagwag's software drive
  it and never uses it as a load.

## The infrared parts, not used

Infrared is dropped. These documents backed the infrared driver now kept in [ir-driver/](../ir-driver/README.md), and
its own page says which figure it took from each.

- **Texas Instruments CD54/74HC(T)4538, SCHS123E, revised October 2003.** Source: not recorded (ti.com). Read
  20 December 2026. A dual monostable that retriggers and resets, triggered from either edge (page 1).
- **Texas Instruments SN74HCT08, SCLS063G, revised August 2024**, and **SNx4HCT74, SCLS169G, revised October 2022.**
  Source: not recorded (ti.com). Read 20 December 2026. Both run from 4.5 to 5.5 V and read 2 V as high
  (page 4 of each). The HCT74's pins are on its page 3.
- **onsemi 2N7000.** Source: not recorded (onsemi.com). Read 20 December 2026. Its gate threshold is 0.8 to 3 V,
  2.1 V typical, and it carries 200 mA continuously (page 2).
- **Texas Instruments LM317, SLVS044Z.** Source: https://www.ti.com/lit/ds/symlink/lm317.pdf. Read 20 December 2026.
  A 1.25 V reference, an adjustable output from 1.25 to 37 V (page 1). It regulates only the difference between its
  input and output (page 2).
- **Mean Well GST25E series.** Source: not recorded (meanwell.com). Read 20 December 2026. The 24 V model gives
  1.04 A (page 2).
- **Mean Well LDD-L series.** Source: one of https://www.meanwell.com/Upload/PDF/LDD-L/LDD-L-SPEC.PDF or
  https://www.meanwell.com.cn/upload/pdf/LDD-L/LDD-L-SPEC-CN.PDF; which one isn't recorded. Read 20 December 2026.
  300 to 700 mA out from 9 to 36 V in, and its dimming pin turns it on when it is left open (page 1).
- **ILS OSLON Black PowerStar IR, ILH-Ix01-xxxx-SC2x1-WIR200 series, V8.** Source:
  https://i-led.co.uk/PDFs/IR/ILH-Ix01-xxxx-SC2x1-WIR200-V8-datasheet.pdf. Read 20 December 2026. Its part table,
  with each part's wavelength, forward voltage and beam angle, is on page 3, and its heatsinks start on page 8.
- **Kingbright L-53F3BT, 5 mm infrared emitter.** Source: https://kyohritsu.com/eclib/OTHER/DATASHEET/LED/l53f3bt.pdf.
  Read 20 December 2026. It peaks at 940 nm (page 2). Its forward voltage and current table doesn't survive text
  extraction, so read it on the page.

[Docs index](../../../../docs/README.md) · Related: [the records](README.md), [electrical parts](../parts.md), [pins](../pins.md), [wiring and electrical review](../wiring-and-electrical-review.md)
