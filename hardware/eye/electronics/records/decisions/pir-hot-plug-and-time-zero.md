# The PIR's 5 V put back by hand on the running Pi, and its time zero: the electronics engineer's pick

*The electronics engineer, 22 December 2026, Opus 5.5 at high effort, under /investigate-a-finding and
/design-a-circuit, on the embedded engineer's F6 addendum to the HC-SR501 settling pick, a session file not kept here.*

- **Read:** that addendum and its S-B1 and S-B3 cases, [the pins](../../pins.md), the PIR and radar pin plan in
  [the wiring and electrical review](../../wiring-and-electrical-review.md#pir-and-radar-pin-plan),
  [the pull-up pick](n7-5-pull-up-pick.md), what Louis already has in [the order list](../../order-list.md), and
  `GpioLines.cs` in the drivers' `Presence/Hardware/Gpio/`, at commit `d502503`. The makers' documents are in
  [the data sheets page](../datasheets.md), each read on 22 December 2026.
- **Nothing was wired, run or measured, and nothing is bought.** The bench is off today and tomorrow.
- None of this reaches the siren, a relay or the armed state. It is a bench act on a bench Pi with no siren's board,
  and the divider below is a temporary bench part, not part of the Eye's circuit. It is 5 V work, so it needs no
  qualified electrician.

## The picks

| Question | Pick |
|---|---|
| **1.** May the PIR's 5 V lead be put back by hand on the running Pi Zero 2 W? | **Yes, under four conditions.** It is plugged and unplugged only at the breadboard's 5 V row. Its moving end is always on the PIR's side, so a lifted end is dead. The PIR's ground stays in. Each run proves the Pi didn't reset |
| **1b.** Is the Pi's pull-up through the 1 kΩ into an unpowered PIR's output harmless? | **Harmless as current, at most about 64 µA, but not inert.** It half powers the PIR, so the PIR is never really off before time zero. **S-B1 therefore watches GPIO23 with the pull-down**, passed explicitly. S-B3 keeps the service's pull-up |
| **2.** A 5 V sense divider to a spare GPIO, so time zero is a logged edge? | **Yes, from parts already owned.** The two unused 330 Ω 0.5 W resistors make a 1:2 divider on the PIR's side of the plug, read on GPIO16 (pin 36) in the same `gpiomon` call as GPIO23. Time zero becomes a kernel-stamped edge on the same clock, and the hand stamp's ±1 s goes |

---

## 1. Putting the 5 V lead back by hand

### What happens at the plug

The moment the lead touches, the capacitor at the input of the PIR's regulator charges straight from the Pi's 5 V. Only
the jumper's and the breadboard's resistance limit it. The PIR's schematic leaves that capacitor out, and the
regulator maker's own circuit uses 10 µF there. The capacitor after the regulator, C101 at 22 µF, can't spike: it charges
through the regulator's 20 to 30 mA limit in about 2.4 ms.

For those few microseconds the charge comes from the Pi's own capacitors, because the supply cable is too slow to help.
Raspberry Pi's reduced schematic draws 47 µF on the 5 V net and two 10 µF at the 3.3 V converter's input, all small
ceramics whose value at 5 V is lower than printed. A worst-case share, with 10 µF at the PIR and the Pi's capacitors
halved, dips the Pi's 5 V by about 1.2 V for some microseconds. Nominal values give 0.7 V. The wires spread it further,
and that isn't quantified. USB gives the field's yardstick: a device may be hot-plugged onto a 5 V port without its own
inrush limit up to 10 µF in parallel with 44 Ω, so a PIR with 10 µF sits right at that limit. So the Pi very likely
rides through, but nothing proves it, which is why each run checks.

Hand insertion bounces, so expect a few such pulses within milliseconds, each smaller than the one before.

The "65 mA" the resellers print isn't a steady draw. The same sheets say under 50 µA at rest, a user measured a little
over 60 µA, and the PIR's own HT7133-1 regulator can only deliver 20 to 30 mA. Our wiring review's table already says
under 0.05 mA. A budget still uses 65 mA as the worst case, which is 2.6% of the Pi's 2.5 A supply.

### Where the hand goes, and which end moves

The header is the wrong place. Pin 2 sits beside pin 4, across from pin 1 (3.3 V) and diagonal to pin 3 (GPIO2). A
socket that lands half on pin 1 drives 5 V into the Pi's 3.3 V rail, and one that slips onto pin 3 puts 5 V on a pin
Raspberry Pi says must never see it. The PIR's own header is wrong too, since its VCC pin sits beside OUT. In the
breadboard, every hole along the 5 V row is the same net, so a slip along the row does nothing. The rows on either side
are kept empty and checked before each run.

The end that moves is the one in the 5 V row, and it belongs to the PIR's side, so a lifted end is dead. Lifting at the
PIR would leave a live 5 V socket hanging over the bench. With the divider below, the PIR's lead gets a row of its own,
and a short link L1 joins that row to the 5 V row. L1's end in the 5 V row is the one that moves.

The PIR's ground stays in the whole time. With ground lifted and 5 V on, the PIR's return current would look for a path
out through OUT and its 2 kΩ into GPIO23.

### Proving the Pi didn't reset

The Zero range has no undervoltage detector, so `vcgencmd get_throttled` can't show a dip. Each run instead records
`cat /proc/uptime` before the plug and after the run, unbroken, and `journalctl -k -b` with nothing new about a reset.
A reset voids the run. S-B3 also records the radar's frames across the plug, since the LD2410C shares the 5 V row and
sees the same dip.

The operator's arm is near the PIR at time zero. So the breadboard sits behind the PIR's lens plane, outside its 110°
cone, and the operator steps out of the field straight after. Edges in the first seconds are kept but marked.

### The pull-up into an unpowered PIR

The path runs: the Pi's pull-up (50 to 65 kΩ to 3.3 V), our 1 kΩ, the PIR's own 1 kΩ (R14), then the BISS0001's output
pin. It can carry at most about 64 µA, far below the Pi's 16 mA a pin and the BISS0001's 10 mA output rating. So
nothing is damaged.

It isn't inert, though. With the PIR's supply open, its 3.3 V rail is at 0 V, so the pull-up holds the output above the
chip's own supply. That is outside the letter of its sheet, which allows a pin 0.3 V above the supply, and the sheet
doesn't draw the output stage. In a CMOS output the usual path is the protection diode to the supply. I assume that
path; it isn't confirmed. The pull-up then charges the PIR's rail and its large capacitors to a level its own resistors
set. My rough estimate is a rail of 1 to 2 V and a pin of 1.5 to 2.5 V, across the Pi's 0.9 and 1.6 V thresholds. E3,
in the pull-up pick's step-1 list, measures it.

That has two consequences. For S-B1, under the pull-up the PIR is never cold before time zero, its ten minutes off never
happen, and the chip's power-up logic starts from a half-powered state. How much that changes the settling, and which
way, is unknown, and a run that sets a safety limit removes such a confound rather than noting it. For S-B3 and the
installed Eye, a PIR that loses its supply while the Pi runs reads this undefined level, not a clean 3.3 V. That is the
mechanism behind the pull-up pick's open item, "PIR supply lost reads undefined".

### The fix for S-B1, with no part

`gpiomon` requests the lines with the pull-down: `-b pull-down` in its version 2, `-B pull-down` in version 1. An
unpowered PIR then sits at a clean 0 V with nothing feeding it, so ten minutes off really are off. Its slowest network,
47 µF behind 1 MΩ, has a time constant of about 47 s, and ten minutes is over twelve of them. Once powered, the PIR drives
its output both ways: its sheets give 3.3 V high and 0 V low, and the reseller's own sketch reads it with no pull. So
the pull-down only lowers the high to about 3.17 V, and every edge the settling needs reads the same.

The flag has to be given every time. The service opens GPIO23 with the pull-up and leaves it set after it stops, as
the pull-up pick says, and `gpiomon` without a flag leaves the bias as it finds it.

A cold boot is closer to this run than to a pull-up run, since the service sets the pull-up only once it starts, by
which time the PIR has been powered since the first instant. GPIO23's pull straight after reset wasn't read, so that
stays unconfirmed. The service's own pull-up is still covered: S-B3 runs with the service, S-B4 with it enabled, and E3
measures the pin with the PIR's 5 V lifted under the pull-up.

### The three options

- **A. Plug at the Pi's header, pin 2.** Pattern: a direct hot plug at the source. For: the fewest wires. Against: pins
  1, 3 and 4 surround it, and a slip puts 5 V on the 3.3 V rail or on GPIO2. Rejected.
- **B. Plug at the breadboard's 5 V row, the moving end on the PIR's side, ground left in, the uptime checked on each
  run, and the pull-down for S-B1 (picked).** Pattern: put the hot plug where any slip lands on the same net, and keep
  the free conductor dead, as lockout practice keeps the disconnected end the de-energised one. For: no part, the act
  the addendum planned, and a PIR truly cold before time zero. Against: a microsecond dip on the Pi's 5 V, 0.7 to
  1.2 V by estimate and not measured, which the uptime check catches.
- **C. A switch in the PIR's 5 V lead.** Pattern: a switched supply. For: no bounce, and no hand near live metal.
  Against: no switch is on the bench. The bench kit's motor switch isn't drawn, reviewed or bought, and buying one is a
  hard stop. Rejected for now, and a fair choice if parts are bought for the white light's bench later.

## 2. A sense divider, so time zero is a logged edge

### The parts on the bench

Louis has two 1 kΩ, both in the PIR's and the radar's OUT leads, one 4.7 kΩ on the 1-Wire line, and two 330 Ω ±5%
0.5 W from the infrared desk demo, which the Eye doesn't use. The Communica 1 kΩ pair in the bench motor kit wasn't
ordered. So the divider uses the two 330 Ω, and nothing is bought.

### The circuit

| Net | What joins it |
|---|---|
| 5V_ROW (row 12) | Pi pin 2, radar VCC, and L1's moving end when plugged |
| PIR_5V (a row of its own, not next to row 12) | PIR VCC, L1's fixed end, the top of R_a |
| T0_SENSE (a row of its own, not next to row 12) | the bottom of R_a, the top of R_b, and a jumper of its own colour to Pi pin 36, GPIO16 |
| GND (row 17) | Pi pin 9, PIR GND, radar GND, the bottom of R_b |

| Ref | Value | Tolerance | Source | Purpose |
|---|---|---|---|---|
| R_a | 330 Ω, 0.5 W | ±5% | already owned, the desk demo's pair ([parts](../../parts.md)) | divider top, PIR_5V to T0_SENSE |
| R_b | 330 Ω, 0.5 W | ±5% | the same pair | divider bottom, T0_SENSE to GND |
| L1 | male-male jumper | | already owned, or in the jumper kit ordered on 22 December | the hand plug, the 5 V row to PIR_5V |

The tap is half the PIR's 5 V: 2.55 V at 5.1 V. At the worst tolerance it stays between 2.26 V (4.75 V supply) and
2.89 V (5.5 V supply), above the Pi's 1.6 V high threshold and below 3.3 V. The divider draws 7.7 mA while plugged, and
each resistor dissipates 20 mW against its 0.5 W.

The tap's source impedance is 165 Ω, so GPIO16's own 50 to 65 kΩ pull can't move it, and unplugged it reads low under
either pull. If GPIO16 were ever set to drive low while plugged, it would sink about 15.5 mA, just under its 16 mA. No
owned resistor is spare for a series guard, so the rule is that only `gpiomon`, which asks for an input, touches
GPIO16. Unplugged, the divider also drains the PIR's input capacitor to 0 V in milliseconds. The PIR's diode keeps it
from draining the 3.3 V side, which the pull-down run leaves to the PIR's own resistors.

GPIO16 has no job on the bench ([the pins](../../pins.md): the thermal sensor's reset, nothing on the bench today). The
service opens only the pins it is given, and nothing in `src/` names a pin number today.

### How it is logged

One `gpiomon` call watches lines 23 and 16 on both edges with the pull-down, so both share one request, one bias and
one kernel clock. Time zero is GPIO16's first rising edge, and its bounces are kept. A run whose GPIO16 rises again more
than 50 ms after the first rise had a bad contact and is repeated; the 50 ms is my proposal, not a sourced figure.
T_settle is measured from that edge, so the ±1 s band and its `Inconclusive` rule go. The `date -u` stamp may stay as a
cross-check only. S-B3 gains the edge where the PIR lost its supply, so the driver's reaction can be timed from it.

### Building it safely

It is built with the Pi unplugged. Before GPIO16's jumper goes on, the 5 V row is powered, L1 plugged and the tap
metered to ground. It must read 2.3 to 2.9 V. Only then is the Pi unplugged again and GPIO16's jumper fitted, last, and
no hole of T0_SENSE or PIR_5V may sit beside the 5 V row. A divider skipped by mistake puts 5 V straight on GPIO16,
which is the one way this harms the Pi, so the meter step is never skipped.

### The three options

- **A. The hand stamp only**, the addendum as it stood. Pattern: an operator's mark. For: no wiring. Against: about
  ±1 s, unmeasured, two clocks joined, an `Inconclusive` band at 60 s, and the operator's other hand on a keyboard at
  the moment of the plug.
- **B. A divider from the owned 330 Ω pair on the PIR's side of the plug, read on GPIO16 in the same `gpiomon` call
  (picked).** Pattern: an event marker on the same instrument and clock as the measurement, a sync channel. For: a
  kernel-stamped edge on the same clock, nothing bought, and the PIR's input drained between runs. Against: four more
  connections, and one wiring mistake that would harm a pin, which the meter step covers.
- **C. Read the PIR's 5 V on the ADS1115's AIN3 through the same divider.** Pattern: sample the rail with the ADC. For:
  it shows the rail's rise, not only a threshold. Against: the ADS1115 is still arriving and needs soldering, a script
  would poll it on its own clock, and its rate and the I²C bus add jitter, for no gain at time zero.

## What the cases must hold

The PIR's 5 V goes back by hand only at the breadboard. Its lead lives in its own row, PIR_5V, and the link L1 joins it
to the 5 V row. Only L1's end in the 5 V row moves, never anything at the Pi's header or the PIR's pins. The rows
beside the 5 V row stay empty, the PIR's ground stays in, the breadboard sits behind the PIR's lens plane, and the
operator steps out of the field after the plug. Each run records the uptime before and after, unbroken, and the kernel
log with no new reset, and a reset voids the run.

**S-B1** watches GPIO23 with the pull-down, passed explicitly, and GPIO16 in the same call. Time zero is GPIO16's first
rise, and T_settle is measured from it. **S-B3** keeps the service's pull-up and the same plug point and divider, and
adds the radar's frames across the plug and the edge where the PIR lost its supply. **E3** measures GPIO23 with the
PIR's 5 V lifted under the pull-up, which is the level S-B3 and the installed Eye read on a lost PIR supply.

## Left open

- **The embedded engineer:** whether S-B1's row takes the pull-down, or why the pull-up must stay. The case is theirs,
  and this is my hardware reason for it.
- **The embedded engineer:** S-B4's `gpioget` names the bias it passed, since GPIO23's pull straight after reset isn't
  confirmed here.
- **Not measured:** the PIR's input capacitor, the Pi's dip at the plug, the half-powered rail's level (E3), and the
  3.3 V converter's input range from its maker's sheet. That range, 2.5 to 5.5 V, was read only through search
  summaries of a distributor's listing and the maker's part page.
- **Not read:** an HC-SR501 review on Elektroda timed out, and radiolocman's HC-SR501 page answered with a server error.

## Sources (read 22 December 2026)

The makers' documents, their revisions and the figures used are in [the data sheets page](../datasheets.md): the
HC-SR501 sheet with its schematic, the BISS0001 sheet, Holtek's HT71xx-1 Rev. 2.60, Raspberry Pi's Zero 2 W reduced
schematics R1 and its hardware documentation, and TI's TPS2062A sheet for USB's hot-plug limit. Two pages beside them:

- Random Nerd Tutorials, "Modifying cheap PIR motion sensor to work at 3.3V", its comments, for the Holtek 7133-1, the
  input capacitor missing from the schematic and an idle draw of a little over 60 µA:
  https://randomnerdtutorials.com/modifying-cheap-pir-motion-sensor-to-work-at-3-3v
- "HC-SR501 motion sensor tested", for "less than 50 μA" and the output through a protection resistor, R14:
  https://chinese-electronics-products-tested.blogspot.com/p/hc-sr501-motion-sensor-tested.html

---

[Docs index](../../../../../docs/README.md) · Related: [the records](../README.md), [the pins](../../pins.md), [the pull-up pick](n7-5-pull-up-pick.md), [the data sheets](../datasheets.md)
