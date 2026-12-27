# The data sheets the Eye's electronics rest on

This is a reference. For every maker's document the electronics work was checked against, it names the document,
its maker and revision, where it was read and when, and the figures the work relies on, in our own words with the
section or page to find them. The makers' documents themselves are not copied here. Open the source to check a figure
before anything rests on it, and read a plot as a picture on the maker's page, never from extracted text.

![The data sheets at a glance: the sensors and radars, the Pi and its bus, the probes and terminals, the motors, and the infrared parts that are not used](diagrams/datasheets-overview.svg)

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
- After its output falls it ignores motion for a set time, 2.5 s by default (item 7, page 2), though page 1 calls a
  "lock time" 0.2 s.
- Its picture of the board's back (page 1) labels the dial on the regulator's side "Time Delay Adjust" and the other
  "Sensitivity Adjust". Clockwise lengthens the delay to 300 s and anticlockwise shortens it to 5 s; clockwise on the
  other dial raises the range from about 3 to 7 m (page 1). Which dial is which on our own board is read from photos,
  not tested. Read as a page image, 27 December 2026.

**HC-SR501 motion sensor, Handson Technology's user guide.** Source: not recorded. It is likely
https://handsontec.com/dataspecs/sensor/PIR%20SR501%20Motion%20Sensor.pdf. Read 20 December 2026.
- Supply 5 to 20 V, a delay adjustable from about 0.3 to 5 minutes, and the same L and H trigger jumper (page 1).

**HC-SR501 motion sensor, "HC-SR501 PIR MOTION DETECTOR", a reseller's three pages with the module's schematic, dated
29 October 2013 in its footer.** No maker is named. Source:
https://courses.ece.cornell.edu/ece5990/ECE5725_Spring2020_Projects/May_15_Demo/Smart%20Lock/W_pp445_yl656/datasheet/31227sc.pdf.
Read 22 December 2026, as page images.
- The schematic (page 2): the supply comes in through a diode, D1, to a 7133-1 regulator, with C101, 22 µF, after it.
  No capacitor is drawn at the regulator's input. OUT comes from the BISS0001's pin 2 through R14, 1 kΩ. C102 and C103
  are 47 µF and C104 is 22 µF, in the sensing network.
- Page 1 gives 65 mA and, in the same list, a static current under 50 µA, which page 3 repeats. A supply of 4.5 to 20 V.
- It outputs a signal 0 to 3 times during the first minute or so after power-on (pages 1 and 3).

**BISS0001, "Micro Power PIR Motion Detector IC", four pages.** No maker or revision is named. Source:
https://www.makerguides.com/wp-content/uploads/2019/07/BISS0001-Datasheet.pdf. Read 22 December 2026.
- Pin 2, VO, is the detector's output, active high, and the chip has a built-in power-up disable (page 1).
- Absolute maximum ratings (page 2): supply 3 to 5 V, any input from 0.3 V below ground to 0.3 V above the supply, and
  an output current of 10 mA at a 5 V supply. The output stage isn't drawn.

**Holtek HT71xx-1, "30mA TinyPower LDO", Rev. 2.60, 27 December 2022.** Source: a distributor's copy,
https://endrich.com/Datenbl%C3%A4tter/Aktive%20Komponenten/HT71xx-1v260.pdf. Read 22 December 2026. The HC-SR501's
regulator.
- The HT7133-1 gives 3.3 V and delivers 20 mA at least and 30 mA typically, with a quiescent current of 2.5 µA typical
  and 4.0 µA at most (page 5). Its input may reach 30 V (page 5) and its absolute maximum is 33 V (page 2).
