---
name: plan-verification
description: Defines verification cases and the evidence needed for acceptance for Nagwag. Use when asked to choose evidence for a requirement or failure case. Holds the procedure, checks and handoff.
---

# Plan verification

Choose evidence that could disprove each requirement.

1. Never mark an unobserved outcome as passed. Keep predictions, simulations and real observations separate.
2. Do not start paid evaluations, external actions or physical work from a test plan.

## Steps

1. Read the acceptance criteria, existing tests and failure history. Check current maker or provider
   documentation online for any external limit. Record source and revision.
2. Specify the initial conditions, input, expected output, allowed effects, forbidden effects and observable
   failure for each case. Include a normal case, a boundary and a recovery or failure case where applicable.
3. Pick the smallest repeatable check that exercises the claim. Identify what still needs integration,
   independent judgement or a real environment. Keep optional new trials outside the current milestone.
4. For an AI task separate selection from outcome, exclude controls from enabled rates and reserve unseen
   inputs. A replay checks the grader. A changed agent needs fresh evidence before its rating is current.
   Write an eval only where what the model reads is new. The rest is an ordinary test. When the harm is a sentence,
   somebody reads every play. A bar covers every turn of a conversation, and somebody reads the turns no criterion
   covers, since a miss there gets no mark. After a prompt changes, count whether each old conversation still reaches
   the case it was made for, and give a case that depends on the model's mood an input that forces it. When a case
   depends on what another model answers first, set the least number of such plays before the run, and count them in
   code. A new fact or check names what it can't be met together with, and the file's reader refuses that pair. An
   input that can't be stored, since it would show a person, is played by hand, the old words first and then the new,
   and is called a try, not a rate.
   Before a kept answer goes into a judge's trial, find the test that plays its tool reply again, `TrialRepliesTests`,
   and fit the answer to a scene that test knows, carrying over the shape of the miss and not its scene. In a trial,
   somebody also reads the judge's reason, since a right mark can have a wrong reason.

Then hold the cases to the rules below, group by group.

### Each case can fail for its own reason

5. A test that guards a race needs a sure sign that the work has started, and each guard is seen red by its own seeded
   defect and, for an assert of absence, by that defect made late, so it acts after the point a hasty assert looks.
   When two writers race, wait for a sign that only the writer under test gives, so the plant goes red in either order.
   A race that luck decides runs 200 rounds, as `CameraWorkTests` does, since one green run shows little.
6. A test that expects a failure also shows how far the work got, so an earlier check can't give the same failure.
   When a guard's death and the work it guards give the same result, ask for the guard's own words.
7. For every case that ends in "dark", "still" or "cool", ask what a part without power would show, and add one sign
   that it had power. An Inconclusive that excuses a guard needs a sign that the guarded thing was right, not only that
   the guard was late.
8. Look for "nothing happens" only after the time when it would have happened, and end the case with the thing
   happening. Where "nothing" on a meter is a pass, a row before it proves that both tips make contact, not only one.
   A row that must do nothing ends with one thing that must do something, so it shows the input was read.
   For a test that says nothing acts, first show that the part would act in that very scene.
   To prove that something is nowhere, such as an open picture in any file, log or reply, put a marker in the input and
   search for every form it can take: as it is, as base64, as hex. Show that the same search finds the marker once,
   where it should be. A step that loses the marker, such as a picture made smaller, needs a check of its own.
   A runner's "one that breaks" test breaks each call its loop makes.
   A test that searches for something that must be absent first asserts that what it searches exists, and that the case
   ended the way its name says. A check that something is not sent first names what would make it be sent, and sets that
   up: a tracing header, for one, travels only while the program is tracing.
9. When a test tells a right value from a wrong one, check that the two differ in its own numbers, at the moment they
   are read. A rule that picks between two readings is tried with the wrong one first, and then second.
10. A part that is stuck fails under any limit. To hold a limit, use a part just inside it and one just past it, and
    give the number in a row that says "at its bound". An upper bound alone needs a lower one beside it.
