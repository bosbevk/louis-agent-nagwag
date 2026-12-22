# Night without IR: evidence, read 2026-12-21. PARTLY DONE

## 1. Camera (done)
PiShop product pages, prices inc VAT:
- Module 3 standard R495.90, 261 in stock /store/raspberry-pi-camera-module-3-standard-76-lens (box holds the camera only)
- Module 3 NoIR standard R539.90, 51 in stock
- Module 3 Wide R679.90, OUT OF STOCK
- Module 3 NoIR Wide R714.90, 51 in stock
- AI Camera R1,324.90, 28 in stock, 76 deg, manual focus
- Zero/Pi 5 camera cable 200 mm R18.89, 53 in stock /store/raspberry-pi-5-camera-adapter-cable-200mm; 300 mm R42.90, 277 in stock
Communica feed (ex VAT, no count): cam-module-3-orig R595 (R684.25 inc), variant not stated; 3w-noir R747.83 (R860.00 inc). Product pages 429.
Angles: Raspberry Pi product brief (June 2024) + docs page: standard 66x41 (75 diag) F1.8 4.74 mm; Wide 102x67 (120 diag) F2.2 2.75 mm.
Maker drawings (standard, wide): same 25 x 23.862 board, same 21 x 12.5 holes dia 2.2, lens centre 14.4 up on both.
Lens dia 5.75 v 6.95; lens front above the board 6.98 v 8.3 (1.32 mm shorter).
Calc f/pixel (1.4 um): 3386 v 1964 px. Person 1.7 m tall: 5/10/15 m = 1151/576/384 v 668/334/223 px (Wide: centre of picture).
Light on sensor (2.2/1.8)^2 = 1.49x. At 2 m the standard sees 1.5 m high, so not a whole standing person.
Reach -35..35 + lens: 136 x 111 deg in total for the standard, 66 x 41 at a time. Pan -18 and +18 together = 102.

## 2. Motors (parts read, not weighed)
PiShop: Pan-Tilt HAT kit R323.79, 17 (PCA9685, 0x40); cradle + 2 SG90 R189.90, 1 left; MG90S R66.90, 14 (2.0 kg.cm at 4.8 V); Servo Driver HAT R263.93, 7 (6-12 V in, 5 V 3 A regulator); SC15 bus servo R373.22, stock not read. DIYElectronics: PCA9685 board R95, HAT R389 (search page only).
Stall current: secondary sources only and they disagree, 360 to 750 mA each (one says 1.5 A). Hobby servos give no position back, but IAimMount must know where the head stopped (PositionLost).

