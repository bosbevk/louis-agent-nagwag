# The Eye without infrared: the mechanical proposal

A proposal from the mechanical engineer, 21 December 2026, on Opus 5.5 at high, for model draft 0.5. Nothing is printed, cut, bought or measured. Every fit here is a check in the drawing, not a real one.

## The design in short

A closed box, 150 wide, 120 high and 92 deep, hangs on the wall under the roof. An 80 mm ball hangs below it and turns 35° each way, left and right, up and down. The camera and one ordinary 3 W light sit side by side in the ball. With its cap the whole Eye is 215 mm high. With the later top light it is 269 mm.

The back of the ball is three aluminium discs cut to the ball's shape. They carry the light's heat straight into the outside air, so the light can stay on while the Eye follows someone.

Pictures are in `draft/`: `eye5-both-fronts.png`, `eye5-hung.png`, `eye5-door.png`, `eye5-cut.png`, `eye5-motors.png`, `eye5-motors-side.png`, `eye5-inside-named.png`, `eye5-extremes.png` and `eye5-bench-named.png`.

## Louis's picks, checked against the drawing

| Pick | In the drawing? |
|---|---|
| 1. At his door, 5 to 10 m | Yes: wall mount and door sketch. The light doesn't reach 10 m, see *At the door* |
| 2. Standard 76° Camera Module 3 in the moving ball | Yes |
| 3. One 3 W star with the 45° lens in the ball | Yes |
| 4. Strong light on top, last | Four screw points, a cable hole and a cap are there now. The light itself is a sketch, with room for its own 90 x 70 board |
| 5. Heat sensor later | Yes: holder, place and blank cap in the body. It never points the Eye |
| 6. One tracking radar, swappable | Yes: LD2450 on its own carrier. **Open until the part is chosen** |
| 7. One radar and one PIR | Yes. The LD2410C has only a bench holder |
| 8. No infrared | Yes: no star ring and no dark disc |
| 9. Both motors turn the ball | Yes |
| 10. Boards 90 x 70, 80 x 50, 70 x 50 and 12 x 10 | Yes, at exactly those sizes. **The extra 5 mm each way isn't there** |
| 11. A bench holder and a spot for every part | Yes, with three gaps named under the table |
| 12. Each bought part on its own carrier | Yes. A changed part of about the same size means a new carrier only |

## What comes out and what stays

| Out | What that frees or breaks |
|---|---|
| IR star pockets, clamp bars, heat plates, lens ring, `led-carrier.scad` | The whole front ring. The old 120 mm drum has no reason left |
| The dark 116 mm disc | It hid the IR stars and let only infrared through. Ordinary black acrylic would block white light, the PIR and the heat sensor, so there is no disc at all |

The optics sums, the measured PIR and Pi sizes, the printing lessons and the ASA stay.

**What each sensor needs in front of it:** the PIR and the heat sensor need an open hole, because glass and acrylic stop body heat. The radar needs a flat plastic wall with no metal in front. Its manual gives 3.92 mm as the ideal ABS thickness, and our wall is 4 mm. Its antenna sits 12.4 mm behind the wall.

## Every part

"Drawn" means it clears its neighbours in the model. **No row is a proven fit until the part is measured.** All holders use M2.5 screws into brass inserts, and the same holder moves from the bench stand to the housing.

| Part | Size, and where it comes from | Spot in the housing | Screws | Play | Result |
|---|---|---|---|---|---|
| Camera Module 3 | 25 x 23.9, maker's drawing | Front half of the ball | 2, plus 2 for its cover | 0.3 | Drawn |
| Air probe at the camera, on its 12 x 10 board | Bare DS18B20; board from the electronics engineer | Clip under the camera's holder | none, glued | 0.2 | **The board isn't drawn, only the sensor's clip** |
| 3 W star | 20 mm, shop page: MEASURE | Aluminium pad in the ball | 2 in the star's notches | - | Drawn |
| 45° lens | 22 x 14.5, shop page: MEASURE | Black tube in front of the star | none | 1 | Drawn. **What holds the lens to the star is open** |
| Metal back | Ours: 3 mm disc, two 2 mm discs, 3 mm strip | Back of the ball | 3 long ones that also close the ball | - | Drawn |
| 60 °C switch | 30 x 15.8 x 11.9, shop page: MEASURE | Aluminium strip in the ball | 2, holes not known | - | Drawn. **Screw holes open** |
| Plate probe | 6 x 50, assumed: MEASURE | Clip on the strip | none | 0.3 | Drawn |
| Nodding motor SER0047 | Maker's drawing | Cradle on the back half's rib | 2 M2 and 2 | 0.3 | Drawn |
| Turning motor SER0047 | The same | Cradle on the plate under the body | 2 M2 and 2 | 0.3 | Drawn |
| PIR | 32 x 24, 23 mm dome, shop page: MEASURE | Front wall, left | 2 | 0.3 | Drawn |
| Tracking radar LD2450 | 44 x 15, maker's manual; its holes: MEASURE | Front wall, middle, over the turning axis | 2 | 0.3 | Drawn |
| Heat sensor, later | 65 x 30.5, maker's drawing; lens height: MEASURE | Front wall, top | 2, plus 4 for the board | - | Drawn |
| Speaker | 100 x 45 x 21, shop page: MEASURE | Front wall, bottom | 2 | 0.3 | Drawn |
| Sensors' board, with the ADS1115 | 70 x 50 x 15, electronics engineer | Middle frame | 2, plus 4 for the board | - | Drawn |
| Power board, with the 5 V converter | 80 x 50 x 18, electronics engineer | Middle frame | 2, plus 4 for the board | - | Drawn |
| Light board, with the INA219 | 90 x 70 x 20, electronics engineer | Back lid | 2, plus 4 for the board | - | Drawn |
| Pi Zero 2 W and microphone board | 65 x 30, maker's drawing; stack height: MEASURE | Back lid | 4, plus 4 for the Pi | - | Drawn. **The microphones have no sound hole yet** |
| Power cable | Not chosen: MEASURE | Clamp in the left wall | none, held by the lid | - | Drawn for a 4.4 mm cable. **The body has two cable holes; with one 24 V pack one is spare** |
| LD2410C | 22 x 16, maker's manual | None: bench only | 2 | 0.3 | Drawn |

