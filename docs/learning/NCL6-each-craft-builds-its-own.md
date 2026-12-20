# NCL6, each craft builds its own files

![NCL6 at a glance: four builders and five reviewers, four guards, one writer to a file, a test that keeps the lists true, and what stays open](diagrams/NCL6-each-craft-builds-its-own.svg)

Until this cleanup, one generic agent, the implementer, built everything: C#, hooks, docs, a part's drawings. This
part gives each kind of work its own builder, makes another craft review what a builder wrote, and puts the limits in
scripts that refuse a call, where before they sat in sentences an agent could read and ignore. It is
[decision record 0020](../adr/0020-each-craft-builds-its-own-files.md) put to work, in 20 steps, and it exercises
skills 1, 7, 10, 15, 16, 17 and 18 of the [goal](../GOAL.md).

## The idea, in one rule

A builder writes only the files of its own craft, and the builder of what a file describes writes it. A builder never
reviews its own work: a different craft reads it, and only reads. No agent commits or pushes. The main session, the
orchestrator, never writes the work either. It routes, saves each owner's draft word for word, records Louis's picks
and checks each step's diff.

Four builders came out of that. The software engineer writes `src/`, `tests/`, the hooks, CI and a project's doc in
`docs/projects/`. The technical writer writes the rest of `docs/`, the agents, skills and rules, and a device's
`guides/`. The mechanical engineer writes `hardware/<device>/` with its OpenSCAD sources and drawings, and the
electronics engineer writes `hardware/<device>/electronics/` in KiCad. Five reviewers read their work: the code,
boundary and plan reviewers, and two new ones, a mechanical reviewer and an electronics reviewer, who may run
`openscad` and `kicad-cli` with their output only into their own folder of the session's scratchpad. The product manager, both
architects and the AI, test, embedded and field engineers stay owners that draft and advise, and now read with a
guarded shell.

## A rule in a prompt is a wish

Telling an agent "never commit" works until the day it doesn't. So each limit is held by a hook, a script Claude Code
runs before a tool call and which can refuse it. There are four, and all four sit in `.claude/settings.json`, because
a hook written in an agent's own file is skipped until the folder is trusted.

The **model hook**, `agent-model-by-difficulty.sh`, refuses an agent's start on any model and effort but Opus at high
or Sonnet at medium, so Haiku is out for every owner and builder. The five reviewers pass only with no model and no
effort passed, so the Opus high in their own files holds. The **read-only guard**, `read-only-agents.sh`, lets the
read-only agents run reading commands and write only into their own folder of the session's scratchpad. The **git guard**,
`agent-git-read-only.sh`, refuses any git that changes git's state for every agent that carries a name, and for one
that carries only an id, as a fork would. It also refuses `gh` in every form, since `gh` signs in with Louis's whole
GitHub token. And `permissions.deny` holds `Agent(fork)`, so the session cannot start a fork. The **path guard**,
`agent-write-paths.sh`, judges `Write`, `Edit`, `NotebookEdit` and Rider's four writing tools, and lets each builder
write only its own folders. The longest folder that holds a path decides who writes it, so `docs/projects/` is the
software engineer's although `docs/` is the technical writer's. A path in no folder is refused for everyone.

Each guard passes a call with no agent name as its very first line, so the main session keeps its shell and its edits
even if a guard's later code breaks. A guard that fails refuses the call, and `.claude/README.md` says how Louis
switches one off again, in Rider or with `disableAllHooks`. Only the software engineer may change a guard, and every
such change gets the boundary review. CI runs `bash -n` on every hook first, then each hook's cases.

## The doors the probes found

A guard that only reads a command's words can be walked round, so the build probed each one with a harmless marker
file in the scratchpad, and several doors were real. A script written into the scratchpad and run under an allowed
name, such as `<scratchpad>/x/cat`, ran, because the read-only guard judged a program by its last path part. Now a
program word holding a slash, a backslash or a leading `~` is refused, so only a bare name from the PATH runs.