11. Before a row repeats a failing act, check that the act really happens. Check that a run made to fail on purpose
    really creates the fault, and say whether it comes once or goes on, since a fault that goes on may end the same
    with the mistake as without it. When a stand-in makes the fault, check that the system gives that very fault for this
    stand-in, and not another one.

### Planted mistakes

A planted mistake is a fault put into the code on purpose, to see the test go red.

12. A planted mistake names the line it changes and is followed to the assert through the exact call the test makes,
    on every system the test runs on. Name anything on the way that gives the same result. When it can sit in several
    places, follow it in each, since one red test rarely holds them all. Read at the moment the mistake shows.
13. Each row, each new case in an old row, each "nothing is sent" and each control that stays green names the mistake
    that turns it red, in its own row, and the assertion that fails. A row that holds an order names a plant that swaps
    it, and one that needs two conditions at once names them as one case. A case that no single planted mistake turns red
    is dropped, or the plan says why it stays.
14. Say green or red before the code for each case and each assertion, not only each row. One that is green is marked
    "proved by its plant", so nobody expects it red. Red and Plant are judged against the step before, never against
    main. A row that asks something of a type new in that step is Red.
15. When two guards hold one thing, say so in the row, and plant both together and each alone. When a time limit hides
    a guard, give one case limits of its own where that limit comes later. Where either of two parts is enough, test each
    one with the other silent. When two limits can both end a case, assert the earlier one.
16. A new protection, a new cause of an old state or a new check at the start changes older rows. Go through each for a
    planted mistake it now hides, a long test that now reaches the cause, and a stop that now has two reasons.
17. When an enum's order or a default changes, walk every planted mistake again, since the first member hides whatever
    was never read.

### Fakes, rigs and wiring

18. Each test's ports and fakes exist at its own step, in the code or an earlier step. A hand read on the bench never
    asks for a line, port or sound card that the driver under test holds. Can the real inputs make this fixture? If
    only a direct call can, say so and ask whether the case exists.
19. When a page lists a fake's modes, walk every later row and name the mode it uses, its planted mistake and control
    included. Before a "the newest one" test leans on a fake, check that it can give two different answers.
20. When a shared test runs on a new thing, plant at least one mistake in that thing for each shared test, not only in
    its rig. A fixture that starts something in its constructor needs a bound outside itself. A trial of a script runs
    the script itself, since a pasted copy of its lines proves only the copy.
21. When a test hands a guard its parts, one case uses the guard as the program builds it, and is refused. Where two
    parts of one type are wired from two settings, one case crosses them. Set a setting the way its owner writes it,
    since a command line and a JSON file don't hand over the same text. When a run proves a setting, show that the
    program under test and the one that ships have the same one. A check of a library's setting makes the library use it
    first, such as one read, since a library may take the setting up only then.
    When a helper makes a safe default, test it through the constructor a program uses, not through the helper alone.
22. When a script reads a sensor the driver also reads, give it every bad reading the driver's own reader refuses.
    Before the rows are written for a file the kernel writes, read in the driver's source what it gives on each
    failure, and for a format the kernel or a tool defines, read its binding page for every shape it allows. When a
    reading is said to prove nothing, say which of its answers prove nothing and which still stop the run.
23. When the twin and the driver share a conversion, write the expected raw value out in the test.
24. A test that moves a fake clock waits until the code's whole round has ended, not only until it has read. Before a
    test acts on a saved change, wait for a sign that the change is in use. When health gains a field, look for each test
    that compares a whole health, and ask whether both sides have settled. A test recipe that lets a held call go says
    what to wait for before the clock moves on.

### Marks, counts and clocks

25. Make each limit on time say what it counts: moving, holding, or power on. For each protection that counts time or
    faults, list everything that sets the count back to zero, and try each one just before it trips.
    A test of a time limit also holds the work open past the limit, and shows that nothing new starts until that work has
    ended.
26. A bench pass mark fits the success rate already measured: nine good in ten allows five of six, not six of six.
    Set each mark well under the largest effect the fault could have. A mark that rests on a sum says which case it was
    worked out for, and is checked against the others.
