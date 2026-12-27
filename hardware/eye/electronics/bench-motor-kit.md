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
angle, and never the MG90S, which don't. The motors' 5 V passes through [a switch](motor-switch/README.md) that only the head's driver's loop
holds closed, proved at each start before any pulse. It has its own page and its own parts, not in the table below.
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
jumper kit, the 120-piece one in 10 cm rather than 20 cm. The converter and the sockets come in his Takealot order, with
two MG90S motors, delivery
expected on 28 December 2026. The MG90S report no angle, so they never turn the head under Nagwag's software and have no
place in this kit's wiring: they are never joined to the rails or to a Pi pin. The 24 V pack has a European 2-pin mains plug, so it needs a
2-pin socket, or an adapter, to go into a South African 3-pin wall socket. [The order list's section on them](order-list.md#ordered-for-the-bench) gives each order and its
prices. The prices and stock below were read on each shop's own page on 22 December 2026 unless a row says otherwise.

The plug adapter below isn't on those order pages. It is on
[the Communica list kept for Louis](order-list.md#the-communica-list-kept-for-louis), and so are the ordinary crocodile-clip leads, the
network cable for the switch's links, the two leads made for 10 A, and the 4.7 kΩ resistors and the wire for the probes. That list is a proposal, and it
isn't ordered (Louis, 26 December 2026).
Stage 1 needs the adapter and the crocodile-clip leads.

**Three things aren't on that list, and the bench still needs them:** the two temperature probes, because the motors need
[the maker's own chip](order-list.md#the-motors-two-probes-only-the-makers-own), and no shop is confirmed to have it; the thermal pad;
and [14 longer cable ties](order-list.md#the-long-ties-round-the-motors-clips), 2.5 mm wide and at least 150 mm long.

> **The switch can't be built yet, and no motor may turn on this bench before it works.** Nothing from Communica is ordered (Louis, 26
> December 2026). Its part of [the bench's list](order-list.md#the-benchs-parts), R369.88, is every part of the switch, the cable for its links
> among them, the short cable ties, the plug adapter, both kinds of test leads, and the probes' resistors and wire. The thermal pad at
> Takealot isn't bought either, and Louis still has to order it. Of all these, stage 1 needs the plug adapter, the crocodile-clip leads
> and, in its step 3, the 470 µF capacitor.

| Part | Qty | Takealot | Other shop | Pick, price with VAT | Stock |
|---|---|---|---|---|---|
| Motor with angle feedback, SER0047 | 2 | none that reports its angle | DIYElectronics https://www.diyelectronics.co.za/store/servos/3219-dfrobot-9g-metal-servo-with-analog-feedback-180-15kg.html | **DIYElectronics**, R284.00 for both | ordered, and shipped on 22 December 2026 |
| Angle reader, ADS1115 | 1 | overseas only https://www.takealot.com/x/PLID102732581 | Make R68.00, 21 in Durban https://make.net.za/product/ads1115-adc-module-16-bit/ | **PiShop**, R48.90 https://www.pishop.co.za/store/4-channels-ads1115-adc-module | 40 |
| 24 V 1.5 A pack | 1 | 2.5 A, R473, DBN and JHB https://www.takealot.com/x/PLID102727192 | PiShop https://www.pishop.co.za/store/power-supply-power-adapter-24v--15a-dc-jack-output-od-55mm-id-21mm-available-in-eu-plug | **PiShop**, R189.90 | 4 |
| Euro to SA plug adapter, CRBT C2002P | 1 | R94 for two, CPT, DBN and JHB https://www.takealot.com/x/PLID66380123 | PiShop, R10.90, but not before January https://www.pishop.co.za/store/euro-adapter-plugtop | **Communica**, R42.38 https://www.communica.co.za/products/crbt-c2002p | 20 on 26 December. Not ordered |
| 24 V to 5 V converter with screw terminals and a voltmeter, LM2596S | 1 | https://www.takealot.com/x/PLID97549182 | PiShop's fixed 5 V buck, R162.90, stops at 27 V in, not picked https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input | **Takealot**, R128.00 | JHB |
| Socket for the pack's 5.5 × 2.1 plug, on red and black wire tails, pack of 10 | 1 | https://www.takealot.com/x/PLID68092032 | Communica, one for R5.98 https://www.communica.co.za/products/cctv-adpt-mj077 | **Takealot**, R89.00 | CPT, JHB |
| Breadboard, 830 points | 1 | R89, CPT and DBN https://www.takealot.com/x/PLID72549016 | PiShop https://www.pishop.co.za/store/830-point-solderless-breadboard | **PiShop**, R19.90 | 98 |
| Jumper wires, 40 each male-male, male-female, female-female | 1 | Zepkvor 20 cm, R169, CPT and JHB https://www.takealot.com/x/PLID103507424 | PiShop https://www.pishop.co.za/store/120pcs-20cm-color-breadboard-jumper-cable-wire-kit | **PiShop**, R79.90 (its page says both 10 and 20 cm) | 72 |
| **Total** | | | | **R881.98** | |

The table leaves out the ordinary crocodile-clip leads, and what stage 2 adds: the switch's parts, the two temperature probes, the
thermal pad, the cable ties and the two 10 A leads. They are in [the order list](order-list.md#the-motors-bench-next), which also gives the
prices it could read and says which of them are bought. A 470 µF 16 V goes across
the motors' 5 V, and it is required now, since the switch's timing counts on it.

Two 1 kΩ resistors guard the angle reader's inputs. They are required once the angle wires are joined in stage 2, since
they also limit the current into an unpowered reader. Two more go in the motors' signal wires, late in stage 2. Louis already has
1 kΩ and 10 kΩ resistors, and how many isn't written down: this kit and the switch need four of 1 kΩ and five of 10 kΩ, and
[the radar's TX](connect-the-pir-and-radar.md) needs one more 1 kΩ. Each is checked with a meter, or by its colour bands,
before it goes in.

## Why these, not the list's

The converter changed. The R82 LM2596 on Takealot (PLID60539879) has bare pads marked IN+ and OUT−, by its own
picture, so its wires must be soldered. The R128 one has a blue screw terminal at each end and a display that shows its
output. It is set by that display, and a meter checks it, since the display may be out.

The socket comes as a pack of 10 at Takealot, R89, so it goes in the same order. Each has a red and a black wire tail, by its
photos, and the tails go straight into the converter's screws. The R5.98 one at Communica is the same
kind on its own, if he orders there anyway. A breadboard and jumper wires join the motors' 5 V, the Pi's ground and the
angle reader without solder.

The angle reader still needs solder. PiShop's and Make's both come with a loose 10-way pin strip ("1 x 10-ways header
pin"), and no ready-soldered one was found here. It is ten easy joints with the strip standing in the breadboard as a
jig, or someone else does it. No motor turns under Nagwag's software until it is soldered and wired, since the head's
driver knows where the head is only from the angle readings.

## How it goes together

Switch the Pi on before the motors' supply and off after it, in every stage.

**Turn a motor by hand only with the service stopped, the 24 V pack out of the wall for at least 10 s and the LED dark. Go
slowly, two seconds or more for 60 degrees, and stop if it feels stiff. Its plug may stay in.** DFRobot's page says "users can
manually make the servo rotate in 360 degrees". The mechanical engineer reads that as unpowered, slowly and without force.
Turned that slowly, a motor makes about 0.3 V by calculation, too little to harm the switch or the reader.

### Stage 1: the supply alone, with today's parts

This stage joins no motor to anything, so it needs no switch. It does need a multimeter and two ordinary crocodile-clip leads, which
are on [the order list](order-list.md). Without them, stop here. **No hand holds a meter's tip while the pack is in the wall.**

1. **Find the pack's plus, with the converter not joined.** The label on the pack should show the plug's centre as plus: that is
   how it reads in its maker's photo, which is of the US-plug version. Push the pack's plug into one of the sockets, and tape
   the socket's two wires to the table by their insulation, the bare ends free and well apart. **With the pack still out of the
   wall,** clip one lead from the red wire to the meter's red tip, and the other from the black wire to its black tip. Pull the
   boots over the metal and tape every clip down. Set the meter to DC volts, on a range above 24 V, with the red lead in the
   volts socket. **Try the pack in the plug adapter first, with nothing in the wall.** It must go fully home, with no metal showing, and must
   not wobble. If it does, don't use it. Hands off, and only then the pack goes into the wall through the adapter. **From here on, "out of
   the wall" means: pull the pack out of the adapter, and leave the adapter where it is.** The Pi's supply never goes in the adapter's
   second socket, or one pull would take both away. The meter must read about **+24 V**. A minus
   sign means the colours are swapped, so mark which wire is really plus. Never trust the colour alone. If it reads anything but
   about 24 V, either way round, take the pack out of the wall and stop. Take the pack out of the wall, then pull its round plug
   out of the socket. The display falls to 0. Only then take the clips off.
2. **Set the converter, with nothing on its output.** The plus wire goes into the converter's IN+ screw and the other into IN−.
   Then push the pack's round plug back into the socket, with the pack still out of the wall. **Before the pack goes in,** put a
   pin-to-pin jumper in each OUT screw and tug it. Clip the meter's red tip to OUT+'s jumper and its black tip to OUT−'s, and
   tape the clips and the converter down, as in step 1. The meter stays on the range above 24 V. Pack in the wall, press the
   button until the display shows the output, and turn the small screw until the display and the meter say about 5.0 V. Touch
   only the button, and the screwdriver by its handle. Anticlockwise lowers it, and it can take more than ten turns. **Then the
   exact reading:** pack out, the dial to the 20 V range, hands off, and the pack in again. The meter must read 4.9 to 5.1 V,
   and where the two differ the meter is right. It leaves the factory at about 20 V, which would destroy the motors (their
   sheet: 4.8 to 6 V, and over-voltage damages them) and burst the 470 µF, which is rated 16 V. Take the pack out of the wall,
   wait 10 s, and take the clips and both jumpers off.

For steps 3 to 5, pull the Pi's power plug out and keep the 24 V pack out of the wall.

3. The converter's OUT+ and OUT− go to the red and blue rails of the new 830-point breadboard, never the sensors' one. The
   470 µF goes across them, its stripe on blue. Nothing else goes on the red rail in this stage.
4. One jumper wire joins the blue rail to a Pi ground pin (pin 34). The Pi keeps its own micro-USB supply, and the
   motors' 5 V never touches the Pi's 5 V pins.
5. The angle reader, once soldered, sits in the breadboard: VDD to the Pi's 3.3 V (pin 1), GND to the breadboard's blue
   ground row or Pi pin 6, 14 or 20 (never pin 9, which the bench already uses), SDA to pin 3, SCL to pin 5, ADDR left
   as the module has it (0x48, check). Then plug the Pi in, with the pack still out of the wall. The Pi's I2C is off until it is turned
   on: `sudo raspi-config nonint do_i2c 0`, once. `i2cdetect -y 1` only reads, so it may
   show the reader at its address. Its A0 and A1 stay empty until stage 2.
6. In the Pi's `/boot/firmware/config.txt`, add `dtoverlay=pwm-2chan,pin=12,func=4,pin2=13,func2=4` and
   `dtparam=audio=off`, so GPIO12 and GPIO13 carry hardware PWM. Nothing may be plugged into the ReSpeaker's Grove
   port.

### Stage 2: the motors' switch, proved before any motor turns

[The motors' switch](motor-switch/README.md) is a small circuit of plug-in parts on a breadboard of its own. A timer chip,
restarted by each rising edge on GPIO8 (pin 24), holds a MOSFET closed in the motors' 5 V plus. A sense line through 10 kΩ
over 10 kΩ reads the switched 5 V on GPIO25 (pin 22), and an LED shows it. The electronics reviewer passed revision D for building, and for
power with no motor joined.
[Its parts from Communica aren't bought yet](#the-parts). No motor is joined until C1 to C7 have passed, C2a and C6a
among them, and powering or turning one waits for Louis's word that day.

**Its time fits [decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md#exceptions).** The record says
that the switch opens by itself within one second of the last edge, and as a rule in about half a second. By sum the drawn circuit takes
about 0.55 s in the middle, and at most 0.89 s at −40 to 85 °C. With any one resistor, capacitor or diode loose it is at most 0.94 s
there, and under 0.8 s in a room. One case isn't proved: R2 loose while the Pi loses its power. Louis said on 23 December 2026: "yes, one second is fine". That is no yes
to powering a motor. [The pick](records/decisions/n7.7-h1-switch.md#the-second-draft-pairs-at-the-gate-and-the-drain) has the sums, and
[what a jam does in that time](records/decisions/n7.7-h1-switch.md#the-time-kept-as-it-is-s8).

**A few faults can still keep the motors on,** such as a leg of the timer chip without contact, Q1's gate leg or Q2's middle leg without contact, a shorted transistor, or something else that
makes edges on the tap line. So somebody stands at the plug whenever the motors have power, with nothing else to do. [The switch's
page](motor-switch/README.md) lists them at its top. On every day with motors joined,
[two legs of the chip are read by meter](motor-switch/README.md#the-first-thing-on-a-day-with-motors-two-legs) before the 24 V first goes in.

The switch's page has every hole, every wire and the checks. Once it is
built, the converter's OUT+ moves from the red rail to the switch, so the red rail, and the 470 µF on it, is fed only
through the switch, never straight from the converter.

Once the switch has passed its checks C1 to C7 with no motor joined, C2a and C6a among them, the two SER0047s go on as its
load, each with a temperature probe on its case as the record asks:

1. Each SER0047's ground wire goes to blue and its plus to red, the switched rail. Male-male wires go into the motor's
   plug. DFRobot's page gives **red for plus, black for ground, white for the signal and brown for the feedback**.
   Compare the motors with that on arrival, before any power.
2. Each signal wire goes into the blue rail too, so no pulse can reach the motor in this stage. After CR-1 each gets its 1 kΩ on the
   way to blue, as SW-2a in N7.7.5's plan says. That is what shows a loose black wire.
3. Each motor's feedback wire goes to the angle reader's A0 and A1, through 1 kΩ. **On the reader's side of each 1 kΩ, a
   1 MΩ goes to the blue rail.** Without it a loose wire reads about 0.5 V, which looks like a real angle. With it, about
   0.1 V. Check each 1 MΩ first: 0.95 to 1.05 MΩ on a meter, or brown, black, green on a four-band one, or brown, black,
   black, yellow on a five-band one. Brown, black, yellow on a four-band one is the 100 kΩ, not this. The feedback is 0 to
   3.3 V by DFRobot's sheet, so it suits the reader on 3.3 V.

The edges come only from a completed pass of the head's driver's loop in the device service. **That driver, `HeadDriver`, is
written, but it has run on pretend motors only, and the device service has no way to pick it yet.** The code that reaches a real
part is written for the motors' pulse, the angle reader, the probes and the switch's two wires. It has run only over fakes, and no program
makes any of it yet. So the checks that need the driver's taps, C5 on, wait for that. The switch is proved by stopping those edges and by killing the service, never by changing its time. The
checks and their pass marks are on [the switch's page](motor-switch/README.md#the-checks-with-power-in-order), worked out for these
two motors and the 470 µF, and timed by hand with `gpiomon` on the sense line alone, never on GPIO8. A person stands at the
24 V plug throughout, as the record asks of every run that powers a motor.

**The probes guard against slow warming only.** A probe reads the outside of a plastic case, so it is too slow and too
cool to catch a jammed motor. **The first runs hold at most 60 s of moving, with at least 10 min of rest.** They stop at 10 °C
over the room, read at once, or at 5 °C 3 minutes after the stop, by [stage 3's rule](#stage-3-the-ser0047s-on-the-device-service). The hold is 45 °C on the probe,
which isn't relied on [until the probe's offset is measured](#until-the-probes-offset-is-measured).
[The pick](records/decisions/n7.7-h1-switch.md#the-probes-hold-and-what-it-is-worth) says why.

**The first start with motors joined has the meter in.** It goes in the motors' 5 V, on DC amps, 10 A. A motor that pushes
quietly shows there at once, while a probe needs minutes. The display may jump as the power arrives, so the mark counts from 2 s
after the LED has come on for good. **For the rest of that start, at 0.15 A or more the plug comes out at once.** **A reading of
0.00 doesn't show that the motors are well.** They may have no power at all. CR-1's steps say how to tell. This is case CR-1 of
[N7.7.5's plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/N7.7.5-verification.md), which has the steps,
the other marks and the order of the cases. It also has a check of each motor's black wire on the meter's diode mark, done
before CR-1 with all power off.

**CR-1 never uses the ordinary crocodile-clip leads.** They are for volts, where almost no current flows. Here the motors' own current
goes through the leads. It is usually under 0.15 A, but two stuck motors can pull 1.76 A until the plug is out. So CR-1, and later the
small push, CR-2, need two leads made for 10 A, one red and one black. Each has a crocodile clip at one end and a 4 mm plug at the other,
which goes straight into the meter in place of the meter's own lead. The meter needs a 10 A socket that takes that plug. The meter goes
*in* the plus wire, between J4's jumper and the red rail's. **Never put it from red to blue:** on amps that is a short circuit. **Never
use these leads on mains:** the red one is made for 30 V AC or 60 V DC at most. **Without the
two 10 A leads, the socket, or the ordinary leads for volts, no motor is joined.** The 10 A leads are on
[the Communica list](order-list.md#the-communica-list-kept-for-louis).

**No run that powers a motor starts when either probe's room reading is over 30 °C, or
[26 °C until the bare probe's offset is measured](#until-the-probes-offset-is-measured),** in this stage and the next.
[Stage 3](#stage-3-the-ser0047s-on-the-device-service) says how the room is read. Wait for a cooler part of the day, and don't point a
fan at the motors: it cools the probes too, and the marks were worked out for still air. In stage M the
room is read once a day, as N7.7.5's plan says. In stage 3 it is read again before each run. Only the electronics engineer raises either number, from the bench's readings.

**The first warm reading comes after CR-1, SW-2a's one minute and AW-3,** in the order of N7.7.5's stage M. With both signal
wires still held at blue, each through its 1 kΩ, the service is started and left alone for ten minutes, which is case SW-2 of
the same plan. Straight after the ten minutes the service is stopped, and both probes are read by hand at once and again 3
minutes later. A rise of more than 7 °C over the room goes to the electronics engineer before a signal wire moves.

### Making the two probes' leads

Each motor's probe is a bare chip, the maker's own DS18B20+, so it comes with three thin legs and no lead. You make the lead at a
table, with nothing joined to the Pi. It takes red, yellow and black wire of 0.22 mm², thin heat-shrink, the soldering iron and the
meter. **It is soldered, not crimped,** because nothing found says that a crimp holds a leg this thin, and a loose one stops the
motors for nothing. Practise on a cut-off resistor leg first.

**Don't solder until [the probe's clip](../motor-probe-clip/README.md) has been changed for this chip.** That is all that is still
awaited: the electronics reviewer has read [the pick](records/decisions/n7.7-genuine-probes.md).

**Try each chip in the big breadboard first, before you cut a leg,** because a copy can then still go back. Do it one chip at a time, with
the Pi unplugged and the 24 V pack out of the wall whenever you move something. Spread the legs gently and put them in three free rows,
in the order of the table below. Join the rows as [the next section](#joining-the-two-probes) says, with the chip's legs in place of the
screws. Then do its Checks 1 and 2, touching the chip's left leg where Check 1 names the black screw, and look at the chip's name and
its bytes. Only one name shows, since one chip is in.

Hold the chip with its flat side towards you and its legs down:

| Leg | Its wire | Cut the leg to |
|---|---|---|
| left, ground | black | 4 mm |
| middle, data | yellow | 8 mm |
| right, 3.3 V | red | 12 mm |

The three lengths put the joints one below the other, so no two sit side by side.

1. Touch something earthed, such as a bare metal tap, before you pick the chip up.
2. Cut three wires of 90 cm. Bare about 3 mm at one end of each.
3. Slide a sleeve of heat-shrink onto each wire, well away from the iron: 10 mm long on the black, 14 mm on the yellow and 18 mm on the
   red.
4. Solder one wire to one leg, the two side by side. Two or three seconds is enough. Let the chip cool before the next one.
5. When all three are cold, tug each wire gently. With the meter on its beep, each wire's far end must beep to its own leg, close to
   the case.
6. Push each sleeve up over its joint, so that no bare metal shows between the case and the wire, and shrink it. If it stays loose,
   thin tape holds it.
7. With the meter on its beep, no two of the three wires may beep together.
8. Twist the three wires loosely together, and put a tag with the motor's name at the far end.

**Red and black swapped make the chip hot,** so look at its flat side once more before it first gets power. On the motor the flat
side lies on the thermal pad, and the first part of the wires lies along the case too. The legs carry most of the heat in, so wires
that hang in the air would make the probe read too low. The small cable tie holds the wires to the clip, so a pull never reaches the
joints.

### Joining the two probes

With the leads made, this needs no soldering. It takes two 3-way screw terminals, one for each probe, a small screwdriver, and one
4.7 kΩ resistor, [one of the two on the list](order-list.md#the-benchs-parts). The Pi is off and unplugged, and the 24 V pack is out of the wall.

The rows below are on the motors' board, the big breadboard. **Do the two paragraphs "Look at the colours first" and "The screws"
before you join anything.** Pick two free rows away from the angle reader, one for 3.3 V and one for data. **Never use the red
rail:** it carries the motors' 5 V, which comes and goes with the switch.

| The probe's wire | Goes into | From the same screw, a jumper to |
|---|---|---|
| red | the terminal's first screw | the 3.3 V row |
| yellow | the second screw | the data row |
| black | the third screw | the blue rail |

Do that for both probes, each on its own terminal, marked with its motor's name. Then, once for both, with the two
Pi ends left off until the checks below say so:

| From | To |
|---|---|
| Pi pin 17, 3.3 V | the 3.3 V row |
| Pi pin 7, GPIO4 | the data row |
| **one** 4.7 kΩ resistor | between the 3.3 V row and the data row. The one serves both probes |

**Look at the colours first.** They are the ones you soldered: red for 3.3 V, yellow for data, black for ground. **A motor's plug has a
red and a black wire too,** so check the tag on each probe's lead before you start, and keep the motors' plugs off the bench.

**The screws.** The terminal is made for 22 to 14 AWG wire, by Communica's page, and the probe's own wires may be thinner. Fold each
bared end back until it is about as thick as the jumper's pin, put it in beside the pin, and tug both after tightening. The terminal's
own pins stick out underneath: cover them with tape, and keep these two terminals away from the one marked "24 V through R7".

**Check 1, before the jumpers go onto Pi pins 17 and 7.** The Pi and the pack are both unplugged. Use the meter:

| Between | Must read |
|---|---|
| the 3.3 V row and the data row, on ohms | 4.4 to 5.0 kΩ. About 2.35 kΩ means both resistors are in |
| each of those two rows and the blue rail | no beep |
| each of those two rows and the motors' red rail | no beep |
| each of those two rows and **the switch board's left red rail**, once that board is there | no beep |
| each terminal's black screw and **Pi pin 39**, a bare ground pin | a beep |

Pin 34's jumper must be joined to the blue rail for that last row. **It proves that the jumper really sits on a ground pin of the
Pi, so touch pin 39 itself, never the jumper.** No beep: look at the jumper's place on the Pi first. If that is right, the blue rail
may be split halfway: join its two halves with two jumpers side by side, since the motors' current comes back along it. **The red rail is
then probably split at the same place, so join its halves the same way.** Tug all four, and beep each rail from end to end. **Don't plug
the Pi in until it beeps.**

**Where the meter's tips go:** they don't fit the breadboard's holes. For the 3.3 V row and the data row, touch the two bare legs of
the 4.7 kΩ resistor, one in each.

**Finding the pins:** hold the Pi with its header along the top edge and the SD card on the left. In the inner row, counting from
the left, pin 7 is the fourth and pin 17 the ninth. Pin 39 is the last one on the right.

**Check 2, the volts, before GPIO4 is joined.** Join **pin 17 only**. Leave pin 7 empty and the 24 V pack out of the wall. Plug the Pi
in. With the meter on DC volts and its black probe on the blue rail, the 3.3 V row **and** the data row must each read 3.2 to 3.4 V.

- **About 5 V:** the jumper is in the wrong Pi pin. Unplug the Pi at once.
- **Lower, or the Pi doesn't start, or a probe gets warm:** unplug the Pi at once, and look for a short or two swapped wires.

**Only then,** shut the Pi down, unplug it, and join pin 7 to the data row. Plug it in again. In `/boot/firmware/config.txt` add
`dtoverlay=w1-gpio,gpiopin=4` and restart. `ls /sys/bus/w1/devices` must then list **two names that start with `28-0000`, the
next two digits not `00`**. Any other name is a copy of the chip: stop there, and join no motor with it. A name is a serial number, so
it never goes into the repository.

**Then see what each one sends,** with `cat /sys/bus/w1/devices/28-*/w1_slave`. Each probe gives two lines. On both, the sixth pair
must be `ff` and the eighth `10`, and the first line must end in `YES`. If not, it is a copy too. Case PF-2 of
[N7.7.5's plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/N7.7.5-verification.md) has the whole check.

**Check 3, the screws hold.** Read both probes ten times with `cat /sys/bus/w1/devices/28-*/temperature`, while you gently move their
leads. The number is in thousandths of a degree. Every reading must be close to the room's. **A missing one, or 85000, means a loose
wire:** unplug the Pi and do that screw again.

Warm one probe in your hand to learn which name is which, and write it on its lead.

**Whenever a wire on either breadboard has been moved or added,** and always once the switch board is joined: take the 24 V pack and
the Pi's plug out, take the jumpers off pins 17 and 7, and do Checks 1 and 2 again. Only then does pin 7 go back.

### The warm-water test: is the probe really pressed on?

A probe that hangs beside the motor still gives a believable temperature: the room's. So before either motor's plug is joined
to the bench, a bag of warm water shows whether its probe follows the case. The same test is also done with the probe held off on
purpose, because a test that can't fail proves nothing. No run may count on a probe until its motor has passed.

You need a small zip bag and a second one to put it in, a kitchen thermometer, a measuring jug, a tray with a rim, a dry cloth and a
little card. The motor is in [its holder](../motor-bench-holder/README.md) with
[the clip](../motor-probe-clip/README.md#putting-it-on-and-taking-it-off) on, because the fitting that is tested must be the one that
runs. In the holder its label side faces down, over the foot. That is the side the bag goes on. The ties and their heads
stand proud there, so a mug wouldn't touch it, but a soft bag moulds round them.

**Keep the water away from the bench.** The Pi is on, since it reads the probes, so:

- The device service is stopped, and stays stopped until the test is over.
- The holder stands in the tray, not yet clamped, at least half a metre from the Pi and every breadboard. The probe's 90 cm lead is
  the only thing that joins it to the bench, and it hangs lower than the Pi on its way there, so a drip can't run along it.
- **The probe isn't waterproof.** If water has reached it or its joints, the Pi's supply comes out of the wall, and that probe isn't
  used again until the electronics engineer has seen it.
- The 24 V pack is out of the wall. The motor's own plug is joined to nothing and hangs outside the tray. No mains plug, adapter or
  multi-plug lies beside the tray or below it.
- Fill, close and empty the bags at the sink, and wipe them dry before they come near.
- **If a bag leaks, take the Pi's supply out of the wall first, with dry hands. If water has reached a plug, an adapter, a
  multi-plug or the wall socket, don't touch it: switch that circuit off at the distribution board, and a qualified electrician
  looks at it before it is used again.** Nothing that got wet is powered again until the
  electronics engineer has seen it.

**The three runs, for each motor.** Any try-out that cuts a tie, such as the clip's own, comes before them.

1. **Pressed.** Fit the clip as its page says. Wait until its probe has changed by less than 0.2 °C in 10 minutes. The other motor's
   probe, well away from the water, reads the room. Write both down.
2. Put 200 ml of water at 45 °C, **never hotter**, in the small bag, press the air out, close it, and put it in the second bag.
   Slide it onto the foot under the motor until it presses on the case all along the label side. It must not reach higher than half
   way up the case, or touch the probe, the clip or the lead. If it doesn't reach the case, fold the dry cloth under it.
3. Read the probe every 30 s for **5 minutes**. Then take the bag out and write down the water's temperature.
4. **Lifted.** Let it all cool until step 1's wait is met again. Cut the ties and **take the pad out**. In its place put two small
   pieces of card, one at each end, each about 2 mm wide and stacked as thick as the pad. The probe now stands off the case by the
   pad's thickness, over air. Fit the clip with new ties, pulled only until the card can't slide. Look in from the side: there must
   be a gap between the probe and the case, all along between the two cards. Then do steps 2 and 3 again.
5. **Pressed again, last.** Let it cool, cut the ties, take the card out, and put in a new strip of pad and new ties. Do steps 2 and 3
   once more. **The clip then stays on.** If its ties are ever cut, or it slips, do the whole test again.

Use the same bags, amount, place and cloth each time. If the water's start or the room is more than 1 °C off the first run's, do
that run again.

**It passes** when both pressed runs rise at least 1.5 times as far as the lifted one after 5 minutes, and reach 1 °C sooner. The
bar for that motor is then halfway between the two rises. **If the lifted run can't be told from the pressed ones, the test is
worthless**, and no run may count on that probe. The 1.5 is provisional.

**Judge it at 5 minutes, not later.** By calculation a lifted probe slowly catches up, so after 10 minutes even a good fitting can
miss the 1.5. Warm air from the bag reaches both probes too and brings them closer together, which is why the bag stays low. So a
good clip may fail this test. A fail stands: it isn't repeated to get a better one. All the readings go to the electronics
engineer, who says what changes before the next try. It isn't a reason to lower the bar.

### Stage 3: the SER0047s on the device service

This stage starts only once stage 2's switch passes. It moves the two signal wires from blue to the Pi, and changes nothing else.

1. Each SER0047's signal wire moves from the blue rail to the Pi, the turning motor to GPIO12 (pin 32) and the nodding motor to
   GPIO13 (pin 33), with everything off. **Each already has its own 1 kΩ, in since stage 2, and keeps it.** Take out the two
   jumpers that join those 1 kΩ to blue, and count them: two. One left in ties a Pi pin straight to ground. A male-female wire
   takes each one's place. Its Pi end stays free until it is measured, as N7.7.5's plan says under "Step 4, before it". Without
   the 1 kΩ, a pulse that outlives the service could feed a motor whose supply is cut, and the switched 5 V might not read as
   off. DFRobot gives no input threshold, so the first turn also shows whether the motor still follows.
2. Only the head's driver in the device service drives them, under the record's fourth exception, with a person at the
   24 V plug on every run until the record's three things are shown on the bench.
3. The switch's cut is tested again as a motor begins a long free turn:
   [check C9](motor-switch/README.md#the-checks-with-power-in-order). A motor's brushes make electrical noise, and noise on the
   heartbeat's wire could look like taps.
4. **Every run ends the same way:** the case's script stops the service. Wait until the laptop says "the service is gone", see the
   switch's LED dark within 1 second of that, and only then take the 24 V out.
   [The switch's page](motor-switch/README.md#ending-every-run) has the times, and says when to pull at once.

**With a signal wire on the Pi, the motors may have power for at most 5 minutes, added up, before a rest.** This limits their heat.
Holding counts, and a new start carries the count on.

**A start script keeps the count. It isn't in this repository, and it has been tried off the Pi only. Until it has passed on the Pi, no
signal wire goes on the Pi.** It counts from 10 s before the first key, and at 5 minutes it stops the service by itself. The pack comes
out some seconds later, once the LED is dark. That is fine, because the motors had no power in the first 20 s counted.

**The person at the plug has a clock too:** a phone timer of 5 minutes and 10 seconds, started at the first key. It is paused only while
the pack is out between CR-2's weights. **When it rings, or when the laptop's ticks stop, pull the 24 V.** The script forgets its count
when the Pi restarts, and 10 minutes after the last start. So the rest below decides when a new stretch may begin, never the script.

A case that can't finish in the time left isn't begun. Then stop as every run ends, and read both probes by
hand at once and again 3 minutes after the stop. **The run is over if either probe is 10 °C or more over its room reading at once,
or 5 °C or more at 3 minutes.** Nothing then starts until the electronics engineer has seen the readings. If neither is, rest at
least 10 minutes, and until each probe is within 2 °C of its room reading. That rest sets both counts back to zero, the 5 minutes
and the 60 s of moving.

**After an FT-8 the Pi is off, so no probe can be read at once.** Take the 24 V pack out first, then give the Pi its power back, and
don't start the service. Read both probes as soon as the Pi answers, and again 3 minutes after its plug was pulled. The same two
marks hold, however long the Pi took. Write down when each reading came. **If there is no reading between 3 and 3½ minutes, run C
stops there,** and whatever was read goes to the electronics engineer.

**A probe's room reading is its own,** taken by hand with the service stopped, when neither probe has changed by more than 0.5 °C in
10 minutes and the two differ by no more than 1 °C beyond their difference in PF-2. Over 30 °C on either, or
[26 °C until the bare probe's offset is measured](#until-the-probes-offset-is-measured), no powered run starts.

FT-8, run C and PF-2 are names from N7.7.5's plan. FT-8 pulls the Pi's plug while both motors hold, run C is the run it belongs to,
and PF-2 is the first reading of both probes side by side.

The steps to 5 and 10 minutes of moving wait until the electronics engineer raises the 5 minutes from the bench's readings.
[The pick](records/decisions/n7.7-h1-switch.md#the-24-vs-own-limit-5-minutes) has the sums behind it.

### Until the probe's offset is measured

This holds in stages 2 and 3, and every other page points here for it.

**Until the electronics engineer has measured how far the bare probe reads under the motor's case, two limits are tighter. No run goes
past 60 s of moving, so the step to 2 minutes waits too. And no run that powers a motor starts when either probe's room reading is over
26 °C, not 30.** The driver's 45 °C stop isn't relied on until then.

Above about 26 °C that stop would have to act before the 5 minutes are up, and nobody knows yet whether this probe reads high enough for
it. [The probes' pick](records/decisions/n7.7-genuine-probes.md#what-is-still-open) says why, and what ends this.

## Checked and assumed

DFRobot's SER0047 sheet gives 4.8 to 6 V, about 200 mA moving, up to 800 mA stalled at 4.8 V, feedback 0 to 3.3 V and
pulses of 500 to 2,500 µs, and it warns that blocking the motor damages it. Two stalled are about 1.76 A at 5 V, by the
electronics reviewer's reading of its figures at 4.8 and 6 V, and about 0.5 A from the 24 V pack. TowerPro's MG90S page, read on 22 December 2026 at https://towerpro.com.tw/product/mg90s-3/, gives
4.8 V, 1.8 kg·cm at 4.8 V and 0 to 55 °C, and names no position output, which is why the MG90S never turns the head.

TI's ADS1115 sheet takes inputs from ground to VDD, with VDD from 2 to 5.5 V. The Pi's 3.3 V pulse to the motors is
common practice, but the sheet gives no input threshold, so it is unverified. Breadboard contacts carry the moving
current easily. A stall carries more, so a motor is never held on purpose.

---

[Docs index](../../../docs/README.md) · Related: [the order list](order-list.md), [the pins](pins.md), [the electrical parts list](parts.md), [decision record 0004](../../../docs/adr/0004-a-devices-limits-live-in-the-device.md)
