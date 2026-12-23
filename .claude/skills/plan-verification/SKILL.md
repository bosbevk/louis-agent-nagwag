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
5. A test that guards a race needs a sure sign that the work has started, and each guard is seen red by its own seeded defect
   and, for an assert of absence, by that defect made late, so it acts after the point a hasty assert would look.
6. When two owners' words are merged into one rule, each owner re-checks their tests against the merged words, since a
   merge can loosen a clause one draft held.
7. Check that each test's ports and fakes exist at its own step, in the code or an earlier step. A hand read on the
   bench never asks for a line, port or sound card that the driver under test holds.
8. When a later step adds a second protection, go through each earlier planted mistake again: the new one may hide it.
9. Make each limit on time say what it counts: moving, holding, or power on.
10. Check that a run made to fail on purpose really creates the fault.
11. Set each mark well under the largest effect the fault could have.
12. When the twin and the driver share a conversion, write the expected raw value out in the test.
13. Say what happens after a fail, so nobody repeats a test until it passes.
14. When a mark rests on a sum, write down the case it was worked out for, and check it against its other cases.
15. When a direction can flip, find every place that adds a correction, and give each its own case.
16. For each part that reads ok, say what last proved it, and how long ago that may be.
17. Before you write a planted mistake down, follow it to the assert, and name anything on the way that gives the same
    result.
18. Look for "nothing happens" only after the time when it would have happened, and end the case with the thing
    happening. Where "nothing" on a meter is a pass, a row before it proves that both tips make contact, not only one.
19. A test that is meant to go red later names the step that turns it red, and that step may do what the test asks.
20. When a guard's death and the work it guards give the same result, the test asks for the guard's own words.
21. In a table of faults, check that each fault can do every step of the test. One that lasts until a new start can't
    come back.
22. Before a "the newest one" test leans on a fake, check that the fake can give two different answers.
23. Follow each planted mistake to its check on every system the test runs on, Windows and Linux.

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
