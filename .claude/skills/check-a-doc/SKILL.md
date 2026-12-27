---
name: check-a-doc
description: Checks a doc in Nagwag's repository claim by claim against what does it, the code, the test that holds it, the bench for hardware, and the decision record or the framework's ADR it names, and reports a verdict for each. Use when Louis asks whether a doc in Nagwag is true, still true or matches the code, as in "is docs/architecture true?", "check record 0010 against the code" or "check the device service's doc". Holds how a doc is read claim by claim, where each claim is checked, the verdicts, the claims table, and where each verdict sends the work. How a doc reads, and its rewrite, is write-the-docs'.
---

# Check a doc

This skill reads a doc one claim at a time and asks of each: what does it, what holds it, and does the doc say it
the way it is? It only reports. How a doc reads, and every rewrite, is `/write-the-docs`. Five stops come first.

1. **The code is the truth, and the bench for hardware.** A claim is checked by reading the code that does it, or
   the record of what the bench showed, never from memory, a summary or another doc. A doc that disagrees is what
   changes.
2. **Never change code to match a doc.** Code that looks wrong is a finding for its owner (`/put-a-finding`), or a
   fix through `/fix-a-bug` on Louis's word.
3. **It only reports.** No doc, record or code is changed here. The fixes are listed in the claims table, and once
   picked they go to `/write-the-docs`.
4. **Not built is not false.** A doc of a design not built yet is checked against the design, not against code
   that isn't there. Its unbuilt claims are "Not built yet", never "Doc wrong".