`git -C` into a repository made in the scratchpad ran a program, since a crafted `core.fsmonitor` runs when git looks
at the tree. A read-only agent's `-C` may now name only the project, a folder inside it or the planning clone beside
it, compared as Git Bash spells a path. `git ls-remote --upload-pack` ran a command of the caller's choosing, so
`check_git`, the same in both guards, holds `ls-remote` to its reading options and refuses `--upload-pack` and the
hidden `--exec` in every spelling. `dotnet` left the read-only list because a planted `global.json` made
`dotnet --info` reach for SDK code in the scratchpad, and no read-only agent used it. Each of these was found on `main`
too, and each landed with its cases written first and seen failing.

The scratchpad itself was a door. It is one folder for the whole session, and every agent could write anywhere in it, so
an agent could overwrite the session's live files, a planted link to a repository among them, or delete the scratchpads
of other sessions. Now each agent writes outside the repository only in its own folder, `<scratchpad>/agents/<agent-type>/`,
the scratchpad being the one Claude Code names to the hook as `scratchpad_dir`. With none named, an agent writes nothing
outside the repository. The session keeps its own files beside `agents/`, and runs nothing inside it.

The git guard is an allow-list. A command that spells git, even with letters split by quotes, passes only as one
plain git call of its own: the whole command, with at most `MSYS_NO_PATHCONV`, `LC_ALL` or `LANG` in front. A
`GIT_CONFIG_*` setting can make even `git status` run a program, so any other setting, any wrapper such as `env` or
`timeout`, and any `;`, `&&`, `|` or redirection is refused, saying "run git as a command of its own". A command that
spells no git, such as `dotnet test`, passes as before. Two exceptions join the reading forms, each only as the whole
command: `git fetch origin main` for the code, boundary and plan reviewers, and the plan reviewer's
`git checkout --detach <commit>` inside its own worktree.

## Judging the word bash passes

Three review rounds each found a new spelling that slipped past the guards: a brace that bash expands into two options,
a wildcard that becomes a file's name, a backslash inside double quotes that hides a part of dots. Each was closed on its
own, and the next round found another. The cause was the same every time. A guard judged a word before bash had
finished with it, so it checked one word while bash ran another. The field calls this canonicalize before validate
(CWE-180), and it is why a check done before the data is put in its final form can always be walked round.

So the guards were changed at the cause. They now judge each word only as bash will hand it to the program. Outside
single quotes they refuse a `$` that isn't escaped, an unquoted brace, wildcard or parenthesis, and an unquoted `#` or
`~` that starts a word, since bash expands or drops each of those first. They also refuse a carriage return and a
backslash at a line's end. Inside double quotes a backslash is kept as bash keeps it, so `a\..\x` stays what it looks
like. A command that needs one of these characters quotes it in single quotes, and it passes as written. A few programs
got their own rule, because they read a word otherwise than its place suggests: `uniq` and `xxd` write their last word,
`rg` reads a `--` given as an option's value and reads on, `printf` can set a variable with `-v`, and `curl` fills a `#`
from the address and turns `{` or `[` into several addresses. One spelling is left, `x=~/y`, which bash expands after an
`=`, and the guard's header says so.

The guards were also too strict in one place, and it hurt honest work. A read-only agent saves a draft into its own
scratchpad folder with `cat > <own folder>/x.md` and a heredoc, which is the text written on the lines after the
command. Both guards refused it. The read-only guard saw backquotes, `$` signs and braces in the text and took them
for commands to run. The git guard saw the word git in the text and took it for a git call. So the ten agents the
read-only guard judges could not save a draft that talked about code or git.

