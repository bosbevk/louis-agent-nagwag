---
name: write-a-skill
description: Writes a new Claude Code skill for Nagwag's repository, or reworks one that is here, including a framework skill brought over and rewritten for Nagwag. Use when Louis asks for a skill, when a procedure keeps being explained again in threads, or when a skill under .claude/skills in Nagwag is added, renamed, split or rewritten. Holds the research first, whether the job is a skill at all, the name and the description, the body's shape, how it is wired in, and how it is tried before it is shown.
---

# Write a skill

A skill is a procedure Claude loads for one job. Only its description is in view all the time, and its body loads
when the job comes up. Six stops come first.

1. **A hard stop is never in a skill.** The body loads on Claude's judgement, so a rule that must hold on every
   turn, such as "nothing is bought without Louis's yes", goes in `docs/CLAUDE.md`.
2. **Research first** (Louis, 2026-11-13: "do research first"). Read Anthropic's skill guidance and the
   repository's own skills before a line is written, and say what each part rests on. Nothing about how skills
   work is said from memory.
3. **Look for one that is already there.** A job that an existing skill nearly covers changes that skill. Two
   skills that both fit one job make Claude guess.
4. **Never contradict the framework.** In a thread with both repositories open, the framework's skills and
   instructions load beside Nagwag's, and Claude Code does not decide between two that disagree. A skill brought
   over keeps the framework's name and says nothing that its framework copy or the framework's `CLAUDE.md` says
   the other way.
5. **Show a new skill before it is committed**, with its sources and what it was tried on. An existing one moulds to
   the work (Louis, 2026-12-20): the writer changes it in that work, each lesson at its step, like ones as one rule.
6. **Tried in real work, with Louis.** The work that uses a skill proves it, and a miss goes back in then (Louis,
   2026-12-06: "we will refine them as we go forwrd"). A job no work met stays untried, said so, never a project.

## Is it a skill?

Where a piece of guidance goes decides when Claude sees it. Pick by the question it answers.

| It answers | It goes in |
|---|---|
| What must hold on every turn | `docs/CLAUDE.md` |
| How one kind of file is written | A rules file. Nagwag's rules live in `.claude/rules/`: some load every session, others load by matching file paths |
| How to do one job, in order | **A skill**, in `.claude/skills/{name}/SKILL.md` |
| How a tool, a board or a project is used, for a person too | A guide in `docs/guides/`, which the skill points at |
| Why a design is the way it is | A decision record in `docs/adr/`, only on Louis's yes |

A one-off answer is none of these. A skill earns its place when the same procedure has been needed more than
once, or when getting it wrong costs a lot.

## The steps

1. **Research.** Read these, and note what you take from each.
   - Anthropic's *Skill authoring best practices*:
     `https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices`.
   - Claude Code's *Skills* page, for the header's fields and how skills load: `https://code.claude.com/docs/en/skills`.
   - The skills already in `.claude/skills/`, for the shape this repository uses, the framework's in its
     `.claude/skills/`, and the way of working's table of skills still to come over. A job one of them covers is
     brought over or changed, never written again under a new name (stop 3).
   - For a skill brought over, the framework's own copy on `origin/main` after a fetch, naming its commit, never a
     stale local `main`, and every path, test and skill it names, so each is rewritten for Nagwag or taken out.
     Every `file:line` it names, its example's too, is opened that day, and one that moved is corrected, never copied.
     In Git Bash on Windows, set `MSYS_NO_PATHCONV=1` first, or `git show` turns the path into a Windows one.
   - For a job with its own craft (writing, a printed part, a board, a law), the sources of that craft. A
     skill's rules come from somewhere a reader can check. Before a rule rests on a source, read how that source
     defines its own terms, and quote its words (one guide's "vertical" hole is a hole printed sideways).
2. **Write its three test jobs first**, in `tests.md` beside the skill. Each is an ask in Louis's own words, what must
   happen, and what must not. Anthropic's guide asks for three before the skill's text, so the text is written to pass
   them. A skill that is changed gets a job for what the change is for, and a count atop `tests.md` moves with each row.
3. **Name it** as a verb and what it acts on, lowercase with hyphens, as the framework's are: `fix-a-bug`,
   `draw-a-diagram`. At most 64 characters, never `claude` or `anthropic` in it, and never a vague word such as
   `helper` or `tools`. The folder and the `name` are the same. A skill brought over keeps the framework's name.
4. **Write the description.** It is all Claude sees when it decides whether to load the skill, so it says what
   the skill does and when to use it, with the words a person would use for that job. Write it in the third
   person, as Anthropic's guide asks (Louis's pick, 2026-11-18): what it does, then "Use when…", then "Holds…".
   It names Nagwag, so a thread with both repositories can tell it from the framework's copy. Keep the use case
   first, since the listing cuts a long description, and stay under 1,024 characters. No colon followed by a
   space, which breaks the YAML header.
