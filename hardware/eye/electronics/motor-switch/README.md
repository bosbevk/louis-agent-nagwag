# The motors' switch, on the bench

> **How-to.** Build the switch that cuts the motors' 5 V when the head's driver stops, and check it before a motor is
> joined: its parts, every hole they go in, the order to build it in, and the checks. **Elsewhere:** why it is this circuit
> is in [the pick](../records/decisions/n7.7-h1-switch.md); the rest of the bench is in
> [the bench motor kit](../bench-motor-kit.md).

![The motors' switch at a glance: the heartbeat, the timer, the gate, the switch and its read-back](diagrams/motor-switch-overview.svg)

> **Revision B, a draft.** The electronics reviewer found the circuit of revision A sound, and its parts may be bought on
> Louis's word. **Don't build it or power it until he has passed this revision.** Nothing here has been built or measured.

The head's driver taps GPIO8 at the end of every pass of its loop. Each tap restarts a timer. While the timer runs, the
motors have power. When the taps stop, because the program died, hung or lost its Pi, the timer runs out in about half a
second and the motors go dead. Nothing in the Pi has to work for that to happen.

[The full drawing](schematic.pdf) comes from `motor-switch.kicad_sch`.

**You need** the parts below, a multimeter, a small screwdriver, a box of short breadboard links, jumper wires, heat-shrink
and tape. **Without a multimeter, don't start.**

## The parts

| Name | Part | How to know it |
|---|---|---|
| U1 | 74HCT4538E, the timer | 16 legs, a notch at the pin 1 end |
| Q1 | IRFZ44, the switch | three legs and a metal tab. Print towards you: G, D, S |
| Q2 | 2N7000 | small, black. **Flat side towards you: S, G, D** |
| Q3 | BC327-40 | the same shape. **Flat side towards you: C, B, E** |
| R1 | 2.2 kΩ | |
| R2, R6, R7, R12, R13 | 10 kΩ, five | Louis has them |
| R3, R4 | 750 kΩ 1% | the two that set the time |
| R5, R15 | 470 Ω | |
| R8, R10, R11 | 100 kΩ | |
| R9 | 47 kΩ | |
| R14 | 220 Ω | |
| C1 | 100 µF | the stripe is the minus leg |
| C2 | 100 nF | |
| C3, C6 | 1 µF film | read the letter after the value: J is 5%, K is 10%, M is 20% |
| C4 | 470 nF film | |
| C5 | 470 µF 16 V | on the motors' board, stripe on blue |
| D1 | 12 V zener, BZX83C12 | **looks the same as D2. Read the print** |
| D2 | 5.6 V zener, BZX79C5V6 | |
| D3 | red LED | the longer leg is the plus |
| D4 | 1N4007 | |
| J4 | three-way screw terminal | spreads the switched 5 V, so no screw holds more than three things |

R2, R6, R7, R12 and R13 can be ordinary 5% parts: at 5% the sense pin sees 2.4 to 2.6 V, which still reads high. By their
bands they are brown, black, orange on a four-band one, or brown, black, black, red on a five-band one. R3 and R4 must be 1%,
since the time rests on them. **If a film capacitor says M, stop and ask:** the time marks on this page are for J and K.

Two more three-way screw terminals hold Q1 and R7.

## Which hole each leg goes in

The switch has a small breadboard of its own, 30 rows. "Left 8" means any free hole of row 8 on the left half, a to e,
since those five are joined. "Right 8" is f to j. The chip sits over the middle with **pin 1 in e5 and pin 16 in f5**, its
notch towards row 1.

The left red rail is the converter's 5 V, always on. Both blue rails are ground, joined by one wire. **The right red rail
stays empty, with tape over it.**

| Part | From | To |
|---|---|---|
| R1 2.2 kΩ | left 15 | left 8 |
| R2 10 kΩ | left 8 | left blue |
| R3 750 kΩ | left 6 | left red |
| R4 750 kΩ | left 6 | left red |
| C3 1 µF | left 3 | left 1 |
| C6 1 µF | right 3 | right 1 |
| D4 1N4007 | band end, right 5 | right 3 |
| R5 470 Ω | right 5 | right blue |
| C1 100 µF | plus, left red | stripe, left blue |
| C2 100 nF | left red, beside row 5 | left blue |
| R6 10 kΩ | left 10 | left blue |
| Q2 2N7000 | S right 16, G right 17, D right 18 | |
| R8 100 kΩ | right 18 | right 22 |
| Q3 BC327-40 | C right 21, B right 22, E right 23 | |
| R9 47 kΩ | right 22 | right 26 |
| C4 470 nF | right 29 | right 27 |
| R11 100 kΩ | right 29 | right blue |
| D1 12 V zener | band end, right 21 | left 21 |
| D2 5.6 V zener | band end, left 21 | left 25 |
| R12 10 kΩ | left 21 | left 17 |
| R13 10 kΩ | left 17 | left blue |
| R14 220 Ω, **in step 7** | left 27 | left blue |
| R15 470 Ω, **in step 7** | left 27 | left 23 |
| D3 LED | long leg, left 23 | short leg, left 24 |

**The short links on the board, 25 of them.** Use stiff ready-bent links, so nothing loops up to be snagged. Where none is
long enough, a jumper wire does.

| From | To |
|---|---|
| left 6 | left 3 |
| left 3 | right 3 |
| left 7, left 9, right 5, right 10 | left red, one link each |
| left 9 | left 7 |
| right 5 | right 10 |
| left 1, left 5, left 12, left 24, left 25 | left blue, one link each |
| left 5 | left 1 |
| right 1, right 6, right 8, right 9, right 16, right 27 | right blue, one link each |
| left 10 | right 17 |
| right 21 | right 29 |
| right 23 | right 26 |
| left 21 | left 27 |
| left blue | right blue |

Left 11, right 7, right 11 and right 12 hold a chip leg and nothing else. **The links left 9 to left 7, right 5 to right 10
and left 5 to left 1 look like extras, and they aren't.** Each gives a chip leg a second way to its supply or ground. If
left 9 came loose on its own, that leg could pick up hum from the mains and hold the motors on with the driver dead.

## Off the breadboard

**Q1 lives in a three-way screw terminal**, not in the breadboard, because it carries the motors' current and its gate
must never hang loose. Spread its legs gently to fit. R10 goes in the same two screws as G and S. The metal tab is
joined to D, so nothing may touch it.

**R7 goes straight into the converter's IN+ screw**, beside the wire from the pack. Its other leg goes in the first way
of a second screw terminal. Slip heat-shrink over R7 and its bare leg. This is what keeps the 24 V off the breadboard.

**J4 is the third screw terminal.** Its first two ways carry the switched 5 V from Q1. Its third stays empty.

| From | To | Wire |
|---|---|---|
| converter OUT+ | Q1's D screw | two jumpers side by side |
| converter OUT+ | switch board, left red | one jumper |
| converter OUT− | motors' board, blue | two jumpers side by side |
| motors' board, blue | switch board, left blue | one jumper |
| Q1's S screw | J4, first way | one stiff link |
| J4, first way | J4, second way | one stiff link |
| J4, second way | motors' board, red | two jumpers side by side |
| J4, first way | switch board, left 21 | one jumper |
| Q1's G screw | switch board, right 21 | one jumper |
| R7's screw terminal | switch board, right 26 | one jumper, marked "24 V through R7" |
| Pi pin 34, ground | motors' board, blue | pin to socket |
| Pi pin 25, ground | switch board, right blue | pin to socket, beside the next one |
| Pi pin 24, GPIO8 | switch board, left 15 | pin to socket, 20 cm or less |
| Pi pin 22, GPIO25 | switch board, left 17 | pin to socket |

These three pictures show the same wires, each on a line of its own. Where a screw or a rail is named twice, it is the
same one.

![The power wires, each on its own line: OUT plus to Q1's D, OUT plus to the switch board's left red, IN plus through R7 to right 26, and OUT minus to the motors' blue rail](diagrams/motor-switch-power-wires.svg)

![The switched 5 V and the gate, each on its own line: Q1's S to J4's first way, on to its second way and the motors' red rail, J4's first way to left 21, and right 21 to Q1's G](diagrams/motor-switch-switched-wires.svg)

![The Pi's four wires, each on its own line: pin 34 to the motors' blue rail, pin 25 to right blue, pin 24 to left 15 and pin 22 to left 17](diagrams/motor-switch-pi-wires.svg)

Tug every wire in a screw. One that moves goes in again. The motors' red rail is fed only through Q1. Take away any wire
from the converter straight to it.

## Build it, in this order

**"Pack out" means the 24 V pack is out of the wall.** It is out for every step here but step 9.

1. **The Pi, by the session.** Nothing but the driver may tap GPIO8, and SPI does when it is on. With the service stopped:

   | Type | It must say |
   |---|---|
   | `tr -d '\0' < /proc/device-tree/soc/spi@7e204000/status; echo` | `disabled` |
   | `ls /dev/spidev*` | no such file |
   | `gpioinfo -c gpiochip0 8` | no consumer named |

   Any other answer stops the build. `pinctrl get 8` isn't the check: on this Pi, SPI's pin shows as a plain output there.
2. **The converter.** Do steps 1 and 2 of [the kit's stage 1](../bench-motor-kit.md#stage-1-the-supply-alone-with-todays-parts):
   the pack's plus by meter, then 5.0 V, checked by meter as well as its display. It leaves the factory near 20 V, and the timer
   dies above 7. Pack out. Then take every wire out of its OUT screws.
3. **Measure R3, R4 and R7 before they go in.** R3 and R4: 742 to 758 kΩ each. R7: 9.5 to 10.5 kΩ. Read the letters on C3
   and C6, and the print on D1 and D2.
4. **Build the switch board** from the two tables, all but R14 and R15. No wire leaves the board yet. Straighten the chip's
   legs first. Then look along both its sides: **all 16 legs must be in their holes**, none bent under.
5. **The diodes, with the meter on its diode mark.** This is the only time a meter can see D2 the wrong way round, because R14
   hides it later.

   | Red probe | Black probe | Must read | If it reads the other way |
   |---|---|---|---|
   | left 21 | left blue | nothing, or well over 1 V | about 0.7 V: D2 is backwards |
   | left 21 | right 21 | 0.5 to 0.8 V | nothing: D1 is backwards |
   | left 6 | left red | 0.4 to 0.8 V | nothing: D4 is backwards |

6. **The timer's own legs, on beep.** Touch the metal of the leg, not the hole beside it. Legs 3, 5, 11 and 16 beep to left red.
   Legs 1, 8, 12, 13 and 15 beep to left blue. Then lift the link from left 9 to left red: leg 5 must still beep. Put it back.
7. **Put R14 and R15 in, and read these.** The meter is on ohms. The chip can pull a reading a little low. If one looks wrong,
   swap the two probes and read again before you take anything apart.

   | Between | Must read | What it proves |
   |---|---|---|
   | left red and left blue | about 470 Ω, never a beep | no short |
   | left red (red probe) and left 6 | about 375 kΩ, once it settles | both timing resistors. **Over 500 kΩ means one is loose** |
   | left 15 and left 8 | about 2.2 kΩ | R1 |
   | left 8 and left blue | about 10 kΩ | R2 |
   | left 10 and left blue | about 10 kΩ | R6 |
   | left 17 and left blue | about 5 kΩ | R12 and R13. **10 kΩ means one is loose** |
   | left 21 and left blue | 205 to 235 Ω | R14 |
   | right 21 (red probe) and left 21 | about 100 kΩ | R11, and D1 not shorted |

8. **Photograph the board** from above and from both sides. A second person compares the photos with the tables, the notch, the
   flat sides, the stripe on C1 and the bands on the diodes. C5's stripe is looked at in step 10.
9. **The sense, before it ever meets the Pi.** Join the converter's OUT+ to left red and its OUT− to left blue, one jumper each.
   Put one jumper from **left red to left 21**. No motor, no Q1 and no Pi wire is joined. Put the pack in the wall.
   - The LED lights, left 21 reads 4.8 V or more, and **left 17 reads 2.4 to 2.6 V**. Over 2.6 V, stop: a loose R13 would put
     the whole 5 V on the Pi.
   - Pack out. **Take the jumper from left red to left 21 away**, and the jumper from OUT− to left blue.
10. **Everything off the board, but not the Pi's wires and not R7's wire to right 26.** Build the motors' board with C5, then
    Q1 with R10, J4 and R7 in their screws. Tug every wire. Then read:

    | Between | Must read |
    |---|---|
    | Q1's G and S screws, red probe on G | about 50 kΩ. 100 kΩ means R10 or R11 is loose |
    | Q1's D and S screws, red probe on D | no beep |
    | motors' red and blue | no beep |
    | converter IN+ screw and R7's far screw | 9.5 to 10.5 kΩ |
    | converter IN+ screw and left red | no beep |

    Now join R7's wire to right 26. Read IN+ to right 26 again: 9 to 10.5 kΩ.
11. **The Pi's wires last**, with the Pi's plug out too: pin 34, then 25, then 24, then 22. A second person looks at the photos
    of the finished whole.

## What happens at power-up

The Pi goes on first. GPIO8 may float up inside the Pi, but the 10 kΩ at the chip holds it near half a volt, which the
chip reads as low. Then the 24 V goes on. The timer resets itself, its output is low, and both pull-downs hold Q1 off. The
LED stays dark, and stays so until the driver's first tap.

## The checks with power, in order

A person is at the 24 V plug from C1 on. **No motor is joined until C7 passes.** C1 to C4 need no driver. C5 on waits for the
head's driver and its boundary review, and the taps come only from that driver. No script or `pinctrl set` ever taps GPIO8.

**At anything unexpected, pull the plug first.** That holds too for a converter display over 5.3 V, since nothing on this bench
stops a failing converter from passing the 24 V on.

| Check | Do | Pass |
|---|---|---|
| C1 | Pi on, 24 V on, no driver running | LED dark; motors' rail under 0.2 V; `pinctrl get 25` reads `lo` |
| C2 | Plug the 24 V out and in ten times slowly, then ten times quickly, under a second out | LED dark every time, without a blink |
| C3 | Measure Q1's G to S with it off | about 0 V |
| C4 | Pack out. Lift both links of left 9, to left red and to left 7. Pack in, and watch the LED for a minute. Pack out, and put both back | no pass mark. Write down what the LED did: it shows whether a loose leg 5 really picks up hum |
| C5 | The driver starts its taps | LED on within 0.2 s; rail 4.8 V or more; G to S 11 to 13 V |
| C6 | The driver stops its taps. Once cold, once after an hour on, and once with each of the two ground wires lifted: pin 25's, then that one back and the one between the boards. Pack out while a wire is moved | the start's note says **0.45 to 0.85 s**, no motor joined |
| C7 | Kill it, freeze it, and pull the Pi's plug, three times each | rail off in under 1.0 s each time |
| C8 | Join the motors, signal wires on blue. Do C1, C5, C6 and C7 again. Watch both motors as the power arrives | the same, but the note now says **0.40 to 0.80 s**. Neither motor twitches |
| C9 | In [the kit's stage 3](../bench-motor-kit.md#stage-3-the-ser0047s-on-the-device-service): do C7 again while a motor turns freely | the same. The motor stops, and doesn't move when the power is back |

**The two bands are for the start's note, in a room of 10 to 40 °C.** The note says how long the switch took to open, and it can
read up to 0.05 s long.

| | The switch itself | What the note can say | The band |
|---|---|---|---|
| Good board, motors joined | 0.43 to 0.71 s | 0.43 to 0.76 s | **0.40 to 0.80 s** |
| Good board, no motor | 0.45 to 0.80 s | 0.45 to 0.85 s | **0.45 to 0.85 s** |

Longer than the band: stop, and look for a loose timing resistor, R3 or R4. That takes 0.82 s or more with the motors joined.
Shorter: stop, and look for a loose timing capacitor, C3 or C6, which gives 0.23 to 0.43 s. Outside the band is a fail, even
under 1.0 s, and it isn't tried again to get a better one.

The pulled plug is timed by phone: film the plug and the LED together at 60 frames a second or more, and count the frames
from the plug leaving to the LED dark. The LED fades out near 2 V, so this can only read long.

## Ending every run

1. Stop the service.
2. **Watch the LED go dark within 1 s.**
3. Only then take the 24 V out of the wall.

A switch that is stuck closed looks just like a good one while the driver taps, and this is the one moment that shows it. If the
LED stays lit, pull the 24 V at once. Nothing runs again until the switch is mended and C1 to C7 have passed once more.

## What it doesn't do

It cuts the power when the driver stops. It doesn't see a jammed motor, a hot one, or a converter that fails and
passes the 24 V on. If Q1 fails shorted while the motors run, nothing shows it until the taps next stop. That is why a
person stays at the plug, with nothing else to do.

---
[Docs index](../../../../docs/README.md) · Related: [the bench motor kit](../bench-motor-kit.md), [the pins](../pins.md), [the order list](../order-list.md), [decision record 0004](../../../../docs/adr/0004-a-devices-limits-live-in-the-device.md)