5. **Say what could not be checked.** A claim you could not find, or could not run, is marked so, never passed
   ([the docs rules](../../rules/docs.md#what-every-doc-is), "true to the code").

## The steps

1. **Make a mechanical pass, before any reading.** Compare every name in backticks with the code, and every row of a
   *Structure* table with the files. Leave `.claude/worktrees` out of this and every later search, since it holds whole
   other checkouts.
2. **Read the doc** top to bottom, its opening note, and the decision records and plan it links.
3. **List its claims.** One row for each sentence that says Nagwag does, has or needs something: a device, a
   tool, a topic, a setting, a type, a number, a limit, an order, what a failure does. Leave out the doc's own
   framing.
4. **Find where each lives** (the next part), and open it. Write the file and line, or the record and its part.
   A count, such as how many conversations an eval holds, is counted again in the file that holds them, even when no
   name in the sentence changed.
5. **Find the test that holds it.** Search the tests for the type, the setting or the behaviour, and name the test.
   When no test holds it, the cell says "none".
6. **Give each row its verdict** (the table below), and write the claims table. Keep the count of each verdict, held
   and wrong among them, as you go.
7. **Send each row on**, as its verdict says, and hand the table to Louis.

For words that wait for a step, say which step makes them true, what could make them untrue before the next change, and
whether they leave out a limit the plan holds.

For a planted mistake's result that you can't run yourself, say whose measure it is. Follow the mistake through the code
to each test said to fail, and check the reason given for each as well as the count.

## Where a claim is checked

| A claim about | Is checked in |
|---|---|
| What Nagwag's software does | The code in `src/`, read that day, at its `file:line`, and the test in `tests/` that holds it |
| What a real device did | What a bench step wrote down: its commit, the write-up, or the project doc's differences from its pretend twin ([decision record 0001][n0001]). A maker's data sheet says what the maker claims, never what the bench showed |
| A design not built yet | The decision record or the plan the doc names. The architecture pages say so in their opening note, and a decision record is a rule for code to come |
| One of Nagwag's decisions | Its decision record in `docs/adr/`, named "decision record 00xx" and linked |
| One of the framework's decisions | The framework's ADR on louis-agent's `origin/main` after a fetch, naming its commit, written "the framework's ADR 00xx" with its full link |
| What the framework's code does, such as what a chat prints or a stop says | louis-agent's source at the release Nagwag takes, in a read-only checkout, naming its commit. Held only when a test there or here holds it |
| Something we don't own, such as a board, a package or a protocol | Its own docs, read on the web that day and linked; "Not stated" where they don't say |

## The verdicts

| Verdict | It means | What follows |
|---|---|---|
| Held | The code does it and a test holds it, the bench record shows it, or the record it names says it the same way | Nothing |
| Doc wrong | The code, the bench record or the named record says something else, or the thing no longer exists | Rewrite the sentence with `/write-the-docs`, keeping every other fact |
| Not built yet | The doc describes a design not built yet, no code does it yet, and the record or the plan it names says it the same way | Nothing now. It is checked again when the part that builds it lands, and the doc's note goes then |
| Not proved | The code does it but no test holds it, or a device claim has no bench record | A finding: a test is code, so it is Louis's step. For a device, ask him for what the bench showed |
| Not found | Nothing does it, and the doc says it is built | Leave it out of the doc, or say it is planned, in the plan |

## The claims table

The report is one table, one row a claim, in the doc's order:

| Claim (the doc's words) | Where it lives | Test | Verdict |
|---|---|---|---|

A claim is quoted short. *Where it lives* is a `file:line`, a bench record, or a record and its part. A cell with
nothing found says "none", never left blank.

## Checks before it is shown

What no test holds is checked by hand, and the report says each holds
([the list in tests.md](../../rules/tests.md#what-is-still-checked-by-hand)).

- Every claim in the doc has a row, and the count of rows and of each verdict is said.
- Every `file:line` was opened in this session, and every test named exists. No line is written for code that
  isn't there.
- Each "Not found" was searched for by its name and by what it does, not only once.
- No "Held" for a device rests on a data sheet alone.
- Every framework decision is "the framework's ADR 00xx" with its link, and every Nagwag record is linked.
- Nothing was changed: no code, no doc, no record.

## Handing it over

Show Louis the claims table, the count of each verdict, and the findings, each sent to its owner on its own
(`/put-a-finding`) and shown with the pick taken. On those picks, the doc fixes go through `/write-the-docs`, one doc
area to a pull request, through
[`/ship-it`](../ship-it/SKILL.md).

## An example

The first row is the framework's, from its `src/docs/guides/debug-and-logs.md`, read at `d4f13bda`. The second is
Nagwag's, from [how the parts talk](../../../docs/architecture/how-the-parts-talk.md).

| Claim | Where it lives | Test | Verdict |
|---|---|---|---|
| `Agent:LogContent` set to `full` shows the values | `LouisAgent.Core/Config/AgentOptions.cs:80`, `Logging/ToolCallRecords.cs:26` | `LogContentTests` | Held |
| "Two kinds of traffic run between the brain and a device" (line 11) | none in `src/`; [decision record 0002][n0002], *Decision* | none | Not built yet |

The framework's own copy of this example names `AgentOptions.cs:71`. On `d4f13bda` that line is another setting,
and `LogContent` is on line 80. That is why every `file:line` is opened that day, never copied. The second row has
no code yet, the page's note says so, and record 0002 says the same, so it waits for part 2 and is not wrong.

## References

- Daniele Procida, [Diátaxis: reference](https://diataxis.fr/reference/): reference follows the shape of the
  machinery it describes
- Jared Bhatti and others, *Docs for Developers* (Apress), and [their interview](https://stackoverflow.blog/2022/06/21/an-engineers-field-guide-to-great-technical-writing-ep-455/):
  "good documentation tells the truth and builds trust"
- The framework's [write-the-framework](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/write-the-framework/SKILL.md),
  at `d4f13bda`, rewritten here without its pages
- [Decision record 0001][n0001], the pretend twin and the bench, and [decision record 0002][n0002], used in the example
- [The docs rules](../../rules/docs.md#what-every-doc-is), true to the code

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0002]: ../../../docs/adr/0002-tools-over-mcp-events-over-mqtt.md
