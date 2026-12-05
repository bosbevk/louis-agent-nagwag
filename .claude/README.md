# Claude's instructions

This folder holds what Claude Code reads to work in Nagwag's repository. This page says how it is laid out. It is
for a person who wants to change an instruction, and for Claude when it needs to find one. By Claude Code's docs,
this page is not one that Claude Code loads by itself.

## Three layers, by when each is needed

An instruction costs room in Claude's context on every turn it is loaded. So each one is loaded only when it is
needed, and the ones that must never be missed are loaded always.

| Layer | Files | When Claude Code loads it |
|---|---|---|
| Always | `docs/CLAUDE.md`, which the root `CLAUDE.md` imports | Every session, whole |
| With a kind of file | None yet. Nagwag's rules files come with child N0.2 | When a matching file is read or edited |
| For a job | `skills/{name}/SKILL.md` | Its description is always in view. Its body loads when Claude judges the job matches, or when someone types `/name` |

Two rules follow from the last row.

1. **A hard stop is never in a skill.** A skill's body loads on Claude's judgement, so what must hold on every turn,
   such as "nothing is bought without Louis's yes", stays in `docs/CLAUDE.md`.
2. **A skill puts its must-dos first.** When a long session is compacted, Claude Code puts back the first 5,000
   tokens of each skill it used, newest first, and 25,000 in all. So an older skill can be dropped whole, and is
   loaded again when its job comes back.

A rule a program can check is guarded by a hook as well, since a hook runs whether or not a skill loaded. Two are
in `hooks/`, named in `settings.json`, copied unchanged from the framework under
[decision record 0001](../docs/adr/0001-three-standing-rules.md)'s exception for development tooling. Their
messages still name the framework's `/ship-it` and `/open-a-pull-request`, which Nagwag gets with child N0.4.
`set-the-author.sh` runs when a session starts and makes Louis the author where none is set or Claude is.
`refuse-claude-lines.sh` runs before every shell command and refuses a commit as Claude, or a commit or a pull
request whose own command text carries a line that names Claude, other than a commit's co-author line.

They are extra safeguards and not where the rule lives. A hook does not run in a cloud thread, nor for a commit
made in Rider's own git window, and it cannot see a message read from a file. So `docs/CLAUDE.md` holds the rule,
and stays the real stop.

## Beside the framework

In a thread with both repositories open, the framework's `CLAUDE.md`, its always-on rules and its skills load
beside these. Claude Code does not decide between two instructions that disagree, so nothing here may contradict
the framework's. A skill both repositories have keeps its name here, and Nagwag's copy is offered under the prefix
`louis-agent-nagwag:` for Nagwag's files. In Rider, opened on Nagwag alone, only this folder loads.

## The skills

A file beside a `SKILL.md` is the skill's own, such as its test jobs in `tests.md`.

| Group | Skill | Its job |
|---|---|---|
| Maintain | `write-a-skill` | A skill is written or changed |

---
[The development guide](../docs/CLAUDE.md) · [Docs index](../docs/README.md)
