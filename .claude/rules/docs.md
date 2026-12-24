---
paths: ["**/*.md"]
---

# Docs: the how of every rule

Loaded when a `.md` file is read or edited. The index of every doc is [docs/README.md](../../docs/README.md).

The rules come in this order: what every doc is, where a doc goes, the docs that have a lifecycle, decision records,
the records, links, and how big a file that Claude loads may be.

## What every doc is

- **True to the code, nothing invented** (Louis, 2026-11-13: "always make sure docs are 100% correct and nothing
  invented which is not there", "if something the ai is typing makes him unsure he must check the code first").
  Every statement in a doc is something the code, a test or a recorded decision shows. How:
  - **Unsure of a sentence: open the code and read it before writing it.** Memory and a good guess are not a
    source. That holds most for a detail: a number, a limit, an order, a name, what happens on a failure.
  - **The why of a design is looked up, never guessed.** A doc may say "so that…" only when that reason is
    written in the code's own summary, in a decision record, or in Louis's words. If it is in none of them, leave
    the reason out. A reason that only sounds right is an invention.
  - **What you could not confirm is left out, or said plainly as not known.** That is anything you did not
    find in the code, a test or a recorded decision: something not built yet, or something you could not run
    or see for yourself. Never write a confident sentence over the gap.
  - **A rewrite keeps every fact** of the text it replaces, and checks each one it restates. Simpler words must
    not change what is said: "the chat portal" is not "the handoff from an admin screen to the chat".
  - **Say what is there today.** What is planned or being built belongs in the plan, not the design doc.
- **Explanatory and detailed** (Louis, 2026-11-13: "it must be explanatory and detailed"). Teaching is not
  thinning. Each part says what happens, how, and why it is built that way, with the particulars a reader needs
  to act: the numbers, the limits, the order things happen in, what a failure does. Shorter sentences, not fewer
  facts.
- **A doc teaches, in the order a reader needs it** (Louis, 2026-11-13: "our documents must read in order for
  people to understand, like you are a teacher teaching people not just a robot index", "it should not be
  difficult to follow"). Someone new reads it once, top to bottom, and can then say what the thing does and how a
  request moves through it. How:
  - **Open with what it is for** and who uses it, in a few plain sentences, before any name of code. Then say how
    the doc is laid out, so the reader knows where they are going.
  - **Walk the main path as a story**, one step at a time, each step building on the one before: what happens,
    then why it is built that way. A picture sits where its part of the story is told.
  - **One idea to a paragraph**, under a heading that says the idea. An example comes before the rule it shows.
  - **A name of code comes after its idea**, only where the reader must find it, never several in a row. The full
    list of types and folders is a table at the end, marked as the place to look things up.
  - **Ids and record links close a section** (*Decided in:* N2.3, decision record 0006). They are not wedged into
    a sentence.
  - **A project doc keeps its shared sections**, the ones the framework's projects' index lists under
    [*Each doc covers*][covers]: *Purpose*, *How it works*, *Structure* and the rest, by those names, so every
    project doc is found the same way. The story is told inside *How it works*, one part after another under its
    own numbered heading (`### 1. Starting up`), each picture beside the part it explains and none in a section
    apart. *Structure* is the lookup.
  - **A robot index fails**: a bold label followed by type names in brackets with ids between them. A doc that
    reads that way is rewritten when it is next touched, the explaining part first.
- **It talks, it doesn't list** (Louis, 2026-11-14: "I do not like these bulleted lsists, it should speak like a
  friend talks"). Every part that explains (a doc's *Purpose*, its *How it works*, a guide, an architecture page,
  a write-up) is written as paragraphs of short, warm sentences, the way you'd tell a friend over coffee. Never a
  numbered or bulleted list of dense points, and never a bold label followed by a run of type names and ids. A list
  is fine only where the reader really scans: steps to type in a how-to, a table of parts, settings or rows.
- **Fixed as touched** (Louis, 2026-11-14: "any touched file not doing it like this must be updated"). A change
  that touches a doc that doesn't talk this way rewrites it in the same change, keeping every fact.
- **Every doc opens with an overview picture** (Louis, 2026-11-19: "All document should open with an overview
  diragram, that's all other diagrams is per doc type"). Under its opening line, a `cards` picture shows what the
  doc is about and its main parts. Nagwag's own tool draws it, `dotnet run --project src/Nagwag.DocDiagrams`, and
  with `-- --check` after it writes nothing and fails naming each stale picture. [`/draw-a-diagram`][draw] is the
  how.
  The other pictures depend on the doc's kind, as `/write-the-docs` lists them. A rewrite keeps every picture a
  doc had.
- **In plain words** (Louis, 2026-10-26): the way a friend would explain it, casual but straight to the point, in
  short everyday sentences. Lead with what it means, then the detail. Say what a technical term means the first
  time. Name code, a class or a file, only where the reader needs to find it.
- **A page that gives `dotnet user-secrets set` also says to mend or delete a damaged settings file first**, since that
  command prints what stands in a file it can't read, every key in it.
- **In English** (Louis, 2026-10-24): every developer doc, manual and write-up. A product's own texts are
  content, not docs.
- **No build history in an official doc** (Louis, 2026-11-13, of a design doc's *What the build decided (CL60.4,
  2026-11-12, unattended)*: "this must be taken out of official docs never ever be there"). A design doc, a guide
  or an architecture page says what the thing is, how it works and why. It never says how the work went: who
  picked what, "Claude's picks", "unattended", what a build found or settled on a date. That is in git, in the
  commit and its pull request. A decision that later work must follow is a decision record, stated as the rule and
  its reason, not as the story of the build. The same holds for a code comment ([the framework's ADR 0050][f0050]).
  A decision record is the exception by its kind: it is the record, so it keeps who accepted it, when, and what
  was weighed, and a change to it keeps its history.

## Where a doc goes

- **One type per doc.** Every doc is a tutorial, a how-to, a reference, an explanation or a plan. It opens with a
  line that says which, and what it answers. New text goes in the doc of its type, and is never duplicated across
  two ([the docs' index](../../docs/README.md)). A how-to lives in `docs/guides/`, a why in `docs/adr/`, a
  project's design in `docs/projects/`, the whole's layout in `docs/architecture/`, plans in the private planning repo, fixes in GitHub Issues, and a lesson in `docs/learning/`.
- **A doc lives with what it is about.** Nagwag's docs are in `docs/`, in the folders above, and the framework's
  stay in louis-agent. Nagwag's decision records are numbered from 0001, and `docs/adr/README.md` lists every one.
- **A doc in `hardware/**` follows this file too.** A device's how-to lives in its `hardware/<device>/guides/`, and a
  doc there is one kind, opens with its overview picture and talks like any other. A picture's source is our JSON,
  in a `diagrams/` folder beside the doc, drawn with
  `dotnet run --project src/Nagwag.DocDiagrams -- --docs hardware` and checked with `--check` after it, and for a
  circuit KiCad's schematic, checked by `kicad-cli sch erc`. A picture that has no source today is redrawn from one
  only when its doc is next touched. Each file in `hardware/` has one writer, the longest folder that holds it
  ([`/draw-a-diagram`][draw]).
- **A bench run's README is a record**, a table in `hardware/<device>/bench/<run>/` ([`/test-on-the-bench`][bench]),
  so it is exempt from the overview-picture rule.
- **A project's docs move with its code** (Louis, 2026-11-13): a step that changes a project checks that project's
  design doc and how-to, and changes what the step made untrue. A picture that no longer shows the code is changed
  in its JSON and redrawn with the diagram tool, never by hand.
- **The Eye's parts page moves with its parts.** A step that adds, changes or removes a part's driver, port, adapter,
  pretend twin, setting, name as bought, arrival or bench result updates that part's row in
  [the Eye's parts and their drivers](../../docs/projects/the-eyes-parts.md) in the same step.

*Decided in:* [the framework's ADR 0013][f0013], [the framework's ADR 0074][f0074].

## The docs that have a lifecycle

- **A plan** lives in bosbevk/louis-planning under nagwag/docs, its pictures beside it in `nagwag/docs/diagrams/`,
  drawn from Nagwag's checkout with `dotnet run --project src/Nagwag.DocDiagrams -- --docs
  ../louis-planning/nagwag/docs`. Louis approves it before step 1. A change Louis approves during the build, and an
  owner's pick taken under rule 10 of [docs/CLAUDE.md](../../docs/CLAUDE.md), go under *Approved during the build*,
  his in his words. It holds at most about ten steps (Louis, 2026-10-28). Bigger work is a parent with dotted
  children (`N4.1`), each with its own plan,
  branch, PR, done-when and write-up, so `main` moves every few days. Mark the plan Done after its lasting parts are in a decision record, a project doc or a write-up. It is written
  with `/plan-a-feature`: the main session never writes it, the product manager drafts it and each part another
  agent owns goes to that owner (*Who writes which part*). Its sections are: *Context* (with *What was looked up* and *Not confirmed*),
  *Design*, *Steps* (with *Which model does which work*), *Verification* with its done-when, *Concepts*, *Waiting
  for you*, *Your answers*, *Approved during the build* and *Sources*.
- **A fix doc** on the private GitHub issue says what and why. It has *Symptom* (the exact error), *Cause* (proved), *Fix*,
  *Tests* and *Confirmed*. When the work is done, the doc's lasting parts move to the project's design doc, the
  issue keeps the symptom, cause and verification. The list is *Finishing a fix* in
  `/fix-a-bug`.
- **A write-up** (`docs/learning/`) closes every piece of work (Louis, 2026-11-13). Every part, fix and cleanup
  ends with its write-up, as rule 8 of [docs/CLAUDE.md](../../docs/CLAUDE.md) says: a part's is its own file, named
  for the part, and names the skills of the goal it exercised, as [the write-ups' index](../../docs/learning/README.md)
  lists them. A parent with no code of its own is closed by its children's write-ups, which its row in that list
  names (Louis, 2026-12-19). Claude writes them, for Louis to read afterwards (Louis, 2026-10-19). No test holds
  it: the list of finished work is in GitHub Issues, which an offline test can't read, so it is checked by hand in
  each review.

## Decision records

- **No new record without Louis's approval** (Louis, 2026-11-13: "the agent may not add adrs without my
  approval"). When work turns up a decision that later work must follow, say so, propose the record in a few
  lines (the rule and its reason) and wait for his yes before writing the file. The same holds for a new rule in
  an existing record.
- **A record is one decision** (Louis, 2026-11-13: "0122 is not an ADR"): the context that forced a choice, the
  choice, and what it costs. It says who it binds. A list of what a part built, its routes, its files and its
  styles, is the project's design doc. A rule found on the way amends the record that already owns that part,
  with his approval as for any new rule.
- **A rule's conditions are written once.** Where a record, or a summary of it, needs a rule's conditions again,
  such as what a check covers, it points at the rule ("every condition of the point above") and names only what it
  adds, never a copied list, since a copy drifts when the rule gains a condition (record 0006's board check,
  2026-12-22). An exclusion ("all but …") names an act, never a word the record already uses as a noun.
- **A carve-out inside an exception, a condition that loosens another rule, says what may happen, its conditions
  after "while"**, so it reads as a permission, never as a fact that clashes with the rule before it. It ends at a
  named merge or commit anyone can see, never when another part "replaces" it. A pointer to another rule's
  conditions names each one it doesn't take, or the words that take its place (record 0004's radar and motors,
  2026-12-22).
- **A record's shape** (`docs/adr/`): Nagwag's own, numbered next free from 0001, with *Context*, *Decision* as a
  rule, *What it costs* and *Links*. [Its README](../../docs/adr/README.md) lists every one. A lasting decision
  gets its record in the same PR as the work.
- **A framework decision is always "the framework's ADR 00xx"**, with its full link to louis-agent, so its number
  is never read as one of Nagwag's own.
- **The quotes and dates that explain a design rule live in its record**, not in `docs/CLAUDE.md`. A way of
  working with Louis keeps his words and their date where it is written.

## The records

- **A record is a table** (Louis, 2026-11-07, of the work log: "we just need something simple as this"): the
  work log is one row per item, with its id and what it is in a few words. Never a prose column. The reasoning
  goes in the plan or a decision record, written when the work starts. A new item takes the next id of its kind
  (`N`, `NFX`, `NCL`). It is a fix, never a bug.
- **Sources of truth.** Use [Nagwag issues](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag) for live work and the private
  nagwag/docs and nagwag/work folders in bosbevk/louis-planning for plans and history.

## Links

- **Relative within the repo.**
- **Every doc ends with its index line**: `[Docs index](…) · Related: …`. It holds for a doc that is new or
  updated; a doc nobody touches keeps its ending until a change reaches it, never in a sweep.
- **A renamed heading takes its anchors with it.** `grep -rn "CLAUDE.md#"` finds the links to one.

## What Claude loads stays small

Every `CLAUDE.md`, every file in `.claude/rules/` and every skill holds at most 200 lines (Louis, 2026-10-29,
CL25). The framework's `ClaudeMdSizeTests` holds it there, and here `InstructionFileSizeTests`, in
`tests/Nagwag.Rules.Tests`, holds it.

What doesn't fit goes to a decision record (the why), a rules file (the how), a skill (a procedure) or a guide (the
how-to), and the file it left keeps one line with the link. When each file is loaded is in
[.claude/README.md](../README.md).

[covers]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/projects/README.md#each-doc-covers
[draw]: ../skills/draw-a-diagram/SKILL.md
[bench]: ../skills/test-on-the-bench/SKILL.md
[f0013]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0013-documentation-structure.md
[f0050]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0050-summaries-like-a-person.md
[f0074]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0074-the-folders-say-what-ships.md
