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
5. **Show it before it is committed.** The whole file, its sources, and what it was tried on. A skill is
   committed only on Louis's word, like any step.
6. **Never "not tried".** A new or changed skill is run on its test jobs in a fresh session before it merges
   (Louis's pick, 2026-11-21). A thread can't start that session itself, so it asks for one.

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
     skill's rules come from somewhere a reader can check.
2. **Write its three test jobs first**, in `tests.md` beside the skill. Each is an ask in Louis's own words, what
   must happen, and what must not. Anthropic's guide asks for three before the skill's text, so the text is
   written to pass them. A skill that is changed gets a job for what the change is for.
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
7. **Try it.** Each job in `tests.md` names its setup, made on a throwaway branch. Give each job, in its own
   fresh session, only its setup and its words: no skill's name, and not `tests.md`. Loading is judged only there,
   since a loaded skill stays loaded. Then watch the work follow its steps. For a skill the framework also has, try
   one job with both repositories open, and check Nagwag's copy is used. Each miss goes back in, then try again.
   Where the session has Anthropic's `skill-creator`, use it beside this skill (Louis, 2026-12-05: "we should use
   it side by side"): it runs the test jobs as evals and tunes the description; this skill keeps Nagwag's rules.
8. **Check it by hand.** Until part 2 brings the tests that hold the skills (Louis's pick, 5 December 2026), go
   through the list in [the way of working](../../../docs/plans/nagwag-way-of-working.md#tests-that-hold-the-skills-and-docs)
   and *Checks before it is shown* below, and say in the review that each holds.

## How the body is written

- **Only what Claude doesn't already know.** Every paragraph costs room in the context each time the skill loads.
  Keep what is true only here: our paths, our boards, our shops, Louis's rules.
- **Louis's own words, with their date**, for a rule that came from him: "Louis, 2026-12-05: …".
- **Exact where a step is fragile, free where it takes judgement.** A command that must run one way is written
  out in full, in a code span, with forward slashes in paths. A step that needs judgement gets the rule and its
  reason, not a script.
- **One word for one thing** across the whole file. A step is not also a task and a stage.
- **Plain words, in short sentences.** A table where the reader scans, paragraphs where it explains.
- **Detail one link away, never two.** A long how-to stays in its guide, and the skill names the guide and the
  part to read.
- **At most 200 lines.** A skill that grows past that splits by job, or moves its how-to into a guide.
- **Nothing that dates**, such as "until the new board arrives". What is true today goes in, and the plan holds
  the rest.
- **No hard stop and no secret.** A stop that must always hold is in `docs/CLAUDE.md`. A device's key, a
  password, a farm's address or a Wi-Fi name is never in any file here.
- **Nagwag's decisions by number, the framework's by name.** Nagwag's own are "decision record 0001", linked. One
  of the framework's is always "the framework's ADR 0052", linked to louis-agent.

## An example

Anthropic's guide says examples show the style and the level of detail more clearly than a description of them
does. So here is a small skill in this repository's shape, for a job done here on 5 December 2026, when the
plan's pictures were redrawn. It is an example only, not a skill here.

````markdown
---
name: redraw-a-picture
description: Redraws a picture in Nagwag's docs from its JSON with the framework's diagram tool, until Nagwag has
  its own. Use when a diagrams/*.json file in Nagwag changed and its SVG must match it again. Holds where the JSON
  goes in a louis-agent checkout, the command, and the copy back.
---
# Redraw a picture

A picture in the docs is a JSON file, and the SVG beside it is what the framework's diagram tool draws from it.

1. **Never edit an SVG by hand.** The next redraw would undo it. Change the JSON.
2. **Never commit the copied JSON in louis-agent.** It is there only to be drawn.

## Steps

1. Copy the JSON under the louis-agent checkout's `src/docs/`, in a `diagrams/` folder.
2. Run `dotnet run --project src/tools/LouisAgent.DocDiagrams` in that checkout.
3. Copy the SVG back beside the JSON in Nagwag, and delete both copies in louis-agent.
4. Look at the SVG yourself, and show it with the step.

## An example

The parts-over-time picture moved its demo to 28 February. Its JSON changed, it was drawn in the checkout, and
`docs/plans/diagrams/nagwag-parts-over-time.svg` was committed with the plan.

## References

- [The way of working](../../../docs/plans/nagwag-way-of-working.md#approved-during-the-build): how the pictures are drawn until N0.4
````

What makes it good, by Anthropic's guide:

- **The description says what and when**, in the third person, names Nagwag, and uses the words a person uses
  for the job. A bad one is "Helps with pictures". It doesn't say which, or when to load it.
- **The stops come first**, two of them, each with its reason.
- **The steps are short and exact.** The command is written out in full, because it must run one way.
- **Only what Claude doesn't know, and short.** No word on what an SVG is; our paths and the two traps. Under 200.

## The header's fields

Claude Code reads more fields than `name` and `description`. Use one only when the job needs it.

| Field | Use it when |
|---|---|
| `paths` | The skill is wanted only once a matching file is open. It stays out of the list until then, so never use it for a job that starts before its file exists |
| `disable-model-invocation: true` | Only a person should start it, with `/name`, never Claude on its own |
| `argument-hint` | It takes what it works on after the command, as `[part number]` |

## Checks before it is shown

- The description, read alone, says what it does, when, and that it is Nagwag's. Would Claude pick it for the
  jobs it was tried on, and not for a nearby job another skill owns?
- The stops are at the top, and none of them is a hard stop that belongs in `docs/CLAUDE.md`.
- Nothing in it contradicts the framework's copy of the same skill, or the framework's `CLAUDE.md`.
- Every command in it was run once, and every path, skill and test it names exists in Nagwag.
- Every rule names where it comes from: Louis's words, a decision record, or a source on the web.
- It has `## An example` from real work, and `## References` with every source linked.
- It has its three jobs in `tests.md`, and each was run in a fresh session, with what happened written down.
- At most 200 lines, its rows are in `docs/CLAUDE.md` and `.claude/README.md`, and its files are in `Nagwag.slnx`.

## Handing it over

Show Louis the whole file, the research it rests on with links, and the jobs it was tried on with what happened.
A choice the research doesn't settle, such as which of two skills a job belongs to, goes to him on its own, with
three options and the one you recommend. When the job turns out not to be a new skill, because it is a hard stop or
another skill covers it, hand that over the same way, with the draft text for where it does go. On his word it is
committed on its own.

## References

- Anthropic, [Skill authoring best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices):
  the name and the description, three evaluations first, concise bodies, the examples pattern, the 500-line limit
- Claude Code, [Skills](https://code.claude.com/docs/en/skills): the header's fields, how a skill loads, and the
  first 5,000 tokens kept after compaction
- The framework's [write-a-skill](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/write-a-skill/SKILL.md), rewritten here
- [The way of working](../../../docs/plans/nagwag-way-of-working.md): Nagwag's own copies of the skills, and the
  checks by hand until part 2
