# The Eye's electronics records

This is a reference. It holds the record behind the Eye's live electronics docs: the electronics engineer's picks and
investigations, the earlier buy lists and drafts they replaced, a page on the data sheets the work was checked
against, and the checks a review ran. The live docs are [the electrical parts list](../parts.md),
[the order list](../order-list.md), [the pins](../pins.md), [the bench motor kit](../bench-motor-kit.md) and
[the wiring and electrical review](../wiring-and-electrical-review.md). Where a record and a live doc disagree, the live
doc is the one that holds today.

![The Eye's electronics records at a glance: decisions, history, data sheets and reviews](diagrams/records-overview.svg)

Each file below is kept as it was written, on the day it names. Paths on the machine it was written on were taken out
before it came here, and a mention of a working file a reader can't open was reworded to say so or to point at the
file kept here. Nothing else was changed, but for dated lines in italics that say what replaced a part. So a file may name a step, a pin or a part that has moved on since,
and a later file, or the live doc, says where.

## Decisions

Each of these answers one question the plan or the brief didn't settle. It gives three options, the pick and the
sources read that day. Each pick was taken under Louis's standing rule that a finding takes its owner's pick.

| File | What it settles |
|---|---|
| [bench-kit-mg90s-and-switch.md](decisions/bench-kit-mg90s-and-switch.md) | The bench motor kit in three stages, with the MG90S out of its wiring and the SER0047s as the switch's load (22 December 2026) |
| [drivers-map-a5-a7-a8.md](decisions/drivers-map-a5-a7-a8.md) | The drivers map: how the LEDs' driver proves GPIO8 is free of SPI (A5), the LD2410C and the body's 1-Wire on GPIO24 (A7), and the WM8960's speaker power, heat shutdown and ceiling, with the version PiShop sells (A8) (22 December 2026) |
| [n7-5-pull-up-pick.md](decisions/n7-5-pull-up-pick.md) | N7.5: GPIO23 and GPIO24 open with the Pi's pull-up, and how the bench proves it by behaviour (21 December 2026) |
| [n7.5.2-e1.md](decisions/n7.5.2-e1.md) | N7.5.2: whether N7.5's step 1 must run first and how without a scope (E1), the motors' warmth, current and cut (M1), and GPIO12, GPIO13 and the I²C bus (M4) (22 December 2026) |
| [n7.7-s2-s4.md](decisions/n7.7-s2-s4.md) | N7.7: proving the motors' cut opens (S2), fixing the probes (S4), the switch without solder (S5) and DFRobot's 50 °C, and the divider that freezes the angle for H5 (22 December 2026) |
| [n7.7-h1-switch.md](decisions/n7.7-h1-switch.md) | N7.7: the motors' switch drawn (H1), revision D after its reviews: an N-MOSFET in the plus lifted from the 24 V, how long it stays closed and the bands a person judges by, and 45 °C on the probes for the first runs (22 December 2026). Its one second was approved by Louis on 23 December 2026 |
| [n7.7-genuine-probes.md](decisions/n7.7-genuine-probes.md) | N7.7: the motors' two probes are the maker's own bare DS18B20+, not steel ones whose chip nobody can name, and how each gets its lead (24 December 2026) |
| [the-eyes-shared-pins.md](decisions/the-eyes-shared-pins.md) | GPIO8 and GPIO25 are the motors' switch's for good, the lights' read-backs go to a second ADS1115 at 0x49, and the top light's command takes GPIO6 (23 December 2026) |
| [pir-hot-plug-and-time-zero.md](decisions/pir-hot-plug-and-time-zero.md) | The PIR's 5 V put back by hand on the running Pi for S-B1 and S-B3, why S-B1 uses the pull-down, and a divider from the two 330 Ω that makes time zero a logged edge on GPIO16 (22 December 2026) |
| [night-without-ir.md](decisions/night-without-ir.md) | The evidence for seeing at night without infrared (21 December 2026) |
| [one-light-in-the-ball.md](decisions/one-light-in-the-ball.md) | One strong light in the ball (21 December 2026) |
| [two-lights-and-boards.md](decisions/two-lights-and-boards.md) | Board sizes, the two lights, and what to buy now and what last (21 December 2026) |

## History

These are the buy lists, part lists and doc drafts that came before the live docs. They are not to be bought from.
Their prices and stock were read on the day each names.

| File | What it was |
|---|---|
| [order-list-2026-12-22-draft.md](history/order-list-2026-12-22-draft.md) | The full order list as it stood on 22 December 2026, its prices and stock read on 21 December, before it became [the order list](../order-list.md) |
| [bench-motor-kit-2026-12-22-draft.md](history/bench-motor-kit-2026-12-22-draft.md) | The bench motor kit as first drafted, before [the live kit](../bench-motor-kit.md) moved the angle reader's ground off pin 9 and added the PWM lines |
| [buy-list-two-shops.md](history/buy-list-two-shops.md) | The buy list with a Takealot link and one other shop for every part (21 December 2026) |
| [parts-list-eye.md](history/parts-list-eye.md) | The whole electrical parts list as it stood on 21 December 2026 |
| [N7-ir-switch-buy-list.md](history/N7-ir-switch-buy-list.md) | The infrared illuminator's buy list, revision B.2. Infrared is dropped |
| [ir-850nm-co-za-parts.md](history/ir-850nm-co-za-parts.md) | 850 nm parts at South African shops (21 December 2026). Infrared is dropped |
| [part2.md](history/part2.md), [wiring-head.md](history/wiring-head.md), [wiring-tail.md](history/wiring-tail.md) | Pieces of the wiring doc's earlier draft, the 940 nm desk demo and its review |
| [bom-2026-12-21.txt](history/bom-2026-12-21.txt) | A plain list of parts from 21 December 2026 |

## Data sheets

[The data sheets page](datasheets.md) lists every maker's document the work was checked against. For each one it gives
the title, the maker and the revision, where it was read, or "not recorded" where that wasn't written down, and the day
it was read. Then it gives the figures the work relies on, in our own words, with the page or section to find each one.
It covers the two radars and the motion sensor, the Pi and its sound board, the current and angle readers, the motor,
and the infrared parts that are no longer used. The makers' documents themselves stay out, because this repository is
public and each document's copyright is its maker's.

## Reviews

[The review of N7.5.2's E1](reviews/n7.5.2-e1-review.md), the PIR and the radar on the bench Pi, is kept word for word
(22 December 2026). `motor-switch-reva-erc.rpt`, `motor-switch-revb-erc.rpt`, `motor-switch-revc-erc.rpt` and
`motor-switch-revd-erc.rpt` are KiCad's rules checks on revisions A to D of [the motors' switch](../motor-switch/README.md). The electronics
reviewer has read revision A, and [the decision file](decisions/n7.7-h1-switch.md#the-first-review-answered) answers him. He has passed revision B
for building, and for power with no motor joined, and by his word that holds for revision C. He has passed revision D for building, and for power with no motor joined.

[His review of the shared pins](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/reviews/electronics/the-eyes-shared-pins-review-1.md),
23 December 2026, is kept with the plans. [The decision file](decisions/the-eyes-shared-pins.md) and [the pins](../pins.md) hold his
conditions.

The electronics reviewer's findings on the infrared illuminator came back as messages, so no written review of those
was kept as a file. What was kept is the checks run on each revision: KiCad's electrical rules check on the illuminator
at revisions B, B.1, B.2 and B.2 final (`ir-illuminator-*-erc.rpt`), and the electrical and design rules checks on the
carrier (`ir-carrier-erc.rpt`, `ir-carrier-drc.rpt`). A clean check is not a measurement. Infrared is dropped, and its
drawing is in [ir-driver/](../ir-driver/README.md).

## What was left out, and why

Some of the work's files stay out of the repository.

- **The shop-reading scripts** (`order.pl` and the other Perl and shell files) stay out because all Nagwag's code is C#
  ([decision record 0001](../../../../docs/adr/0001-three-standing-rules.md)).
- **A small Python fixer** stays out because no Python lives under `hardware/` outside the old scripts' folder.
- **The C# generators** that wrote the infrared driver's KiCad files stay out because they are loose files in no
  project, and the drawing they made is already in [ir-driver/](../ir-driver/README.md).
- **The makers' documents** stay out, both the PDFs and their text, because this repository is public. Each one's
  source, date and the figures relied on are in [the data sheets page](datasheets.md) instead.
- **The shops' saved pages** stay out. Each price and stock line is in the file that used it, with its link and date.
- **The reviewer's copies of the schematics and their netlists** stay out, because they are snapshots of files git
  already holds.

[Docs index](../../../../docs/README.md) · Related: [electrical parts](../parts.md), [order list](../order-list.md), [pins](../pins.md), [wiring and electrical review](../wiring-and-electrical-review.md)