## 3. Thermal (parts read, not weighed)
PiShop: MLX90640 55x35 R1,499.90, 4 in stock; Waveshare 80x62 Thermal Camera HAT, 45x45 deg, 25 fps, NETD 150 mK, R1,670.52, 4 in stock.
CLASHES of the 80x62 HAT: it uses GPIO23 and GPIO24 (our PIR and radar OUT) and SPI0; its I2C address 0x40 is the PCA9685's default too (0x41 selectable on the thermal HAT).
Communica feed: Hikvision DS-2TD2608-2/QA/FP R4,475 ex VAT (96x72 per resellers; maker's page not readable yet).
110 deg MLX90640, AMG8833, Lepton: no result at PiShop or Communica.

## 4. Sonar and radar (parts read, not weighed)
PiShop HC-SR04P 3-5.5 V R39.91, 403. Communica waterproof ultrasonic not available. Cats hear to 85 kHz, dogs about 45 kHz, so 40 kHz is audible to both.
LD2450 (Hi-Link manual): 6 m, +-60 deg, 3 targets with x/y, 5 V 120 mA, UART. No result at PiShop, Communica, Netram, DIYElectronics, Rabtron, Hobbytronics; RoboFactory and Botshop searches gave nothing usable. Fruugo.co.za charges R314.49 shipping, origin not read. Communica RD-03D R191.30 ex VAT, not available.
DIYElectronics C4001 25 m radar R259 (search page; stock and sheet not read).

## 5. White LEDs (picked as a proposal: four 3 W stars, 45 deg lenses, LDD-700H, a new simpler circuit)
Inputs: 230 lm per star (shop's low figure); losses 0.85 lens x 0.92 window x 0.90 warm = 0.70, all assumed; beam cos^m with half intensity at 22.5 deg.
Four aimed in pairs at -16/+16 deg: 711 cd centre, 352 cd at 33 deg. 3 lx at 15.4 / 10.8 m, 30 lx at 4.9 / 3.4 m. Two: 356 / 176 cd, 10.9 / 7.7 m and 3.4 / 2.4 m. Bare 5 W (425 lm): 112 cd, 6.1 m and 1.9 m. Four fanned -51/-17/17/51: about 350 cd to 33 deg, 10.8 m and 3.4 m.
Heat: 120 x 60 mm closed housing 5.3 K/W (convection and radiation 8 W/m2K, 2.4 mm wall, 0.1 inside film; assumed). 6.5 W LED heat, 2.5 W Pi: camera's 50 C reached at 34% duty at 25 C night, 20% at 30 C.
Cost: new circuit R1,037.37; kept infrared protection R695.81 + 353.25 + 36.22 = R1,085.28.
## 6. Heat: 80x62 at 45 deg = 0.56 x 0.73 deg a pixel; person 1.7 x 0.5 m = 26.6 x 10.2 at 5 m, 13.4 x 5.1 at 10 m. 32x24 at 55x35: 13.2 x 3.3 and 6.7 x 1.7.
## 7. Motors: SER0047 sheet, 1.3 kg cm and 0.8 A stopped at 4.8 V, 0 to 3.3 V feedback, -10 to 50 C. DIYElectronics quantity 4, R142.00.
## 8. Direction: dropped by Louis's word. No LD2450/LD2451/LD2461/RD-03D at PiShop, DIYElectronics, Rabtron, Netram, RoboFactory, Hobbytronics by their own searches; Bobshop and Botshop returned the same page for every word, so unproved. The wider search and web search were stopped.
## 9. Checks, 2026-12-21: DocDiagrams --docs hardware --check exit 0, 10 unchanged; Nagwag.Rules.Tests 486 passed, 1 skipped, 0 failed.

## 10. Corrections after the review of PR #69, 2026-12-21
Light redone from 160 lm (Rabtron's title; its text says 230 to 250), 0.70 through the lens, window and warm LED: four at -16/+16 deg 495 cd ahead, 245 cd at 33 deg; 124/20/4.9 lx at 2/5/10 m; 3 lx 12.8 / 9.0 m; 30 lx 4.1 / 2.9 m. Two: 247/123 cd, 9.1/6.4 and 2.9/2.0 m. Bare 5 W at 400 lm: 105/88 cd, 5.9/5.4 and 1.9/1.7 m. Fanned: 243 cd, 9.0 and 2.8 m.
3 lux: i-PRO FAQ en120911, the minimum for its own cameras' AI-VMD, not a general detection level.
Heat: 10 W in (LDD at 90% assumed, its efficiency chart not viewable here), about 1.5 W leaves as light (300 lm/W assumed), about 9 W stays, was 6.5. At 5.3 K/W with a 2.5 W Pi: camera stop at 48 C gives 21% at 25 C, 10% at 30 C, 0 at 34.8 C; the 50 C limit itself reaches 0 at 36.8 C.
Camera 0 to 50 C: Camera Module 3 product brief, RP-008151-DS-1, "Operating temperature".
INA219: SBOS448G 7.1, IN+ and IN- -0.3 to 26 V.
Latch: 74HCT74E ex 5.95, socket ex 2.15, 2N7000 ex 2.10, 1N4148 ex 0.50 on Communica's feed, all available; bare DS18B20 PiShop R21.90, 643. Small parts R275.56, light R1,072.73, needed R2,028.72, all R4,195.04.
