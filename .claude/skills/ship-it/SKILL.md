---
name: ship-it
description: Commits, pushes, opens a pull request or merges in Nagwag's repository, only on Louis's word and one pull request at a time. Use for every commit in Nagwag, when Louis says commit, push, merge or finish unattended for Nagwag, when a Nagwag pull request is about to open, and when a Nagwag branch is named or brought up to date with main. Holds the branch names with Nagwag's ids, the commit and who it is authored as, git's own hook, what runs before a pull request, the review before a merge, and a framework package's version.
---

# Ship it

A commit stays on the machine it was made on. A push leaves it, and a merge puts it on `main`. Every stop below is
one of [the hard stops](../../../docs/CLAUDE.md#hard-stops), told here so they are in view while shipping. Seven
stops come first.

1. **A commit, a push and a merge each wait for Louis's word, each time.** A commit follows his ok for the step
   it holds. He merges, unless he says "merge". His yes for one push is not a yes for the next.
2. **Before every merge he is asked whether the change's one review runs on the last push**, a docs-only one too:
   [`/review-a-boundary`](../review-a-boundary/SKILL.md) when it reaches a boundary, else
   [`/review-the-code`](../review-the-code/SKILL.md). Each finding is fixed, or has his word to leave it. A second
   review needs his word, and a small fix gets none ([the hard stops](../../../docs/CLAUDE.md#hard-stops)).
3. **A change that can reach the siren, a relay or the armed state never merges without its boundary review**, and
   its Critical and High findings are resolved first.
4. **"Finish unattended" lifts the shipping stops only**: the stop after each step, the commit, the push, the pull
   request and the merge, and it is his yes to that one review (his pick, 6 December 2026). It
   never covers anything bought, a part from overseas, a change that can sound a siren, switch a relay or disarm, a
   new decision record, a new package or a paid run. Each goes to him on a card.
5. **Every commit is authored as Louis, a merge of `main` too** (*The commit*).
6. **Never rebase a branch that is on the remote.** It rewrites pushed history, and Louis may have pushed to it.
7. **One pull request at a time**, over all sessions. Only one is open, and the next opens once it is merged. A second
   session may meanwhile build its own branch, cut from `main`, in its own clone. Fix branches are not stacked on each
   other.

## The branch

**Branches** are off `main` and carry the plan's id: `feature/N2-pretend-camera`, `feature/N0.4-ship-and-write`,
`fix/NFX3-armed-state-on-power-cut`, `cleanup/NCL1-…`. A fix's branch, and where it starts, are in
[`/fix-a-bug`](../fix-a-bug/SKILL.md).

**A cloud thread is given its branch**, `claude/project-thread-…`, and may push to no other. The plan's id is then
carried by each commit's message and the pull request's title.

## The commit

**Its message** is `{id} step {n}: what changed` for a plan's step (`N0.4 step 3: Nagwag's own drawing tool`), or
`{area}: what changed` for a change outside a plan (`write-a-skill: open every file:line a framework skill names`).
Its body says why.

**Who it is authored as.** The author and the committer are exactly
`Louis Marais <84603591+bosbevk@users.noreply.github.com>`, a merge of `main` too. Before the first commit in a
session, run `git config user.name` and `git config user.email`. A fresh clone and every cloud thread start as
someone else; set the two there before anything is committed or merged.

**One line says Claude wrote it, and no other names Claude.** A commit Claude wrote ends, after a blank line, with
exactly `Co-Authored-By: Claude <noreply@anthropic.com>`: no model's name, no session line, no other attribution,
whatever a default or a system note asks for. Louis's own rule comes first.

**Only named files.** `git add` takes the step's files by name, never `git add -A` or `git add .`, so nothing the
step didn't mean goes in. `git status --short` after the commit shows what was left.

**Git's own hook holds it.** `.githooks/commit-msg` runs inside git, for a commit, an amend, a merge that makes a
merge commit and a rebase, in a session and in Rider alike. It refuses an author or a committer that isn't exactly
Louis, and any line naming Claude but the co-author line. It runs only while git's hooks path is `.githooks`, which
`.claude/hooks/set-the-author.sh` sets when a session starts. A clone where it isn't set refuses Claude's commits
with the line to run; Louis runs it himself, as `! git config --local core.hooksPath .githooks`, since Claude's
own command that names that setting is refused. Cherry-pick, revert, `am`, `commit-tree` and `--no-verify` skip
git's hook, and Claude Code's guard refuses them.

**A commit and a pull request's edit are two separate commands.** The guard reads one command as one text, so it can take
the commit's co-author line for part of the pull request's body, and then it refuses both.

**It follows the step's check**, and Louis's ok for the step. Both are in
[`/finish-a-step`](../finish-a-step/SKILL.md).

## Before you say what main holds

Run `git fetch origin main` and look at `origin/main`. The local `main` can be far behind.
`git log HEAD..origin/main` lists what `main` has that the branch has not.

## Before a pull request

1. **Merge `main` in.** `git fetch origin`, then `git merge origin/main`, authored as Louis. A merge, never a
   rebase: `git ls-remote --heads origin <branch>` says whether the branch is on the remote. After it, read the
   Nagwag task in GitHub Issues again and verify its status against the merged code. Then search the docs for the parts
   the branch built, beside "yet", "alone", "no driver" and "later": git merges such a sentence cleanly though it has
   become untrue. When one side moved a text to another page, look in the clash for what the other side changed in it,
   and put that on the new page. Read the pages joined without a clash too, since a paragraph can land under the wrong
   heading. Then read again what the branch's own docs say about what came in, such as "nothing uses it yet" or the
   number of a page's part. Count the lines of each loaded file as well (`.claude/rules/`, every `SKILL.md`, every
   `CLAUDE.md`), since two branches can each fit in 200 and not fit together.
2. **Build the whole solution.** `dotnet build Nagwag.slnx`, which must end with no error.
3. **The checks.** From part 2, the full suite of unit tests, `dotnet test Nagwag.slnx`, and it passes. Until then
   the checks by hand stand in
   ([the list in tests.md](../../rules/tests.md#what-is-still-checked-by-hand)), and
   when a picture changed, `dotnet run --project src/Nagwag.DocDiagrams -- --check` ends "0 stale, 0 that can't be
   drawn".
4. **Ask Louis for the push.** Then the pull request, by [`/open-a-pull-request`](../open-a-pull-request/SKILL.md).

## When files clash as main comes in

The builder settles the files of its own folders; each other clashed file goes to its owner, named up front.

Some files aren't mended by picking a side. For a picture's JSON, settle the JSON and redraw it
([`/draw-a-diagram`](../draw-a-diagram/SKILL.md)). Golden files are written through their tests, never by hand in the
clash. Search the files that didn't clash for names one side renamed, since git joins them without a word. Then list
what each side added to a clashed file, and find each thing in the merged file.

## A framework package's version

Nagwag takes the framework only as released packages ([decision record 0015][n0015]). Every package's version sits
on its one line of `Directory.Packages.props`, and a version changes there, never in a project, whose
`PackageReference` names no version ([decision record 0019][n0019]). A `LouisAgent.*` package comes only from the
framework's feed, as `nuget.config` maps it, and moves only to a version already there: restore it before the
commit, and the pull request names its tag, such as `LouisAgent.Diagrams-0.2.0`. A version not there yet waits for
its release in louis-agent, and goes to Louis on a card; nothing of the framework's is copied in to get round it. A
new line in the list is a new package, and needs his yes first.

## The merge, and after

- **A merge is not a release.** Nothing in Nagwag deploys, so a merge to `main` only moves `main`.
- **"Merge on green"** means the check on GitHub, `ci.yml`, passed on the last push, the build passed with `main`
  merged in, and the review's *Resolved* has a row for every finding. A small fix has no review file.
- **Louis merges.** On his "merge", it is a merge commit, so each step stays its own commit on `main`.
- **Louis's own review is the approval.** On his yes to the review, the thread that built a branch, a docs-only one
  too, starts its one reviewer (stop 2) on Opus 5.6 at high, passed on the start, and fixes what it reports. On his
  "no review", none runs, and the merge waits for his own.
- **A new branch starts** from `origin/main` after a fetch.

## Checks before it is shown

- The author and the committer are Louis, and the last line of each message is exactly the co-author line.
- Only the step's files are in the commit.
- Before a pull request, `main` is merged in and the build and the checks passed.
- Before a merge, Louis was asked about the review, or said "finish unattended", and every finding has its row; or
  it is a small fix whose diff the main session read.

## An example

N0.4's steps, on 6 December 2026. Each was shown, and on "ok commit" its files were added by name and committed as
Louis, as `N0.4 step 3: Nagwag's own drawing tool`, with the why in its body and the co-author line last. Git's own
hook passed each one. Nothing was pushed until Louis said so.

## References

- [docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops), the hard stops, *Every commit is Louis's* and *"Finish
  unattended"*
- `.githooks/commit-msg` and `.claude/hooks/`, which hold the author and the message
- [Decision record 0015][n0015], the framework only as released packages, and [record 0019][n0019], one package
  list, its sources mapped
- [The framework's ADR 0075](https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0075-test-what-you-touch.md),
  the full suite once, before the pull request
- The framework's [ship-it](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/ship-it/SKILL.md), at
  `d4f13bda`, rewritten here

[n0015]: ../../../docs/adr/0015-the-framework-only-as-released-packages.md
[n0019]: ../../../docs/adr/0019-one-package-list-its-sources-mapped.md
