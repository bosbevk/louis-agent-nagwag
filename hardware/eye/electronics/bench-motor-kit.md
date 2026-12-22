# The bench motor kit

This is a reference: the smallest kit that lets the Pi Zero 2 WH turn both of the head's motors and read their angles
on a table, before any housing, and the order it goes together in. Everything plugs in or screws down, except the
angle reader's pin strip (below).

![The bench motor kit at a glance: the parts and where to buy them, why these, how it goes together in three stages, and what was checked and assumed](diagrams/bench-motor-kit-overview.svg)

## What may turn a motor here

Nagwag's software turns the head's motors on this bench only as the fourth exception of
[decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md#exceptions) allows, and every
condition of that exception holds here. Three of them shape this page. The head's driver in the device service knows
where the head is only from the motors' own angle readings, so it can drive the two SER0047s, which report their
angle, and never the MG90S, which don't. The motors' 5 V passes through a switch that only the head's driver's loop
holds closed, proved at each start before any pulse, and the parts in the table below don't include that switch yet.
And until that switch is proved on the bench, every run that powers a motor has a person at the motors' 24 V plug.

So the kit goes together in three stages. The first uses only the parts below and joins no motor to anything. The
second builds the switch and proves it, with the two SER0047s on it as its load and their signal wires held at ground,
so no pulse can reach them. Only the third moves those two signal wires to the Pi's pins, for the device service to
drive. No script or tool by hand ever writes the motors' signal lines
(GPIO12 and GPIO13) or the switch's heartbeat (GPIO8): a bench script that sets a line the service owns fights it,
and it would turn a motor outside the record.

## The parts

It is a proposal, and Louis buys. Most of it was ordered on 22 December 2026, by his own order pages: the two SER0047
motors (shipped that day), the angle reader, the 24 V pack, the converter, the pack of sockets, the breadboard and a
jumper kit, the 120-piece one in 10 cm rather than 20 cm. He also ordered two MG90S motors from Takealot, delivery
expected on 31 December 2026. They report no angle, so they never turn the head under Nagwag's software and have no
place in this kit's wiring: they are never joined to the rails or to a Pi pin. The 24 V pack has a European 2-pin mains plug, so it needs a
2-pin socket, or an adapter, to go into a South African 3-pin wall socket. The plug adapter below wasn't ordered, so it
is still a proposal. [The order list's section on them](order-list.md#ordered-for-the-bench) gives each order and its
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

Also at Communica (prices without VAT on its search, VAT added): 1 kΩ × 2, R0.81, which guard the angle reader's
inputs, https://www.communica.co.za/products/mfr25f-1k0, and a 470 µF 16 V, R1.55, across the motors' 5 V,
https://www.communica.co.za/products/470uf-16vr. The 470 µF is optional. The 1 kΩ pair was optional here, and
[the N7.5.2 pick](records/decisions/n7.5.2-e1.md) makes it required once the angle wires are joined in stage 2, since
it also limits the current into an unpowered angle reader. Takealot: none found for single parts. Communica's delivery
wasn't read.

The table holds no part for stage 2's switch, and none for the temperature probe each SER0047's case carries. Both are named in N7.7's records, in [the switch's picks](records/decisions/n7.7-s2-s4.md) and
[the N7.5.2 pick](records/decisions/n7.5.2-e1.md), and neither is priced here: the switch's drawing waits for its
parts' stock lines.

## Why these, not the list's

The converter changed. The R82 LM2596 on Takealot (PLID60539879) has bare pads marked IN+ and OUT−, by its own
picture, so its wires must be soldered. The R128 one has a blue screw terminal at each end and a display that shows its
output, so it is set to 5.0 V without a meter.

The socket comes as a pack of 10 at Takealot, R89, so it goes in the same order. The R5.98 one at Communica is the same
kind on its own, if he orders there anyway. A breadboard and jumper wires join the motors' 5 V, the Pi's ground and the
angle reader without solder.

The angle reader still needs solder. PiShop's and Make's both come with a loose 10-way pin strip ("1 x 10-ways header
pin"), and no ready-soldered one was found here. It is ten easy joints with the strip standing in the breadboard as a
jig, or someone else does it. No motor turns under Nagwag's software until it is soldered and wired, since the head's
driver knows where the head is only from the angle readings.

## How it goes together

Switch the Pi on before the motors' supply and off after it, in every stage.

### Stage 1: the supply alone, with today's parts

This stage joins no motor to anything, so it needs no switch.

1. The pack goes into the wall through the adapter, its plug into the screw-terminal socket, and two jumper wires run
   from the socket to the converter's IN+ and IN−. **Before anything else is joined, switch on and turn the
   converter's screw until its display shows 5.0 V:** it leaves the factory at about 20 V, which would destroy the
   motors (their sheet: 4.8 to 6 V, and over-voltage damages them).
2. The converter's OUT+ and OUT− go to the breadboard's red and blue rails. The optional 470 µF goes across them,
   its stripe on blue. Nothing else goes on the red rail in this stage.
3. One jumper wire joins the blue rail to a Pi ground pin (pin 34). The Pi keeps its own micro-USB supply, and the
   motors' 5 V never touches the Pi's 5 V pins.
4. The angle reader, once soldered, sits in the breadboard: VDD to the Pi's 3.3 V (pin 1), GND to the breadboard's blue
   ground row or Pi pin 6, 14 or 20 (never pin 9, which the bench already uses), SDA to pin 3, SCL to pin 5, ADDR left
   as the module has it (0x48, check). `i2cdetect -y 1` only reads, so it may show the reader at its address. Its A0
   and A1 stay empty until stage 2.
5. In the Pi's `/boot/firmware/config.txt`, add `dtoverlay=pwm-2chan,pin=12,func=4,pin2=13,func2=4` and
   `dtparam=audio=off`, so GPIO12 and GPIO13 carry hardware PWM. Nothing may be plugged into the ReSpeaker's Grove
   port.

### Stage 2: the motors' switch, proved before any motor turns

The switch is the heartbeat-held cut of [the N7.5.2 pick](records/decisions/n7.5.2-e1.md) (H1), built from plug-in
parts on the breadboard as [the switch's picks](records/decisions/n7.7-s2-s4.md) say (W1): a timer chip retriggered by
heartbeat edges on GPIO8 (pin 24) holds a P-MOSFET closed in the motors' 5 V plus, and a sense line through 10 kΩ over
10 kΩ reads the switched 5 V on GPIO25 (pin 22). It isn't drawn, reviewed or bought yet, so this stage waits for all
three. Once it is built, the converter's OUT+ moves from the red rail to the switch's input, so the red rail, and the
470 µF on it, is fed only through the switch, never straight from the converter.

With the switch in, the two SER0047s go on as its load, each with a temperature probe on its case as the record asks:

1. Each SER0047's ground wire goes to blue and its plus to red, the switched rail. Male-male wires go into the motor's
   plug. Check the wire colours on arrival, since the sheet doesn't name them.
2. Each signal wire goes into the blue rail too, so no pulse can reach the motor in this stage.
3. Each motor's feedback wire goes to the angle reader's A0 and A1, through 1 kΩ. The feedback is 0 to 3.3 V by
   DFRobot's sheet, so it suits the reader on 3.3 V.

The edges come only from a completed pass of the head's driver's loop in the device service, which is N7.7's and has no
code yet. The switch is proved by stopping those edges and by killing the service, never by changing its time. The
checks and their pass marks are in [the switch's picks](records/decisions/n7.7-s2-s4.md) (S2), worked out for these two
motors and the 470 µF, and timed by hand with `gpiomon` on the sense line alone, never on GPIO8. A person stands at the
24 V plug throughout, as the record asks of every run that powers a motor.

### Stage 3: the SER0047s on the device service

This stage starts only once stage 2's switch passes. It moves two wires and nothing else.

1. Each SER0047's signal wire moves from the blue rail to the Pi, the turning motor to GPIO12 (pin 32) and the
   nodding motor to GPIO13 (pin 33), on male-female wires, with everything off.
2. Only the head's driver in the device service drives them, under the record's fourth exception, with a person at the
   24 V plug on every run until the record's three things are shown on the bench.

## Checked and assumed

DFRobot's SER0047 sheet gives 4.8 to 6 V, about 200 mA moving, up to 800 mA stalled at 4.8 V, feedback 0 to 3.3 V and
pulses of 500 to 2,500 µs, and it warns that blocking the motor damages it. Two stalled are 1.6 A at 5 V, about 0.4 A
from the 24 V pack. TowerPro's MG90S page, read on 22 December 2026 at https://towerpro.com.tw/product/mg90s-3/, gives
4.8 V, 1.8 kg·cm at 4.8 V and 0 to 55 °C, and names no position output, which is why the MG90S never turns the head.

TI's ADS1115 sheet takes inputs from ground to VDD, with VDD from 2 to 5.5 V. The Pi's 3.3 V pulse to the motors is
common practice, but the sheet gives no input threshold, so it is unverified. Breadboard contacts carry the moving
current easily. A stall carries more, so a motor is never held on purpose.

---

[Docs index](../../../docs/README.md) · Related: [the order list](order-list.md), [the pins](pins.md), [the electrical parts list](parts.md), [decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md)
