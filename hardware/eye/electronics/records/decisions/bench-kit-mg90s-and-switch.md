# The bench motor kit against record 0004's fourth exception: the electronics engineer's pick

*The electronics engineer, 22 December 2026, Opus 5.5 at high effort, under /design-a-circuit and
/investigate-a-finding, on finding 6 of the code review of PR #76.*

The finding: [the bench motor kit](../../bench-motor-kit.md) wired the motors' 5 V straight from the converter to the
breadboard's rails, with no switch, and said the two MG90S, which report no angle, turned the head until the SER0047s
came. [Record 0004](../../../../../docs/adr/0004-a-devices-limits-live-in-the-device.md#exceptions)'s fourth exception
lets the device service drive only motors whose angle its driver reads, behind a switch proved at each start, with a
probe on each case, attended until the switch is proved. So the page read as if the service might drive what the
record forbids. Nothing was drawn, wired, measured or bought.

## The claims checked

- The kit had no switch in the motors' 5 V: **true**, its wiring step 2 joined the converter's output to the rails.
- The MG90S reports no angle: **true**. TowerPro's page names no position output, and housing.md's own table says so.
- The kit said the motors move without the angle reader on the first day: **true**, and under the record the head's
  driver refuses every move without angle readings, so no software could move them that way.
- The MG90S was needed to stand in until the SER0047s came: **doubtful**. The SER0047s shipped on 22 December, and
  the MG90S's delivery is expected on 31 December, by the order list. *(Corrected 22 December, in the evening: it is now
  expected on 28 December.)*

## The three options

**(a) The MG90S and the switchless wiring as a hand test only**, driven by a standalone servo tester, never by the Pi.
The pattern is a component checked on its own, outside the system. For: it uses the MG90S and shows a motor turning
soon. Against: a servo tester is a new purchase with no stock line read; driving GPIO12 or GPIO13 by hand from the Pi
breaks /design-a-circuit step 12 (a by-hand tool never writes a line the service drives); and a hand test proves
nothing the service's path needs, while one page carrying two wirings invites the wrong one.

**(b) The MG90S dropped from the head**, the kit the SER0047s alone. The pattern is "test as you fly": NASA's product
verification page says final testing "should be done on the flight articles in the flight configuration if possible".
For: one configuration, matching the record. Against: on its own it leaves the switchless wiring in place, so it
fixes only half the finding.

**(c) My pick: the kit in three stages, the MG90S out of its wiring.** The pattern is staged integration: NASA's
product integration page has each element "checked prior to fitting it into the next higher assembly". Stage 1 uses
today's parts and joins no motor to anything. Stage 2 builds the heartbeat-held cut (H1, W1 and R1 in
[n7.5.2-e1.md](n7.5.2-e1.md) and [n7.7-s2-s4.md](n7.7-s2-s4.md)) and proves it with the two SER0047s on it as the
load, signal wires at ground. Stage 3 moves the two signal wires to GPIO12 and GPIO13 for the head's driver alone.

I first drafted (c) with an MG90S as stage 2's load, and withdrew it: S2's 1.0 s pass mark was worked out from the
SER0047's 40 mA at rest across the 470 µF, and TowerPro gives no current at rest for the MG90S. A smaller draw could
slow the rail's fall towards the mark, so the MG90S would make the proof measure a different load from the one that
flies.

**Why (c):** it meets every condition of the exception without a new part, keeps (b)'s single configuration, closes
the switchless wiring, and proves the cut on the motors it protects.

## Left open

- Whether the MG90S are kept or returned is Louis's. Takealot's return terms weren't read.
- If he wants to see a motor turn before the switch is built, the only way outside the record is a standalone servo
  tester, a purchase and a change to the kit, not proposed here.
- housing.md, the mechanical engineer's, still calls the MG90S the bench's turning motor and says its turn "is known
  only from what was asked". Theirs to change.
- Stage 2's parts and the case probes have no stock lines yet, and stage 2 also waits for N7.7's driver, which makes
  the heartbeat.

## Sources

Read on 22 December 2026: DFRobot's SER0047 page, https://www.dfrobot.com/product-1971.html ; TowerPro's MG90S page,
https://towerpro.com.tw/product/mg90s-3/ ; NASA, 5.2 Product Integration, https://www.nasa.gov/reference/5-2-product-integration/ ;
NASA, 5.3 Product Verification, https://www.nasa.gov/reference/5-3-product-verification/ .

---

[Docs index](../../../../../docs/README.md) · Related: [the bench motor kit](../../bench-motor-kit.md), [the order list](../../order-list.md)
