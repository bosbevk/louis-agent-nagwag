# NFX6, a bench run's logs can be committed (23 December 2026)

![NFX6 at a glance: git now takes a bench run's logs, the evidence rule allows a .txt file, and each file is looked at for a key, an address or a serial number before the commit](diagrams/NFX6-bench-logs-can-be-committed.svg)

A bench run is how Nagwag proves something on real hardware, and its logs are part of the proof. NFX6 is a small fix
that lets those logs into the repository. It works on two skills of the [goal](../GOAL.md): safety and security (15),
and testing and shipping (18).

## The logs would have stayed on the laptop

[The bench skill](../../.claude/skills/test-on-the-bench/SKILL.md) says a run keeps its run files and service log in
`logs/`. But `.gitignore`, git's list of what to leave alone, left out `*.log` and `logs/` everywhere. So the logs of a
run would never have reached the repository, and nothing on the laptop said so. The test that checks every run folder,
`BenchEvidenceTests`, also refused a `.txt` file.

That test reads the files on your disk, not the files git holds. So it can be green on the laptop while git never took
a file. A copy without the file, such as the one GitHub checks, only notices when the run's README names it.

## Two exceptions, after the rule they undo

`.gitignore` still leaves logs out, and two lines under `hardware/*/bench/` let them back. One is for the `logs/`
folder and one for `*.log` files. The folder needs its own line, because git can't let a file back in while the file's
folder is left out. Each exception also stands after the line it undoes. The evidence rule now allows `.txt` beside
`.log`.

The price is that a log is now one `git add` away from a public repository. So the bench skill says what never goes
in, a board's serial number and a network address among them, and that a log is filtered before it is saved. It also
says to run `git add --dry-run` on the run folder, which shows what git would take without taking it.

## What was measured

No model was called and no eval measured this fix. Before it, `git check-ignore --no-index`, which asks git whether it
would leave a path out, named three bench paths. After it, it named none of them. `logs/chat.log`, `*.env`, `*.key`
and `*.pem` are still left out. No bench log has been committed yet, so no real run has been through it.

Two tests stand for the fix. `ARunsTextFile_Passes` holds that a run may keep a `.txt` log.
`TheIgnoreList_LetsARunsLogsThrough` reads `.gitignore` and holds that each exception comes after its rule. It never
asks git, so `--dry-run` stays the check by hand.

## What didn't work

The check meant to guard a run's evidence could stay green while git dropped part of that evidence. A rule about files
on disk doesn't say whether those files get committed.

## For the framework

Nothing to move.

## What to read

git's own pages on [`.gitignore`](https://git-scm.com/docs/gitignore) and
[`git add`](https://git-scm.com/docs/git-add), and the fix's
[issue](https://github.com/bosbevk/louis-planning/issues/310).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
