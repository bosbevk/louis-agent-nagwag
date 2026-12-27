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
   interfaces. Separate explicit requirements from assumptions. Before you write that no record changes, quote every
   sentence of the record on that state, and say for each how the new behaviour keeps it.
2. Trace the main path and one failure from input to observed result. Name the owner of each state change,
   the consumers, the contract, permitted actions and evidence for each link. When a call's own failure changes a state,
   and that change cancels the same call, say whether the caller sees the failure or the cancellation first, and what
   guarantees that order. When a decision is made on one thread and answered on another, say which facts travel with it
   and which are asked again. When a second writer sets a state, say what it replaces, and where it gets the rest of
   what it writes. When notes from two threads share a queue, say what sets their order, and whether anything reads it.
   When a question leaves a case out, write down what each asker does with that case.
3. Record constraints, competing options and consequences. Identify where two owners can disagree, a
   dependency can fail, or a retry can repeat an effect. Prefer an existing component when it fits.
   When the design points at an existing class as its example, name what that class relies on around it.
   For each pick, search the approved plans for one that already names what replaces it, and say so in the pick.
   When something may run only in one place (one board, one machine), say what in the code checks the place, and
   whether the check still holds when the settings or the whole card are copied. Before adding a computed property to a
   record, look for what writes or lists its fields. Name every reply that holds a changed record, found by a search,
   not only the obvious one.
4. Match each requirement to a verification case and an observable acceptance condition.
   For a change to what the Eye notices, compare the whole Eye with `main`, also with an event accepted and never
   answered. A claim of "never fewer than today" is tried by running the old rule and the new one side by side on the
   same random input, with a worse rule planted that must lose.
   Made-up input keeps to what the real sensors can give, such as a hold or a shortest sighting; harder input is counted
   apart.
