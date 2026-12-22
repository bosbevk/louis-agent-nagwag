# One strong light in the ball

A proposal from the electronics engineer, 2026-12-21. Nothing is ordered, drawn or measured. Prices include VAT and
leave out delivery. Prices and stock were read today. Parts carried over from `parts.md` keep its price and date.

**Louis decided after this page:** the ball gets the 3 W star, and a strong light on top is bought last. That is in
`two-lights-and-boards.md`. This page stays as the comparison behind it.

## The pick

**One 5 W white star behind the 45° lens we already chose, run at 350 mA from a 15 V pack.** It is the strongest LED
with a lens that can go in a ball of about 88 mm. No 24 V is needed.

- **Straight ahead it nearly matches four 3 W LEDs:** a person at about 12 m instead of 13, a face at 3.8 m instead of 4.1.
- **It makes about a third of their heat:** 2.9 W instead of 9 W.
- **It loses at the picture's edge:** a person at 5.6 m instead of 9, a face at 1.8 m instead of 2.9.
- **So it suits a ball that turns to the person.** Without the motors, the edges stay dim.

Four things can still change this pick:

1. **The lens may not fit.** The shop says it suits "lambertian power LEDs", and the 5 W star has the same small domed
   body in the shop's picture. Nobody has tried the pair. One star and one lens, R56.50, would show it.
2. **The 400 lumens is the shop's word.** No maker's sheet was found, and the title says white where the text says warm white.
3. **It takes the heat sensor's place in the 88 mm ball.** By a rough sum the camera, the heat sensor and this light
   don't fit side by side.
4. **The LED driver changes,** so the way it is held dark is drawn again. See *What drives it*.

## The options side by side

All are pointed straight along the camera's lens. "Edge" is 33° to the side, where the picture ends. Lux is how much
light lands on something. A person is taken to need 3 lux and a face 30, as in `parts.md`.

| | 3 W star, 45° lens | **5 W star, 45° lens** | 10 W LED, no lens | 10 W LED, 44 mm lens |
|---|---|---|---|---|
| Lowest light by the shop, as run | 160 lm at 700 mA | **400 lm at 350 mA** | 700 lm at 700 mA | 700 lm at 700 mA |
| Lux at 2 m, ahead / edge | 44 / 9 | **109 / 23** | 46 / 39 | 191 / 41 |
| Lux at 5 m, ahead / edge | 7.0 / 1.5 | **17 / 3.7** | 7.4 / 6.2 | 31 / 6.6 |
| Lux at 10 m, ahead / edge | 1.7 / 0.4 | **4.4 / 0.9** | 1.8 / 1.5 | 7.6 / 1.6 |
| Shows a person to, ahead / edge | 7.6 / 3.5 m | **12.1 / 5.6 m** | 7.8 / 7.2 m | 16 / 7.4 m |
| Shows a face to, ahead / edge | 2.4 / 1.1 m | **3.8 / 1.8 m** | 2.5 / 2.3 m | 5.0 / 2.3 m |
| Power into the LED | 2.4 W | **3.9 W** | up to 8.4 W | up to 8.4 W |
| Heat left in the ball | 2.0 W | **2.9 W** | 6.8 W | 6.8 W |
| Room beside the camera in an 88 mm ball | likely | **likely, without the heat sensor** | likely, without the heat sensor | no |
| Supply | 12 V | **15 V** | 24 V | 24 V |
| The light, in total | R678.03 | **R950.11** | R804.03 | R923.03 |
| Needed parts, in total | R1,634.02 | **R1,906.10** | R1,760.02 | R1,879.02 |
| Everything, in total | R3,800.34 | **R4,072.42** | R3,926.34 | R4,045.34 |

"Everything" still counts the heat sensor at R1,670.52. If this light takes its place, the pick comes to R2,401.90.
The light in `parts.md` today is R1,072.73, needed R2,028.72, everything R4,195.04.

**Turned down to half,** the light halves and the reach drops by about 30%:

