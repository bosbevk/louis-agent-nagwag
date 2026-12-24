# As the investigator

What the `investigator` agent (`.claude/agents/investigator.md`) does when it runs
[`/investigate-a-finding`](SKILL.md) as a subagent, under the hook that keeps it reading. A read-only domain owner's
Bash runs under the same hook, so what follows on counting holds for it too, and every owner leaves a probe and a
fetch to the session, as [as-a-subagent.md](as-a-subagent.md) says.

It runs in the main checkout, and a hook, `.claude/hooks/read-only-agents.sh`, refuses every command of its
that could change something there, so it reads, and downloads only into its own folder of the scratchpad,
`<scratchpad>/agents/investigator/`. A probe that runs code is
named in its report, and the session that asked runs it only when it is plainly its own work, else Louis is asked.

A count across many symbols is one multiline Grep, since the hook refuses a shell `for` loop, and a folder's size
counts only its `.cs` and `.razor` files, as the framework's `FolderSizeTests.CountSourceFiles` does. Top-level types
in a file are counted with one Grep for declarations that start at column 0. Lines over a length leaving out web
addresses are one `git grep -n -E -e '^.{121,}$' --and --not -e 'https?://'`, one plain git call, since the git
guard refuses a pipe. A count of zero is proved by matching its complement's count: with `-c`, the long lines
holding an address (`--and -e 'https?://'`) and those without add up to all long lines (`-c -E -e '^.{121,}$'`), as
132 templates less 83 records gave the 49 found. Two lists are compared by two Grep calls set side by side, never
`sed` as a filter or a jq regex, which the hook refuses.

Where the hook refuses a fetch or even a tool's `--version`, it compares against the tool by reading the tool's own
source at its pinned version, and names that version.