5. **Write the body** in this order:
   - One or two lines on what the job is, then **the stops first**, numbered, at most seven. When a long session
     is compacted, Claude Code puts back only the first 5,000 tokens of each skill it used, newest first, and
     25,000 in all, so an older one can be dropped whole. What must never be missed is at the top.
   - The **steps**, numbered, one action each, in the order they are done. A job with a subject outside the repo
     (a tool, a board, a sensor, a shop, a law) has a step that says what to read on the web first, and where
     (Louis, 2026-11-21: "it is important that all these skills do research on the internet first on the subject
     where needed").
   - The **detail** after the steps, under headings that say what each part is for.
   - **Checks**, then **Handing it over**: what is shown to Louis, and where the work goes next.
   - **`## An example`**: one worked case of the job, from real work in this repository.
   - **`## References`**, last: the decision records, guides and outside sources its rules rest on, linked.
     Louis, 2026-11-18: "a skill should always include references and an example".
6. **Wire it in.**
   - A row in the *Skills* table of `docs/CLAUDE.md`, as `` `/name` ``, under its group, and a row in
     `.claude/README.md`'s table. Both name exactly the skills there are.
   - Every file of the skill in `Nagwag.slnx`, in a `/.claude/skills/{name}/` folder, as the docs are.
   - A guide that should send Claude to it gets one line with the link.
   - Codex's pointer, `.agents/skills/{name}/SKILL.md`, whose description is the source's whole, or the source's cut
     before its first " Use ", changed whenever the source's is; `SkillPointerTests` in `tests/Nagwag.Rules.Tests` holds it.
7. **Try it in real work.** `tests.md` holds the scenarios the skill must handle; the next real work that meets one
   is its trial, and Louis sees how it went. A job run alone, on his word, runs in a fresh session given only its
   setup and words, since a loaded skill stays loaded and loading is judged only there. For a skill the framework
   also has, check that Nagwag's copy is used. A hook or agent that comes with it is proved live: one call it must
   allow, one it must refuse (a frontmatter hook that looked right never fired in N2.2.1.2). Each miss goes back in.
   With Anthropic's `skill-creator` in the session, use it beside this skill (Louis, 2026-12-05: "we should use it
   side by side"): it runs the jobs as evals and tunes the description; this skill keeps Nagwag's rules.
8. **Run the tests that hold it.** `SkillFilesTests` in `tests/Nagwag.Rules.Tests` holds its shape: its name, its
   description, its example and references, its `tests.md`, its rows and its files in `Nagwag.slnx`. Then go
   through *Checks before it is shown* below by hand, and say in the review that each holds.

## How the body is written

- **Only what Claude doesn't already know.** Every paragraph costs room in the context each time the skill loads.
  Keep what is true only here: our paths, our boards, our shops, Louis's rules.
- **Louis's own words, with their date**, for a rule that came from him: "Louis, 2026-12-05: …".
- **Exact where a step is fragile, free where it takes judgement.** A command that must run one way is written
  out in full, in a code span, with forward slashes in paths. A step that needs judgement gets the rule and its
  reason, not a script.
- **One word for one thing** across the whole file. A step is not also a task and a stage.
- **Plain words, in short sentences.** A table where the reader scans, paragraphs where it explains.
- **Detail one link away, never two.** A long how-to stays in its guide; the skill names it and the part to read.
- **At most 200 lines.** A skill that grows past that splits by job, or, nearing it, moves detail into a sibling
  reference file in its folder, listed in `Nagwag.slnx`, then searches for links to it and the old file's name.
- **Nothing that dates**, such as "until the new board arrives". What is true today goes in; the plan holds the rest.
- **No hard stop and no secret.** A stop that must always hold is in `docs/CLAUDE.md`. A device's key, a
  password, a farm's address or a Wi-Fi name is never in any file here.
- **Nagwag's decisions by number, the framework's by name.** Nagwag's own are "decision record 0001", linked. One
  of the framework's is always "the framework's ADR 0052", linked to louis-agent.

## An example

Anthropic's guide says examples show the style and the level of detail more clearly than a description of them
does. So here is a small skill in this repository's shape, for a job done here: redrawing the docs' pictures. It is
an example only, not a skill here, since [`/draw-a-diagram`](../draw-a-diagram/SKILL.md) holds that job.

````markdown
---
name: redraw-a-picture
description: Redraws a picture in Nagwag's docs from its JSON with Nagwag's own tool, src/Nagwag.DocDiagrams. Use
  when a diagrams/*.json file in Nagwag changed and its SVG must match it again. Holds the command, the check, and
  what is committed.
---
# Redraw a picture

A picture in the docs is a JSON file, and the SVG beside it is what Nagwag's own tool draws from it.

1. **Never edit an SVG by hand.** The next redraw would undo it. Change the JSON.
2. **Never commit the JSON without its SVG.** The check fails on a picture that isn't what its JSON draws.

## Steps

1. Change the JSON in the `diagrams/` folder beside the doc.
2. Run `dotnet run --project src/Nagwag.DocDiagrams` anywhere in the repository.
3. Run `dotnet run --project src/Nagwag.DocDiagrams -- --check`, which must end "0 stale".
4. Look at the SVG yourself, and show it with the step.

## An example

When the tool came, every picture was drawn again with it: "0 written, 40 unchanged", and the check exited 0, so
nothing in `docs/` changed.

## References

- `src/Nagwag.DocDiagrams`, the tool, and decision record 0015, why it draws with the framework's packages
````

What makes it good, by Anthropic's guide:

- **The description says what and when**, in the third person, names Nagwag, and uses the words a person uses
  for the job. A bad one is "Helps with pictures". It doesn't say which, or when to load it.
- **The stops come first**, two of them, each with its reason.
- **The steps are short and exact.** The command is written out in full, because it must run one way.
- **Only what Claude doesn't know, and short.** No word on what an SVG is; our paths and the two traps. Under 200.

## The header's fields

Claude Code reads more fields than `name` and `description`: `paths`, `disable-model-invocation` and
`argument-hint`. When each fits is in [header-fields.md](header-fields.md).

## Checks before it is shown

- The description, read alone, says what it does, when, and that it is Nagwag's. Would Claude pick it for the
  jobs it was tried on, and not for a nearby job another skill owns?
- The stops are at the top, and none of them is a hard stop that belongs in `docs/CLAUDE.md`.
- Nothing in it contradicts the framework's copy of the same skill, or the framework's `CLAUDE.md`.
- Each command was run once, or named for the session if you may not run it; each path, skill and test named exists.
- Every rule names where it comes from: Louis's words, a decision record, or a source on the web.
- It has `## An example` from real work, and `## References` with every source linked.
- It has its three jobs in `tests.md`, and says which real work has tried them so far, and which are untried.
- At most 200 lines, its rows are in `docs/CLAUDE.md` and `.claude/README.md`, and its files are in `Nagwag.slnx`.
- After a change to a rule in `docs/CLAUDE.md`, a grep of `.claude/skills/`, `.claude/agents/` and `.codex/agents/` for
  its old phrases, such as "goes to Louis", "on a card" and "wait for his pick", finds each sentence it made false.

## Handing it over

Show Louis the whole file, the research it rests on with links, and which jobs real work tried, and how.
A choice the research doesn't settle, such as which of two skills a job belongs to, goes to its owner on its own
(`/put-a-finding`), and its pick is taken; another skill that covers the job goes the same way, with the draft
text for where it does go. A job that is a hard stop goes to him with three options and the draft text for
`docs/CLAUDE.md`, and waits. On his word it is committed on its own.

## References

- Anthropic, [Skill authoring best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices):
  the name and the description, three evaluations first, concise bodies, the examples pattern, the 500-line limit
- Claude Code, [Skills](https://code.claude.com/docs/en/skills): the header's fields, how a skill loads, and the
  first 5,000 tokens kept after compaction
- The framework's [write-a-skill](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/write-a-skill/SKILL.md), rewritten here
- [The way of working](../../../docs/plans/nagwag-way-of-working.md): Nagwag's own copies of the skills, and the
  rule tests that hold them
