# How much heat one light inside the ball may make

**Superseded on 21 December 2026.** This was for an 88 mm ball with a stronger LED. The numbers for the chosen design are under *Heat* in `eye-without-ir.md`.

Worked out on 21 December 2026, on Opus 5.5 at high. This is a sum, not a measurement, and the bench has the last word.

**Plan on an LED that turns at most 7.5 W into heat (a 10 W class one), lit for up to 2 minutes at a time.** Lit without
stopping, the same ball carries about 5 W of heat on a 25 °C night and about 2 W on a 30 °C one.

The ball is 88 mm across. Its back half is a stack of aluminium discs, cut to follow the ball's shape, in outside air.
The LED's pad stays at or under 58 °C, just below the 60 °C switch, and the air at the camera at or under 48 °C.

| Heat the LED may make | 25 °C night | 30 °C night | If the cooling is 30% worse than reckoned |
|---|---|---|---|
| Without stopping | 4.9 W | 2.2 W | 2.2 W and 0.4 W |
| 5 minutes from cold | 10.1 W | 8.6 W | 9.8 W and 8.3 W |
| 2 minutes from cold | 15 W | 13 W | 15 W and 13 W |
| 1 minute from cold | 19 W | 16 W | 19 W and 16 W |
| 30 seconds from cold | 21 W | 18 W | 21 W and 18 W |

- The bursts count only the pad and the metal. The LED's own chip runs hotter than its pad, so its own sheet decides.
- After a long burst the metal needs about 12 minutes to lose most of its heat. Over an hour, the average heat has to
  stay under the first row.
- The camera and the motor's own heat is what limits the first row. I took 1.2 W for them, because no sheet gives the
  camera's figure. On a 30 °C night they alone bring the camera's air to about 44 °C while it films without stopping.
- To run a 10 W class LED without stopping on a 30 °C night, the ball grows to about 115 mm.

Assumed: still air, matt black metal, 6 W per square metre and degree between discs 7 mm apart, 1.3 degrees for each
watt from the LED's pad to the discs, and a printed wall with an air gap between the metal and the camera.