| At half | Person, ahead / edge | Face, ahead / edge | Heat in the ball |
|---|---|---|---|
| 3 W star | 5.4 / 2.5 m | 1.7 / 0.8 m | 1.0 W |
| **5 W star** | **8.5 / 4.0 m** | **2.7 / 1.2 m** | **1.5 W** |
| 10 W, no lens | 5.5 / 5.1 m | 1.8 / 1.6 m | 3.4 W |
| 10 W, 44 mm lens | 11.3 / 5.2 m | 3.6 / 1.7 m | 3.4 W |

**The 10 W LED isn't shown at its full 900 mA.** No driver we found stops there. The 700 mA one stays under the LED's
limit, and the 1,000 mA one goes over it. At 900 mA it would give 900 lm and leave 8.7 W in the ball.

## What the camera loses

| | Four 3 W | Two 3 W | **One 5 W** |
|---|---|---|---|
| Person, ahead / edge | 13 / 9 m | 9 / 6 m | **12.1 / 5.6 m** |
| Face, ahead / edge | 4.1 / 2.9 m | 2.9 / 2.0 m | **3.8 / 1.8 m** |
| Heat | 9 W | 4.5 W | **2.9 W** |

- **Against four,** it loses little ahead and about 40% of the reach at the edge.
- **Against two,** it wins ahead and loses about a tenth at the edge.
- **There is no second LED.** If the one fails, the Eye is dark.

## How much heat the ball can carry

This is a sum for a closed plastic ball with 2 mm walls, in still air. It assumes 0.5 W for the camera and leaves the
motors out. The light stops when the camera's air reaches 48 °C.

| Steady heat allowed from the LED | 25 °C night | 30 °C night |
|---|---|---|
| 72 mm ball | 1.1 W | 0.7 W |
| 88 mm ball | 1.9 W | 1.4 W |

**No strong LED can stay on in a closed plastic ball,** and even the 3 W star at full power is just over. So the light
works in bursts, or the heat needs a metal way out. The burst times below assume a 50 g aluminium plate that starts at
the ball's own temperature and stops at 55 °C.

| 88 mm ball | One burst at 25 / 30 °C | Share of the time it may be on, 25 / 30 °C |
|---|---|---|
| 3 W star | 9 / 7.5 min | 92% / 67% |
| **5 W star** | **6.5 / 5 min** | **63% / 46%** |
| 5 W star at half | 13 / 10 min | all the time / 92% |
| 10 W LED at 700 mA | 2.8 / 2.2 min | 27% / 19% |
| 10 W LED at 350 mA | 5.6 / 4.5 min | 55% / 39% |
| 10 W LED at 900 mA | 2.2 / 1.7 min | 21% / 15% |

A plate of twice the weight doubles the burst, but not the share of time. In the 72 mm ball the 5 W star gets 5.8 and
4.6 minutes, and 37% and 25% of the time. The camera's air may reach 48 °C before the plate reaches 55 °C, and then
that stop comes first.

**To stay on all the time,** the plate has to be part of the ball's outside skin. The 5 W star needs about 120 cm² of
bare aluminium outside at 25 °C and 145 cm² at 30 °C. Half of an 88 mm ball is about 120 cm². The 10 W LED needs about
280 and 340 cm², more than the whole ball.

## What drives it

**The LDD-700H doesn't suit the 5 W star.** It gives 700 mA, and the star takes 300 to 400 mA. Pulsing it doesn't
help, because each pulse is still 700 mA. The BuckPuck 3021-D-E-350 gives 350 mA ±10%, so at most 385 mA.

**The 15 V pack suits the BuckPuck better than 24 V.** The BuckPuck takes 32 V at most. On a 24 V pack our surge clamp
could let 41 V through. On 15 V, a 1.5KE18A clamp holds a spike to about 25 V.

**The 15 V is tight.** The driver needs 2.5 V above the LED, and the reverse guard takes about 0.5 V. So the star may
need at most about 11.2 V, and the shop says 11 V. Its voltage at 350 mA is measured cold first. If it is higher, the
24 V 1.5 A pack goes in for R55.80 more, and then the clamp has to be solved again.

**Every protection in `parts.md` stays:**

