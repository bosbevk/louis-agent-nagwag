# N7.5, the sensor lines' pull (electronics engineer's pick, 21 Dec 2026, HEAD 5864e67)

Saved by the session from the electronics engineer's hand-back; the pick is taken (rule 10).

Steps 1 and 5 (the GPIO adapter, now step 6) must hold this:

1. GPIO23 (PIR OUT, pin 16) and GPIO24 (LD2410C OUT, pin 18) are each opened with `PinMode.InputPullUp`, never
   `Input` or `InputPullDown`, through the existing 1 kΩ series resistor: the SoC's internal 50 to 65 kΩ pull to
   3.3 V, no external part. The adapter sets the pull explicitly on every open, because on the Pi Zero 2 W (a
   `brcm,bcm2835-gpio` block) the pull can't be read back, and a previous run, pinctrl or the boot default may
   have left any value. The pull may stay set after the pin closes (the RaspberryPi3 driver writes no pull on
   close), which is harmless here.
2. A cut OUT wire reads high, "detected". For the PIR, the stuck-high bound makes it a fault. For the radar, the
   OUT-against-frames cross-check makes it a fault in an empty room. A short to ground reads low under any pull,
   written down as a limit: the radar's frames still report presence, and the PIR's quiet is never absence
   (record 0017).
3. Step 1 proves the pull by behaviour, not by `pinctrl get`, which prints `--` for the pull on this chip.
   - Pass marks under the pull-up: a lifted lead reads hi at about 3.3 V; idle reads lo, ≤ 0.9 V at the pin;
     triggered reads hi, ≥ 1.6 V; about 50 to 65 mV across each 1 kΩ when low.
   - With pull-down set, a lifted lead reads lo.
   - Also recorded: the first 60 s after a cold power-up (PIR warm-up), the pin voltage with each sensor's VCC
     lifted (E3), and the line after the service stops and after a power cycle.
   - Before either OUT meets a Pi pin, its sensor-side high level is measured at ≤ 3.6 V, and the wiring review's
     oscilloscope check is recorded or raised as a finding.
4. No new part, so no shop check. The boundary review on the last push reads this pick, because it decides how a
   wiring fault reads.

Step 1's full bench list (nine items: as built, before connecting, as found, pull by behaviour, connected under
`ip pu`, cold power-up, E3, after the stop, gpiodetect/gpioinfo and `pinctrl get 14,15`) is in the engineer's
hand-back of 21 Dec; the session carries it into the bench brief.

Open, after E3: whether "PIR supply lost reads undefined, and a short to ground reads quiet" is written down
beside the radar's limits (embedded engineer and the plan's owner).
Found on the way: `hardware/eye/electronics/wiring-and-electrical-review.md` lines 64 and 96 are out of date (TX/RX
now connected; name the pull-up; say what a cut wire reads) — the electronics engineer's to update.

*Corrected 22 December 2026 by the electronics engineer: "TX/RX now connected" was wrong. TX is joined only after its level
is checked, and RX stays empty ([the bench page](../../connect-the-pir-and-radar.md)). The wiring review is up to date.*