**Bench holders still missing:** the power cable and the 12 x 10 air board have none. The light, its switch, its probe and the nodding motor share one stand, which holds the ball's whole back half.

## Can it be put together

1. Front wall: PIR, radar, speaker, then the heat sensor when it comes.
2. Both boards onto the middle frame, on the table. Then the frame goes in with four screws.
3. Turning motor into its cradle, and the cradle onto the plate. The fork hangs in the ring, and the whole unit goes up from below with four screws.
4. Ball: camera in the front half; light, metal and nodding motor on the back half; three screws from behind.
5. Light board and Pi on the lid, the cable clamp, then the lid.

In the model a screwdriver reaches every carrier in that order. To reach a front sensor, the lid, the clamp and the frame come out first. The motors come out without opening the box's back.

## The motors

The sizes come from DFRobot's own SER0047 sheet: 22.9 x 12.2 x 28.5 mm, ears 33.4 mm long, holes 28 mm apart, 1.3 kg·cm when stalled at 4.8 V. It gives no torque for steady work.

- **They fit in the drawing.** I checked nine positions: the middle, both ends of each axis, and all four corners. Ball, metal, fork and body never touch. The check first found the metal rubbing the fork by about half a millimetre, and I cut a notch there. Positions between those nine weren't checked, and **the cables aren't in the check**.
- **They are strong enough on paper.**

| | Weight and speed | Rubbing | Cable, a guess | Needed | Stalled, 4.8 V |
|---|---|---|---|---|---|
| Turning | 0.04 | 0.24 to 0.48 | 0.1 to 0.2 | **0.4 to 0.7 kg·cm** | 1.3 |
| Nodding | 0.09 | small | 0.1 to 0.2 | **0.2 to 0.3 kg·cm** | 1.3 |

- **The motor doesn't carry the weight.** About 210 g hangs in a printed ring under the body.
- **With the power off** only the gears' own friction holds the ball. It is close to balanced: its weight sits 4 mm behind the middle. The bench has to show whether it stays put.
- **Following someone for minutes:** the maker gives no life, noise or holding figures. The camera sees 66° across, so the ball needn't copy every step. My proposal is to move only when the person is more than about 10° off centre, in slow steps, and to stop driving the motor in between. Both are settings. Treat the motors as parts that wear out.
- **If they prove too weak or noisy:** the only stronger one I found is the SC15 at R373.22. It is much bigger and doesn't fit this ball.
- **Cables:** they leave through the hollow right pivot, then a curved slot by the turning axis. The camera's flat 16 mm ribbon dislikes twisting, so it is the weak point. Run 10,000 full swings on the bench before it hangs.

## Heat

These are sums. I add 0.8 or 1.5 W for the camera and nodding motor, since no sheet gives the camera's heat.

| Night | Camera's air, 0.8 W | Until the 48 °C stop, 0.8 W | Until the 48 °C stop, 1.5 W |
|---|---|---|---|
| 25 °C | 41 °C | stays on | 56 min |
| 30 °C | 46 °C | stays on | 30 min |
| 35 °C | 51 °C | 40 min | 16 min |

With cooling 30% worse than I reckon, the shortest case is 14 minutes. The light's own pad stays at 45 to 56 °C, under its 60 °C switch.

**The light is no longer the limit; the camera and motor are.** Turning the light off at 48 °C would hardly cool the camera, so the electronics engineer has to decide what else slows down.

