# Connect the motion sensor and the radar on the bench

> **How-to.** It joins the radar's one missing wire, TX, to the bench Pi, and checks the PIR's and radar's other wires on
> the way, without risking the Pi. **Elsewhere:** why each wire goes where it does is in
> [the pick](records/decisions/n7.5.2-e1.md) and [its review](records/reviews/n7.5.2-e1-review.md); every pin is in
> [the pins](pins.md).

![Connecting the PIR and the radar at a glance: both OUT wires off, the power wires checked and then the software, TX's wires with the plug out, a meter check, then the signal wires joined with TX last](diagrams/connect-the-pir-and-radar-overview.svg)

A Pi's pins work at 3.3 V, and 5 V can kill one. Nobody has measured the three signal wires: the PIR's OUT, the radar's
OUT and the radar's TX. So the two OUT wires come off the Pi first. With a meter, all three are measured before they touch it.
The radar's two power wires are checked even earlier, before the Pi gets its plug: a radar wired back to front would have
5 V on its TX, and its own pins work at 3.3 V.

This is for the Pi Zero 2 WH and the LD2410C radar. Keep the other radar, the LD2450, and both motors off the bench.

**You need** one 1 kΩ resistor, tape, a phone for photos, and a multimeter if there is one. The two 1 kΩ already in the
PIR's and radar's OUT wires stay where they are. The jumper wires are:

- two **pin-to-socket** wires, a pin at one end and a socket at the other: one for the radar's TX, one for the Pi's pin 10;
- seven **pin-to-pin** wires: five to touch the meter to, and two to park the OUT wires with.

**"Off" on this page means the Pi's power plug is out**, and the USB devices and HDMI cable are off too. After a shutdown
with the plug still in, both sensors still have 5 V and the Pi's light is dark, so a dark light doesn't mean off.

**"Stop" means:** pull the plug at once if anything is warm, smells or reads a wrong voltage. Otherwise shut down first, then
pull it. Leave every wire where it is, photograph it and ask. Don't go on until you have an answer.

**A "joint"** is the solder joint beside the printed name on the radar's flat antenna side.

## Before you start: the PIR's screws, jumper and dials

**Metal near the two mounting holes.** This comes from photos of one new HC-SR501, good to about 0.4 mm either way, and
nothing was measured. On the back, at one hole, the regulator's metal tab is about 0.6 mm from a screw head 3.2 mm
across, and it probably carries the 5 V less a diode's drop. At the other hole a head may lie on a track from the chip.
On the front, a pale frame is probably ground (about 80 per cent sure), and the holes seem to cut into it. So a bare
metal head may be 3.3 mm across at most, and no ordinary washer goes on this board. With metal screws in it, don't
power it until a strip of paper slides under or past both heads. Do that check with the plug out.

**The jumper and the dials.** This is about 90 per cent sure, from photos. The jumper on **L** gives one pulse for each
movement. The time dial is the one nearest the three-legged regulator, and turned fully anticlockwise it gives the
shortest pulse. A [reseller's sheet](records/datasheets.md#the-motion-sensor-and-the-radars) shows and says the same of
the board it pictures. Turn a dial only with the plug out.

**To try them,** once the PIR has power, wait a minute for it to warm up, then keep moving in front of it for 30 s while
its OUT is watched (the meter as in step 14, or pin 16 read on the Pi once it is joined). OUT should go high for a
short while, drop low, and go high again. The sheet gives 5 s as the shortest high, but the Eye's first HC-SR501, not
the new board in the photos, had its highs [timed at 0.7 to 2.2 s](../bench/2026-12-24-pir-highs-and-lows/README.md),
with its dials' positions not recorded. A meter can miss a high that short. A high of more than 10 s means a dial or the
jumper isn't as wanted.

## A. Check the power wires, then the software, with both OUT wires off the Pi

Steps 1 to 5 are Louis's, all with the plug out. The Pi gets its plug only in step 6.

1. Take the two OUT wires off the Pi and park them.
   - Rows 3, 7, 25 and 31 of the breadboard must be empty. Everything on this page goes on the same side of the breadboard's
     middle gap as the wires already in rows 12 and 17. The two sides of a row aren't joined.
   - Take the PIR's OUT wire off Pi pin 16 and the radar's OUT wire off pin 18. They look alike, so put tape on each and
     write "PIR 16" and "RADAR 18". They stay off until step 16.
   - Park the **PIR's in row 3** and the **radar's in row 7**. If a wire ends in a socket, push a pin-to-pin wire into the
     socket and the wire's other end into the row.
   - If a wire is on the radar's TX or RX, or on Pi pin 8 or 10, take it off.
2. Hold the Pi with its header along the top edge and the SD card on the left. The pins you need are near that left end:

   | | | | | | | | | | |
   |---|---|---|---|---|---|---|---|---|---|
   | **Edge row** | **2** | 4 | 6 | 8, empty | **10** | 12 | 14 | **16** | **18** |
   | **Inner row** | 1 | 3 | 5 | 7 | **9** | 11 | 13 | 15 | 17 |

3. Look at the PIR. Its little yellow cap must sit on **L**. If it sits on H, lift it off and push it on over L. If there is
   no cap to move, stop here. Look at the radar too: if it has no pins soldered in, stop here.
4. **Check the power wires, before the first power.** These should be there now:

   | From | Goes to |
   |---|---|
   | Pi pin 2, 5 V | breadboard row 12, then PIR VCC and radar VCC |
   | Pi pin 9, ground | breadboard row 17, then PIR GND and radar GND |
   | Pi pins 8, 10, 16 and 18 | nothing |

   Rows 11, 13, 16 and 18 are empty, and rows 12 and 17 hold three wires each. The meter's tips don't fit the breadboard's
   holes, so push one pin-to-pin wire into row 12 and one into row 17. Set the meter to beep and touch these:

   | Touch | It must |
   |---|---|
   | row 12's wire and the radar's VCC joint | beep |
   | row 17's wire and the radar's GND joint | beep |
   | row 12's wire and Pi pin 4, the bare pin beside pin 2 | beep |
   | row 17's wire and Pi pin 6, the third on the edge row | beep |
   | row 12's wire and row 17's wire | not beep steadily. One short chirp is fine |

   If one differs, stop. Take both wires out again, so that rows 12 and 17 are back to three wires each.

   *With no meter:* photograph the radar from **both** sides with its wires on, rows 12 and 17, and the Pi's pins. Somebody
   else finds VCC and GND by the names on the antenna side. On the pins' side the order is reversed, and the words VIN and GND
   there belong to test pads, not to the pins. They follow both wires from the radar to rows 12 and 17, and on to Pi pins 2
   and 9. If any part of a wire can't be followed, stop. The Pi gets no plug until they have said yes.
5. Check the two OUT wires are still parked, the PIR's in row 3 and the radar's in row 7, each through its own 1 kΩ. With a
   meter, still with the plug out: push a pin-to-pin wire into row 3 and one into row 7, and turn the dial to Ω. Row 3's wire
   and the solder joint of the PIR's middle pin read 900 to 1100 Ω. Row 7's wire and the radar's OUT joint read the same. Take
   both wires out again.
6. **The session:** power the Pi, with the supply in the socket marked PWR IN. Write down its model,
   `tr -d '\0' < /proc/device-tree/model`, and what the supply's label says it gives. The Zero 2 WH can't detect a weak
   supply, so a clean `vcgencmd get_throttled` proves nothing.
7. **The session:** set the radar's port, then reboot.
   - In `/boot/firmware/config.txt`, under `[all]`, add `enable_uart=1`. No other line is needed.
   - In `/boot/firmware/cmdline.txt`, remove `console=serial0,115200` and its space. Leave the rest on its one line.
8. **The session:** check it. Every one must hold before TX is wired.

   | Type | It must say |
   |---|---|
   | `readlink -f /dev/serial0` | `/dev/ttyS0` |
   | `grep -c 'console=\(serial0\|ttyS0\)' /proc/cmdline` | `0` |
   | `systemctl is-active serial-getty@ttyS0` | anything but `active` |
   | `vcgencmd measure_clock core` | about `250000000` |
   | `sudo pinctrl get 14,15` | `TXD1` and `RXD1` |
   | `sudo pinctrl get 15` | `hi`, and `pu` if it prints the pull. This chip may print `--` there |

   If pin 15 reads `lo` with nothing on it, stop and ask the embedded engineer.
9. Shut down. When the green light has stopped, **pull the plug**.

## B. TX's wires, with the plug out

These two pictures show how it all ends up. Each line is one wire's own path, and no two paths join. The wires to pins 16,
18 and 10 go on only in part D.

![The PIR's three wires, each on its own line: Pi pin 2 to row 12 to VCC, pin 9 to row 17 to GND, and pin 16 through 1 kilohm to OUT](diagrams/connect-the-pir-and-radar-pir-wiring.svg)

![The radar's four wires, each on its own line: Pi pin 2 to row 12 to VCC, pin 9 to row 17 to GND, pin 18 through 1 kilohm to OUT, and pin 10 to row 31, 1 kilohm, row 25 and TX](diagrams/connect-the-pir-and-radar-radar-wiring.svg)

10. Check the new resistor is 1 kΩ. A meter says 950 to 1050 Ω. By its bands it is **brown, black, red** on a four-band
    one, or **brown, black, black, brown** on a five-band one.
11. Find the radar's **TX**. Turn the radar to its flat antenna side, the side with two gold squares. The five names are
    printed there, beside the five solder joints. They run TX, RX, OUT, GND, VCC, so TX is the end pin **furthest from VCC**.
    Seen from the pins' side the order is the other way round. **Ignore the words VIN, DM, DP and GND on the pins' side.** They
    belong to four small test pads, and VIN sits next to the TX end. Don't go by wire colour either: the maker's own picture
    draws TX red and VCC black.
12. Run a pin-to-socket wire from TX, its socket on the radar, to row 25. Put the 1 kΩ from row 25 to row 31. **Nothing
    goes from row 31 to the Pi yet.** The radar's RX stays empty, and so does Pi pin 8.

    *If your breadboard stops at row 30,* use row 30 wherever this page says 31.

    *Without a spare 1 kΩ:* the two 330 Ω do instead, one from row 25 to row 28 and one from row 28 to row 31. Check each
    one first: 313 to 347 Ω on a meter, or orange, orange, brown on a four-band one, or orange, orange, black, black on a
    five-band one. Their bare legs must not touch each other except in row 28. They stay in for as long as TX is joined.
13. Photograph the radar's both sides, the breadboard and the header. Somebody else compares them with this page.

## C. Measure

14. The meter's tips don't fit the breadboard's holes, so give them something to touch.
    - With the plug still out, push one end of a pin-to-pin wire into each of rows 3, 7, 12, 17 and 25, the breadboard end
      first. Tape each wire's plastic to the table, with its metal tip bare and **at least 3 cm from the next one**. Write the
      row number on each piece of tape. **Row 12's tip will carry 5 V,** so put it at the far end, away from row 17's.
    - Black probe in COM, red in the socket marked V. **Never the socket marked A or 10 A, and never an A or mA place on the
      dial:** that shorts the Pi's 5 V through the meter. Dial on **20 V DC**. Check both leads and the dial once more.
    - Plug the Pi in and wait a minute, so the PIR settles.
    - Hold the black probe on row 17's wire. Touch the red probe to one other wire at a time. A high from the PIR can
      be as short as 0.7 s, and the meter can miss it. So put the red probe on row 3's tip first, then have somebody else
      keep moving in front of the PIR while you hold it there and watch the screen. Try up to five times, lifting the probe
      and waiting ten seconds in between, before you count row 3 as not high.

    | Red probe on the wire from | It must read |
    |---|---|
    | row 12, the 5 V | 4.75 to 5.4 V |
    | row 25, the radar's TX | 3.0 to 3.6 V |
    | row 3, the PIR's OUT, while somebody moves in front of it | 3.0 to 3.6 V |
    | row 7, the radar's OUT, with you near it | 3.0 to 3.6 V |

    Write the four numbers down.

15. **When to stop.** Row 12 is meant to read about 5 V. The other three never are.

    | You read | Do this |
    |---|---|
    | row 3, 7 or 25 **over 3.6 V** | **pull the plug and stop.** That wire never meets the Pi |
    | row 12 outside 4.75 to 5.4 V | pull the plug and stop |
    | row 25, TX, under 3.0 V | pull the plug and stop: it is probably on the wrong radar pin |
    | row 3 or 7 under 3.0 V | it may just see nobody, or on row 3 the meter may have missed a short high, so move or step closer and read again, row 3 up to five times as in step 14. If it stays under 3.0 V, pull the plug and stop |

**With no meter,** skip this part and check the photos twice. Step 16 waits until somebody else has compared the photos
and Louis has said yes to going on without a meter. That yes is for this bench only, and it is written down as "TX and both
OUT levels not measured".

## D. Join them

16. Shut down and **pull the plug**. Take the five test wires out. If you parked an OUT wire with a pin-to-pin wire, pull that
    out of its socket too. All five test wires must lie on the table, since row 12's would be a loose 5 V tip. Rows 12 and 17
    are back to three wires each. Then move the PIR's OUT wire, marked "PIR 16", from row 3 to Pi **pin 16**, and the radar's,
    marked "RADAR 18", from row 7 to **pin 18**. Rows 3 and 7 are now empty.
17. Last of all, run a pin-to-socket wire from row 31 to **pin 10**, its socket on the Pi. Pin 8 stays empty. Row 31 holds only
    the resistor's leg and this wire. Row 25 holds only the radar's TX wire and the resistor's other leg.
18. Plug in. Pull the plug at once if anything is warm or smells, or the Pi doesn't start.

**If you move any wire after step 5,** other than as a step tells you to, whether at a sensor, in the breadboard or on Pi pin
2 or 9: plug out, and take the wires off pins 10, 16 and 18. Take the row 31 wire out of the breadboard too. Park the two OUT
wires as in step 1. Do steps 4 and 5 again, then go on from step 11. Nothing goes back on the Pi until it has been measured
again. The one exception is a wire's **breadboard end** that step 19 or 21 lifts, one at a time, and puts back in the same
row. A wire that came off a sensor's own pin is always measured again.

## E. The checks, by the session

19. With the service stopped, set the pull on 23 and 24 and read them. Read only the `hi` or `lo`.

    | Pin set to | Its wire | Reads |
    |---|---|---|
    | `ip pu` | on, nobody near | `lo` |
    | `ip pu` | off | `hi` |
    | `ip pd` | off | `lo` |

    Everybody leaves the room for the first row, because the radar sees whoever sits at the bench. Pull the plug each time a
    wire is moved, and lift it as step 21 says. Leave both pins on `ip pu`. **Never use `pinctrl set` on 14 or 15**, and
    never set any of these pins as an output.

    Keep anything that moves by itself away from the radar, such as a 3D printer or a fan: the radar can take it for a
    person.
20. Wait out the settling time the plan gives, then start the service. Good frames from the radar prove TX is right.
21. For the plan's cases that lift TX or an OUT, pull the plug first. Lift the wire's **breadboard end** at the
    **sensor's side** of its resistor, and park it in row 3 or row 7, never beside row 12 or 17. Lift one wire at a time. Before
    the plug goes in again, check that it is back in the row it came from and that rows 3 and 7 are empty. If the only end you
    can lift is on the sensor's own pin, the rule under step 18 holds: measure it again.

## What is still not proved

A meter misses a spike of a few millionths of a second, and the oscilloscope check in
[the wiring review](wiring-and-electrical-review.md#pir-and-radar-pin-plan) isn't done. The 1 kΩ holds a fault to about
1.2 mA if TX were at 5 V, and to 3.3 mA if TX landed on pin 8. Raspberry Pi publishes no limit for the first, so it is small, not
proved harmless.

---
[Docs index](../../../docs/README.md) · Related: [the Eye's parts and their drivers](../../../docs/projects/the-eyes-parts.md), [the pins](pins.md), [the wiring and electrical review](wiring-and-electrical-review.md), [the bench motor kit](bench-motor-kit.md), [the guides](../guides/README.md)
