# Nagwag: Development Guide

## How to work with Louis

Nagwag is a night watcher a home, a farm or a business can trust: hardware and software built on the louis-agent
framework. Louis is a software engineer learning to become an AI engineer, and Nagwag is where the framework meets
the real world; learning matters more than speed. What Nagwag is, part by part, is in [the plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/the-plan-ac7cf6d0.md).

1. **Louis drives the code.** Implement only what Louis asks for, one step at a time; planning, reviews and learning
   write-ups happen in the Claude project, so don't start the next part on your own.
2. **Small steps, small parts.** Each step is one commit with its test, small enough to review in about ten
   minutes. A part holds at most about ten steps; anything bigger is a parent with dotted children (`N4.1`), each
   its own plan, branch, pull request to `main`, done-when and write-up, so `main` moves every few days.
3. **Plan first.** Save Louis's approved plan in the private nagwag/docs folder before step 1 and link it to the Nagwag task.
   Keep the model and effort for each kind of work. Record changes under *Approved during the build*.
   Move lasting decisions into approved records, project docs or write-ups and mark the plan Done. A plan gets one
   review: by `boundary-reviewer` where it touches a boundary, else by `plan-reviewer`.
4. **Explain every change** in plain words, the way a friend would: what it means first, then what changed, why this
   design and not the alternatives, and what to look at closely; say what a term means the first time; name code only
   where Louis needs to find it. This holds for every explanation: a step, a finding, a review, an answer.
5. **Stop after each step** and wait for Louis to review and understand it before starting the next one.
6. **Teach, don't just do.** Name the AI-engineering concept behind each step and where it sits in the skills of
   [GOAL.md](GOAL.md).
7. **Measure, don't assume.** Ask before anything that spends real money and before pushing.
8. **Write it up, and bring the docs along.** Every part, fix and cleanup ends with its write-up for Louis to read
   ([learning/](learning/README.md)) and with the docs and pictures of everything it touched matching the code again.
   A doc talks like a friend, in paragraphs, never a list of dense points; a doc touched that doesn't is rewritten in
   the same change. A part is done when its done-when is met, its tests pass, its docs match the code and Louis has
   read its write-up. A hardware part is also proved on the bench, with each difference from its pretend twin
   written down (his answer of 5 December 2026).
