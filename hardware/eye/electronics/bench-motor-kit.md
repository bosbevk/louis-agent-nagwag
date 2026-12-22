# The bench motor kit

This is a reference: the smallest kit that lets the Pi Zero 2 WH turn both motors and read their angles on a table,
before any housing. Everything plugs in or screws down, except the angle reader's pin strip (below).

![The bench motor kit at a glance: the parts and where to buy them, why these, how it is wired, and what was checked and assumed](diagrams/bench-motor-kit-overview.svg)

It is a proposal, and Louis buys. Most of it was ordered on 22 December 2026, by his own order pages: the two SER0047
motors (shipped that day), the angle reader, the 24 V pack, the converter, the pack of sockets, the breadboard and a
jumper kit, the 120-piece one in 10 cm rather than 20 cm. He also ordered two MG90S motors from Takealot, which turn the
head on the bench until the SER0047s come. The 24 V pack has a European 2-pin mains plug, so it needs a 2-pin socket,
or an adapter, to go into a South African 3-pin wall socket. The plug adapter below wasn't ordered, so it is still a
proposal. [The order list's section on them](order-list.md#ordered-for-the-bench) gives each order and its
prices. The prices and stock below were read on each shop's own page on 22 December 2026 unless a row says otherwise.

| Part | Qty | Takealot | Other shop | Pick, price with VAT | Stock |
|---|---|---|---|---|---|
| Motor with angle feedback, SER0047 | 2 | none that reports its angle | DIYElectronics https://www.diyelectronics.co.za/store/servos/3219-dfrobot-9g-metal-servo-with-analog-feedback-180-15kg.html | **DIYElectronics**, R284.00 for both | ordered, and shipped on 22 December 2026 |
| Angle reader, ADS1115 | 1 | overseas only https://www.takealot.com/x/PLID102732581 | Make R68.00, 21 in Durban https://make.net.za/product/ads1115-adc-module-16-bit/ | **PiShop**, R48.90 https://www.pishop.co.za/store/4-channels-ads1115-adc-module | 40 |
| 24 V 1.5 A pack | 1 | 2.5 A, R473, DBN and JHB https://www.takealot.com/x/PLID102727192 | PiShop https://www.pishop.co.za/store/power-supply-power-adapter-24v--15a-dc-jack-output-od-55mm-id-21mm-available-in-eu-plug | **PiShop**, R189.90 | 4 |
| Euro to SA plug adapter | 1 | R135, CPT and JHB https://www.takealot.com/x/PLID101995746 | PiShop https://www.pishop.co.za/store/euro-adapter-plugtop | **PiShop**, R10.90 | 74 |
| 24 V to 5 V converter with screw terminals and a voltmeter, LM2596S | 1 | https://www.takealot.com/x/PLID97549182 | PiShop's fixed 5 V buck, R162.90, stops at 27 V in, not picked https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input | **Takealot**, R128.00 | JHB |
| Socket for the pack's 5.5 × 2.1 plug, screw terminals, pack of 10 | 1 | https://www.takealot.com/x/PLID68092032 | Communica, one for R5.98 https://www.communica.co.za/products/cctv-adpt-mj077 | **Takealot**, R89.00 | CPT, JHB |
| Breadboard, 830 points | 1 | R89, CPT and DBN https://www.takealot.com/x/PLID72549016 | PiShop https://www.pishop.co.za/store/830-point-solderless-breadboard | **PiShop**, R19.90 | 98 |
| Jumper wires, 40 each male-male, male-female, female-female | 1 | Zepkvor 20 cm, R169, CPT and JHB https://www.takealot.com/x/PLID103507424 | PiShop https://www.pishop.co.za/store/120pcs-20cm-color-breadboard-jumper-cable-wire-kit | **PiShop**, R79.90 (its page says both 10 and 20 cm) | 72 |
| **Total** | | | | **R850.50** | |

Optional, at Communica (prices without VAT on its search, VAT added): 1 kΩ × 2, R0.81, which guard the angle reader's
inputs, https://www.communica.co.za/products/mfr25f-1k0, and a 470 µF 16 V, R1.55, across the motors' 5 V,
https://www.communica.co.za/products/470uf-16vr. Takealot: none found for single parts. Communica's delivery wasn't
read.

## Why these, not the list's

- **The converter changed.** The R82 LM2596 on Takealot (PLID60539879) has bare pads marked IN+ and OUT−, by its
  own picture, so its wires must be soldered. The R128 one has a blue screw terminal at each end and a display that
  shows its output, so it is set to 5.0 V without a meter.
- **The socket comes as a pack of 10 at Takealot,** R89, so it goes in the same order. The R5.98 one at Communica is
  the same kind on its own, if he orders there anyway.
- **A breadboard and jumper wires** join the motors' 5 V, the Pi's ground and the angle reader without solder.
- **The angle reader still needs solder.** PiShop's and Make's both come with a loose 10-way pin strip
  ("1 x 10-ways header pin"). No ready-soldered one was found here. It is ten easy joints with the strip standing in
  the breadboard as a jig, or someone else does it. The motors move without it on the first day.

## How it is wired

1. The pack goes into the wall through the adapter, its plug into the screw-terminal socket, and two jumper wires run
   from the socket to the converter's IN+ and IN−. **Before anything else is joined, switch on and turn the
   converter's screw until its display shows 5.0 V:** it leaves the factory at about 20 V, which would destroy the
   motors (their sheet: 4.8 to 6 V, and over-voltage damages them).
2. The converter's OUT+ and OUT− go to the breadboard's red and blue rails. The optional 470 µF goes across them,
   its stripe on blue.
3. Each motor: its ground wire to blue, its plus to red, and its signal wire to the Pi, the turning motor to GPIO12
   (pin 32) and the nodding motor to GPIO13 (pin 33). Male-male wires go into the motor's plug, male-female wires go
   to the Pi. Check the wire colours on arrival, since the sheet doesn't name them.
4. One jumper wire joins the blue rail to a Pi ground pin (pin 34). The Pi keeps its own micro-USB supply, and the
   motors' 5 V never touches the Pi's 5 V pins.
5. The angle reader sits in the breadboard: VDD to the Pi's 3.3 V (pin 1), GND to the breadboard's blue ground row or Pi pin 6, 14 or 20 (never pin 9, which the bench already uses), SDA to pin 3, SCL
   to pin 5, ADDR left as the module has it (0x48, check), and each motor's feedback wire to A0 and A1, through 1 kΩ
   if bought. The feedback is 0 to 3.3 V by DFRobot's sheet, so it suits the reader on 3.3 V. Switch the Pi on before
   the motors' supply and off after it.
6. In the Pi's `/boot/firmware/config.txt`, add `dtoverlay=pwm-2chan,pin=12,func=4,pin2=13,func2=4` and `dtparam=audio=off`, so GPIO12 and GPIO13 carry hardware PWM. Nothing may be plugged into the ReSpeaker's Grove port.

## Checked and assumed

- DFRobot's SER0047 sheet: 4.8 to 6 V, about 200 mA moving, up to 800 mA stalled at 4.8 V, feedback 0 to 3.3 V,
  pulses 500 to 2,500 µs, and blocking it damages it. Two stalled are 1.6 A at 5 V, about 0.4 A from the 24 V pack.
- The Pi's 3.3 V pulse to the motors is common practice, but the sheet gives no input threshold: unverified.
- Breadboard contacts carry the moving current easily. A stall carries more, so a motor is never held on purpose.
- TI's ADS1115 sheet: inputs from ground to VDD, VDD 2 to 5.5 V.

---

[Docs index](../../../docs/README.md) · Related: [the order list](order-list.md), [the pins](pins.md), [the electrical parts list](parts.md)