- Its basic circuit puts 10 µF at the input and 10 µF at the output (page 8).
- Its SOT89 pins run GND, VIN, VOUT, so the input is the middle one (*Pin Assignment*, read again 27 December 2026). The
  sheet's text doesn't say what the metal tab joins. A tab joined to the middle pin is usual for this case, so the tab
  on our board [probably carries the input](../connect-the-pir-and-radar.md#before-you-start-the-pirs-screws-jumper-and-dials).
  The regulator's maker and case were not read off our board.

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
- Every model since the B+ detects a supply below 4.63 V (±5%) and logs it, except the Zero range (the power supply
  section, read 22 December 2026). So a dip on a Zero 2 W leaves no warning.

**Raspberry Pi, Pi Zero 2 W reduced schematics, RPI-ZERO2W revision R1, 15 October 2021.** Source:
https://pip-assets.raspberrypi.com/categories/584-raspberry-pi-zero-2-w/documents/RP-008360-DS-1-raspberry-pi-zero-2-w-reduced-schematics.pdf.
Read 22 December 2026, as a page image. One sheet.
- The micro-USB power input, J1, goes straight onto the 5V net with C1, 47 µF. The header's 5 V pins, 2 and 4, are on
  that same net. No fuse, diode or surge part is drawn, and it is a reduced schematic.
- The PAM2306 that makes 3.3 V and 1.8 V takes its input from the 5V net, with C3 and C4, 10 µF each, and C2, 100 nF.
  All are 6.3 V X5R ceramics.

**TI TPS2062A and TPS2066A, SLVS798G, January 2008, revised June 2024.** Source:
https://ti.com/document-viewer/TPS2062A/datasheet/GUID-1EFB7151-A002-447F-9502-48F5EC38F663. Read 22 December 2026.
A web page, found by section.
- Section 8.6: a USB function whose load at power-up is more than 44 Ω in parallel with 10 µF must limit its own
  inrush. That is the yardstick used for hot-plugging the PIR onto the Pi's 5 V.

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
- `spi0-1cs` keeps one chip select, on GPIO8 unless `cs0_pin` moves it, and its source switches spidev 0.1 off. The
  Zero 2 W's own tree otherwise gives the SPI bus two, GPIO8 and GPIO7 (read again on 22 December 2026, with the
  overlay sources). The overlay turns SPI on by itself (its source, read 23 December 2026).
- `w1-gpio` puts a 1-Wire line on `gpiopin`, GPIO4 by default.
- `i2c_arm` turns the Pi's I2C bus on, and it is off unless `config.txt` says otherwise (read 23 December 2026).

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

Read again on 22 December 2026 from Seeed's own copy, https://files.seeedstudio.com/wiki/MIC_HATv1.0_for_raspberrypi/src/ReSpeaker%202-Mics%20Pi%20HAT_SCH.pdf,
and its Eagle source, the `_SCH.zip` beside it, whose nets name every connection:

- Both speaker supply pins sit on the board's 5 V net, with the Pi's 5 V pins and the board's micro USB socket, and no
  diode between them.
- Only the right speaker channel is wired out, through two 120 Ω ferrite beads (L6, L7) to the JST 2.0 socket J2.
- The codec's ADCLRC/GPIO1 is tied to its DACLRC and through R13, 10 Ω, to the Pi's GPIO19.
- R4, 10 kΩ, pulls GPIO17 up to 3.3 V, and the button K1 joins it to ground.
- The three LEDs run from the 5 V net through R7, 0 Ω; R9, to 3.3 V, isn't fitted. Their data and clock come from
  GPIO10 and GPIO11 through R2 and R3, 10 Ω each.

**Wolfson WM8960, Production Data Rev 4.2, August 2013.** Source:
https://cdn.sparkfun.com/assets/a/3/a/7/4/WM8960_datasheet_v4.2.pdf. Read 22 December 2026.
- The codec answers on I²C at address 0x1A, written 0011010 in binary (control interface, page 63). The page shows
  it shifted as the write byte, 0x34.