Bash is calmer about it than the guards were. When the word that ends a heredoc is quoted, as in `<<'EOF'`, bash
expands nothing in the text, so a backquote there is only a backquote. The
[Bash manual](https://www.gnu.org/software/bash/manual/html_node/Redirections.html) says that when any part of that
word is quoted, the lines of the here-document are not expanded. So both guards now read the first line the way bash
does. When the word is one plain word quoted whole (`<<'EOF'`, `<<"EOF"` or `<<\EOF`), they set the text aside as data
and judge only the command line. That line may be `cat` or `tee` alone, with one plain `>` or `>>` and no stream number
before it. The read-only guard holds the file to the agent's own folder. The git guard sets the text aside only when
the file is in that folder too, and then reads only the words of the command line, never the text nor the file's name.

Everything else stays refused, each with its reason named. That means a word that isn't quoted, since bash would expand
the text, and `<<-`, whose tabs the guards don't strip. A second heredoc or a here-string beside it is refused, and so
is a word that is more than one plain word. A command line that bash carries on to the next line, or that has a comment
after the heredoc, is refused too. So is a stream number before the `>`, which sends the text somewhere other than the
file. So is a missing closing line, and anything after it but one line break. Wherever the guard isn't sure how bash
would read the line, it refuses. In the git guard a heredoc into any other file is read whole, as every command is.

One door had to stay shut. In `cat > a$'\'<<'EOF'`, bash reads `$'\'` as a string holding a quote, so the `<<'EOF'`
sits inside that string, no heredoc starts, and the next line runs as a command. A reader that only looked for
`<<'EOF'` would have set that line aside as data. The review probed this on a crafted call and found it refused, but
only because the git guard counts a `$'` as spelling git. So the read-only guard now refuses a command line that holds
a `$'` quote by name, besides any `$` outside single quotes. The git guard never sets such a body aside, so it reads the
whole command, and the `$'` still makes that command spell git. The idea is the one this section began with: a guard
has to judge a command the way its interpreter will read it, never a simpler way.

## What a word check cannot see

This is the honest limit, and record 0020's Context says it. The guards read a command's words, so they hold against
honest slips, not against a command built to hide git. An agent that writes `git commit` into a script and runs it
gets round the git guard, and so does one that builds git's name while the command runs, or pipes decoded text into a
shell. Git's own `commit-msg` hook checks the author and the message of a commit, but it doesn't run for every way
to make one, and it holds no push, reset or stash. Louis's review before he merges is the backstop. A guard is a
second wall, never the only one.

## One writer to a file

Two hardware docs, `parts.md` and `ir-ring-kit-and-assembly.md`, each held two crafts' words. They were split
paragraph by paragraph by the longest-folder rule. The electrical parts, the wiring and the electrical review went into
`hardware/eye/electronics/`, the bench-camera and assembly how-tos into `hardware/eye/guides/`, and the casing,
carriers, print plans and fit checks stayed in `hardware/eye/`. The seven wiring pictures and the supply wiring guide
moved from `drawings/` into `electronics/`: the electronics engineer copied each and the mechanical engineer removed
the originals, since neither may write the other's folder. Each half was then reviewed by the other craft, and the
moved files are byte for byte the same. The eight hardware skills each follow the split to the file that holds their
craft's part.

Two rules came with it. Record 0001 now allows OpenSCAD `.scad` files as CAD source for printed parts, written by the
mechanical engineer and never run by Nagwag's software, while every tool that draws the docs stays C#. And
`HardwareScriptsTests` refuses a `.py` file in `hardware/` outside `hardware/scripts/`, which is kept only as a
record. A doc in `hardware/` now follows the docs rules too: its pictures come from our JSON, and a circuit's from
its KiCad schematic, checked with `kicad-cli sch erc`.

## A test that keeps the lists true

Nagwag now keeps the same fact in several places: the model hook's list, the guards' lists, the table of owners in
`/route-specialist-work`, and each agent's Codex pointer. A fact kept twice drifts, so `AgentRosterTests` reads
every list against the files in `.claude/agents/`. Every name in a list must be an agent file, every agent file but
the investigator and the code, boundary and plan reviewers must be in the owners table (the two craft reviewers
are in it), and every agent has its Codex pointer. A run
that finds no list at all fails, so the test cannot pass by reading nothing. It was written with planted mistakes
first, and six failed on their assertions before it passed.

## The implementer is retired

The implementer was the last piece of the old way, and it stayed until every builder that replaced it had been built
and probed live, so the work could always go on. Then its agent file and its Codex pointer were deleted, and the path
guard and `AgentRosterTests` lost their exceptions for it. Every skill and agent that named it now names the craft's
builder: `do-a-step`, `finish-a-step`, `plan-verification`, `review-the-code`, `test-on-the-bench` and the rest.
`docs/CLAUDE.md` says in plain words that each step goes to its craft's builder, passed Opus high or Sonnet medium,
and links record 0020 for Louis's words and the reasoning.

Two more rules followed from the same idea. `/plan-a-feature` now says the main session never writes a plan: the
product manager drafts the scope and steps, and each part another agent owns goes to that owner. And every agent's
report ends with *What I found lacking*, so a gap in a skill, a tool or an agent file reaches Louis with the
orchestrator's own.

A last rule came from Louis on 2026-12-20: "skills should not be fixed it's must mould to what we need, this must be
a rule". Before it, a gap an agent reported waited for his word before any skill changed. Now the technical writer
changes the skill in the same work that found the gap, and he reads the change in that step's diff and commit. An
agent file, a hook or a tool still waits for his word, because those change what the guards enforce, and a skill
only changes how a job is done.

The first use of that rule was the check-in. It told a reviewer to use no tool at all, but a subagent's reply
reaches the session only through SubagentHandback, so an agent that obeyed could never answer. Every check-in on
that pull request called SubagentHandback and still showed 0 tool uses. So the check-in now names that call as its one
call, and a pass is still zero tool uses.

The same pull request's review showed two more gaps. A reviewer's `git -C <path> fetch origin main` was refused,
because the git guard passes a fetch only as exactly `git fetch origin main`, so the reviewers' files now say to run
git plainly in the main checkout they already stand in. And the review skill asked the reviewer to read the pull
request's check on GitHub, which needs `gh`, and `gh` is refused for every agent. Now the session reads the check and
gives the result in the review brief, and the review marks it as coming from the session.

## What it taught

The first lesson is that a rule in a prompt is a wish and a rule in a hook is a wall, which is least privilege for
agents: each gets only the access its job needs (skills 15 and 1, since the model pair is a rule too). Giving each
build to a worker and keeping the orchestrator off the files is orchestrator-workers from Anthropic's *Building
effective agents* (skill 10, and skill 7, since a skill and a rules file are the context other agents load). A
builder that never judges its own work is evaluator-optimizer, and Louis stays the human in the loop who reads
each reviewer's pair in `/tasks` before a merge (skill 16). `AgentRosterTests` teaches that one fact kept in two
places drifts and a test should hold both (skill 18). The *What I found lacking* ending is a feedback loop in
what the agents report, and it works on the same ground as observability (skill 17).

## What was measured

The model hook, the read-only guard, the git guard and the path guard each have a suite that was seen failing before its
guard changed, and each ends 0 wrong; the later door closes show their counts in their commits, from 94 wrong cases
in the path rule to 223 for `git -C`. `Nagwag.Rules.Tests` held 429 tests at the first builder and 444 at the last
text step, with one skip that was there before. Each builder and each reviewer was proved live with one allowed call and one
refused call, and the model hook refused a technical-writer start on Opus with medium effort.

## What is still open

Some things were not confirmed. Louis's `/subtask` probe, to see whether a fork carries an id the git guard sees, and
his `/tasks` reads of each reviewer's model and effort, are still his to do. Rider's four writing tools were not
connected, so the path guard reads their path fields from Rider's tool definitions and the live call is owed. What
the plan reviewer's `cwd` says inside its own worktree is not known, and the first real plan review finds out.

The plan also listed gaps found on the way, each a proposal for Louis and none a one-line fix. They are a
review skill for a printed part and the bench-proof lists the two hardware builders drafted; `.gitignore` lines for
KiCad's own files; a rule that `review-the-electronics` and `buy-the-hardware` return results to the owning writer
instead of recording them; a circuit layer for `review-a-boundary` beyond one line; the `.githooks/commit-msg`
header, which says git runs it for a whole rebase; whether Claude Code's sandbox can keep `.git` from an agent's
writes; a contradiction about the 2 mm aluminium plates between two hardware docs; and `gh`'s missing scope for
the project board. `GOAL.md` has no row for building with agents yet.

## For the framework

Nothing to move: every guard here is Nagwag's own hook of Claude Code. The idea of a guard that judges by a list of
named agents is not in the framework, and no framework fix is owed.

## What to read

[Decision record 0020](../adr/0020-each-craft-builds-its-own-files.md) holds the rule, and its Context holds the
limits of a word check. `.claude/README.md` lists each agent, each hook and the way back from a broken guard, and
`.claude/skills/route-specialist-work/SKILL.md` holds the owners table that `AgentRosterTests` checks.

---
[Write-ups](README.md) · [Goal](../GOAL.md)