| Protection | What changes |
|---|---|
| Latch, lit only by a new command | nothing |
| Watchdog, with the heartbeat from a finished safety pass | nothing |
| 60 °C switch that also clears the latch | it moves into the ball, on the LED's plate. A broken wire reads as hot, so it goes dark. |
| Power switch in the supply | nothing |
| The driver's own off pin | it works the other way round: high is dark, low is lit. A 2N3906 transistor holds it high unless the latch and the watchdog both allow light. |
| Supply loss clears the latch | its resistor values are worked out again for 15 V |
| Current sensor in the driver's minus wire | nothing |
| Stop at 48 °C at the camera | nothing |

- **A short is a new weak point.** The BuckPuck stands a shorted output for up to 15 seconds only. The current sensor
  and the fuse have to act before that.
- **The wires bend.** Two wires for the LED, two for the 60 °C switch and three for the temperature sensors cross the
  moving joint. If the two switch wires short together, the hardware no longer sees a hot plate, and only the
  temperature sensor does. They need to be kept apart.
- **Turning it down is optional.** A dimming signal may only make it darker. It must never be able to light it.
- **The 15 V pack also runs the motors.** Their converter takes 6.5 to 27 V, and light and motors together need about
  14 W of its 30 W.

## Eyes and glare

IEC 62471 is the standard for eye safety of lamps. For a cold white light, a published table puts the edge of its
low-risk group at 500 lux. Closer than that, staring into the light is a real risk.

| | Low risk from |
|---|---|
| 3 W star | 0.6 m |
| **5 W star** | **0.95 m, and about 1.05 m if it runs brighter than the shop's lowest** |
| 10 W, no lens | 0.6 m |
| 10 W, 44 mm lens | 1.25 m |
| Four 3 W, for comparison | 1.0 m |

- **The 5 W star beside a door at head height is too close.** It has to be mounted where nobody's eyes come within
  about 1 m of it, or stay turned down.
- **At 0.2 m the sum gives about 11,000 lux,** some 20 times that edge. That leaves a few seconds, not minutes. A blink
  is quick enough, but a child who stares isn't covered.
- **It will dazzle.** At 2 m a person gets about 109 lux in the eyes, and the light follows them.
- **This is an estimate, not a clearance.** A qualified person has to assess it before it is lit near people.

## What the next one up needs

The 10 W LED behind the 44 mm lens shows a person to about 16 m and a face to 5 m. It needs:

- **A bigger ball.** The lens in its bracket is 52 mm wide. With the camera's 29 mm holder that is 81 mm, and an 88 mm
  ball has about 67 to 74 mm there. My guess is 105 to 115 mm. The mechanical engineer has to work it out.
- **A real way out for 6.8 W of heat,** or bursts of about 2 minutes and a fifth of the time.
- **The 24 V pack and the LDD-700H,** which has one left in stock.
- **A test of the lens.** The shop sells it for bigger LED chips, and its 45° isn't proved with this one.

**Stronger LEDs we looked at and left out:**

- **Cree XM-L T6, 10 W, and Cree MC-E, 8 W:** the best-documented ones, but both show 0 in stock at Rabtron.
- **20 W and 30 W LEDs, R89 and R97:** they need 30 to 34 V and leave about 20 W or more in the ball.

## For the mechanical engineer

| Part | Size | From |
|---|---|---|
| 5 W star | 20 mm star. The LED's body is about 8 mm wide, scaled from the picture. | shop; measure it |
| 45° lens in its holder | 22 mm wide, 14.5 mm high | shop |
| 10 W LED | 29 × 20 mm with its tabs, lit square 11 × 11 mm, thickness not given | shop |
| 44 mm lens kit | lens 44 mm wide, 18.5 high. Cup 50 wide, 11 high, 26 × 26 opening. Bracket 52 wide, 7 high. | shop |
| 60 °C switch | 30 × 15.8 × 11.9 mm, on the plate in the ball | your draft |
| BuckPuck driver | 21 × 21 × 11 mm, in the body, not in the ball | maker's sheet |

- **Heat in the ball:** 2.9 W for the pick. Plan for 3.6 W, in case the star runs at 385 mA and 12 V.
- **Plate:** 50 g of aluminium is about 40 × 40 × 11.5 mm solid. It counts for the nod motor's load and balance.
- **Window:** the light needs its own, with a wall between it and the camera, or its glow gets into the picture.
- **Two bare temperature sensors:** one on the plate and one in the air beside the camera. The metal probe is too long.