Read again on 22 December 2026 for [the drivers map's A8](decisions/drivers-map-a5-a7-a8.md):

- Its control port only takes writes: a read request sends it back to idle (page 63).
- Its class D speaker outputs give 1 W per channel into 8 Ω bridge-tied, at 0.032% distortion with a 5 V speaker
  supply (page 8), and are 87% efficient at 1 W (page 1).
- The speaker supply runs from 2.7 to 5.5 V and must never pass 7 V (page 5). The peak, AVDD times the speaker boost,
  must stay under it (page 5, note 5), and the boost runs from 1.00 to 1.8 times (table 25, page 39).
- The speaker volume runs from −73 dB to +6 dB in 1 dB steps (table 25, page 39), and the DAC's full scale is AVDD/3.3
  volts rms (page 8).
- A thermal shutdown, on by default, switches the speaker and headphone outputs off at about 150 °C (pages 46 and 47,
  table 31). The sheet doesn't say how it recovers and gives no thermal resistance. Its "Temperature ok" flag can come
  out only on the ADCLRC/GPIO1 pin (table 32, page 47).

Read again on 23 December 2026 for [the shared pins](decisions/the-eyes-shared-pins.md): an output's low level is promised for 1 mA, at
a tenth of its digital buffer supply (DBVDD) or less, which is 0.33 V at 3.3 V.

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
- Its low level is promised for 3 mA, at 0.4 V or less. An input stands up to 10 mA continuously if a resistor limits it. Read
  23 December 2026.

**Raspberry Pi, "Using I2C on Raspberry Pi SBCs", white paper RP-010076-WP, release 2, 8 June 2026.** Read 23 December 2026 by the
electronics reviewer, whose copy these figures come from.
- GPIO2 and GPIO3 have 1.8 kΩ pull-ups soldered to the Pi (page 10).

## The temperature probes, the thermal board and the screw terminals

**Dallas Semiconductor DS18B20, "Programmable Resolution 1-Wire Digital Thermometer", marked preliminary, footer 050400.** Source: an old
copy at SparkFun, https://cdn.sparkfun.com/datasheets/Sensors/Temp/DS18B20.pdf. Read 23 December 2026. Analog Devices, which owns the part
now, didn't answer, so **its newest sheet isn't read**.
- Its supply is 3.0 to 5.5 V, and it draws at most 1.5 mA while it measures (page 24).
- It is right to ±0.5 °C from −10 to 85 °C (page 1).
- A measurement takes at most 750 ms at 12 bits and 187.5 ms at 10 bits (page 9). A step at 10 bits is 0.25 °C.
- When it gets power it shows 85 °C until it has measured (page 5).
- Its own memory takes at least 50,000 writes (page 8), so 10 bits is saved once and not at every start.
- With the flat side towards you and the legs down, the left leg is ground, the middle one data and the right one the supply (page 1).
- PiShop's probes may be copies. The kernel's own notes say that some of those stay at 12 bits. Its bare one names no maker, only
  "Generic1" (24 December 2026). So the motors use [the maker's own part](decisions/n7.7-genuine-probes.md).

**Texas Instruments LM34, SNIS161D, March 2000, revised January 2016.** Source: https://www.ti.com/lit/ds/symlink/lm34.pdf. Read 24 December
2026, only for its TO-92 case, the same kind as the bare DS18B20's. The Eye doesn't use the part.
- In that case "the copper leads are the principal thermal path to carry heat into the device", so it can read nearer to the air than to the
  surface. TI says to keep the wiring at the surface's own temperature where it leaves the part (page 16).

**Raspberry Pi's kernel driver for it, `w1_therm.c`, branch rpi-6.12.y.** Source:
https://raw.githubusercontent.com/raspberrypi/linux/rpi-6.12.y/drivers/w1/slaves/w1_therm.c. Read 23 December 2026.
- It holds the line while a probe measures: 750 ms at 12 bits and 190 ms at 10 bits. Then it lets go, and takes the line again
  to fetch the result.

**Waveshare Thermal Camera HAT, schematic, no revision or date.** Source:
https://files.waveshare.com/wiki/Thermal-Camera-HAT/Thermal_Camera_HAT_Sch.pdf, linked from
https://www.waveshare.com/wiki/Thermal_Camera_HAT. Read 23 December 2026, as page images. Page 1 is the schematic, page 2 the board's
print and page 3 a photo with its sizes.
- Its chip is the MI48A0. It makes its own 3.3 V from the Pi's 5 V, with an RT9193-33.
- **It has no pull-ups on the I2C bus.** Its reset line has one, 10 kΩ to its own 3.3 V, with a push button to ground.
- The link H1 sets the address: to ground is 0x40, to 3.3 V is 0x41. The photo shows it as a tiny soldered part on the 0x40 side.
- Its own header would put reset on pin 16, GPIO23, and data-ready on pin 18, GPIO24. The PIR and the radar have those, so our loose
  wires take them to GPIO16 and GPIO5 instead. Its chip select is on pin 26, GPIO7.

**Screw terminals CZM5,08-2E and CZM5,08-3E, a one-page drawing with no maker, revision or date.** Source: the sheet Communica links for the
CZM5,08-2E, http://archive.communica.co.za/Content/Catalog/Documents/D1862696808.pdf. Read 23 December 2026, as a page image. It
covers the kind with two ways and with three.
- 16 A, 300 V, and wire up to 1.5 mm². **It doesn't say how thin a wire may be.** Communica's page gives 22 to 14 AWG.
- Its pins are 1.0 mm, 4.2 ± 0.2 mm long and 5.0 or 5.08 mm apart. The block is 7.6 mm deep and 10.1 mm high without them, and
  5.08 mm wide for each way.
- The screw is M2.6, and it presses on a thin bronze leaf that protects the wire.

## The motors

**DFRobot SER0047, the 9 g metal servo with angle feedback, product page.** Source:
https://www.dfrobot.com/product-1971.html. Read 22 December 2026. It is a web page, with no revision.
- Supply 4.8 to 6 V.
- At rest, 40 mA at most, give or take 5 ("Static Current: ≦40±5mA"). That is a maximum, and the page gives no minimum.
- About 200 mA moving freely at 4.8 V, and up to about 800 mA stuck at 4.8 V (1,100 mA at 6 V).
- Pulses from 500 to 2,500 µs, with 1,500 µs in the middle.
- Its angle wire gives 0 to 3.3 V.
- It works from −10 to 50 °C, and doesn't say whether that is the case or the air.
- It warns that holding it blocked damages it for good.
- Its wires: red plus, black ground, brown feedback, white signal. To be compared with the motors in hand.

Read again on 22 December 2026, the same figures, with the SKU SER0047 on the page.

**TowerPro MG90S, the 9 g metal servo with no angle wire, product page.** Source:
https://towerpro.com.tw/product/mg90s-3/. Read 22 December 2026. It is a web page, with no revision.
- It runs at 4.8 V.
- It turns with 1.8 kg·cm stuck at 4.8 V and 2.2 kg·cm at 6.6 V.
- It works from 0 to 55 °C.
- It names no position output and gives no current at rest, so the bench motor kit never lets Nagwag's software drive
  it and never uses it as a load.

## The motors' switch

Read on 22 December 2026 for [the motors' switch](../motor-switch/README.md).

**Texas Instruments CD54/74HC(T)4538, SCHS123E, revised October 2003.** Source:
https://www.ti.com/lit/ds/symlink/cd74hct4538.pdf.
- On power-up the chip resets itself (page 1), so Q starts low.
- An HCT input reads low up to 0.8 V and high from 2 V, on a 4.5 to 5.5 V supply.
- The time is K × R × C. At 5 V, K is 0.63 to 0.77 at 25 °C and 0.602 to 0.798 from −40 to 85 °C.
- With a timing capacitor of 0.5 µF or more, a 1 A diode goes from the timing pin to the supply (page 10, figure 12).
- While a half's reset is low, its output stays low. The truth table names no pulse for the reset being let go (page 2). The two halves of
  one chip match within about 1% (page 7, a typical figure). Noise may reach a timing pin above 1 MΩ (page 4, note 4). Read 26 December 2026.
- Read again on 24 December 2026, with figures 1 and 2 as pictures: the reset at power-up comes from a capacitor inside the chip (page 3,
  figure 2). The sheet gives it no supply rise time, and says nothing of an input that is already high. An input is allowed from
  0 V to the supply, and ±20 mA into its diodes at most (page 4).

**Raspberry Pi's kernel device tree for the Zero 2 W, `bcm2710-rpi-zero-2-w.dts`, branch rpi-6.12.y.** Source:
https://raw.githubusercontent.com/raspberrypi/linux/rpi-6.12.y/arch/arm/boot/dts/broadcom/bcm2710-rpi-zero-2-w.dts.
- With SPI on, GPIO8 and GPIO7 are its chip selects, set as plain outputs that the kernel drives. So `pinctrl` shows an
  output there, and never a chip-select function.
- Read on 24 December 2026, the same branch: `bcm283x.dtsi` has two more SPI buses, `spi@7e215080` and `spi@7e2150c0`, both `disabled`.
  Their overlays use GPIO8 only when `cs0_pin` or its like names it. `spi.c` names every chip select on a plain pin after its bus, as
  "… CS0", which is what `gpioinfo` shows. The `dpi18` overlay, a parallel screen, takes GPIO0 to 21 as `a2`.

**onsemi MC74HC4538A, 17 July 2026.** Source: https://www.onsemi.com/pdf/datasheet/mc74hc4538a-d.pdf.
- Pins 1 and 15 must be wired to ground. Used as a second opinion on the same chip.
- Its power-on reset keeps the trigger from being taken "during this state" (page 11). Read 24 December 2026.

**Vishay IRFZ44, 91291, Rev. C, 25 October 2021**, and **Infineon IRFZ44N, Rev. 2.1.** Source: vishay.com and
infineon.com.
- 20 V at most between gate and source. Vishay's is at most 0.028 Ω with 10 V on the gate; its threshold is 2 to 4 V.

**Infineon IRF4905.** Source: infineon.com. The P-MOSFET not picked.
- Its low resistance is promised only at 10 V on the gate, and its threshold is 2 to 4 V.

**onsemi 2N7000, NDS7002A/D, Rev. 11, March 2025**, and **onsemi BC327, Rev. 2, January 2024.** Source: onsemi.com.
- The BC327 holds 45 V, and its leakage and gain set the two resistors at its base.

**Vishay BZX55, 85604, Rev. 2.0, 7 November 2024.** Source: vishay.com. Read in place of the BZX83 and BZX79, whose
own sheets weren't found.
- The 12 V part holds 11.4 to 12.7 V, and the 5.6 V part 5.2 to 6.0 V.

**Hitano MEB series, metallized polyester film capacitor, mini box type, `MEB_20181227`.** Source:
https://hitano.com.tw/wp-content/uploads/doc/MEB_20181227.pdf. Read 23 December 2026, for the timing capacitors C3 and C6.
- It lists 1 µF at 100 V, with legs 5 mm apart and 0.6 mm thick, in a box 7.8 mm long, 13 mm high and 7.8 mm deep.
- The sheet gives ±5% (J). Hitano's web page for its film capacitors gives 5% and 10% for this series, and no 20%.
- Communica names Hitano and the legs' 5 mm, but not the series, so the letter on the part is still read before it goes in.

**Hitano epoxy-coated radial ceramic capacitors, Ver. 4, 18 February 2025.** Source:
https://hitano.com.tw/wp-content/uploads/doc/MONO-100V_20250218.pdf. Read 23 December 2026, for C2 and C10.
- 104 is 100 nF, 102 is 1 nF, and K is ±10%. Communica's own code differs from Hitano's, so its last digits aren't proved by this.

**Texas Instruments LM2596, SNVS124G, March 2023.** Source: ti.com. The converter's chip.
- It gives up to 3 A.
- Its efficiency, both typical at 25 °C, 12 V in and 3 A: 80% for the fixed 5 V version (section 7.6), and 73% for the
  adjustable version set to 3 V out (section 7.8). The adjustable one is ours. No row is given for 24 V in and 5 V out.
  Read 23 December 2026.

**BusBoard Prototype Systems BB400, Rev 7.** Source:
https://www.busboard.com/documents/datasheets/BPS-DAT-(BB400)-Datasheet.pdf. Read 24 December 2026. **It isn't our breadboard.** Ours is
Communica's BMT board, and no maker's sheet was found for it, so BB400 only shows what a board of this kind takes.
- It takes solid wire of 21 to 26 AWG, 0.4 to 0.7 mm, and is rated 36 V and 2 A. It is 8.5 mm thick.

**The network cable, Communica's CAB04PR UTP SOLID COPPER.** Source:
http://archive.communica.co.za/Content/Catalog/Documents/D3937925654.pdf. Read by the electronics reviewer on 24 December 2026.
- Solid bare copper, 24 AWG, 0.511 mm. The sheet gives no voltage rating.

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
