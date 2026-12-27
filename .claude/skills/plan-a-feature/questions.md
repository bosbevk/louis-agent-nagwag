# The questions every Nagwag plan answers

Detail for [`/plan-a-feature`](SKILL.md), part of *Research before you write it*. Read it before you write the
steps of a plan, and answer every question that reaches the work, in the plan.

- Which model and effort does each kind of work take? Every plan names them
  ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 3).
- Does it touch a device tool? Then its pretend twin's test comes first in the steps, and the real device's after
  ([decision record 0001][n0001]).
- Is it a hardware part? Then its done-when includes the bench proof, with each difference from its pretend twin
  written down ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 8).
- Does it add, remove or rename one of the five programs? Then the same step changes `hosts.md`'s paths,
  which `ProgramsTests` holds ([repo-map.md](../../rules/repo-map.md)).
- Does a step put a new setting in a build file, or add a new kind of file? Search `tests/Nagwag.Rules.Tests` for its
  name first. Build files are held to a list of what is allowed, `BuildFileAllowList`, so a name that isn't there is
  refused.
- Can a step reach the siren, a relay or the armed state? Then that step names its boundary review
  ([docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops), and decision records [0004][n0004], [0006][n0006],
  [0010][n0010] and [0014][n0014]).
- Does the work run real hardware? Name the record's exception that covers this part's id and its hardware, such as one
  of decision record [0004][n0004]'s. With none, write the words it needs, which wait for Louis's yes.
- Does it need a part? Every part is printed at home or bought in South Africa, read on a South African shop's
  own page that day ([decision record 0001][n0001]). A part only an overseas shop has is a finding.
- Does a motor work through gears? Then say whether each angle is the motor's or the part's.
- Does it copy a helper, such as a test project's own? Then the plan lists every copy there is, on `main` and on each
  open branch too, found with `git grep -l <its name> <branch>`, one branch at a time, and says whether they become one.
- What does it change on the real device, and what does the real device do on the day each part merges? When a step
  makes a dependency required, say what the real composition hands over until the step that brings the real one.
- Does it add log lines? List the log lines the plan adds. A new line the chat says by itself is held against those
  already there.
- Which record sentences does it make true, and which "Not built yet" does it make untrue? Each sentence gets the step
  that makes it true, and that step lists each place in `docs/architecture/` and `.claude/` that makes the same claim.
- Which words has Louis approved that no record holds yet? Look for them in the plans that wait to write them, and name
  each one this plan clashes with.
- Does a sentence say that something is let go? Look up who holds it, and give the step that makes the holder the test.
- Does a case end "like another"? Read that other ending in full, and check that the step has all it needs.
- Does it add a lock or a switch? Search the later plans for "anything else" rules that would fall under it.
- Does Louis run a check by hand? Give him its exact command, already tried as he will type it, in a plain window: a new
  one, with nothing set up in it by the session. A planner that may run nothing names it for the session to try, and
  says it is untried until then.
- Does it buy something? Each buy says what the part is for, whether it is bought, and which order already holds it, so
  nothing is paid for twice. Prices and totals stay on the order list alone.
- Does it change what a number in a log means? Then say whether earlier measurements that use it come first, or the log
  keeps the old number too.
- Does it split a part? Search for every plan that waits for one of its steps, every test that assumed the order, and the
  repository for its cases' names as well as its number. Before a review, search the plans for this part's id, list what
  each page expects of which step, and read each *Done when* line against the table it sums up.
- Does it wait for another plan? Read that plan's own answers that day, for each wait: a yes may have been given, or the
  plan may have found something new since.
- Does it wait for a release in another repository? Name the release, say whether anybody has approved it, and say what
  happens if it never comes, or comes without a part this plan needs.
- Does it add a machine or a job to GitHub's checks? Name the step that adds it.
- Does a step raise a package's version? Name each of our projects that takes the package, read from the project files,
  and say whether the Eye's own program changes with it.
- Does a step use a part that only a later step or another repository brings? Say what stands in for it until then, and
  what Louis reads on the screen meanwhile.
- Did a reviewer close a finding on a condition? Name the step that holds that condition.
- Does it say that Louis "is asked again"? Name who looks, when, and by what sign, each time it says so.
- Does it carry work to a later part? Put the words on that part's issue in the same fold, not only in this plan. A
  question that outlives the plan goes in the row of the later part that must answer it.
- Does it ask Louis something? Each question names what rests on it and when it is needed. One that nothing rests on yet
  goes in a later list.
- Does it put work or files on a device? Then its *Design* names each loop with a deadline that shares the machine, and
  who makes each folder, with which rights ([`/design-a-system`](../design-a-system/SKILL.md), steps 25 and 6).
- Is there a date the work is counted against, such as a demo? Look in that count before his first page is written, and
  say on the page whether these steps are in it.
- Does a page need another owner's words, such as a record's new text? Link the one source, never a copy, and say in the
  page's own words what it needs from them.
- Does it show a screen? For each line, heading and button on it, name every way into that state, and what in the code
  knows the words.

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0004]: ../../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[n0006]: ../../../docs/adr/0006-what-nagwag-may-do-alone.md
[n0010]: ../../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md
[n0014]: ../../../docs/adr/0014-only-the-sirens-board-switches-the-house-siren.md
