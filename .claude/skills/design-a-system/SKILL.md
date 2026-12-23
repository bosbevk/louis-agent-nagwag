---
name: design-a-system
description: Maps requirements to responsibilities and interfaces for Nagwag. Use when asked to define boundaries, requirements and ownership. Holds the procedure, checks and handoff.
---

# Design a system

Map an agreed goal to the parts responsible for delivering it.

1. Preserve existing decisions and flag conflicts for the orchestrator.
2. Keep proposals separate from verified behaviour. Do not edit code or approve a design here.

## Steps

1. Read the relevant plan, decisions and implementation. Look up current primary documentation for external
   interfaces. Separate explicit requirements from assumptions.
2. Trace the main path and one failure from input to observed result. Name the owner of each state change,
   the consumers, the contract, permitted actions and evidence for each link. When a call's own failure changes a state,
   and that change cancels the same call, say whether the caller sees the failure or the cancellation first, and what
   guarantees that order.
3. Record constraints, competing options and consequences. Identify where two owners can disagree, a
   dependency can fail, or a retry can repeat an effect. Prefer an existing component when it fits.
   When something may run only in one place (one board, one machine), say what in the code keeps it there.
4. Match each requirement to a verification case and an observable acceptance condition.
5. Name who creates each disposable and who disposes it: whoever creates it disposes it. In a DI container the
   registration form decides ([Microsoft's guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection/guidelines#disposal-of-services),
   read 2026-12-21): the container disposes what it creates, a type or a factory registration, and never an instance
   registered ready-made, which its creator disposes. Check which form the code uses.
6. For every state that is stored, say what happens at the first start, with a damaged file, when a save fails, after a
   power cut mid-save, on a machine that can't save safely, and with a file an older version wrote. Each answer says
   whether the state is kept, reset or refused, who sees it, and what test proves it.
7. For every age or deadline, say which clock measures it, since the time of day can jump.
   Say from which moment an age counts, before or after the act.
   When a wait is added, say which check and which act it sits between.
8. For two sensors on one body, ask whether they disturb each other (the same band, the same power rail, the same
   view), and ask what each sees that the part it helps doesn't, since a sensor that points a part where to look must
   see more than that part already sees before it turns, and needs to reach no further than what wakes the device.
   Ask too whether a sensor moves with the part it steers, what it reports while it moves, and how long until its
   reading is right again.
9. Never take a part's "nothing seen" as proof that nothing is there: it may be dead, blind or looking the wrong way.
   For a state that runs long, such as a visit, say how it ends, and what happens when the ending can't be observed.
   When a part stops to protect itself, say which promise each protection breaks, what the Eye says then, what goes
   on, and which pages name that promise.
10. For every rule that names a sensor, say what holds while that sensor isn't fitted. A rule that grants a permissive
    outcome, such as leaving an armed area asleep, names every sensor that can start the event, not only the one it
    leans on, and says what holds while each one's reading can't be counted.
    Evidence holds only for the time it was taken, so say what happens to anything noticed after it.
    A stored setting that is missing is a first start (step 6), and only a person writes a default that wakes the house
    less.
11. Every heat sum names the state it is for and what runs in that state, read in the code.
12. Before the pick, count the code lines of every file the design adds to, and the files in its folder.
13. For every angle, speed or distance, say which thing it's measured on, and what sits between that and the motor or
    sensor: gears, a lever, a direction.
14. For each thing held down or refused, name who can lift it, and check that the hold doesn't refuse them too.
15. For every wait that grows, say what is lost at its longest during an armed event, and what may cut it short.
    Weigh it against a wait that doesn't grow at all.
16. For each self-test, say what one false failure switches off, for how long, and what still watches meanwhile.
17. Before a retry is made faster, read what the part keeps from the failed try, and for how long. Say from which moment
    the retry's wait is counted, and what happens if the failed try hasn't really ended by then.
18. For each fault a part can find by itself, say who hears of it when nobody asked, and whether one that mends itself
    is ever said.
19. For each yes a person gives that is remembered, say what it is bound to: the call, its values, and the device it was
    given for. Ask whether the thing behind an address can change while the address stays the same, and if so, what
    notices it and ends the yes.

## Checks

Every boundary has an owner, a consumer and a failure outcome. Flag unowned requirements, conflicting
writers and unconfirmed versions. Include the cost and delivery impact of proposed work.

## Handing it over

Return the boundary map, file references, unresolved decisions and verification cases to the orchestrator.
Send implementation questions back through the approved plan.

## An example

For the Eye, distinguish enclosure geometry from board dimensions. Record which drawing owns each dimension and which fit requires a real measurement.

## References

- [NASA logical decomposition](https://www.nasa.gov/reference/4-3-logical-decomposition/)
- [NASA design solution definition](https://www.nasa.gov/reference/4-4-design-solution-definition/)