27. Two readings compared across a change need a sign that nothing else changed. Comparing two readings of one part
    can't see a fault that shifts both.
    To choose between two ways, run both equally long, from the same start (heat, room, what is already stored) and
    under the load that matters. Compare a count or a middle value, never the single worst. Say beforehand which way
    stays when the difference is only luck.
28. A mark a person reads from a log is tested where the log line is written, not only where the number is made. A
    done-when that rests on a CI log first asks what that log prints: `dotnet test` prints how many passed, not which.
29. For each part that reads ok, say what last proved it, and how long ago that may be. Of every hardware case, ask what
    it reads when the part is unplugged or its wire is loose.

### Every path, and the cases around it

30. A new script that can refuse gets a case that makes it refuse, in the same pick. Try it through its caller too:
    the proof is that the next act didn't happen.
31. When a rule lists the only reasons for a refusal, give each reason a case, and one case where a reason not on the
    list gets through. When two places or two limits refuse with one answer, write a case for each where only it acts.
    Every refusal has a control beside it that must pass, or a check that always says no goes green.
32. Each call the design says can hang has its own case, or a reason why not. A check that runs at two points in a pass
    gets, at each, a case the other can't see. For each way to put a setting back, ask whether it still works when the
    card can't be written.
33. When a direction can flip, find every place that adds a correction, and give each its own case.
34. A wall that reads names lists every way the language can shorten a name before its rows are written, and a
    hand-check line carries an example shown to compile.
35. In a table of faults, check that each fault can do every step of the test. One that lasts until a new start can't
    come back.
36. A trial that moves or changes something real names who puts it back if the script under test ends early, and ends
    by checking that it is back. A try by hand never touches what the person owns, such as the recycle bin: it works on
    what it made itself, and clears away only that. Anything broken on purpose is signed or enrolled with test keys only.
37. Say what happens after a fail, so nobody repeats a test until it passes. After an agent's miss, fix its words
    first. If the criterion itself was wrong, say what the miss scores under the new one, and keep the old mark on
    record. A test meant to go red later names the step that turns it red, and that step may do what the test asks. A
    bench that comes before the reviews ends with a table: what changed since, and which run is done again.
38. When two owners' words are merged into one rule, each owner checks their tests against the merged words, since a
    merge can loosen a clause one draft held. Search the plans for a new case's name before you give it, and when a
    case moves to another file, check that each row saying "as in" still points at something that file can run. When code
    moves, check that each test that finds its target by that code still reads the right thing.
39. For a web program, ask the program itself for its addresses, and try those its list doesn't show too, such as a
    library's own. Compare a shut address with one that doesn't exist, letter for letter, headers too. Try it all in
    `Development` as well, where .NET does more by itself. For each web test, say which program was started, and what .NET
    looks up by that program's name, such as its list of page files, since a test's own program has another name.
40. A row whose result depends on another repository's release has both results written down: the one with the release,
    and the one without it.
41. When a plan is cut into parts, list every check with its one home. That includes the checks of a part that has no
    page yet, and those picked since the approval.

## Checks

A deliberately incorrect result must fail. Report the denominator, missing observations and uncertainty
where relevant. Preserve failing examples and identify which revision must be retested.

A missed event is counted only against a stimulus the test caused or a second sensor that saw the same thing. Without
one of them nothing was missed that anyone can show, so the plan says what cannot be counted and leaves that rate
unmeasured, never zero.

## Handing it over

Return a table of requirement, fixture, expected result, failure signal, owner and evidence still needed.
The builder of the code writes the failing test first. A probe of an agent's configuration, such as a guard, a tool
grant or a preloaded skill, is one live call that must be allowed and one that must be refused, each named in the
table. Report any physical trial separately.

## An example

For an Eye fit check, a matching CAD dimension verifies the model only. Record the expected gap and leave the measured fit open until an actual print is inspected.

## References

- [NASA verification](https://www.nasa.gov/reference/5-3-product-verification/)
- [NASA validation](https://www.nasa.gov/reference/5-4-product-validation/)
- [Evaluating agent behaviour](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents)
