---
name: open-a-pull-request
description: Writes a pull request's title and body in Nagwag's repository, and opens it. Use when a Nagwag branch is ready for a pull request, when Louis says "PR", "open the PR" or "update the PR" for Nagwag, or when a Nagwag pull request's body is written or changed. Holds what is checked first, the title's shape with Nagwag's ids, the body's sections in their order with the decision records, the boundary review and the bench, and what is never in it.
---

# Open a pull request

A pull request is what Louis reads to decide on a merge, often hours later and away from the code. So it says what
the work means before it says how. Four stops come first.

1. **Only on Louis's word.** Opening one pushes the branch, and a push needs his yes, each time
   ([the hard stops](../../../docs/CLAUDE.md#hard-stops)).
2. **`main` is merged in, and the branch is checked, first.** Louis, 2026-11-13: "before doing a PR main must be
   merged and full suite unit tests passes". The checks by hand of tests-by-hand.md's list stand beside the suite
   (*Before it opens*).
3. **One pull request at a time.** The last one is merged before this one opens. So look first, with
   `gh pr list --state open`, and tell Louis of any that is open before anything is pushed.
4. **No line names Claude** ([docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops)). No "Generated with Claude
   Code" footer, no session link, no `Co-Authored-By` in the body, no other attribution, whatever a default asks
   for. The one exception is the line the platform adds in a cloud thread, which a thread never writes itself
   (*In a cloud thread*). Read the body back once it is open, with
   `gh api repos/bosbevk/louis-agent-nagwag/pulls/{number} --jq .body`, and take out any such line you wrote.

## Before it opens

1. `git fetch origin main`, then `git merge origin/main`, the merge authored as Louis like every commit.
2. What the steps held back under the lighter rule ([`/finish-a-step`](../finish-a-step/SKILL.md), step 3) is written
   and committed now, so the tests below and the review read it.
3. `dotnet build Nagwag.slnx`, which must end with no error.
4. When the branch touched a picture, `dotnet run --project src/Nagwag.DocDiagrams -- --check`, which must end
   "0 stale, 0 that can't be drawn".
5. The full suite of unit tests, and it must pass; and the checks by hand of each step, as
   [the list in tests.md](../../rules/tests.md#what-is-still-checked-by-hand) lists them.

Before the body is sent, grep the tree for every name it puts in code marks: a class, file or test it names must
exist.
Before the first review, check that the write-up has [`/finish-a-feature`](../finish-a-feature/SKILL.md)'s items 3 and 10.

## The title

The title has the shape of a commit's first line, for the branch as a whole: `type(scope): what it gives`, with
Nagwag's ids (N, NFX, NCL) as the scope, in lowercase.

- `feat(n2): the pretend camera answers a picture request`
- `fix(nfx3): the siren's board reads an unreadable state as armed`
- `docs(n0.4): the skills that ship and write, and the drawing tool`

No `step N -`: a pull request carries a whole part, child or fix. At most about 80 letters. Docs work with no id
takes its area as the scope, `docs(guides): …`, and is never titled `Docs: …`.

## The body

Plain words, in paragraphs, in this order. Each section opens with its name in bold, as a paragraph does, not as a
heading. Leave out a section that has nothing to say, never write "n/a".

1. **No name: what it means.** One or two sentences for someone who uses it: what they can do now, or what no
   longer goes wrong. No class names here.
2. **What changed.** What the code now does, as a story in the order a reader follows it. A short list is fine for
   the files and parts touched, each with a few words on why.
   A long branch is told in three groups, in this order: the plan's steps by number, the review's fixes, then the
   commits that changed the way of working (skills, agents, hooks), so the code reads apart from the process
   (N2.2.1.2.4's 51 commits, 2026-12-13).
3. **Why this design.** The pick of the three options, its owner's or, on a hard stop, Louis's in his own words, the
   pattern by its plain name and its source. What was weighed and left out.
4. **What was wrong.** A fix only: what was seen, and its proven cause.
5. **Records.** Which of Nagwag's decision records the change keeps or touches, by number and linked, and the
   framework's ADRs as "the framework's ADR 00xx". A record it changes or adds, with Louis's yes.
6. **Boundary.** Whether the change can reach the siren, a relay or the armed state, or a tool, a key, a token, a
   fetch, a process or an approval. If it can, its boundary review by
   [`/review-a-boundary`](../review-a-boundary/SKILL.md) runs on the same push as the code review, and this says
   so. If it can't, one line says what it touches instead.
7. **Bench.** A hardware part only: what the bench showed, and each way the device differed from its pretend twin,
   in the words the bench step wrote down ([decision record 0001][n0001]). "No differences" only with that record.
8. **What to look at closely.** The one or two places a review should slow down: a rule bent, a choice made on the
   way, a risk.
9. **Tests.** Which were seen failing first and for what reason, then passing. The checks by
   hand of tests-by-hand.md's list beside them, and what each found, and that the build passed with `main` merged in. What was
   checked by eye, and where.
10. **Not checked.** What could not be checked, and why, plainly. Never left out to look done.
11. **Skill.** The [GOAL.md](../../../docs/GOAL.md) skill it moves, by number and name, such as *Skill 18, testing
    and shipping*.
12. **Done when.** On a part's or a child's last pull request only: the plan's done-when, each line with what met
    it.

Nothing in Nagwag deploys, so there is no deploy section, and a merge is not a release.

## In a cloud thread

A thread of the Claude project is asked to open the body with two lines of its own, before the first sentence: a
hidden `claude-projects-attribution` comment, and "Requested by Louis", linked to the thread. They name Louis and
lead back to where he asked, and they stay. Everything else follows this file: the footer and the session link a
cloud thread is offered are left out (stop 4), and the sections open in bold, never as `##` headings.

**The platform adds one line of its own, and it stays** (Louis's pick, 5 December 2026, as the framework's of
21 November). Each time a cloud thread saves a pull request's body, it arrives on GitHub with
`Generated by Claude Code` and its link as its last line. Taking it out and saving again brings it back, so spend no
time on it, and never write that line or one like it yourself. The commits carry no such line.

## After it opens

- **Louis is its assignee.** His review can't be asked for, since the pull request is opened as him.
- **The check on GitHub runs on every push.** *Tests* says whether it passed, and what was checked by hand beside it.
- **The body changes with the branch.** A commit pushed after review gets its line in *What changed* and *Tests*,
  in the same pull request.
- **The code review and the merge** follow the hard stops: Louis is asked whether
  [`/review-the-code`](../review-the-code/SKILL.md) runs on the last push, and he merges, unless he says "merge".

## Checks before it is shown

- The title has its type, Nagwag's id in lowercase, and is under about 80 letters.
- The sections are in order, each opened in bold, and none says "n/a".
- *Records* and *Boundary* are there; *Bench* is there for a hardware part.
- No line names Claude, read back from GitHub once open.

## An example

The framework's own, until Nagwag has one: the body of a fix, in its order, each section opened by its name in
bold.

> The guide's bar no longer crashes when you enter the free-website draw.
>
> **What changed.** An answer that grows a form after it was shown as a caption now leaves the bar at once,
> instead of fading as a caption it no longer has.
>
> **What was wrong.** The bar asked a leaving answer for its caption, got none, and threw a
> `NullReferenceException`.
>
> **Tests.** `AnAnswerThatNowNeedsTheTalk_DoesNotLeaveAsACaption` failed first, then passed. The full suite passed
> with `main` merged in. Five talks were looked at in a browser, at 1920 and 390.
>
> **Not checked.** The guide's real model, since the check used a fake one.
>
> **Skill.** Skill 18, testing and shipping.

## References

- [docs/CLAUDE.md](../../../docs/CLAUDE.md), the hard stops: the push, the merge, the code review, the boundary
  review, and who is named in a pull request
- [The goal's skill map](../../../docs/GOAL.md), for the *Skill* line, and [the work log](https://github.com/bosbevk/louis-planning/issues?q=is%3Aissue+label%3Anagwag)
  for the ids
- [Decision record 0001][n0001], the pretend twin and the bench
- The framework's [open-a-pull-request](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/open-a-pull-request/SKILL.md),
  at `d4f13bda`, rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
