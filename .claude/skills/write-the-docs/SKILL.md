---
name: write-the-docs
description: Works as the technical writer for every doc in Nagwag's repository that a developer or Claude reads. Use whenever a design doc, a guide, an architecture page, a README, a decision record, a write-up, a rules file or a skill's words in Nagwag are written, rewritten or reviewed for how they read. Holds the four kinds of doc and the shape of each, the pictures each kind shows, the sentence rules with their sources, the voice, the checks by hand, and how a rewrite is shown.
---

# Write the docs

The technical writer turns what the code does into a doc a newcomer can read once, top to bottom, and then explain.
Nagwag's docs are in `docs/`. Six stops come first.

1. **Every fact comes from the code.** Read the code, the test or the decision record before a sentence says what
   it does. A reason ("so that…") is written only when the code's summary, a decision record or Louis's words give
   it ([the docs rules](../../rules/docs.md#what-every-doc-is)). A fact about a board, a sensor or a part comes
   from its maker's data sheet, read on the web that day and linked, or from what the bench showed. A fact about
   something else we don't own, such as GitHub, a package or a protocol, comes from its own docs, read that day and
   linked.
2. **A rewrite keeps every fact.** List the facts of the old text first, and tick each one off in the new.
   Plainer words never change what is said. A rule you shorten is read again alone, to see that it still says who
   does what.
3. **One kind per doc.** Know whether it is a tutorial, a how-to, a reference or an explanation before the first
   line, and keep it that kind ([the framework's ADR 0013][f0013], Diátaxis). Text of another kind moves to its own
   doc and gets a link.
4. **Know the reader and the question.** Who opens it, what they already know, and the one question it answers.
5. **It talks like a friend.** Paragraphs of short, warm sentences where it explains; a list only where the reader
   scans or types (Louis, 2026-11-14).
6. **Only what is now, outside a decision record.** A design doc, a guide, an architecture page, a write-up's
   explanation or a rules file says what the thing is, how it works and why, never who decided, when, or what was
   turned down. A decision later work must follow is a decision record's, and the doc links it. A decision record
   is the record, so it keeps who accepted it, when and what was weighed, and a change to it keeps that history
   ([the framework's ADR 0050][f0050], [the docs rules](../../rules/docs.md)).

## The steps

1. **Read.** The doc, the code it describes, its decision records and the docs that link to it. For a board or a
   part, its maker's data sheet on the web. Write down its facts.
2. **Name its kind and its reader**, and write the opening line that says both:
   `> **How-to.** What it answers. **Elsewhere:** where the rest is.`
3. **Outline in the reader's order**, by the shape of its kind (the table below). Headings say the idea of each part.
4. **Draft** it, the whole thing, without polishing.
5. **Edit** it against the sentence rules, one pass for each column of the table. Read it aloud.
6. **Check** it (the list below): facts, pictures, links and anchors, by hand.
   Beside each sentence of a decision record that runs ahead of the code, write "Not built yet" and what builds it.
   When the thing is built, delete that note first, and write new words only if something is left; a note that stays
   names who builds the rest. When a rule's wording changes, search for its test's name and change every copy.
   When words Louis approved collide with a sentence already in a record, keep the approved words exactly, fit the
   old sentence only as far as it must change to read with them, and list each fit, before and after, in the hand-back.
   Prove the words exact: join each from its source and find it with `grep -F` in the record, byte for byte. When
   they give a rule a new end, a sentence elsewhere still true today but false once that end comes, as in *What it
   costs*, stays as it is, and the hand-back names it for the commit that brings the end.
   Where a record or a summary needs a rule's conditions again, point at the rule and name only what it adds, never
   a copied list ([the docs rules](../../rules/docs.md#decision-records)).
   When the code is still being built while you write, read every message the doc quotes again in the code just before
   you hand back, and name each one whose words differ from the brief's.
7. **Show it** before and after, with the facts list ticked off.

## The four kinds, and the shape of each

Diátaxis says each doc is "one, and only one" of four kinds, and that mixing them makes "confused, confusing
documentation". [The framework's ADR 0013][f0013] follows it, and Nagwag keeps it. A plan is a fifth kind with its
own skill (`/plan-a-feature`).

| Kind | It is | Its shape here | Its home |
|---|---|---|---|
| Tutorial | A lesson: the reader learns by doing | Numbered steps that always work, one result to see at the end, no detours into why | `docs/guides/` |
| How-to | A recipe for one goal, for someone who can already work | When to use it, then numbered steps to type, then what to check; the why is a link | `docs/guides/` |
| Reference | A description that follows the shape of the thing | Tables of parts, settings, pins and rows, in the code's own order; no instructions | The *Structure* of a project doc, the indexes |
| Explanation | A discussion of why it is this way | The story of the main path in paragraphs, each part what happens, then why; a picture beside its part | `docs/projects/`, `docs/architecture/`, `docs/adr/`, `docs/learning/` |

A project doc holds two kinds on purpose: *How it works* explains, *Structure* is the reference at the end, kept
apart under their own headings ([the docs rules](../../rules/docs.md#what-every-doc-is)).

## The pictures

Every doc opens with an overview picture, straight under its opening line (Louis, 2026-11-19): a `cards` picture of
what the doc is about and its main parts. The rest depend on its kind. Each is a JSON file in a `diagrams/` folder
beside the doc, never Mermaid and never an SVG edited by hand, and a rewrite keeps every picture the doc had.
Nagwag's own tool draws them, by [`/draw-a-diagram`][draw], which holds this same table.

| Kind | After the overview |
|---|---|
| Tutorial | An `activity` flow of the lesson's steps, start to the result |
| How-to | An `activity` flow of its steps, beside them; none when it has no steps, such as a table of fixes |
| Reference | A `classes` or `package` picture of what it lists, where it lists types or projects |
| Explanation | The story's pictures, each beside its part: a `component` flow, a `sequence`, an `object` flow |
| Project doc | A `classes` picture, and by its kind: a library its main path as an `activity` flow and a `sequence`; a program, such as the siren's board's, a `sequence` and a `deployment` picture of the board it runs on; a console tool its `activity` flow; a contracts library nothing more |
| Decision record, write-up | The overview; a story picture beside its part where the story has one |
| Plan | Those of its four pictures that fit (`/plan-a-feature`) |

A project doc states its kind in its first lines (library, contracts library, program or console tool), the way the
framework's project docs do, so the kind's pictures can be checked. `DesignDocTests`, in `tests/Nagwag.Rules.Tests`,
holds that every project in `src/` with code has its page in `docs/projects/`, that the page's opening quote names its
kind of doc in bold, and that before its first `## ` heading it says it is one of those four kinds, never two. It
doesn't compare the kind with the code, so a review checks that and the pictures.

## The sentence rules

| Rule | How | Source |
|---|---|---|
| Speak to the reader | "you", not "we" or "the developer" | Google, *Highlights*; Bhatti, *Docs for Developers* |
| Active voice, present tense | "The siren's board sounds the siren", not "The siren is sounded" or "will sound" | Google; Microsoft, *Writing tips* |
| Lead with what matters | The point first, the detail after; no warm-up, no "this section describes" | Microsoft, *Top 10 tips*; Google, "don't pre-announce" |
| Conditions before instructions | "To redraw a picture, change its JSON", not the other way round | Google |
| Short sentences | Split a sentence with many commas, or over 25 words | Microsoft; GOV.UK |
| A tool's answer reads alone | A sentence that can follow another in a tool's answer never opens with "they" or "it" | Nagwag's tools' answers |
| One term per concept | A step is never also a stage or a task, across the whole doc | Microsoft, *Writing tips* |
| A term explained the first time | Say what "pretend twin" means where it first appears | Our docs rules |
| Code in code font | Every type, file, command, setting and topic in backticks | Google |
| Imperative in steps | "Run…", "Open…", one action a step | Microsoft |
| Sentence-case headings | No full stop or colon at the end | Google; Microsoft |
| Descriptive links | The link names where it goes, never "here" | Google |
| Unambiguous dates | 2026-11-19, never 19/11 | Google |
| A framework decision by name | Always "the framework's ADR 0013", linked to louis-agent; Nagwag's own is "decision record 0001", linked | [The docs rules](../../rules/docs.md#decision-records) |

## The voice

Microsoft's guide asks for a voice that is "warm and relaxed, crisp and clear, ready to lend a hand", and to
"write like you speak". That is the friend over coffee Louis asked for: contractions are fine, jargon is not, and
every excess word goes. Warmth never costs a fact: the numbers, the limits, the order and what a failure does stay
in ([the docs rules](../../rules/docs.md#what-every-doc-is), "explanatory and detailed").

## Checks before it is shown

What no test holds is checked by hand, and the review says each holds
([the list in tests.md](../../rules/tests.md#what-is-still-checked-by-hand)).

- Every fact from the old text is in the new, and each was checked in the code, a data sheet or the bench. Say
  which you could not confirm.
- The opening line names the kind and the question, and nothing of another kind is left in the body.
- The overview picture stands under the opening line, the kind's other pictures are there, and none was lost.
- No sentence over 25 words; name the longest. This lists each longer one in Git Bash, as file, the paragraph's first
  line and the word count. It skips headings, tables, pictures and fenced code, and an odd abbreviation can split a sentence.

  ```bash
  awk 'function check(   n,i,c,s,w){gsub(/\]\([^)]*\)/,"]",text); gsub(/[.!?]["*)`]* /,"&\n",text); n=split(text,s,"\n"); for(i=1;i<=n;i++){c=split(s[i],w," "); if(c>25) print FILENAME ":" start ": " c " words: " substr(s[i],1,60)} text=""}
  /^ *```/{check(); code=!code; next} code{next}
  /^ *$|^#|^\||^!\[|^\[[^]]*\]:|^---/{check(); next}
  /^ *([-*]|[0-9]+\.) /{check(); sub(/^ *([-*]|[0-9]+\.) /,"")}
  {sub(/^ *>? */,""); if(text=="") start=FNR; text=text $0 " "}
  ENDFILE{check(); code=0}' docs/path/to/doc.md
  ```
- Text wraps at about 120 characters, which a small edit easily breaks. After the last edit, this lists each longer
  line; a table's row, a picture, a link and a heading may stay long:
  `awk 'length>122 && !/^[|!#[]/ {print FILENAME ":" FNR}' docs/path/to/doc.md`
- No bulleted list where it explains; no bold label followed by type names in brackets.
- No build history: no "Claude picked", no "unattended", no dates of how the work went.
- Every framework decision is "the framework's ADR 00xx" with its link, and every Nagwag record is linked.
- Every link and anchor resolves (`grep -rn "file.md#"` for a renamed heading), and the index line closes the doc.
- A decision record another supersedes changes only its status line and its row in `docs/adr/README.md`; the rest
  stays as written.
- A rules file or a skill holds at most 200 lines.

## Handing it over

Show the doc before and after, the facts list ticked off, and the rule each change follows. One doc area goes in
one pull request (the guides, then the projects, and so on), small enough to review in about ten minutes, through
[`/ship-it`](../ship-it/SKILL.md). A choice the rules don't settle goes to its owner
through `/put-a-finding`.

## An example

The framework's, from its `src/docs/guides/debug-and-logs.md`, its *Logs* part, until Nagwag has a doc rewrite of
its own to show. Before:

> stdout is a protocol for the ACP and MCP servers, so every log goes through `ILogger` to stderr.

The facts: the ACP and MCP servers use stdout as their protocol; every log goes through `ILogger`; logs go to
stderr. After:

> The ACP and MCP servers talk to their client over stdout. That's why every log goes through `ILogger` to stderr.

What changed: the sentence starts with who does what (active, the subject first), "is a protocol" is said in plain
words, and the rule follows its reason. Every fact is still there, and nothing new was claimed.

## References

- Daniele Procida, [Diátaxis](https://diataxis.fr/), and Canonical, [Diátaxis, a new foundation for Canonical documentation](https://ubuntu.com/blog/diataxis-a-new-foundation-for-canonical-documentation)
- Google, [Developer documentation style guide: Highlights](https://developers.google.com/style/highlights)
- Microsoft, [Brand voice: above all, simple and human](https://learn.microsoft.com/style-guide/brand-voice-above-all-simple-human),
  [Top 10 tips for style and voice](https://learn.microsoft.com/style-guide/top-10-tips-style-voice) and
  [Writing tips](https://learn.microsoft.com/style-guide/global-communications/writing-tips)
- Jared Bhatti and others, *Docs for Developers* (Apress), and [their interview on the Stack Overflow podcast](https://stackoverflow.blog/2022/06/21/an-engineers-field-guide-to-great-technical-writing-ep-455/)
- [The framework's ADR 0013][f0013], one kind per doc, and [the framework's ADR 0050][f0050], summaries like a person
- The framework's [write-the-docs](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/write-the-docs/SKILL.md),
  at `d4f13bda`, rewritten here, and its `ProjectFloor`, the pictures a project doc shows by its kind
- [The docs rules](../../rules/docs.md), how every doc here is written

[f0013]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0013-documentation-structure.md
[f0050]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0050-summaries-like-a-person.md
[draw]: ../draw-a-diagram/SKILL.md