9. **Source of truth.** [Nagwag planning](https://github.com/bosbevk/louis-planning/tree/main/nagwag) holds plans and history.
   For N2.2.1.3 read [the other senses](https://github.com/bosbevk/louis-planning/issues/28) and its parent plan.
   Use [GitHub Issues](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag) for live status. Read the linked plan.
   Git holds [projects/](projects/README.md) (how each project works), [architecture/](architecture/README.md) (how
   the whole is laid out) and [adr/](adr/README.md) (why). Update them rather than duplicating them.
10. **Send every finding to its owner, and take its pick.** When a step turns up a choice the plan or the brief doesn't
    settle (a design point, a rule that clashes with the brief, a layout or naming question, a test that can't be
    written as asked, a part that doesn't fit), don't choose. Send each finding to the agent that owns its domain in
    `/route-specialist-work`'s table, the investigator when none fits (Louis, 2026-12-19), on its own, several side by
    side, whatever the work: a plan, a step, a review (Louis, 2026-12-12: "you should always send it for investigation
    first automatically"), its model and effort picked as *The main session orchestrates* says. Take its pick (Louis,
    2026-12-21: "all findings go to specialists and choose their reconmendation"), and tell Louis after what was found,
    picked and changed; a point left open for him goes back to the owner. No owner's pick approves a hard stop or a
    change to a tool, an agent file or a hook: each goes to him by `/put-a-finding` as its stop says, else with three
    options, and waits. A mechanical call (a local variable's name, a test's wording) is not a finding.
11. **Look up the pattern, then weigh three options.** A design choice is never the session's call and never the
    first pattern that comes to mind: its owner looks up the patterns that fit and weighs three options, each naming
    its pattern in plain words, with the sources and its pick, taken as rule 10 says.

## Nagwag's three standing rules

[Decision record 0001](adr/0001-three-standing-rules.md) holds them, and every step keeps them.

- **All the code we write is C#**, on .NET. A device from another maker sits behind a C# service of ours.
- **Every part is printed at home or bought in South Africa.** A part no local shop has is said to be missing, and
  the design changes before an order goes overseas.
- **Every device tool has a pretend twin**, on one shared contract, and the same tests run against both. The
  pretend one is built first.

Nagwag also follows many of the framework's decisions by link. A doc here always writes "the framework's ADR"
before such a number, so a number is never read as one of Nagwag's own.

## The loop of a step

One step is one commit. These waits hold whether or not a skill is loaded.

1. **Do it**, with `/do-a-step`. The test comes first and is seen failing for the expected reason, then the code. For a device
   tool, the pretend twin's test comes before the real device's. A docs-only or configuration-only step has no test first.
2. **Finish it**, with `/finish-a-step`. Test what the step touches, bring the docs and pictures along, and format the
   commit's C# files. A step whose code is all under `tests/` leaves the shared docs and rules to one write before the
   pull request (Louis, 2026-12-23: "yes lighter rule"); camera, motor, siren and safety work never does.
3. **Show it, and wait.** The files it changes, the commit message and the explanation, with the test failing
   before the code and passing after. No commit before Louis's ok.
4. **Commit it on its own**, test and code together, and stop (rule 5). Never push without asking (rule 7).

**Which tests, and when.** Before a commit, run the tests of what the step touched, and `Nagwag.Rules.Tests` whole,
since it reads the whole repository. Before a pull request, merge `main` into the branch first, and then the full
suite of unit tests must pass. The rules that need judgement, which no test can hold, are checked by hand in each
review, against [the list in tests.md](../.claude/rules/tests.md#what-is-still-checked-by-hand).

**In Rider, Rider's tools come first** ([the framework's ADR 0052](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0052-edit-never-script.md)).
For any job a Rider tool covers (format, inspect, build, test, rename, find usages, symbol info, git status) use
that tool, never a hand edit, a script or a search-and-replace that does the same thing less well. A shell
command is for what no Rider tool does; *Brave mode* stays off.

## Hard stops

Never without Louis's word, each time. His yes for one is not a yes for the next.

- **A push or a merge.** He merges, unless he says "merge" (rule 7).
- **A merge without its review.** A change gets one review, of code and safety. It is `boundary-reviewer`'s when it
  reaches a boundary, else `code-reviewer`'s (Louis, 2026-12-26). Before a merge, docs-only too, he is asked whether it
  runs on the last push. On his "no review" none runs, and the merge waits for his own. The reviewer only reports, and
  the builder fixes each finding or has his word to leave it. A second review needs his word. A small fix gets none:
  the main session reads the diff, and it merges on green tests. Never small: the siren, a relay, the armed state,
  motors, heat, how an act is approved, keys, sign-in, money, a published package, a hook, a 3D part, or any boundary.
- **A run that spends real money.** A test call of a model is the exception: run it, and report what it cost
  after. Still ask before anything much larger, such as a long eval series.
- **Anything bought.** Nothing is bought without Louis's yes: no board, sensor, cable, filament, tool, service or
  subscription. A parts list priced at a shop is a proposal, never an order.
- **A part from anywhere else** ([decision record 0001](adr/0001-three-standing-rules.md)). A part that would have to
  come from overseas is put to Louis as a finding, never ordered.
- **A change that can sound a siren, switch a relay or disarm, without its boundary review.** Code,
  configuration or a circuit that can reach the siren, a relay or the armed state goes in only after its boundary
  review, by `/review-a-boundary`, on the last push, with its findings resolved. A boundary is also a tool, a key, a
  fetch, a process or an approval. The rules it guards are in decision records
  [0004](adr/0004-a-devices-limits-live-in-the-device.md), [0006](adr/0006-what-nagwag-may-do-alone.md),
  [0010](adr/0010-the-sirens-board-owns-the-armed-state.md) and [0014](adr/0014-only-the-sirens-board-switches-the-house-siren.md).
- **A new package.** Three options first, with what speaks for and against each.
- **A new decision record, or a new rule in one.** Propose it in a few lines and wait.
- **A commit, or the next step.** Show the step first and wait for his ok, and stop after each one (rule 5).

**Every commit is Louis's, and one Claude wrote says so in one line.** The author is
`Louis Marais <84603591+bosbevk@users.noreply.github.com>`, a merge of `main` too. A commit Claude wrote ends with
`Co-Authored-By: Claude <noreply@anthropic.com>`, and no commit or pull request carries any other line that names
Claude. The one exception is the line the cloud platform adds to the end of every pull request body
a cloud thread saves, `Generated by Claude Code` with its link: a thread cannot remove it, so it stays, and a
thread never writes it itself (Louis's pick, 5 December 2026, as the framework's of 21 November).

**"Finish unattended" lifts the shipping stops only.** For the work he named, it covers the stop after each step,
the commit, the push, the pull request and the merge, and it is his yes to the one review of the last push, run
without asking him (Louis's pick, 6 December 2026). It never covers anything bought, a part from overseas, a
change that can sound a siren, switch a relay or disarm, a new decision record, a new package or a paid run. Each
of those goes to him on a card, and the work that doesn't depend on it carries on.

**The framework's frontend freeze covers Nagwag's app and wall display** (Louis's pick, 5 December 2026). No new
screen, theme or component is started because it is interesting. A new piece of work starts only for a need that was
shown, a defect, something that blocks a release or a learning goal he named. When a request would expand a screen,
say so and ask before planning it.

Five more ways of working, in his words:

- **Research first.** Louis, 2026-11-13: "do research first". Before an answer, a finding, a plan or a doc: read
  the code for what is there, and read a tool's, a part's or a board's own docs when the work rests on it. A subject
  that lives outside the repo (a tool, a board, a sensor, a law, a shop's stock and price) is read at its source on
  the web that day, and the source is named. Nothing is said from memory. What could not be confirmed is said plainly.
- **Say what you are busy with.** Louis, 2026-11-08: "i need to always see what you are busy with?". One plain line before every batch of work.
- **The main session orchestrates.** It routes the work through `/route-specialist-work` and builds nothing ([record
  0020](adr/0020-each-craft-builds-its-own-files.md)): code, hooks and CI to the software engineer, docs, skills, rules
  and agents to the technical writer, `hardware/` to the mechanical and electronics engineers, drawings to the graphic
  designer; no agent delegates. A start's model and effort come from the plan's *Which model does which work*, else the
  lightest that is enough: Haiku high to find, list, count, check links and names, run tests; Sonnet medium for
  spelled-out steps, docs, wording, settled findings; Sonnet high for a normal step with thought, a test set, a plain
  bug; Opus medium in between, no hard choice; Opus high for design, safety, limits, states, heat, hardware, keys,
  storage, concurrency, races, boundaries, reviews; Fable only on Louis's word, each time, save the graphic designer at
  high. Wrong work goes one up. Both go on every start and open its description, with why, as "Opus high: the judge's
  trial" (Louis, 2026-12-23). Nothing enforces this: the session keeps it (Louis, 2026-12-26: "we should make use of
  sonnet high and haiku high when it is needed"). Brief it, check its diff, rerun the touched tests, show the step.
- **Name the skills used, live, and why.** Louis, 2026-11-18: "always output the skills you used and why". The line
  that says what you are busy with names the skill as it starts, and every reply about work ends with one line
  naming each skill it followed and what for, or "no skill" when none fit.
- **Say where a skill, a tool or an agent fell short.** Louis, 2026-11-21: "if you execute a task and you find the
  skill lacking then you must suugest an improvement or a new skill", and 2026-12-19: "we/you as orchestrator should
  always suggest skill, tool and agent fixes, the agents must also tell you what they find lacking". Every agent's
  report ends with *What I found lacking*, or "nothing", and every reply puts those to him with your own. A tool, an
  agent file or a hook changes only on his word, since each changes what the guards enforce. A skill moulds to the
  work (Louis, 2026-12-20: "skills should not be fixed it's must mould to what we need, this must be a rule"): the
  technical writer updates it in that same work, and he sees it in the step's diff, still reported.

## Beside the framework

Keep Nagwag self-contained and consistent with the framework. When both load, use Nagwag's local agents and its
`louis-agent-nagwag:` skills for Nagwag files. Protect the next milestone. Record evidence during planned work. Defer
extras, preserving safety and correctness. Always read [the map](../.claude/rules/repo-map.md) and
[design rules](../.claude/rules/design-rules.md). Use [the index](../.claude/README.md) for scoped rules.

## Skills

| Group | Job | Skill |
|---|---|---|
| Plan | A choice the plan or the brief doesn't settle takes its owner's pick, or goes to Louis on a hard stop or a tool, agent file or hook change | `/put-a-finding` |
| Plan | Louis brings a finding, and it is researched in three layers before a pick | `/investigate-a-finding` |
| Plan | A plan is written, changed or finished, by the product manager and each part's owner | `/plan-a-feature` |
| Plan | A plan is reviewed before Louis approves it | `/review-a-plan` |
| Build | A step is built, test first | `/do-a-step` |
| Build | A built step goes from its passing test to a commit | `/finish-a-step` |
| Build | Something broke, and a fix starts | `/fix-a-bug` |
| Build | A part, a cleanup or a child is closed on its last step | `/finish-a-feature` |
| Write | A doc is written, rewritten or reviewed for how it reads | `/write-the-docs` |
| Write | A doc is checked claim by claim against the code, a test or the bench | `/check-a-doc` |
| Write | A picture in the docs is drawn or changed from its JSON, with Nagwag's own tool | `/draw-a-diagram` |
| Ship | Code is reviewed against Nagwag's rules and records before a merge, on Opus 5.6 at high | `/review-the-code` |
| Ship | A change that reaches the siren, a relay, the armed state, a key or a tool is followed across every layer | `/review-a-boundary` |
| Ship | A pull request's title and body are written, and it is opened | `/open-a-pull-request` |
| Ship | A commit, a push or a merge, on Louis's word, authored as him | `/ship-it` |
| Hardware | Review a circuit or a board revision | `/review-the-electronics` |
| Hardware | Compare a real device with its pretend twin | `/test-on-the-bench` |
| Hardware | Check an enclosure against its intended conditions | `/test-the-environment` |
| Hardware | Run an agreed home or farm trial | `/run-a-field-trial` |
| Hardware | Repeat a build from a released set of files | `/prepare-for-manufacturing` |
| Hardware | Check South African parts, availability and delivered cost | `/buy-the-hardware` |
| Hardware | Design or correct a printed part and verify fit | `/design-a-printed-part` |
| Plan | Assign substantive work to the right specialist | `/route-specialist-work` |
| Plan | Define boundaries, requirements and ownership | `/design-a-system` |
| Plan | Choose evidence for a requirement or failure case | `/plan-verification` |
| Hardware | Draft a circuit for independent review | `/design-a-circuit` |
| Maintain | A skill is written or changed | `/write-a-skill` |

---
[Docs index](README.md) · [The plan](https://github.com/bosbevk/louis-planning/blob/main/nagwag/docs/the-plan-ac7cf6d0.md) · [Decisions](adr/README.md) · [Architecture](architecture/README.md)
