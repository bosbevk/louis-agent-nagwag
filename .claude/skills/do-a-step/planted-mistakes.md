# Seeing a test fail, and planted mistakes

Detail for [`/do-a-step`](SKILL.md), *Test first*. A planted mistake is a fault you put into the code on purpose, to see
a test go red. Read this before you plant one, or write a test that waits, runs on its own thread or walls off a method.

## The red run

Save the red run's whole output, and quote its assertion lines from there. A red case inside `Assert.Multiple` can hide a
throw from the trx's message, so read each failed case's stack trace too (N2.2.1.2.4's L1).

A test that is green before the code, such as a check of a guarantee that already holds, is named in the hand-back with
the plant that proves it. So is one that passes on the stubs. Seed the mistake in the tree with Edit, see the test fail,
name its red output, and take it out. Or prove it on a changed copy in your own scratchpad folder, then remove the copy.
Where a case has two checks, put the count at the part first, or the other check hides it.
Before the step is handed back, each case that was green from the start has gone red under some plant.

A test of code that may call `Assert.Ignore` catches it, or its red run reads Skipped and CI stays green.

A test that counts a tool's answers also shows a failed one. A call that threw still comes back as an answer, with its
fault in `FunctionResultContent.Exception`, so a bare count takes it for a good one.

## Planting and taking out

A plant counts only when the run's output names the test that failed. Plant and revert whole lines, never a split one,
each carrying your mark (one word). Change only marked lines, and search for the mark after each revert, before the next
plant. A search misses a lost or unmarked line, so after the last revert read `git diff` of every file you planted in,
and the whole `src/` diff once more. A file you touched only to plant in shows no line in `git status`.
Never plant a type's default value (0, false, null, an enum's first member): the test may pass for the wrong reason.
Plants that hit different rows may share a run. Name each plant's row before the run. A new file shows nothing in
`git diff`, so keep a copy of it before the first plant, and compare the source with its kept copy byte for byte after
every round, not only at the end (a failed undo was caught that way in N7.7.2 step 2a).

While another agent works in this checkout, plant only in a file your step owns, and say when the plants were in. A file
planted in `src/` for one run, to see a check over the real `src/` go red, is deleted by its full path, with no `cd`
before it. A plant that blocks runs against one named test with `--blame-hang-timeout`, since on Windows a `timeout`
leaves the test host running. A plant that ends a loop gets a round of its own.

## A plant that stays green

It says one of two things. The test is wrong: mend it, then plant again. A planted mistake that goes red on the real
thing and stays green on the fake means the fake's test is too blunt. Or the code is not needed: find what hides the
mistake, then remove the code, or add the test that shows why it is there. Try removing it before you write a test for it.

When one test covers several causes, plant a mistake in each cause's own line, from a state where no other protection
acts. When an order or a priority changes, plant the new order alone first, with every caller still asking the old
question.

## Waits, threads and clocks

A test waits through a helper that asserts it finished within the wait, and a wait for something that never happens ends
in an assertion that names it, so red fails on an assertion, not a timeout. Code on its own thread (`Task.Run`): move a `FakeTimeProvider` one tick short of the deadline, let real time pass
briefly, then move the last tick (N7.5). A test of a fitted driver waits on `StartupSignal`, not `ApplicationStarted`.
A test that says "not yet" checks the thing itself, such as the stop, and not only the call that ends after it. A test
that fails only by chance gets the delay that makes the race certain: the old test then fails, the new one passes, and
the new one still fails when what it waits for never comes. `FakeTimeProvider`'s local time is UTC by default, so set its
local zone away from UTC before a test that says a time is UTC.

When a step moves work to another thread, run the tests once with every such call made late, longer than the tests' own
short waits. One such run finds what twenty plain runs find by luck.

A git read is the only command in its Bash call, since the git guard refuses a chain after it.

## Walls, rule tests, deletions

When a plan relies on a build check, plant the mismatch first, before anything is built on it.

A wall test, one that reads compiled code for who may call a method, proves each kind of catch with a caught case: a type
of its own that holds only that offence, in a `CaughtCases/` folder beside the wall, asserted by its name. Nested in the
wall's class it is charged to the class, which already calls the target (N2.2.1.2.4's L1).

A rule over committed files is first tried on the files already there.

A rules test the repository already passes is proved red by stubbing its readers to find nothing, so its planted cases
and self-check fail. With no code to stub, prove each planted case by an exact expected list, a passing case beside each
failing one (`AgentPointerTests`). When a stand-in already meets a rule test, misname its row once to see it red, and say
so.

For a rule with several exceptions, list its branches and name the row each would turn red. A branch with none gets a row.

A deletion's test first is a list that names what goes, changed first and seen failing on the thing still there. A removed
test case only stops running, so it can't fail: when a list is all there is, say so when the step is shown. A test that
must stay quiet can't be seen failing first either: name it as one when shown, and prove it with a seeded defect. A step
that changes a rule searches the tests for each case pinning the old one, and names them.

---
[The skill](SKILL.md)