5. Name who creates each disposable and who disposes it: whoever creates it disposes it. In a DI container the
   registration form decides ([Microsoft's guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection/guidelines#disposal-of-services),
   read 2026-12-21): the container disposes what it creates, a type or a factory registration, and never an instance
   registered ready-made, which its creator disposes. Check which form the code uses.
6. For every state that is stored, say what happens at the first start, with a damaged file, when a save fails, after a
   power cut mid-save, on a machine that can't save safely, on a disk that no longer takes writes, and with a file an
   older version wrote. Each answer says whether the state is kept, reset or refused, who sees it, and what test proves
   it. For every setting, say what a blank, a null, and text where a number belongs read as. For a choice, say it for a
   list and a number too, and put the safest member first. Before a guard covers every setting, search the records for
   "missing or unreadable", and let through each one a record gives a value. When saved values are refused, say how a
   person gets out, and check that the natural way out doesn't raise the same fault. When a file is trusted or refused as
   a whole, check every later plan that adds a value to it. When a package keeps the state, say what the package does
   when its store is gone: fail, or make an empty one without a word. Name the package's own setting that decides what a
   power cut does to a save, and the test that goes red when a new version changes that setting's default. For every
   option handed to a package, say whether it is filled from settings, and whether a setting may switch it on. For each
   check on settings or input, say what the code behind it does when a caller skipped the check, and whether that error
   repeats the value. When one part refuses input so that another can use it, a test runs both over the same values.
   For every name a program gives itself, say who else reads it: its secrets, its keys, its settings files, and the log's
   filter.
   When a setting that decides how long something is kept changes, say what happens to what is already there. For every
   delete of more than one thing, give the order, and say what a power cut leaves after each step.
   When a rule waits for a state such as "kept", say how the very first one gets it.
   For each folder, say who makes it, with which owner and rights, and who can already read the folder above it. When it
   holds something about a person, say who can read it, and what a file moved into it brings along. Check its path
   against the sister plans.
   For anything private, held in memory only too, say whether the system can write that memory to a disk, by swap or a
   crash copy. For a secret, list each library error that could quote it, also when it is pasted into the wrong setting
   or its file is damaged. When the secret goes into a header, an address or a process argument, name the check it gets
   where it enters, and the test that tries it with a letter outside ASCII and with a line break.
   For a connection that carries a secret, name each setting that decides who may receive it: the address, redirects, the
   proxy, and the check of the certificate. Say too what the connection adds by itself, tracing headers among them, and
   who in the program is handed the request.
   Before you go round a library's check because of its error, read that error's text in the library's source.
   For a program or a library we start, say what it reports about itself, to whom, and what switches that off in the
   build that is installed. For a program, say too from which folder it loads code, what it inherits from us (variables,
   open files and pipes, the folder it works in), and what ends it when we crash.
7. For every age or deadline, say which clock measures it, since the time of day can jump.
   For each age that is measured, say what it is worth just after the clock jumps, and whether the wait then ends later
   than on `main`. For a claim of never less than today, list every way the old behaviour starts afresh.
   For a time counted from the last of something, try a steady run of that thing just inside the limit, and say what
   ends it.
   Say from which moment an age counts, before or after the act. When a time is compared with a limit, say on which
   side of the call it is taken, and which way it can be wrong.
   When a wait is added, say which check and which act it sits between.
   When waits are added up, name the one path that runs through all of them. If there is none, take the longest path.
   For every time limit, say in which phases it runs, what runs in its place in the others, and what may start it again.
   Follow it to the work it should stop, through each package on the way, and say whether it really gets there.
   When a state hands out a copy, say how long a caller may keep it, and which test goes red when it is kept longer.
   For each limit that calls work off, say how the part that remembers failures tells it from a caller who left.
8. For two sensors on one body, ask whether they disturb each other (the same band, the same power rail, the same
   view), and ask what each sees that the part it helps doesn't, since a sensor that points a part where to look must
   see more than that part already sees before it turns, and needs to reach no further than what wakes the device.
   Ask too whether a sensor moves with the part it steers, what it reports while it moves, and how long until its
   reading is right again.
9. Never take a part's "nothing seen" as proof that nothing is there: it may be dead, blind or looking the wrong way.
   For a state that runs long, such as a visit, say how it ends, and what happens when the ending can't be observed.
   When a part stops to protect itself, say which promise each protection breaks, what the Eye says then, what goes
   on, and which pages name that promise. A part that never started leaves no last message, so say who expects it.
   For a record over time, say how the time the device was off shows.
10. For every rule that names a sensor, say what holds while that sensor isn't fitted. A rule that grants a permissive
    outcome, such as leaving an armed area asleep, names every sensor that can start the event, not only the one it
    leans on, and says what holds while each one's reading can't be counted.
    Evidence holds only for the time it was taken, so say what happens to anything noticed after it.
    A stored setting that is missing is a first start (step 6), and only a person writes a default that wakes the house
    less.
11. Every heat sum names the state it is for and what runs in that state, read in the code.
12. Before the pick, count the code lines of every file the design adds to, and the files in its folder, for every later
    step the plan names, test folders too. For every new edge between two folders, name each rules test that reads
    either folder, built or only planned, and say whether it stays green. For a wall that reads one folder, ask what
    outside it can change what a name inside means (a `global using`, a build file's `<Using>`, a type in an enclosing
    namespace). When a seam takes a test's own part, say how a test uses the program's default for it.
13. For every angle, speed or distance, say which thing it's measured on, and what sits between that and the motor or
    sensor: gears, a lever, a direction. For a rule that sets a motor's pulse, say where the nearest physical stop is.
14. For each thing held down or refused, name who can lift it, and check that the hold doesn't refuse them too. For each
    gate, say how its own cure gets through, such as the update that mends what the gate stops on. For each new check at
    the start, which combination that starts today does it stop, and which tests build that combination? For each
    thing that waits for another part's word or signal, a hold too, say who gives it in every composition, the pretend
    one too, and what happens when that one is stuck or already gone, or the wait never ends. An optional argument that guards something fails shut when it is left out. When something may pass a
    limit, ask whether its failures pass too.
15. For every wait that grows, say what is lost at its longest during an armed event, and what may cut it short.
    Weigh it against a wait that doesn't grow at all. When two limits can refuse one act, say which wait the caller
    hears. The first minute after every start, when nothing is known yet, counts as the worst case.
16. For each self-test, say what one false failure switches off, for how long, and what still watches meanwhile.
    A check that passes on one look can be passed by one wrong look, so say how many looks prove it, and what a too
    good answer means. When a safety check turns bad, say what happens to the work already in hand.
17. Before a retry is made faster, read what the part keeps from the failed try, and for how long. Say from which moment
    the retry's wait is counted, and what happens if the failed try hasn't really ended by then.
18. For each fault a part can find by itself, say who hears of it when nobody asked, and whether one that mends itself
    is ever said. For each code or note a fault leaves, say what tells two parts with the same fault apart, and check
    that the field is there today. When a state keeps or shows only one of several causes, put first what a person must
    act on, say who never hears of a second one, and check that no code decides by the one shown. When two states give
    the same reason, name every caller that must tell them apart, and what it asks instead.
    When a failure is left uncounted because something else reports it, say what clears that report, and whether the
    report is still true then.
19. For each yes a person gives that is remembered, say what it is bound to: the call, its values, and the device it was
    given for. Ask whether the thing behind an address can change while the address stays the same, and if so, what
    notices it and ends the yes. When two devices can answer at the same address, say what tells the reader which one
    it is. For each yes that waits, say what makes it out of date, and who checks.
20. For every call out of a driver, its journal, its stop and letting go of a part included, say what happens if it never
    comes back: what ends the wait and when that clock starts, what was written down before, what still runs or stays on,
    what the caller hears, and who above then counts the part as down. Compare that with the other parts that share the
    contract. For every act that can't be undone, such as words said aloud, list each error its caller can get, and say
    for each whether the act may already have happened. Do all the work that can throw before the act.
21. For every act that sets an output from a measurement, say how many readings back it, and what one wrong reading
    does. When a rule compares two readings, or holds an output to the nearer end of a range, try it with the earlier
    one as the wrong one. When it measures from the last value, repeat it ten times with the same small error and see
    where it ends. Count a safety limit from something that doesn't move. When one pass both reads and judges, say what
    ends by the reading after the judgement has thrown it out.
22. For anything that runs unattended, say how many hours a day each link it needs must be up, and who opens it again
    when it drops.
23. For each call that turns input into a result, say what an empty input gives, and which declared failure carries it.
    For everything a device sends us to keep, say what bounds its size, its count and its time if that device lies, and
    whether it can push out what we already have. A cap on a reply needs a cap on each list inside it. When an answer
    from outside is over its limit, say what it counts as if it isn't the kind you expected, such as a web page where a
    sound should be. A limit counted as a person counts, such as letters, needs a second one on the raw size, since one
    letter can carry many marks.
24. For each guard, say what goes wrong without it in the part being built now. If nothing does, leave it out, and write
    down which later part brings it back. When the reason for a guard falls away, weigh the guard again, and look for a
    real input it would refuse. For a guard that a later run takes out, answer what the end of
    [`/review-a-boundary`'s lifecycle page](../review-a-boundary/lifecycle.md) asks, and for a secret a program shows,
    say who else reads that screen.
25. For each part added to a program, name every loop with a deadline that already runs there, and say whether the new
    part takes its threads, its processor time or its pauses for cleaning memory.
26. For each limit that rests on a measured number, name who measures it, who sets it, when it is measured again, and
    what counts until then.

## Checks

Every boundary has an owner, a consumer and a failure outcome. Flag unowned requirements, conflicting
writers and unconfirmed versions. Include the cost and delivery impact of proposed work.

## Handing it over

Return the boundary map, file references, unresolved decisions and verification cases to the orchestrator.
Send implementation questions back through the approved plan. A pick that moves a type or a duty names the pictures
that show it.

## An example

For the Eye, distinguish enclosure geometry from board dimensions. Record which drawing owns each dimension and which fit requires a real measurement.

## References

- [NASA logical decomposition](https://www.nasa.gov/reference/4-3-logical-decomposition/)
- [NASA design solution definition](https://www.nasa.gov/reference/4-4-design-solution-definition/)