## Parts for the pick

| Part | Shop | Qty | Price | Stock today | Link |
|---|---|---|---|---|---|
| 5 W white star, 11 V, 400 to 450 lm (1 spare) | Communica | 2 | R90.00 | available, no count | https://www.communica.co.za/products/bdd-star-power-led-white-5w-11v |
| 45° lens, 22 mm (1 spare) | Rabtron | 2 | R23.00 | 66 | https://www.rabtron.co.za/high-power-led-lenses-optics/7383-high-power-led-lens-45-deg.html |
| BuckPuck 3021-D-E-350, 350 mA driver | Rabtron | 1 | R304.75 | 10 | https://www.rabtron.co.za/350ma-led-drivers/5040-buckpuck-350ma-dc-led-driver-pcb-mount-3021-d-e-350.html |
| 15 V 2 A pack | Rabtron | 1 | R145.00 | 16 | https://www.rabtron.co.za/switchmode-powersupply/9889-plug-in-switch-mode-power-supply-15v-2a.html |
| 60 °C switch, KSD-60 | Communica | 1 | R36.22 | as in `parts.md` | https://www.communica.co.za/products/ksd-60 |
| INA219 current sensor | PiShop | 1 | R28.90 | as in `parts.md` | https://www.pishop.co.za/store/ina219-i2c-interface-high-side-dc-current-sensor-breakout-power |
| DS18B20, bare | PiShop | 2 | R43.80 | as in `parts.md` | https://www.pishop.co.za/store/ds18b20-temperature-sensor-to-92 |
| The small parts of `parts.md`, with the clamp changed to 1.5KE18A at the same price | Communica | | R275.56 | as in `parts.md`; clamp available | https://www.communica.co.za/products/1-5ke-18a |
| 2N3906 transistor (1 spare) | Communica | 2 | R2.88 | available | https://www.communica.co.za/products/2n3906 |
| **Total** | | | **R950.11** | | |

Rabtron is closed until 4 January 2027.

**What the other options swap in:**

- **3 W star:** two stars at R35.00 (102 in stock), the LDD-700H at R120.75 (1 left), a
  [12 V 2 A pack](https://www.pishop.co.za/store/ac-dc-12v-2a-power-supply-adapter) at R68.90 (11) and a plug adapter at R10.90.
- **10 W LED:** two [10 W LEDs, 9 to 12 V](https://www.communica.co.za/products/bdd-rect-power-led-white-10w-12v) at
  R49.00 (available), the LDD-700H, a
  [24 V 1.5 A pack](https://www.pishop.co.za/store/power-supply-power-adapter-24v--15a-dc-jack-output-od-55mm-id-21mm-available-in-eu-plug)
  at R189.90 (4) and the plug adapter. That pack is R132.10 cheaper than today's.
- **44 mm lens:** [the kit](https://www.communica.co.za/products/acm-44mm-high-powr-led-reflector) at R119.00 (available).

## How the numbers were made

- **Light:** as in `parts.md`. The lens keeps 85%, the window 92% and a warm LED 90%. The 45° beam is at half strength
  22.5° off its middle. The same 85% is assumed for the 44 mm lens, which is generous.
- **Heat:** 300 lumens for each watt that leaves as light. The ball gives off 8 W for each square metre and degree.
- **Sources:** the shop pages above;
  [the BuckPuck sheet](https://www.rabtron.co.za/index.php?controller=attachment&id_attachment=81), Rev 3.1, May 2013;
  [Mean Well's LDD-H sheet](https://www.meanwell.com/Upload/PDF/LDD-H/LDD-H-SPEC.PDF); and
  [Lighting Global's Eco Design Notes, issue 5](https://www.lightingglobal.org/issue_5_eyesafety2_econotes/), May 2015,
  which repeats the 500 lux from IEC TR 62778, Table C.2. The standard itself wasn't read.
- **Ball sizes:** the mechanical engineer's draft 0.2, with an 88 mm ball with the heat sensor and a 72 mm one without.
- **Not confirmed:** every LED's real light, voltage and heat path, the lens on the 5 W star, the camera's own heat,
  the plugs on the packs, and the driver's off pin as we would wire it.
