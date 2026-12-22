
## 6. The buy list (a proposal for Louis, never an order), read 2026-12-20

**How the prices were read:**
- **RS.** The figures come from search-engine copies of za.rs-online.com. RS's own pages refuse WebFetch (403), and the auto-mode check denied a curl with a browser agent, so confirm each on the live page. Louis accepted RS's delivery from its overseas warehouse.
- **Communica.** Prices come from its product search, are taken as ex VAT (parts.md's R145 → R166.75 shows ×1.15), and the products page is `https://www.communica.co.za/products/<code>`.
- **PiShop.** Prices were read earlier today.

**RS South Africa** (free delivery over R1,500, according to the listing copy):

| Part | RS no. | Qty | Inc VAT | Stock words (search copy) |
|---|---|---|---|---|
| ILS ILH-IO01-94SL-SC201-WIR200, 940 nm, ±40° star | [773-2880](https://za.rs-online.com/web/c/?searchTerm=773-2880) | 4 | R273.39 each = **R1,093.56** | "45 available, 4–6 working days" |
| Mean Well LDD-500L (pin version) | [149-582](https://za.rs-online.com/web/p/led-drivers/0149582) | 1 | **R78.44** | "128 ready to ship from another location" |
| Panasonic AQY412SX, normally closed (1 spare) | [247-4285](https://za.rs-online.com/web/p/solid-state-relays/2474285) | 2 | R81.95 each = **R163.90** (R71.26 ex) | "253 ready to ship from another location" |
| Mean Well GST25E24-P1J, 24 V 1.04 A, Europlug, 5.5/2.1 mm centre + | [117-6181](https://za.rs-online.com/web/p/ac-dc-adapters/1176181) | 1 | **R402.10** | "264 from UK/Europe, 4–6 working days" |
| EPCOS B32522C0106K000, 10 µF 63 V polyester film, ±10% (C5) | [896-1203](https://za.rs-online.com/web/p/film-capacitors/8961203) | 1 | **R72.30** (R62.87, taken as ex VAT) | not shown in the copy |
| **RS subtotal** | | | **R1,810.30** | |

**Communica** (shipped from Samrand; delivery is shown at checkout):

| Part | Code | Qty | Inc VAT |
|---|---|---|---|
| 74HCT4538E | 74hct4538e | 1 | R8.49 |
| 74HCT74E | 74hct74e | 1 | R6.84 |
| 74HCT32E | 74hct32e | 1 | R9.78 |
| 16-pin IC socket | STD16P ICSOC | 1 | R2.42 |
| 14-pin IC socket | STD14P ICSOC | 2 | R4.95 |
| 1N5822 | 1n5822 | 1 | R4.26 |
| 1N4007F | 1n4007f | 1 | R0.46 |
| IRF9540, maker not named (1 spare) | [irf9540](https://www.communica.co.za/products/irf9540) | 2 | R51.75 |
| 2N7000 (1 spare) | [2n7000](https://www.communica.co.za/products/2n7000) | 2 | R4.83 |
| 100 nF X7R 50 V radial (1 spare) | X7R0104K52T | 6 | R12.77 |
| 100 µF 63 V (C1) | 100uf-63vr | 1 | R2.74 |
| 10 µF 63 V (C4) | 10uf-63vr | 1 | R0.69 |
| 1% ¼ W metal film: 1M0 ×1, 1K0 ×3, 10K ×8, 15K ×1, 220R ×1, 100K ×2, 270R ×1 (only the 1M0 and 1K0 prices were read; the rest assumed at the same R0.35) | MFR25F | 17 | R6.84 |
| 1 A quick-blow 20 mm fuse (1 spare) | 1A 5X20 F/B | 2 | R4.83 |
| Inline 20 mm fuse holder | FUSE I/L 20MM | 1 | R17.76 |
| DC socket with lead for the 2.1 mm plug (fit not verified) | MP121 + LEAD | 1 | R7.36 |
| Fischer heatsink, two stars on each | SK48-37,5AL | 2 | R119.60 |
| Heatsink paste, 10 g | WLP10G | 1 | R36.80 |
| Double-sided protoboard, 9 × 15 cm | BMT D/S PROTOBOARD 9X15CM | 1 | R27.00 |
| M3 × 10 nylon screw (per-piece price not confirmed) | [m3-10n](https://www.communica.co.za/products/m3-10n) | 8 | R23.00 |
| M3 nylon washer (per-piece price not confirmed) | [ws3-4-0-6n](https://www.communica.co.za/products/ws3-4-0-6n) | 8 | R11.59 |
| M3 nylon nut (per-piece price not confirmed) | [m-3n](https://www.communica.co.za/products/m-3n) | 8 | R23.46 |
| **Communica subtotal** | | | **R388.19** (R337.56 ex) |

**PiShop** (delivery is shown in the cart):

| Part | Qty | Inc VAT | Stock |
|---|---|---|---|
| INA219 breakout | 1 | R28.90 | "13 In Stock" |
| Waterproof DS18B20 probe with resistor | 1 | R34.90 | "54 In Stock" |
| **PiShop subtotal** | | **R63.80** | |

**Total: R2,262.29 inc VAT**, plus Communica's and PiShop's delivery. The carrier's PCB, a dummy-load resistor and the
Pi harness wire are not in the list (see *Decisions left open*).

## 7. What Louis checks with a meter, and what the bench must prove

**Unpowered, before soldering and after:**
1. **The pack.** GST25E24 open circuit reads 23.5–24.5 V, centre positive.
2. **Each star.** The diode test reads forward one way only; mark the polarity. Star base to its pads reads open.
3. **The heatsinks.** With the nylon screws fitted, heatsink to any LED pad, and to the 24 V return, reads open.
4. **The IRF9540.** Read the maker from its marking. On the diode test the body diode reads about 0.5 V from D (red lead) to S (black lead).
5. **The 2N7000 and the INA219.** Check the 2N7000's pin order against its marking, and measure the INA219's shunt (assumed 0.1 Ω).
6. **After soldering.** +24V to GND is not a short. +24V_SW to GND reads about 110 kΩ (R15 + R16). U1.3 to U1.4 reads near 0 Ω, because U2 is normally closed.
7. **The carrier's returns.** On the carrier alone, J1.2, J2.2 and J3.2 are not joined.

**Bench proofs**, after review, with a qualified person present. The first ones drive a dummy load: for example
33 Ω rated 25 W or more, which takes 16.5 V at 500 mA, inside the LDD's 2–32 V output range.
- **a. Power-up with the Pi off.** SWRB is 0 V, U1.3 to U1.4 is below 0.5 V, and there is no output pulse (scope, or a min/max meter).
- **b. Lighting it.** With INH high, HB edges every 1 s and a CMD edge, +24V_SW is about 23 V and RB is high. With REQ high, the output is 500 mA ±5% (Mean Well's tolerance).
- **c. Heartbeat lost.** The 24 V is gone within about 6.3–7.7 s (C5 ±10%, R5 1%, plus the 4538's own spread).
- **d. Heartbeat back.** The light stays dark until a new CMD edge.
- **e. Inhibit.** INH low darkens it at once.
- **f. DIM held open** (U2 lifted, or REQ forced high), then HB stopped: dark within 7 s. This is the independent cutoff.
- **g. Q1 failed on.** With Q1's pull-up lifted to simulate it, SWRB is high while RB is low, which software must flag.
- **h. Pi brown-out.** The light goes dark, and the INA219's Calibration register reads 0 afterwards.
- **i. Heat.** 30 minutes at 500 mA in the housing's air, with the DS18B20 and a thermocouple on a star's base. The case temperature stays well under 125 °C, and the heat trip and its clearing point are set from this run.
- **j. The real LightsLimits** are stated from these numbers (N7's fifth point).
- **k. F2, F3, F10 and F11**, as the reviewer names them.

## 8. Hand-over to the software engineer (assumptions, not decisions)

**The pins:**
- **GPIO27 CMD**, an output that defaults low. Its rising edge sets EN_LATCH, but only while the watchdog is alive, and its level drives REQ.
- **GPIO22 HB**, an output. Rising edges retrigger the 74HCT4538, whose τ is about 7 s nominal, so send an edge well inside that, every 1 s for example. Holding the level high does nothing, on purpose.
- **GPIO26 INH**, an output. Low clears the watchdog, and with it the latch, at once. It must be high for the light to come on.
- **GPIO25 RB**, an input: EN_LATCH through 10k over 15k, which reads 3.0 V when high.
- **GPIO6 SWRB**, an input and new: the switched 24 V is present. RB low with SWRB high means Q1 failed on. RB high with SWRB low means Q1 or the fuse failed off.
- **GPIO4**, 1-Wire: the DS18B20 on the heatsink, read as BoardCelsius.

**The INA219 (F8).** It sits on the low side, so its Bus Voltage register reads about 0 V; don't use it to tell whether
the supply is there. Calibration resets to 0 at power-up or brown-out, because the registers are volatile and the
power-on reset sits at 2 V. Write Calibration and Configuration at every start, and again whenever a read finds
Calibration at 0, then read them back. PGA /1 (±40 mV, 0.4 A on 0.1 Ω) leaves too little room over the ≈0.30 A input
current, so use /2 (±80 mV, 0.8 A). It measures the 24 V input current, not the LED current; whether
LightsReading.CurrentAmps means that is open, for the architect and the software engineer.

**The dark currents.** With the enable off the current is 0 A. With the enable on and DIM low it is about 1 mA (Mean
Well: 1 mA at 24 V with DIM off), which is 10 LSB at 10 µV over 0.1 Ω. The provisional 0.05 A dark limit still tells
on from off.

## 9. What N7's lights child plan needs (for the product manager)

**The steps.** Each is its own commit, on Louis's word.
1. **Commit revision A**: the carrier, the cutoff, the README and the picture. Then run /review-the-electronics on the committed revision, and /review-a-boundary for the cutoff, on the same push. The boundary review follows the lights' protection path (CMD, HB, INH, the latch, Q1 and U2) and confirms there is no path to the siren, a relay or the armed state. Its findings are resolved before any soldering.
2. **Louis's buy.** Not a commit.
3. **The unpowered meter checks** of section 7, recorded in a bench log.
4. **The cutoff alone on the dummy load**: proofs a–h, with measured numbers in the log.
5. **The carrier and the stars on their heatsinks**: proof i, then the real LightsLimits replace Provisional. This is a code step for the software engineer.
6. **The real ILightsHardware** over the pins above, with the tests on the same contract as PretendLightsHardware. The pretend twin is already there. Software engineer.
7. **The controlled optical test** of section 5. It decides whether 940 nm stays or the stars swap to 850.
8. **The housing.** Its fit, the heat path and the optical shielding go to the mechanical engineer, and the wiring guide to the technical writer.
9. **Later.** A South African board house for the carrier PCB (a finding), and parts.md and the wiring review brought up to date as built.

**Models.** Opus high for the reviews in step 1 and for steps 4–6 (a boundary, a limit, a driver's protection). Sonnet
medium for the docs and the guide.

**Done when:**
- dark at power-up, within 7 s of a lost heartbeat, at once on inhibit, and with DIM open;
- a heartbeat that comes back doesn't relight it;
- the limits are stated from the bench;
- the target is readable at 7 m on the axis at the fixed exposure.

## Decisions left open

- **The carrier PCB.** It needs a board house in South Africa; none is checked yet. Protoboard comes first.
- **940 nm against 850 nm.** Only the controlled test settles it.
- **What CurrentAmps means**, now that the sensor reads input current. For the architect and the software engineer.
- **The dummy load** (about 33 Ω, 25 W or more) is not priced.
- **parts.md and wiring-and-electrical-review.md** still describe the 850 nm ring review and the four-LED desk demo. They are mine, and they come along in the build step; nothing has been built yet.
- **One supply or two.** Whether the Pi's 5 V supply and the 24 V pack later become one.

## What blocked me

- **RS's pages** give a 403, and the curl was denied by auto mode, so I worked from search copies only; the B32522's stock wasn't shown.
- **The MOSFETs' maker sheets.** Infineon's IRF9540N URL gave a 404, Vishay's was a 404 earlier, and Communica doesn't name its maker.
- **No IMX708 quantum-efficiency curve** is published.
- **The reviewer's F2, F3, F10 and F11** text never reached me.
- **The AQY412SX's SOP4 pitch on protoboard** isn't confirmed from Panasonic's drawing; I take it as 2.54 mm, unverified. The fallback is the carrier PCB, or a pitch adapter.

## What I found lacking

- **design-a-circuit** has nothing on taking over another session's draft: what to keep, how to fold two drafts together, which files stay. It also has no check that a net name doesn't clash with a system word ("armed", "siren", "relay"). **Proposed:** a short "taking over a draft" section, and a naming check against the decision records' words.
- **buy-the-hardware** names no way to read RS South Africa. WebFetch gets a 403 and a curl is denied. **Proposed:** say plainly that RS figures come from search copies, flagged "confirm live", or from a cart Louis pastes, so each run doesn't find this out again.
- **No PDF or SVG rendering** (no pdftoppm), so I couldn't look at a schematic PDF or the redrawn picture. **Proposed:** add poppler's pdftoppm to the dev setup.
- **The git guard (`.claude/hooks/agent-git-read-only.sh`)** refused two calls that held no git at all: a `sed` range piped to a `grep -v`, and a heredoc whose report text mentions git. Both look like false positives. **Proposed:** match `git` only as a command word, not inside quoted data (a hook change, on Louis's word).
- **The cleanup line.** Claude Code's rm check rightly stopped `rm -f $C/*.kicad_prl`. **Proposed:** the design-a-circuit cleanup step should spell it `"${C:?}"/*.kicad_prl` or use a literal path.
- **Course corrections.** Four arrived during this task and each one changed the scope. No file is at fault, but the coordinator could gather Louis's new inputs before re-briefing a running agent.
