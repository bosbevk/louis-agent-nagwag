# NFX6, a bench run's logs can be committed (23 December 2026)

![NFX6 at a glance: git now takes a bench run's logs, the evidence rule allows a .txt file, and before the push a test and a person check the run's files for keys, addresses and serial numbers](diagrams/NFX6-bench-logs-can-be-committed.svg)

A bench run is how Nagwag proves something on real hardware, and its logs are part of the proof. NFX6 is a small fix
that lets those logs into the repository. It works on two skills of the [goal](../GOAL.md): safety and security (15),
and testing and shipping (18).

## The logs would have stayed on the laptop

[The bench skill](../../.claude/skills/test-on-the-bench/SKILL.md) says a run keeps its run files and service log in
`logs/`. But `.gitignore`, git's list of what to leave alone, left out `*.log` and `logs/` everywhere. So adding a run's
folder would have left its logs out without a word. The test that checks every run folder, `BenchEvidenceTests`, also
refused a `.txt` file.

That test reads the files on your disk, not the files git holds. So it can be green on the laptop while git never took
a file. A copy without the file, such as the one GitHub checks, only notices when the run's README names it.

## Two exceptions, after the rule they undo

`.gitignore` still leaves logs out, and two lines under `hardware/*/bench/` let them back. One is for the `logs/`
folder and one for `*.log` files. The folder needs its own line, because git can't let a file back in while the file's
folder is left out. Each exception also stands after the line it undoes. The evidence rule now allows `.txt` beside
`.log`.

The price is that anything put in a run's `logs/` is now one `git add` away from a public repository. So the bench skill
says what never goes in, what may be taken out of a log, and that a filter called `hide` runs on the Pi, proved first
with a line that prints only a count. The part of it that reads the Pi's number hasn't been run on a Pi yet. The skill
also says to run
`git add --dry-run` on the run folder, which shows what git would take without taking it.

## A check that reads what the files hold

`RunPrivacyTests` reads every file in the run folders but the pictures, opening each `.gz`, and the names of files and
folders. It looks for an address, a board's serial number, a private key, a secret beside its name, a tell-tale file
name and a radar's Bluetooth name. A finding says where and what kind, never the text.

It can't see inside a picture, a secret with no name beside it or after a plain colon, a serial number that isn't 8 to
16 hex digits, an address with no separators, a home network address or a Wi-Fi name. So a person still looks. It helps
only before the push, because GitHub's check runs once the text is public.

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

The first review then found that the fix leaned on a person's look alone, which is why the check above came in. The
skill also asked for filtered logs without saying what may be filtered, and the list checked by hand didn't ask for the
look. The ignore test's summary claimed more than the test holds, and two sentences here were off.

## For the framework

Nothing to move.

## What to read

git's own pages on [`.gitignore`](https://git-scm.com/docs/gitignore) and
[`git add`](https://git-scm.com/docs/git-add), and the fix's
[issue](https://github.com/bosbevk/louis-planning/issues/310).

---
[Write-ups](README.md) · [Goal](../GOAL.md) · [Docs index](../README.md)