A closed plastic 80 mm ball would give about 14 and 10 minutes at 25 and 30 °C with a cool camera, and only 6 and 2 with a warm one. The parts themselves would fit about 72 mm, but there a warm camera leaves no light at all on a 30 °C night.

## At the door

- **Height:** the light at 2.6 m and the body tilted 15° down. The roof must be at least 2.85 m up, to leave room for the later top light.
- **It must also turn 45° toward the door.** The door is on the same wall, so a visitor stands 70 to 80° off straight ahead. Hung square, the ball reaches 68° and misses them. The mount is drawn with that turn.
- **A face at the door:** the ball nods 11 to 18° of its 35°, so it sees the face easily. Nodded fully down, the picture reaches the ground from 0.9 m out.
- **On the wall:** a 120 x 150 plate with four 6 mm plugs. The cable leaves the body's left side, hangs in a loop so drops fall off, and goes through a 16 mm hole in the plate.

| Light's height | Roof needed | Closest eyes, 1.80 m eye height |
|---|---|---|
| 2.6 m | 2.85 m | 0.80 m |
| 2.4 m | 2.65 m | 0.60 m |
| 2.2 m | 2.45 m | 0.40 m |

Under 2.6 m the light must dim or stay off when the radar has someone close. That is the electronics engineer's to settle.

**5 to 10 m is only partly met.** By the electronics engineer's sums the ball's light shows a person to 7.6 m straight ahead and a face to 2.4 m. The radar's manual says 6 m, tested at 1.5 m high, and we hang it at about 2.7 m. Beyond that waits for the top light or a lamp at the door.

**The radar and the ball point the same way.** The radar sits exactly over the turning axis, so its left and right angle is the motor's angle. Its nod needs a sum, since it sits 118 mm above the ball. The leftover error is measured once and kept as a setting.

## Splash, damp, dust and insects

- The speaker's slots slope down and out. A thin film and 1 mm foam go behind them, or fine mesh against insects.
- The PIR's dome sits in a foam ring with neutral silicone. The lid and the cap sit on foam strip.
- The turning joint is under the body, so the body is its roof. Its slot is open to insects: a brush or felt ring there isn't drawn.
- Both windows are glued in with neutral silicone, and ball and body each have a 3 mm drain hole.
- No weather rating is claimed. It needs a splash test before the seven nights.

## Why the old camera may have broken

Not proven. The likely causes in the old mount are tight 1.7 mm holes, bare screws on a thin board and a screw 1.65 mm from the ribbon's latch. In the new mount no screw touches the board: it drops into a tray and a cover holds it. Power off first.

## Three ways to build it

| | For | Against |
|---|---|---|
| 1. Patch the old drum | Quickest | Holds neither a moving ball nor the speaker. Thrown away later |
| 2. A fixed housing now, a moving one later | Something on the wall sooner | Two housings, about 16 steps |
| **3. This design, printed once (my pick)** | One housing. The ball can hang locked until the motors come | More to print before anything hangs, about 14 to 15 steps |

Under option 3, `hardware/eye/` gets new `.scad` files for the body, ball, carriers and stands, new drawings, and a new `parts.md`. `nagwag-eye-proto.scad` and `led-carrier.scad` become a record.

**28 February 2027** is a bench demo and needs only the bench holders. The housing is for the seven nights, with a checkpoint in early February.

## Still loose

1. Every shop-page size, and the 5 mm extra on each board. The body would grow by about that much.
2. The microphones' sound hole.
3. The cables: neither drawn nor in the check, and the light side of the ball is tight.
4. How the lens is held, and the 60 °C switch's screw holes.
5. The lip at the outer edge of both windows is thin and may not print cleanly.
6. The top light's inside and its cooling: 6.8 W by the electronics engineer's sum.
7. The aluminium discs: no shop price found, so a local cutter has to quote.
8. The exact radar and any other part that changes.

## What Louis measures

- Wall height at the spot, height and depth of the roof, distance to the door, and which side of the door.
- PIR: board, hole spacing, dome, depth.
- Speaker: size and holes. Pi and microphone board: height of the stack, and the holes.
- When they arrive: the motor's horn, spline, cable length and cable exit; the radar's holes and plug; star, lens and 60 °C switch; both probes; the camera board's thickness; the power cable.
- One printed sample of the insert hole before anything else.

## Sources read on 21 December 2026

DFRobot SER0047 sheet; Hi-Link LD2450 manual V1.00 and LD2410C manual V1.00; Raspberry Pi RP-008153-DS-1, RP-009992-DS-1, RP-008154 and RP-008358-DS-1; Waveshare's heat sensor drawing; the electronics engineer's `one-light-in-the-ball.md` and `two-lights-and-boards.md`; the shop pages in `parts-list-mechanical.md`. The model is `draft/eye5-draft.scad`, drawn in OpenSCAD 2021.01. Overlaps were checked on a 0.5 mm grid, and 0.6 mm for the nine positions, so a touch smaller than that can be missed.
