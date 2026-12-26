# The motors' switch, on the bench

> **How-to.** Build the switch that cuts the motors' 5 V when the head's driver stops, and check it before a motor is
> joined: its parts, every hole they go in, the order to build it in, and the checks. **Elsewhere:** why it is this circuit
> is in [the pick](../records/decisions/n7.7-h1-switch.md); the rest of the bench is in
> [the bench motor kit](../bench-motor-kit.md).

![The motors' switch at a glance: the heartbeat, the timer, the gate, the switch and its read-back](diagrams/motor-switch-overview.svg)

> **Revision D. The electronics reviewer passed it on 26 December 2026 for building, and for power with no motor joined. No motor is joined
> until C1 to C7 have passed, C2a and C6a among them, and powering or turning one waits for Louis's word that day.** Nothing here has been
> built or measured.
>
> **Its time fits [decision record 0004](../../../../docs/adr/0004-a-devices-limits-live-in-the-device.md#exceptions),** which says
> that the switch opens by itself within one second of the last edge, and as a rule in about half a second. By sum the drawn circuit takes
> about 0.55 s in the middle, and at most 0.89 s at −40 to 85 °C. **With any one resistor, capacitor or diode loose it still opens in time,** by
> sum: at most 0.94 s there, and under 0.8 s in a room. One case isn't proved, R2's, in the list below. Louis said on 23 December 2026: "yes, one second is fine". That is no yes to
> powering a motor. [The pick](../records/decisions/n7.7-h1-switch.md#the-second-draft-pairs-at-the-gate-and-the-drain) has the sums.
>
> **What this switch doesn't protect against.** These faults can keep the motors on, and nothing in the circuit stops that:
>
> - the timer chip's ground leg, leg 8, or its supply leg, leg 16, without contact in the board
> - the chip's output, leg 6, stuck high, or left 9 touching left 10
> - Q1, Q2 or Q3 shorted, two of their legs touching, or metal between two pins under Q1's terminal
> - Q1's gate leg without contact in its screw, or Q2's middle leg without contact in the board: the gate then keeps its charge
> - something else that makes edges on the tap line, such as SPI
> - both timing resistors loose at once, or both R9 and R18
> - R2 loose, and then the Pi loses its power. It most likely opens, but that isn't proved. The reading before every 24 V finds a loose R2
> - a converter that fails and passes far more than 5 V
>
> **So somebody stands at the plug whenever the motors have power, with nothing else to do.** Every start and every stop shows most of these,
> but only for that moment. [Two legs are read by meter](#the-first-thing-on-a-day-with-motors-two-legs) on each day with motors.
> [The pick](../records/decisions/n7.7-h1-switch.md#what-still-holds-the-motors-on-and-which-check-shows-it) has the whole list, fault by fault.
>
> **It can't be built yet.** Its parts from Communica, the cable for its links among them, aren't ordered (Louis, 26 December 2026), as
> [the order list](../order-list.md#the-motors-bench-next) says.

The head's driver taps GPIO8 at the end of every pass of its loop. Each tap restarts two timers, the two halves of one chip. While both
run, the motors have power. When the taps stop, because the program died, hung or lost its Pi, the first timer to run out makes the
motors dead, in about half a second. Nothing in the Pi has to work for that to happen.

The halves are called A, on the chip's left side, and B, on its right. B holds A off until B itself runs. So after a stop the first tap wakes
B, and the second one, a twentieth of a second later, gives the motors their power at the latest.

[The full drawing](schematic.pdf) comes from `motor-switch.kicad_sch`.

**You need** the parts below, a multimeter, a small screwdriver, jumper wires, heat-shrink and tape. For the short links you need 1 m of
solid copper network cable, 24 AWG (0.51 mm), a wire stripper that does 24 AWG, and side cutters. **Without a multimeter, don't start.**

AWG is a number for how thick a wire is, and a higher number is a thinner wire. Louis has a stripper, but nobody has checked that it
does this size. Look for 24, 0.5 mm or 0.2 mm² beside one of its notches.

From step 2 you also need two ordinary crocodile-clip leads. **They are for reading volts only.** The motors' current, in CR-1 and CR-2,
needs [two leads made for 10 A](../order-list.md#the-benchs-parts).

## The parts

| Name | Part | How to know it |
|---|---|---|
| U1 | 74HCT4538E, the timer | 16 legs, a notch at the pin 1 end |
| Q1 | IRFZ44, the switch | three legs and a metal tab. Print towards you: G, D, S |
| Q2 | 2N7000 | small, black. **Flat side towards you: S, G, D** |
| Q3 | BC327-40 | the same shape. **Flat side towards you: C, B, E** |
| R1 | 2.2 kΩ | |
| R2, R6, R7, R12, R13 | 10 kΩ, five | Louis has them |
| R3, R4 | 750 kΩ 1% | they set the time, one for each half |
| R5, R15 | 470 Ω | |
| R8 | 100 kΩ | |
| R9, R10, R11, R16, R18 | 47 kΩ, five | R10 and R11 are a pair, and so are R9 and R18 |
| R14, R17 | 220 Ω, two | a pair |
| C1 | 100 µF | the stripe is the minus leg |
| C2 | 100 nF | small. **104 is printed on it.** Not to be swapped with C10 |
| C3, C6 | 1 µF film, one for each half | read the letter after the value. **It must be a J,** which is 5%. K is 10%, M is 20% |
| C4 | 470 nF film | |
| C5 | 470 µF 16 V | on the motors' board, stripe on blue |
| C10 | 1 nF | small. **102 is printed on it** |
| D1 | 12 V zener, BZX83C12 | **looks the same as D2. Read the print** |
| D2 | 5.6 V zener, BZX79C5V6 | |
| D3 | red LED | the longer leg is the plus |
| D4, D5 | 1N4007, two | |
| J4 | three-way screw terminal | spreads the switched 5 V, so no screw holds more than three things |

R2, R6, R7, R12 and R13 can be ordinary 5% parts: at 5% the sense pin sees 2.3 to 2.7 V, which still reads high. By their
bands they are brown, black, orange on a four-band one, or brown, black, black, red on a five-band one. R3 and R4 must be 1%,
since the time rests on them. **If C3 or C6 has any letter but J, or no letter, stop and ask:** with a K, and one other part loose, almost
nothing of the one second is left at the extremes.

**Each pair does one job, so that either one can come loose.** R10 and R11 empty Q1's gate, R14 and R17 drain the motors' 5 V, and R9 and
R18 hold Q3 off. Nothing looks different with one of a pair gone. Steps 6 and 10 read each pair.

Two more three-way screw terminals hold Q1 and R7.

## Which hole each leg goes in

The switch has a small breadboard of its own, 30 rows. "Left 8" means any free hole of row 8 on the left half, a to e,
since those five are joined. "Right 8" is f to j. The chip sits over the middle with **pin 1 in e5 and pin 16 in f5**, its
notch towards row 1. With row 1 at the top, the flat sides of Q2 and Q3 both face the middle of the board.

The left red rail is the converter's 5 V, always on. Both blue rails are ground, joined by one wire. **The right red rail
stays empty, with tape over it.**

| Part | From | To |
|---|---|---|
| R1 2.2 kΩ | left 15 | left 8 |
| R2 10 kΩ | left 8 | left blue |
| C10 1 nF | left 8 | left blue |
| R3 750 kΩ | left 6 | left red |
| R4 750 kΩ | right 7 | right 10 |
| R16 47 kΩ | left 7 | left blue |
| C3 1 µF | left 3 | left 1 |
| C6 1 µF | right 3 | right 1 |
| D4 1N4007 | band end, left red | left 3 |
| D5 1N4007 | band end, right 5 | right 3 |
| R5 470 Ω | right 5 | right blue |
| C1 100 µF | plus, left red | stripe, left blue |
| C2 100 nF | left red, beside row 5 | left blue |
| R6 10 kΩ | right 17 | right blue |
| Q2 2N7000 | S right 16, G right 17, D right 18 | |
| R8 100 kΩ | right 18 | right 22 |
| Q3 BC327-40 | C right 21, B right 22, E right 23 | |
| R9 47 kΩ | right 22 | right 26 |
| R18 47 kΩ | right 22 | right 26 |
| C4 470 nF | right 29 | right 27 |
| R11 47 kΩ | right 29 | right blue |
| D1 12 V zener | band end, right 21 | left 21 |
| D2 5.6 V zener | band end, left 21 | left 25 |
| R12 10 kΩ | **left 27** | left 17 |
| R13 10 kΩ | left 17 | left blue |
| R14 220 Ω, **in step 6** | left 27 | left blue |
| R17 220 Ω, **in step 6** | **left 21**, never beside R14 | left blue |
| R15 470 Ω, **in step 6** | left 27 | left 23 |
| D3 LED | long leg, left 23 | short leg, left 24 |

**The short links on the board, 25 of them.** A link is a short wire that joins two rows. You cut 20 of them from the network cable, as
[the next part](#cut-the-links) shows, and they lie flat, so nothing loops up to be snagged. The other five are jumper wires, because
they go round the chip's place. The table marks them.

| From | To |
|---|---|
| left 6 | left 3 |
| right 7 | right 3 |
| left 9 | left red |
| right 5, right 10 | left red, **one jumper wire each** |
| right 5 | right 10 |
| right 8 | right 10 |
| left 8 | right 9, **a jumper wire** |
| right 11 | left 7, **a jumper wire** |
| left 1, left 5, left 24, left 25 | left blue, one link each |
| left 12 | left blue, **two links, each in holes of its own** |
| left 5 | left 1 |
| right 1, right 6, right 16, right 27 | right blue, one link each |
| left 10 | right 17, **a jumper wire** |
| right 21 | right 29 |
| right 23 | right 26 |
| left 21 | left 27 |
| left blue | right blue |

Left 11 and right 12 hold a chip leg and nothing else. Left 8, left 21, right 5 and right 10 are full. **The links right 5 to right 10
and left 5 to left 1, and the second one from left 12, look like extras, and they aren't.** Each gives a chip leg a second way to its
supply or ground, which both halves share.

**R16 sits beside leg 3, never beside right 11.** It holds half A off if the jumper from right 11 comes loose. Then the motors get no
power at all, which is the safe way to fail.

**R17 and R14 sit in two rows.** If the link from left 21 to left 27 comes loose, R17 still drains the motors' 5 V. R12 is with R14, so the
sense then reads "no power", and the driver stops.

**R6 sits beside Q2, never beside the chip.** If the jumper from left 10 comes loose, R6 then still turns Q2 off, and the switch opens.
[The pick](../records/decisions/n7.7-h1-switch.md#what-still-holds-each-input-when-one-wire-is-loose) lists what holds every other input.

### Cut the links

Do this at the start of step 4, while the board is still empty. Network cable is a bundle of thin copper wires in one grey sheath, each
wire in its own coloured insulation. Each is solid, one strand and not many fine ones, so it goes into a breadboard by itself. Take off
the sheath and untwist the wires. Throw away any piece whose insulation is cut. A metre gives far more wire than you need, so throw
away anything you doubt.

1. **Try one first.** Bare 6 to 7 mm and push it into five places on the empty board, the rails too. It must need a push. It must stay in
   when you turn the board over and tug the wire gently. **If it is loose, stop: this board needs thicker links.** We found no maker's
   sheet for this board, so this try is the only proof that the wire fits.
2. **Cut 20 links to lie flat.** Lay the wire from one hole to the other, and add 6 to 7 mm at each end. That part is bared and bent
   straight down. No bare copper may show above the board. **The link from left blue to right blue goes round the end of the board,** never
   over rows 5 to 12, where the chip goes.
3. **A nick or a scratch ring in the copper: throw it away.** It breaks there later, where nobody sees it.
4. **Beep every link before it goes in,** from end to end, while you bend it gently. Once it is in, a second path can hide a broken one.
5. Don't put a link in a hole that has held a thicker leg, such as D4's. That hole may not grip a thin wire any more.
6. **A link that you lift for a check comes straight up.** Steps like 7 and checks like C4 lift some. If one is kinked, cut a new one, and
   beep it before it goes in.

**Two links need the most care.** Right 23 to right 26 can stand at 24 V, behind R7, and right 21 to right 29 is the gate, at about 17 V.
The cable's sheet gives no voltage. So lay those two flat, with whole insulation, and keep their ends away from other bare copper.

## Off the breadboard

**Each terminal has three bare pins underneath.** Push them into a piece of thick cardboard or foam, and put tape under it, so that
nothing can touch a pin. Then tape the three terminals and the converter to one board, so that no wire bends when something is moved.
Under Q1's terminal, metal between two pins can give the motors power past the switch.

**Q1 lives in a three-way screw terminal**, not in the breadboard, because it carries the motors' current and its gate
must never hang loose. Spread its legs gently to fit. R10 goes in the same two screws as G and S. Slip heat-shrink or
tape over its legs first, so only the tips inside the screws are bare: they pass over D. The metal tab is joined to D, so nothing may touch it.

**R7 goes straight into the converter's IN+ screw**, beside the wire from the pack. Its other leg goes in the first way
of a second screw terminal. Slip heat-shrink over R7 and its bare leg. This is what keeps the 24 V off the breadboard.

**J4 is the third screw terminal.** Its first two ways carry the switched 5 V from Q1. Its third stays empty.

**Two wires join Q1 and J4, and you cut them from the network cable too,** about 5 cm each. They carry the motors' current. Bare 12 mm at
each end and fold it flat in half, so 6 mm goes in the screw. Folded, it is thick enough for the screw to grip. All the copper goes under
the leaf, the small metal plate that the screw presses down. **No bare copper may show outside the terminal.** Tighten, then tug each
wire in that screw by itself. Copper settles under a screw. So after C6's hour, with all power off, tighten every screw once more and tug
every wire and Q1's three legs again.

**Every time one of these screws is opened again, for the meter in CR-1 and CR-2 too, tug all its wires again, the folded one first, and Q1's leg if it holds one.** If
the wire between J4's two ways comes loose, the motors are dead while the LED stays lit, and they can jerk when it touches again. So a
motor that should turn and doesn't, while the LED is lit, means: pull the plug, then look here.

**Use one folded wire each, never two side by side.** Two would put five wires in J4's first way, and no screw here holds more than three
things. Nothing else in this table is cut from the cable.

| From | To | Wire |
|---|---|---|
| converter OUT+ | Q1's D screw | two jumpers side by side |
| converter OUT+ | switch board, left red | one jumper |
| converter OUT− | motors' board, blue | two jumpers side by side |
| motors' board, blue | switch board, left blue | one jumper |
| Q1's S screw | J4, first way | one solid wire, each end folded back |
| J4, first way | J4, second way | one solid wire, each end folded back |
| J4, second way | motors' board, red | two jumpers side by side |
| J4, first way | switch board, left 21 | one jumper |
| Q1's G screw | switch board, right 21 | one jumper |
| R7's screw terminal | switch board, right 26 | one jumper, marked "24 V through R7" |
| Pi pin 34, ground | motors' board, blue | pin to socket |
| Pi pin 25, ground | switch board, right blue | pin to socket, beside the next one |
| Pi pin 24, GPIO8 | switch board, left 15 | pin to socket, 20 cm or less, beside pin 25's ground wire and **never beside a motor's wire** |
| Pi pin 22, GPIO25 | switch board, left 17 | pin to socket |

These three pictures show the same wires, each on a line of its own. Where a screw or a rail is named twice, it is the
same one.

![The power wires, each on its own line: OUT plus to Q1's D, OUT plus to the switch board's left red, IN plus through R7 to right 26, and OUT minus to the motors' blue rail](diagrams/motor-switch-power-wires.svg)

![The switched 5 V and the gate, each on its own line: Q1's S to J4's first way, on to its second way and the motors' red rail, J4's first way to left 21, and right 21 to Q1's G](diagrams/motor-switch-switched-wires.svg)

![The Pi's four wires, each on its own line: pin 34 to the motors' blue rail, pin 25 to right blue, pin 24 to left 15 and pin 22 to left 17](diagrams/motor-switch-pi-wires.svg)

Tug every wire in a screw. One that moves goes in again. The motors' red rail is fed only through Q1. Take away any wire
from the converter straight to it.

## Volts with the 24 V in: clips, never a hand

**No hand holds a meter's tip while the 24 V is in.** A tip that slips can join two screws or two rows. That can give the motors
power past the switch, or put 5 V or more on the Pi. So each of these readings is made with two ordinary crocodile-clip leads, **one pair of
points at a time:**

1. **All power off:** the service isn't running, the LED is dark, the pack is out, and then the Pi's plug is out. Wait 10 s.
2. Try the two leads first. With the meter on beep, each must beep from clip to clip and go on beeping while you wiggle it. One that
   doesn't isn't used. Then push one pin-to-pin jumper into each of the two places in the table below. Clip a lead onto each jumper's free pin, and the other
   ends onto the meter's two tips. Pull the boots over the metal. Tape every clip down, clear of the other lead, of the Pi and of
   its wires. Tug each lead.
3. **If the table gives ohms, read them now.** A lead that touches nothing also shows about 0 V, so this proves both clips.
4. Turn the dial to DC volts, on the 20 V range, with the red lead in the volts socket. Say both aloud.
5. **Hands off.** The Pi's plug goes in first. [GPIO8 is read](#before-the-24-v-goes-in-read-gpio8), and then the pack goes in. In step 9
   the Pi stays unplugged. Where the driver must run, the case's script starts it. Read the display.
6. If the service ran, [end the run as every run ends](#ending-every-run). If it didn't, take the pack out. Then, if the Pi
   is on, shut it down and pull its plug. Wait 10 s. Only then is a clip touched.
7. Before anything else is done on the page, take both jumpers out and count them: two. One left behind is a loose live end.

| Reading | Red lead | Black lead | First, on ohms |
|---|---|---|---|
| the switched 5 V, in step 9 | left 27, which is joined to left 21 | left blue | |
| the sense, in step 9 and C5 | left 17 | left blue | |
| the motors' rail, in C1, C5 and C8 | the motors' red | the motors' blue | **2 kΩ range:** 100 to 120 Ω. **205 to 235 Ω: R14 or R17 is loose.** With the motors joined: 20 to 120 Ω. Under 20 Ω: stop, the clips touch or there is a short |
| Q1's G to S, in C3 and C5 | right 29, which is joined to G | left 27, which is joined to S | **200 kΩ range, red lead on right 29:** 10 to 27 kΩ, once it settles. This proves the clips only. Step 10 proves R10 and R11 |
| the timer's input, in C2a | right 9, which is joined to left 8 | left blue | **20 kΩ range:** 1.5 to 10.5 kΩ, once it settles. This proves the clips only |

**These leads never carry the motors' current.** A meter on volts draws almost nothing, so any sound lead will do. In CR-1 and CR-2 the
meter sits in the motors' own 5 V instead. That is usually under 0.15 A, but two stuck motors can pull 1.76 A until the plug is out.
Ordinary leads have no rating that we know of, and a thin one can lose enough volts to spoil the reading. So those two cases use
[two leads made for 10 A](../order-list.md#the-benchs-parts), with a clip at one end and a plug for the meter's socket at the other.

**G to S is never read at Q1's own screws,** because D sits between them. **In C5 three clips can kill the Pi:**

- **Left 17's** is joined straight to the Pi's pin 22. Tape it clear of left red, of the motors' red and of every other 5 V point.
- **Right 29's** stands about 17 V above ground. Tape it clear of the Pi's wires and of the timer chip.
- **Left 27's** carries 5 V, though it is on the black lead. Tape it clear of the Pi's wires too.

## Build it, in this order

**"Pack out" and "out of the wall" mean: pull the 24 V pack out of its plug adapter, and leave the adapter where it is.** The pack is out
for every step here but 2 and 9, which say when it goes in. The Pi's plug is out from step 2 to the end of step 11. **Nothing on this page is soldered.** The meter's tips don't
fit the breadboard's holes, so touch a bare leg of a part in that row, or push a pin-to-pin jumper into a free hole of
that row or rail. Never let a tip touch two rows at once. That is for readings with the pack out. With it in, the meter is
[clipped on first](#volts-with-the-24-v-in-clips-never-a-hand). **If a reading isn't what the table says:** pack out, look
for a loose leg or one in the wrong row, and read again. Still wrong: stop and ask. Don't go on.

1. **The Pi, by the session.** Nothing but the driver may tap GPIO8, and SPI does when it is on. With the service stopped:

   | Type | It must say |
   |---|---|
   | `tr -d '\0' < /proc/device-tree/soc/spi@7e204000/status; echo` | `disabled` |
   | `ls /dev/spidev*` | no such file |
   | `gpioinfo -c gpiochip0 8` | no consumer named |
   | `pinctrl get 8` | no `a` with a number |

   Any other answer stops the build. The first three are the check for SPI, and the third names any of the Pi's SPI buses that holds
   the pin. `pinctrl get 8` can't show that, because SPI's pin is a plain output on this Pi, so its `ip` or `op` proves nothing here.
   But an `a` with a number means that another part of the Pi has the pin. The `hi` or `lo` on the same line has a use of its own: it
   is [read before every 24 V](#before-the-24-v-goes-in-read-gpio8).
2. **The converter.** Do steps 1 and 2 of
   [the kit's stage 1](../bench-motor-kit.md#stage-1-the-supply-alone-with-todays-parts): the pack's plus by meter, then 5.0 V, checked by
   meter as well as its display, with the meter clipped on each time. It leaves the factory near 20 V, and the timer dies
   above 7. Pack out. Then take every wire out of its OUT screws, and take every wire of the motors' board off the Pi. Pin
   34's goes back in step 11, and the angle reader's after it. If the probes were already joined, pins 17 and 7 go back
   last, after check C2a, which borrows pin 17, by [the kit's Checks 1 and 2](../bench-motor-kit.md#joining-the-two-probes).
3. **Measure R3, R4 and R7 before they go in.** R3 and R4: 735 to 765 kΩ each. R7: 9.5 to 10.5 kΩ. One outside that
   isn't used. Read the letters on C3 and C6, and the print on D1 and D2.
4. **[Cut the links](#cut-the-links) first, while the board is empty,** and beep each one. Then
   **build the switch board** from the two tables, all but **the chip**, R14, R15 and R17. No wire leaves the board yet. Keep the
   middle of rows 5 to 12 clear, since the chip goes there in step 7. The five wires that cross it, or go round it, are jumper wires laid
   clear of that place: right 5 and right 10 to left red, left 8 to right 9, right 11 to left 7 and left 10 to right 17.
5. **The diodes, with the meter on its diode mark.** The chip isn't in yet, because it would hide D4 and D5. This is the
   only time a meter can see D2 the wrong way round, because R14 and R17 hide it later.

   | Red probe | Black probe | Must read | If it reads the other way |
   |---|---|---|---|
   | left 21 | left blue | nothing, or well over 1 V | about 0.7 V: D2 is backwards |
   | left blue | left 21 | 0.5 to 0.8 V | nothing, or well over 1 V: D2 is loose, or backwards |
   | left 21 | right 21 | 0.5 to 0.8 V | nothing: D1 is backwards |
   | left 6 | left red | 0.4 to 0.8 V | nothing: D4 is backwards |
   | right 7 | left red | 0.4 to 0.8 V | nothing: D5 is backwards |

6. **Put R14, R15 and R17 in, and read these.** The meter is on ohms, and the chip still isn't in.

   | Between | Must read | What it proves |
   |---|---|---|
   | left red and left blue | about 470 Ω, never a beep | no short |
   | left red (red probe) and left 6 | about 750 kΩ, once it settles | R3, half A's time |
   | left red (red probe) and right 7 | about 750 kΩ, once it settles | R4, half B's time |
   | left 15 and left 8 | about 2.2 kΩ | R1 |
   | right 9 and left blue | about 10 kΩ | R2, the jumper from left 8 to right 9, and C10 not shorted |
   | right 11 and left blue | about 47 kΩ | R16, and the jumper from right 11 to left 7 |
   | left 10 and left blue | about 10 kΩ | R6, and the jumper from left 10 to right 17. Nothing: one of them is loose |
   | left 17 and left blue | about 5 kΩ | R12 and R13. **10 kΩ means one is loose** |
   | left 21 and left blue | 100 to 120 Ω | R14 and R17. **205 to 235 Ω means one is loose** |
   | right 21 (red probe) and left 21 | about 47 kΩ | R11, and D1 not shorted |
   | right 22 (red probe) and right 26 | about 24 kΩ | R9 and R18. **47 kΩ means one is loose.** Both loose might hold the motors on |
   | right 22 (red probe) and right 18 | about 100 kΩ | R8 |

   Turn the dial to beep, and look at the two links that you cut with the most care. The red probe goes on the first row named:

   | Between | Must do | What it proves |
   |---|---|---|
   | right 23 and right 26 | beep | the 24 V link |
   | right 23 and right blue, then right 23 and right 21 | no beep, both times | the 24 V link isn't on ground or on the gate |
   | right 21 and right 29 | beep | the gate's link |
   | right 22 and right 29 | no beep | the gate's link isn't on Q3's base |

   **Now show that Q2 stays off when its jumper is loose.** Lift the jumper out of left 10 and turn the dial to ohms. Put the red probe on
   Q2's middle leg, in right 17, and the black one on its S leg, in right 16. **Right: about 10 kΩ, 9.5 to 10.5.** That is R6, holding Q2
   off by itself. **Wrong: no reading, which many meters show as 1 or OL.** Then R6 isn't in Q2's row, and a jumper that shakes loose could
   leave the motors on. Move R6 to right 17 and read again. **Put the jumper back in left 10,** and read the row for left 10 and left
   blue above once more: about 10 kΩ. Without that last reading, the jumper isn't proved.

7. **Now the chip.** Touch bare earthed metal first, such as a tap. Straighten its legs, set the notch towards row 1, and press
   it in. Look along both its sides: **all 16 legs must be in their holes**, none bent under. Then the meter on beep. Touch the
   metal of the leg, not the hole beside it.
   - Legs 5, 11, 13 and 16 beep to left red. Legs 1, 8 and 15 beep to left blue.
   - Leg 2 beeps to C3's leg in left 3, and leg 14 to C6's leg in right 3. Legs 4 and 12 both beep to R1's leg in left 8. Legs 3 and 10
     both beep to R16's leg in left 7. Leg 6 beeps to Q2's middle leg in right 17.
   - Lift the wire from right 5 to left red: leg 16 must still beep to left red. Put it back. Lift the one from right 5 to right 10: leg
     16 must still beep. Put it back.
   - Do the same for leg 1, with the links left 5 to left blue and left 5 to left 1, and for leg 8, with its two links from left 12 to left
     blue.
   - These must **not** beep: left red to left blue, left 5 to left 6, left 6 to left red, left 6 to left 7, left 7 to left 8, left 8 to
     left 9, left 9 to left 10, right 6 to right 7, right 7 to right 8, right 8 to right 9, right 9 to right 10, right 10 to right 11.
8. **Photograph the board** from above and from both sides. A second person compares the photos with the tables, the notch, the
   flat sides, the stripe on C1, the bands on the diodes, and that C10 says 102 and C2 says 104. C5's stripe is looked at in step 10.
9. **The sense, before it ever meets the Pi.** Join the converter's OUT+ to left red and its OUT− to left blue, one jumper each.
   Put one jumper from **left red to left 21**. No motor, no Q1 and no Pi wire is joined. Take the two readings
   [by clips](#volts-with-the-24-v-in-clips-never-a-hand), one after the other, with the pack out between them.
   - The LED lights both times. Left 27, the same 5 V as left 21, reads 4.8 V or more, and **left 17 reads 2.3 to 2.7 V**. Anything
     else: pack out, and check R12 and R13. A loose R13 would put the whole 5 V on the Pi.
   - Pack out. **Take the jumper from left red to left 21 away**, and the jumper from OUT− to left blue.
10. **Now join the wires that leave the board,** the ones in the table under *Off the breadboard*, but not the Pi's four and not
    R7's wire to right 26. Build the motors' board with C5. **Its stripe is on blue. Look, and let a second person look, before any power:**
    the wrong way round it can burst. Then Q1 with R10, J4 and R7 in their screws. Tug every wire, and each of Q1's three legs. Then read:

    | Between | Must read |
    |---|---|
    | Q1's G and S screws, red probe on G | about 24 kΩ. 47 kΩ means R10, R11 or a wire between the boards is loose |
    | Q1's D and S screws, red probe on D | no beep |
    | motors' red and blue, on ohms | 100 to 120 Ω, once it settles. 205 to 235 Ω means R14 or R17 is loose. A beep that stays means a short |
    | converter IN+ screw and R7's far screw | 9.5 to 10.5 kΩ |
    | converter IN+ screw and left red | no beep |
    | Q1's S screw and J4's second way | a beep that holds while you wiggle each of the two folded wires |

    Now join R7's wire to right 26. Read IN+ to right 26 again, red probe on right 26: 8.5 to 10.5 kΩ.
11. **The Pi's four wires last, and each proves its row before it meets the Pi.** The pack and the Pi's plug are both out.
    Push each wire into its place on the breadboards, and **leave its Pi end free**. In a wrong row, pin 22's or pin 24's wire can
    put 5 V straight on the Pi, and a ground wire can short the 5 V through it. For pin 22's wire in the switched 5 V, nothing
    before C5 would show it.

    Put the meter on ohms, the 20 kΩ range. Push a pin-to-pin jumper into the socket at the wire's Pi end, and touch the jumper's
    bare pin with one tip. Do one wire at a time:

    | The Pi end of the wire for | The other tip on | Must read | What a wrong row can read |
    |---|---|---|---|
    | pin 34 | the converter's OUT− screw | 0.00 to 0.05 kΩ | about 0.11 kΩ: the motors' red |
    | pin 25 | the converter's OUT− screw | 0.00 to 0.05 kΩ | 0.47 kΩ or less, but not 0: a row on the 5 V that is always on |
    | pin 24, first | R1's bare leg in **left 15**, the end that shares no row with C10 | 0.00 to 0.05 kΩ | about 2.2 kΩ: left 8, past R1. Anything else: another row |
    | pin 24, second | R1's other bare leg, in left 8 | 2.0 to 2.4 kΩ | 0: left 8 itself |
    | pin 22, first | R13's bare leg in **left 17**, the end that isn't in the blue rail | 0.00 to 0.05 kΩ | about 5 kΩ: left 21 or left 27, the switched 5 V. Anything else: another row |
    | pin 22, second | the converter's OUT− screw | 4.7 to 5.4 kΩ | **0.10 to 0.12 kΩ: the switched 5 V.** 0.47 or less: the 5 V that is always on |

    **Pins 24 and 22 must pass both their rows.** The first row of each is the one that proves the place. The second alone isn't
    enough: a row that holds only a leg of the chip, such as left 11, can read about 5 kΩ too, and left 11 carries 5 V as soon as the
    pack goes in.

    **Any other answer, or none: that wire doesn't go on the Pi.** Find its row again, move it, and read it again.

    Now take the jumpers out of the sockets, and hold the Pi with its header along the top edge and the SD card on the left.
    Counting from the right-hand end, pin 40 is the first in the edge row, so 34 is the fourth, 24 the ninth and 22 the tenth.
    Pin 25 is in the inner row, the eighth from the right, directly below 26.

    **Pin 34's wire goes on first, alone.** Then measure from **Pi pin 39**, the bare ground pin at the right-hand end of the inner
    row, to the converter's OUT− screw: 0.00 to 0.05 kΩ. Anything else: the wire isn't on a ground pin. Then 25, then 24, then 22.
    A second person looks at the photos of the finished whole.

    **If one of these four ever comes out of its place on a breadboard, by accident or for C6,** take both plugs out and its Pi
    end off, put it back, and read it again by the table before any power goes on.

    From now on left 17 reads **2.0 to 2.5 V** with the LED lit, not step 9's 2.3 to 2.7 V, because the Pi pulls that pin down a
    little. That is right, and the Pi still reads it as high. **It is measured in C5, in the last of its three starts,** by clips.
    Over 2.7 V: pack out, and check R13.

## What happens at power-up

The Pi goes on first. GPIO8 may float up inside the Pi, but the 10 kΩ at the chip holds it near half a volt, which the
chip reads as low. Then the 24 V goes on. The timer resets itself, its output is low, and both pull-downs hold Q1 off. The
LED stays dark, and stays so until the driver's first or second tap.

**A killed service can leave GPIO8 high.** A tap is a high and then a low, and a kill can land between the two. The code sets the
pin low as it lets the pins go, so an orderly stop leaves it low. Only a kill still leaves it high, or a program that ends while a
read hangs. The switch opens all the same, since a steady level is no tap. But if the 24 V then goes out and comes back, the timer
powers up with its input already high. Its maker says that it resets itself at power-up, and gives no word on an input that is high
by then. Two things answer that: the rule below keeps the pin low before the 24 V goes in, and check C2a tries what the timer does
if it isn't.

### Before the 24 V goes in, read GPIO8

This holds every time, whenever pin 24's wire is on the Pi and the Pi is on. With the service stopped, the session types
`pinctrl get 8`. **It must say `lo`.**

- **`hi`, or no answer:** the 24 V stays out. Restart the Pi, and read it again.
- **Still `hi`:** stop, and look for a loose R1 or R2, or pin 24's wire off its place. The Pi pulls that pin up inside, and only R2
  holds it down.
- **If the 24 V ever goes off and comes back by itself,** pull it, and read the pin before it goes in again.

In check C2 one reading before the first plug is enough, since no program runs between the others.

## The checks with power, in order

A person is at the 24 V plug from C1 on. **No motor is joined until C1 to C7 have passed, C2a and C6a among them.** C1 to C4 need no driver. C5 on waits for the
head's driver in the device service and its boundary review, and the taps come only from that driver. No script or `pinctrl set`
ever taps GPIO8. The driver, `HeadDriver`, is written and has run on pretend motors only. The device service can't pick it yet, and
no program reaches a real part yet. The code for the motors' pulse, the angle reader, the probes and the switch's two wires is written, and
has run only over fakes.

**At anything unexpected, pull the plug first.** That holds too for a converter display over 5.3 V, since nothing on this bench
stops a failing converter from passing the 24 V on.

| Check | Do | Pass |
|---|---|---|
| C1 | [Clip the meter](#volts-with-the-24-v-in-clips-never-a-hand) to the motors' rail. Pi on, 24 V on, no driver running | LED dark; motors' rail under 0.2 V; `pinctrl get 25` reads `lo` |
| C2 | Plug the 24 V out and in thirty times, filmed, by [the steps below](#the-24-v-out-and-in-thirty-times) | LED dark every time, without a blink, on the film too; the converter's display comes back every time. It counts only by the rule in C2a's row |
| C2a | The same thirty with the timer's input held high, as a kill can leave it, by [the steps below](#the-same-with-the-timers-input-held-high). **No motor joined, no service running** | the same, and the meter shows the input high from the first plug to the last. **C2 and C2a count only once C5 has passed on the same board, with nothing mended or changed since but C4's link and pin 24's wire,** since a board that can't light is dark too. If anything else was mended, do both again |
| C3 | Clip the meter to Q1's G to S. Pi on, 24 V on, no driver running | about 0 V |
| C4 | Pack out. Lift the link from left 9 to left red, so leg 5 is loose and can pick up hum. Pack in, and watch the LED for a minute. Pack out, put it back, and beep leg 5 to left red again | LED dark all the time, since half B holds half A off. It counts only once C5 has passed on the same board, as C2 does |
| C5 | The driver starts its taps. **Three starts, one for each reading:** the motors' rail, then Q1's G to S, then left 17. The clips are moved between them, with all power off | at each start the LED is on within 0.2 s; rail 4.8 V or more; G to S 10 to 13 V; left 17 at 2.0 to 2.5 V |
| C6 | The driver stops its taps. Once cold, once after an hour on, and once with each of the two ground wires lifted: pin 25's, then that one back and the one between the boards. Pack out while a wire is moved, and the Pi's plug too. **After each of the two wires is back and tugged, take pin 25's Pi end off and read its row of step 11 again,** 0.00 to 0.05 kΩ. That reading passes through both ground wires, so it proves both, but not pin 25's own place on the Pi. Each time, put that end back on pin 25, counted as in step 11, tug it and photograph it: pin 34's wire would hide a loose one from the meter. Only a start writes the note, so each reading is a new start of the service: cold, after an hour on, and one with each ground wire lifted | the start's note says **0.40 to 0.80 s**, no motor joined |
| C6a | **Before any motor is joined, and straight after C6's cold reading:** one start with R3 lifted, one with R4 lifted, and one with both back, by [the steps below](#each-half-of-the-timer-on-its-own) | each lifted one: 0.40 to 0.80 s, and no more than 0.05 s shorter than the cold one just before them. Both back: within 0.10 s of the cold one |
| C7 | Kill it and freeze it, three times each, timed by the session with `gpiomon` on the sense line alone, never on GPIO8. Then pull the Pi's plug three times, filmed | rail off in under 1.0 s each time. **After a kill or a freeze also no more than 0.10 s longer than this board's cold time in C6.** Longer: stop, something makes edges after the driver has died |
| C8 | Join the motors, signal wires straight on blue. Do C1 again. **The first start is then CR-1, [with the meter in](../bench-motor-kit.md#stage-2-the-motors-switch-proved-before-any-motor-turns), on its two 10 A leads.** After it, all power off, the meter's own leads back in, the red one in the volts socket. The two jumpers from J4's second way to the motors' red rail, which CR-1 took out, go back, and are tugged at the motors' red rail. Every wire in J4's second way is tugged, the folded one too, and Q1's S screw must beep to the motors' red rail. Then each signal wire gets its 1 kΩ on the way to blue, as N7.7.5's plan says before SW-2a, **and the meter goes back to DC volts with its red lead in the volts socket.** Then do C5 again **for the motors' rail alone**, C7 again, and C6 once, cold, with no wire lifted, in the order of N7.7.5's stage M. Watch both motors as the power arrives | the same, and the note's time is also no more than 0.05 s longer and 0.15 s shorter than this board's first cold time in C6. Neither motor twitches |
| C9 | In [the kit's stage 3](../bench-motor-kit.md#stage-3-the-ser0047s-on-the-device-service), **with C10 fitted** and nothing blocking a motor: kill the service just as a long turn begins, three times, then freeze it the same way, three times. A hand is too slow, so N7.7.5's plan gives a small watcher for it. Then pull the Pi's plug three times while both motors hold | rail off in under 1.0 s each time. **The motor finishes its turn first, and that is expected.** Neither motor moves when a freeze ends. After a kill or a pulled plug, the next start's own turn home is the only movement. If the kills' middle time is over 0.05 s longer than in C8, stop: noise is restarting the timer |

**One band holds for every start's note, 0.40 to 0.80 s, in a room of 10 to 40 °C.** The note says how long the switch took to open, and it
can read up to 0.05 s long.

| | The switch itself | What the note can say |
|---|---|---|
| Good board, motors joined | 0.41 to 0.69 s | 0.41 to 0.74 s |
| Good board, no motor | 0.41 to 0.73 s | 0.41 to 0.78 s |

Outside the band is a fail, even under 1.0 s, and it isn't tried again to get a better one. Stop, and ask. **No power at all** is what a
loose C3 or C6, or a loose jumper from right 11, looks like. **A loose R3 or R4 doesn't show in this note,** because the other half still
opens the switch in time. Check C6a finds it. So C6a is done again whenever the board was opened, moved or knocked. One loose part of a pair
can hide in the band too. Step 6 or step 10 finds it.

The pulled plug is timed by phone: film the plug and the LED together at 60 frames a second or more, and count the frames
from the plug leaving to the LED dark. The LED fades out near 2 V, so this can only read long.

### The 24 V out and in, thirty times

This is how checks C2 and C2a pull the plug. **Pulling it doesn't yet show that the timer lost its power,** because the pack and the
converter can carry this small load for a moment. The converter's display is the sign to go by. Nobody has measured how closely the
timer's 5 V follows it, so the slow ones wait 5 seconds more. Film the LED and the display together, at 60 frames a second or more.
The film matters, since a very short pulse lights the LED for only about a tenth of a second.

1. **Ten times slowly:** the 24 V out, wait until the display is dark and 5 seconds more, then in.
2. **Ten times quickly:** the 24 V out, and back in the moment the display goes dark.
3. **Ten times quicker still:** under a second out, whatever the display does. The 5 V may only dip here, and a dip is worth trying
   too, because the timer's maker doesn't say how far it must fall for the reset to work again.

Each time, wait for the display to come back before the next one. In the first two kinds it must have gone dark, and one where it
didn't is done again. If it doesn't come back, the 24 V never did, and that one doesn't count.

**Any light at a plug going in, or a light that stays on: pull the 24 V.** No motor is joined until the circuit is changed and
reviewed. Thirty dark ones don't prove that it can never happen, which is why the rule about GPIO8 stays.

**C2 and C2a are both done again** after a new pack, converter or timer chip, or a new C1, C2, C3, C6, D4, D5, R1, R2, R5 or R16, each
time with no motor joined.

**The same chip, taken out and put back, isn't a new one,** if check C5 had already passed on this board after both were done. What it does at
power-up hasn't changed, and step 7 and the next start find a leg that isn't in. If that check hadn't passed yet, do both again: the board may have
been dark only because a leg was loose. A chip that was dropped or had a leg bent counts as new. One that had power while it sat the wrong
way round is thrown away.

### The same, with the timer's input held high

This is check C2a. It comes after C2, with no motor joined and no service running. Pin 24's wire is moved to the Pi's own 3.3 V, so
the timer's input is high before the 24 V comes, just as a kill can leave it. **No command sets the pin high instead.** Decision
record 0004 lets only the driver's own completed passes tap this switch, and a typed high would be a tap. Moved this way, the
input never rises while the timer has power, so nothing taps it at all.

1. **All power off.** If the probes are joined, take pins 17 and 7 off the Pi and tape their ends.
2. Move the Pi end of pin 24's wire to **pin 17**. It is in the inner row, the twelfth from the right-hand end, held as in step 11. A
   second person counts.
3. [Clip the meter](#volts-with-the-24-v-in-clips-never-a-hand) to the timer's input, and put it in the film's picture.
4. The Pi on, then the 24 V in. **GPIO8 isn't read here:** its wire is off it, so it says `hi`. The LED stays dark, and the meter reads
   **2.5 to 2.9 V**. Near 0 V, the wire isn't on pin 17. Near 3.3 V, R2 is loose. Near 4 V, the wire is on a 5 V pin. Each of those:
   pull the 24 V, all power off, and look.
5. Do the thirty above. Whenever the 24 V is in, the meter is back at 2.5 to 2.9 V. With it out, the reading should fall,
   to about 1.1 V. That is a sum and no pass mark, so write down what it was.
6. After the last one, with the 24 V in, read the meter once more: 2.5 to 2.9 V. **If it isn't, the check hasn't been done.**
7. All power off, both jumpers out and counted. Pin 24's wire goes back to **pin 24**, the ninth from the right-hand end in the edge row,
   and a second person counts.
8. The Pi on, with the 24 V out. **`pinctrl get 8` must say `lo`.** With the wire anywhere else it says `hi`, because then only the Pi's
   own pull is left on the pin. So this shows that the wire is home.
9. If the probes were joined, all power off, and pins 17 and 7 go back by
   [the kit's Checks 1 and 2](../bench-motor-kit.md#joining-the-two-probes).

### Each half of the timer on its own

This is check C6a. It comes straight after check C6's cold reading. **No motor is joined.** Lifting a timing resistor is the very fault the
second half is there for: that half then never runs out, and the other one must open the switch by itself.

1. [End the run as every run ends](#ending-every-run), then take out the Pi's plug. Wait 10 s.
2. Touch bare earthed metal first. Lift R3's leg out of **left red**, and nothing else. Tape the leg, so that it touches nothing. Photograph
   which leg is out.
3. The Pi on, then the 24 V in, then start the service once. **It passes when the note says 0.40 to 0.80 s, and no more than 0.05 s
   shorter than the cold time.** Half B has then opened the switch alone.
4. Everything off as in step 1. Put R3's leg back into left red. Push a jumper into left red, and touch its pin and R3's leg: it must beep.
5. Touch bare earthed metal first. Lift R4's leg out of **right 10**, and nothing else. Tape it, photograph which leg is out, and do step 3
   again. Half A has then opened the switch alone, which also shows that R3 is really back.
6. Everything off as in step 1. Put R4's leg back into right 10. R4's leg must beep to left red.
7. **The next start's note must be within 0.10 s of the cold time.**

**If the switch stays on in step 3 or 5, pull the 24 V.** The half that should have opened it is broken: look at its resistor, its
capacitor and its links. That is `Failed`. No motor is joined until it is mended, and C6's cold reading and all of this have been done again.

## The first thing on a day with motors: two legs

Leg 8 is the timer chip's ground, and leg 16 its supply. Each has two links, but the leg itself touches the board in one place only. Without
that contact the chip can keep the motors on, and a start doesn't surely show it. So the meter looks, with all power off. No part is lifted and
no motor comes off. Do this **before the 24 V first goes in on every day with motors joined,** and again whenever the board was moved or
knocked.

1. The pack is out, and then the Pi's plug. Wait 10 s. The meter is on beep, with its own two tips. Touch bare earthed metal first.
2. **Leg 8,** the last one on the chip's left side, in left 12. One tip goes on C2's bare leg in the left blue rail. Touch the other lightly
   to the side of leg 8. It must beep.
3. **Leg 16,** the first one on the chip's right side, in right 5. One tip goes on C2's other leg, in the left red rail. Touch the other
   lightly to the side of leg 16. It must beep.

**Never press the leg.** One that beeps only when it is pressed is loose. **If either doesn't beep, the 24 V stays out.** With all power
off, press the chip home and do step 7's beeps. The board then counts as opened, so C6's cold reading and C6a are done again first, with no
motor joined.

This proves the two legs at that moment, and no longer. The other faults at the top of this page have a look of their own, at every run. The LED
is dark with the 24 V in and no service running. The start's note gives a time inside the band. And the LED goes dark within 1 second of "the
service is gone".

## Ending every run

1. The case's script stops the service, and the laptop says "stopping". The LED may stay lit for up to 10 seconds, because the
   driver is still ending its work.
2. The laptop says "the service is gone". **The LED must be dark within 1 second of that.** Dark sooner is fine.
3. Only then take the 24 V out of the wall.

**Pull the 24 V at once if the LED is still lit 10 seconds after "stopping", or 1 second after "the service is gone", or as soon
as the laptop says PULL THE PLUG.**

**With the 24 V in, only a case's script starts or stops the service.** If it ever has to be stopped by hand, pull the 24 V first.
Then nobody has to time the LED.

Once a motor's signal wire is on the Pi, [the kit's stage 3](../bench-motor-kit.md#stage-3-the-ser0047s-on-the-device-service) also
says how long the 24 V may stay in, and when both probes are read after the stop, after C9's pulled plugs too.

A switch that is stuck closed looks just like a good one while the driver taps, and this is the one moment that shows it.
**If the LED was still lit 1 second after "the service is gone",** nothing runs again until the switch is mended and C1 to C7 have
passed once more, C2a and C6a among them. **If "the service is gone" never came,** the program didn't end. Nothing runs again until the embedded engineer
has named the cause, and then the first case shows the switch opening again.

## What it doesn't do

It cuts the power when the driver stops. It doesn't see a jammed motor, a hot one, or a converter that fails and
passes the 24 V on. If Q1 fails shorted while the motors run, nothing shows it until the taps next stop. The same goes for every fault in
the list at [the top of this page](#the-motors-switch-on-the-bench). That is why a person stays at the plug, with nothing else to do.

---
[Docs index](../../../../docs/README.md) · Related: [the Eye's parts and their drivers](../../../../docs/projects/the-eyes-parts.md), [the bench motor kit](../bench-motor-kit.md), [the pins](../pins.md), [the order list](../order-list.md), [decision record 0004](../../../../docs/adr/0004-a-devices-limits-live-in-the-device.md)
