# 0020. Each craft builds its own files

**Status:** Accepted · **Date:** 2026-12-19 · **Recorded:** 2026-12-19 (Louis, on NCL6's plan, choice 9: "a new record 0020, as worded") · **Amended:** 2026-12-20 (Louis, on NCL6's review fixes, the scratchpad rule: "yes to all three, finish unattended"); 2026-12-21 (Louis, each pick recorded, an owner's as well as his: "yes to both agent files and 0020")

![0020 at a glance: each craft builds its own files, another craft reviews them, no agent commits or pushes, a guard holds each builder to its paths, and the orchestrator never writes the work](diagrams/0020-each-craft-builds-its-own-files.svg)

## Context

Until now one agent, the implementer, built every step's code, and the session that orchestrated the work briefed it.
Louis's words of 12 December 2026 set that up: "you will never implement the code but hand it off to the implementer".
The work now has more crafts than code: documents, skills and agent files, a circuit, a printed part. Each has its own
builder and its own reviewer, and a builder that can write anywhere can write another craft's files or mark its own
work as reviewed. So the rule is now about who writes which files and who may not review what.

The guards that hold a builder to its paths are hooks of Claude Code on Louis's machine, extra safeguards as in
[record 0001](0001-three-standing-rules.md). They don't run in a cloud thread or in Codex, and `docs/CLAUDE.md` holds
the rule.

The git guard reads a command's words, so it holds against honest slips, not against a command built to hide git. An
agent that writes `git commit` into a script and runs it gets round it, and so does one that builds git's name while
the command runs, such as `gi?.exe` or `$(printf '\147it')`, or pipes decoded text into a shell. Git's own commit-msg
hook checks the author and the message of a commit made by `git commit`, a merge or a reword during a rebase, and the
committer's name too, while git's hooks path points at `.githooks`; it doesn't run for a plain pick, squash or fixup in
a rebase, `cherry-pick`, `revert`, `am`, `commit-tree` or `--no-verify`, it holds no push, reset or stash, and it can't
tell who ran the commit. Louis's review before he merges is the backstop.

The read-only guard, which holds the read-only agents, refuses a program named by a path, such as `/usr/bin/anything`. It
still reads only words. So a program found on the `PATH` that runs a file an agent wrote into the scratchpad still
gets past it, beside the git guard's script-file limit above, and Louis's review is the backstop here too.

The path guard reads a shell command's words for the files it writes, and judges each as a Write of that file. It
can't see a script or a program that writes for itself, such as `dotnet run`, `python`, a test or a build, nor a
command handed to another shell, such as `bash -c` or `eval`. It judges a folder removed or moved by its own path, so
a folder that holds another craft's folder, as `docs/` holds `docs/projects/`, passes for the craft that owns the
outer one. Louis's review is the backstop here too.

The scratchpad is one folder for the whole session, and until the rule below an agent could write anywhere in it. The
boundary review of pull request #57 (its findings H4 and M1) found two ways that went wrong: an agent could delete every session's
scratchpad, and one could overwrite the session's own live files, a planted link to a repository among them. Each agent
now has a folder of its own, so a write that goes wrong stays among that agent's own files.

## Decision

**Each craft builds its own files.** A builder writes only the files of its own craft, and the builder of what a file
describes writes it. A builder never reviews its own work: another craft reviews it, read-only. No agent commits or
pushes. A guard holds each builder to its paths, and only the software engineer changes a guard, with a boundary
review each time. The orchestrator never writes the work. It saves each owner's draft word for word, records each
pick, Louis's in his words, with the date, and keeps each step's record.

An agent writes outside the repository only in its own folder of the session's scratchpad,
`<scratchpad>/agents/<agent-type>/`, named by Claude Code's `scratchpad_dir`; with none named, it writes nothing outside
the repository.

## What it costs

A change that crosses crafts takes more than one builder and more than one hand-off, and the orchestrator keeps the
record of each. A builder stuck on a path outside its craft stops and hands the work back, since the guard refuses the
write. Because only the software engineer changes a guard, a path that is wrong waits for that engineer and a boundary
review.

A brief names the agent's own folder for every file the agent must write outside the repository, and the session keeps its
own files in the scratchpad outside `agents/`. A hook that cannot read `scratchpad_dir` leaves an agent no place to write
outside the repository, so it hands the work back.

The guards are word checks, and the three limits above stay open. What holds against them is Louis's review before a
merge.

## Links

- [Decision record 0001](0001-three-standing-rules.md), the guards as extra safeguards, and where the rule itself is held
- [Decision record 0004](0004-a-devices-limits-live-in-the-device.md), [0006](0006-what-nagwag-may-do-alone.md),
  [0010](0010-the-sirens-board-owns-the-armed-state.md) and
  [0014](0014-only-the-sirens-board-switches-the-house-siren.md), the rules a boundary review guards

---
[Decisions](README.md) · [Architecture](../architecture/README.md)
