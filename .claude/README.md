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
| With a kind of file | `rules/`: `repo-map.md`, `design-rules.md` and `photos.md`, which have no `paths` header and so load in every session, and `csharp.md`, `csharp-summaries.md`, `csharp-locks.md`, `csharp-names.md` and `csharp-scope.md`, which load when a `.cs` file is read or edited. `tests.md`, `tests-clocks.md` and `tests-by-hand.md` load with a file under `tests/`. `docs.md` loads with any `.md` file. `prompts.md` loads with a prompt under an `agents/` folder or a `SKILL.md`, both under `src/` (never Claude Code's own agents and skills in `.claude/`), with a `…ToolMessage.cs`, and with the tools and resource classes, `src/**/Tools/*.cs`, `src/**/*Tools.cs` and `src/**/*Resource.cs`. `hosts.md` loads with any file in the five programs' folders | When a matching file is read or edited; a rule with no `paths` header, at the start of every session |
| For a job | `skills/{name}/SKILL.md` | Its description is always in view. Its body loads when Claude judges the job matches, or when someone types `/name` |
| For a code or boundary review | `agents/code-reviewer.md` and `agents/boundary-reviewer.md`, each a subagent that pins Opus 5.6 at high, preloads its review skill whole, and may use only Read, Grep, Glob, Bash, Write, WebFetch, WebSearch and Rider's eight read tools (`get_file_problems`, `lint_files`, `search_symbol`, `get_symbol_info`, `search_text`, `search_regex`, `findTests`, `get_project_problems`): no agent of its own, no other MCP tool and no edit tool | When a thread starts the agent for a review, with model `opus` and effort `high` passed on the start and the brief's first line saying so, which the agent accepts as its check (`skills/review-the-code/check-in.md`); its skill is its procedure, and it reviews directly |
| For a plan's review | `agents/plan-reviewer.md`, a subagent that pins Opus 5.6 at high, preloads `review-a-plan` whole, runs in a temporary Git worktree of its own, and may use only Read, Grep, Glob, Bash, WebFetch, WebSearch and Rider's eight read tools, with `disallowedTools` taking Write and Edit away. It checks out the code commit and reads the GitHub plan supplied in its brief, writes no file, and replies with the review file's text, which the session that started it saves in its scratchpad, outside `agents/`. Rider's tools answer for the main checkout, not its worktree | When a thread has saved a plan in GitHub Issues, as `review-a-plan`'s third stop says; its skill is its procedure, and it reviews directly |
| For an investigation | `agents/investigator.md`, a subagent that pins Opus 5.6 at high, which holds when a session passes no model (a session passes Sonnet medium only for a finding about wording, naming or a doc's claim, as `docs/CLAUDE.md` rule 10 says), preloads `investigate-a-finding` whole, and may use only Read, Grep, Glob, Bash, WebFetch, WebSearch and Rider's eight read tools, with Write and Edit taken away. It runs in the main checkout, not a worktree, since a worktree starts from the default branch and would miss the current branch edits. A `PreToolUse` hook in `settings.json`, `hooks/read-only-agents.sh`, which acts only on the calls of the agents it lists, the investigator among them, holds it to reading there: every Bash command it gives is judged before it runs, and one that could write outside its own folder of the scratchpad, `<scratchpad>/agents/investigator/`, change git's state or GitHub, or run code is refused. It spends no money, and a probe that runs code is named in its report for the session to run | When a session hands a finding to be investigated as a subagent; its skill is its procedure, and its reply is the whole answer |
| For a craft's files | `agents/software-engineer.md`, `agents/technical-writer.md`, `agents/mechanical-engineer.md` and `agents/electronics-engineer.md`, the four builders. Each preloads the skills of its craft and names no model and no effort: the session that starts it passes Opus with high effort or Sonnet with medium, and the model hook refuses any other start. Each may read, write and edit files, run Bash and read the web, and the software engineer also has PowerShell and Rider's tools. `hooks/agent-write-paths.sh` holds each to the files of its own craft, and `hooks/agent-git-read-only.sh` holds its git to reading. Each runs in the main checkout, on the session's branch, while that session waits; it spends no money, starts no agent, and stops and hands back a choice the plan or the brief doesn't settle. Each hands its change back uncommitted | When a session hands one the work of its craft; its report names the files changed, the sources it checked and what blocked it, and ends with what it found lacking |
| For a craft's review | `agents/mechanical-reviewer.md` and `agents/electronics-reviewer.md`, each a subagent that pins Opus 5.6 at high, preloads the skills of its review, and may use only Read, Grep, Glob, Bash, WebFetch and WebSearch, with Write and Edit taken away. Its Bash runs under the read-only guard, which lets these two alone also run `openscad` and `kicad-cli sch`, every output into the reviewer's own folder of the scratchpad, `<scratchpad>/agents/<agent-type>/`. It reviews in the main checkout what the mechanical or electronics engineer handed back | When a session hands over a part, an enclosure or a circuit another agent drafted; never work the same agent built |
| For how a product looks | `agents/graphic-designer.md`, which pins Fable at high and preloads five design skills of Louis's plugins. It may use Read, Write, Edit, Grep, Glob, Bash, WebFetch, WebSearch and twelve of the Playwright browser's tools, and writes only in its own scratchpad folder | When a session hands one a drawing brief; another agent checks what it draws |
| For a specialist, writing only in its own scratchpad folder | `agents/product-manager.md`, `agents/systems-architect.md`, `agents/software-architect.md`, `agents/ai-engineer.md`, `agents/test-engineer.md`, `agents/embedded-engineer.md` and `agents/field-engineer.md`. Each preloads its skills, names no model and no effort, and may use only Read, Grep, Glob, Bash, WebFetch and WebSearch, and the five planners also Write and Edit, kept to their own scratchpad folder by the path guard, which holds the shell writes of all seven there too. Its Bash runs under the read-only guard, which runs no code, and its git under the git guard | When a session hands one a brief for analysis, the part of a plan it drafts, or a finding in its domain |

Every agent a session starts also loads `docs/CLAUDE.md` and the always-on rules: Claude Code's subagents page says a
subagent loads the CLAUDE.md files its main conversation does, and none of Nagwag's agent files sets
`omitClaudeMd`. Most of their files also say to read the guide and the scoped rules.

Two rules follow from the first three rows.

1. **A hard stop is never in a skill.** A skill's body loads on Claude's judgement, so what must hold on every turn,
   such as "nothing is bought without Louis's yes", stays in `docs/CLAUDE.md`.
2. **A skill puts its must-dos first.** When a long session is compacted, Claude Code puts back the first 5,000
   tokens of each skill it used, newest first, and 25,000 in all. So an older skill can be dropped whole, and is
   loaded again when its job comes back.

A rule a program can check is guarded by a hook as well, since a hook runs whether or not a skill loaded. Louis's
rule that every commit is his, and that only one co-author line names Claude, has three: two of Claude Code's in
`hooks/`, named in `settings.json`, and one of git's own in `../.githooks/`. All three are allowed as development
tooling by [decision record 0001](../docs/adr/0001-three-standing-rules.md). The two in `hooks/` start from the
framework's, and Nagwag's no longer match them byte for byte.

The choice of model for an agent's start has one too, `hooks/agent-model-by-difficulty.sh`, run before every Agent
call. It judges the agents named in its one list, `judged`: the `investigator`, each of the twelve domain owners in
`skills/route-specialist-work/SKILL.md`'s table, such as `technical-writer` or `embedded-engineer`, and the five
reviewers, `code-reviewer`, `boundary-reviewer`, `plan-reviewer`, `mechanical-reviewer` and `electronics-reviewer`,
each with its file in `agents/`. Their names may be written in any case, since Claude Code
finds an agent that way. Every other agent's start passes untouched, before the hook reads the start as JSON. The
investigator gets two pairs: no model and no effort, for its own Opus 5.6 at high, or Sonnet with medium effort. An
owner's file pins no model and no effort, so a start that gave neither would run on whatever the session runs on.
That is why an owner's two pairs are both named on the call, Opus with high effort or Sonnet with medium, and a start
with neither is refused. A reviewer's file pins Opus 5.6 at high, and a reviewer started with neither loaded at
medium effort and refused, so a reviewer gets one pair, passed on the call: `opus` and `high` (Louis, 2026-12-21:
"always pass opus high"). Anything else it refuses, naming the agent and its
pairs. The graphic designer's file pins Fable at high, the one agent Fable runs for by Louis's word of 23 December
2026, and it starts with neither, or with `fable` and `high` on the call. Haiku it refuses for every agent it
judges, and Fable for every other, since that runs only on Louis's word and he starts it himself. Its cases are in
`hooks/test-agent-model-by-difficulty.sh`, which the check on GitHub runs.

The commit itself is judged by git's own hook, `.githooks/commit-msg`, since 5 December 2026 (Louis's pick, "Git's
own hooks + a small guard"). Three boundary reviews kept finding new ways to spell an author or a message in a
command that a hook reading the command's text missed. Git's hook runs inside git, after the command is parsed, so
it judges the author and the committer git will really write, through `git var`, and the message it will really
keep, however they were given. It stops a commit unless both are exactly Louis Marais and his noreply address, and
unless the message is free of a session trailer, a "Generated with" or "Generated by" Claude Code line, a session
link, and any co-author line naming Claude or Anthropic but the plain `Co-Authored-By: Claude <noreply@anthropic.com>`.
Git runs it for `git commit`, `--amend` too, a merge that makes a merge commit, and `git rebase`, from a session and
from Rider's git window alike, but only while `core.hooksPath` is `.githooks`.

`set-the-author.sh` runs when a session starts. Where this repository's own git config holds anything but Louis's
exact name and noreply address, his personal address too, it sets Louis there, and it sets `core.hooksPath` to
`.githooks`. It acts only on the repository it sits in.

`refuse-claude-lines.sh` is the small guard around git's hook, before every command of Claude Code's Bash and
PowerShell tools and before the GitHub tools of an MCP server that write. For a git command (as `git`, `git.exe` or
its full path, on any line of the command) it refuses a commit, a merge, a pull or a rebase while git's hook is not
switched on; what makes a commit without git's hook (`cherry-pick`, `revert`, `am`, `commit-tree`, `fast-import`,
`filter-branch`, `--no-verify` and commit's `-n`); and what could switch git's hook off or hide a verb (a mention of
`hooksPath`, git configuration from the environment, an included config file, or an alias). It also refuses what
never passes through git on this machine when its text names Claude: a pull request's body or merge message by
`gh`, a pull request, an issue, a file, a commit or a merge through GitHub's API by `gh` or `curl` or GraphQL, and
the GitHub tools. A comment, a review and a reply pass. Text that only writes about these lines is refused too, so
it goes in a file.

Git's hook counts as switched on when `core.hooksPath` leads to this repository's own `.githooks` and its
`commit-msg` is there. That is the plain `.githooks` the start sets, or the absolute path Claude Code writes in its
place whenever it makes a worktree for an agent, such as a reviewer: Claude Code rewrites the setting there, and git
still runs the same hook through it. On Windows the two are compared as Git Bash spells a path, so backslashes, a
drive letter or another case don't matter; a path to any other folder, or none, still refuses the commit.
`test-refuse-claude-lines.sh` holds those cases on a throwaway repository of its own, and the check on GitHub runs it.

One line that names Claude may stand in a pull request all the same: the footer the cloud platform adds to the end of
every pull request body a cloud thread saves, `Generated by Claude Code` with its link (Louis's pick, 5 December 2026,
in `docs/CLAUDE.md`). The platform adds it after the save, in a cloud thread, where no hook runs, and a thread never
writes it itself. So the guard needs no exception and stays as strict as it is: a command that would write the footer,
such as a Rider session saving a body copied with the footer in it, is refused, and the body is sent again without it.
The exception is the platform's own line, never a permission to write one.

`read-only-agents.sh`, the read-only guard, guards another rule. It is named in `settings.json` before every Bash and
PowerShell command, and a subagent's command fires it too, carrying the agent's name. It judges only the commands of
the agents on its one list, the investigator, the product manager, both architects, the AI, test, embedded and field
engineers, and the mechanical and electronics reviewers, matching each name in any case of its letters, and lets
every other caller's pass at once. A call that carries no agent's name, the main session's, passes on the hook's first
line after it reads its input, before any of its functions is defined, so a mistake further down can't refuse the
session's own commands. Five of the ten, the planners, hold Write and Edit, and the path guard keeps them to their own
folder. For the other five, taking Write and Edit away doesn't stop a shell command from writing, and these agents work
in the main checkout, so the hook holds every one of the ten to a shell that writes only in its own folder, and each
refusal names the agent it refused.

It splits a command the way the shell does, quotes and all, and judges each word only as bash will hand it to the
program, since a check of a word that bash then changes judges another word than the one that runs. So outside single
quotes it refuses an unescaped `$`, an unquoted `{ } * ? [ ( )`, and an unquoted `#` or `~` that starts a word, each of
which bash expands or drops first. It refuses a carriage return, and a backslash before a line break or at the end of
the command. Inside double quotes a backslash is dropped only before `"`, `\` or `$`, as bash drops it, and outside any
quote it keeps the next character. To pass such a character, quote it: single quotes keep every one, as in
`awk '{print $1}'` and `git grep -nE '^.{121,}$'`, and double quotes keep all but `$`, as in `find src -name "*.cs"`.
A few programs are read as they read: `uniq` and `xxd` take only options before their last word, `rg` has every word
judged, `printf` takes no option, and `curl` refuses a `#` in an `-o` name and a `{` or `[` in an address unless `-g`
is given. One spelling is beyond it, bash's tilde after an `=` in a word that looks like a setting, such as `x=~/y`.

It lets a command run only when every part is a program on its read list, used to read: files, git's reading commands,
and `curl` or `pdftotext` writing only into the agent's own folder of the session's scratchpad,
`<scratchpad>/agents/<agent-type>/`. Anything else is refused with code 2, a failure of the hook itself too, since
Claude Code lets a call run when its hook fails any other way. A setting in front of a program is refused too, `GIT_` ones included, but
for `MSYS_NO_PATHCONV`, `LC_ALL` or `LANG` with a plain value, and `env` and `export` are not on its list.
One heredoc is let through, because it is the way the five without Write and Edit, the investigator, the embedded and
field engineers and both craft reviewers, write a file into their own folder; the five planners write with Write and
Edit. It is one whose delimiter is a
single plain word quoted whole (`<<'EOF'`, `<<"EOF"` or `<<\EOF`), fed to `cat` or `tee` alone with one `>` or `>>`
with no stream number before it, into the agent's own scratchpad folder, with nothing after its closing line but the
line break. Bash expands nothing in such a body, so the guard never judges it and only reads the command line. Every
other heredoc is refused: an unquoted delimiter, `<<-`, a second heredoc or a here-string, a `$'` quote on its command
line, a stream number before the `>` (which sends the body somewhere other than the file), anything after the closing
line, or no closing line at all.
`test-read-only-agents.sh` holds its cases, the commands it must let run and the ones it must refuse, for each agent it
judges.

`agent-git-read-only.sh`, the git guard, does the same job for git, for every agent a session starts. It judges every
subagent's command, whatever agent it names, and a call that carries an agent's id and no name, as a fork's might. The
main session's call carries neither and passes at once, and `settings.json` denies `Agent(fork)` besides. A builder
has to write files and run the tests, so most of what it does passes untouched, `dotnet` and all. What the guard stops
is git changing git's state, and `gh`, which reaches GitHub with Louis's whole token and which it refuses in every
form. A command that spells git passes only as one plain git call of its own: the whole command is git, with nothing
in front of it but `MSYS_NO_PATHCONV`, `LC_ALL` or `LANG` set to a plain value, and no `;`, `&&`, `|`, redirection,
`$( )` or wrapper such as `env` or `bash -c`. The one heredoc the read-only guard lets through, a quoted plain-word
delimiter fed to `cat` or `tee` alone with one `>` or `>>`, is read differently here, and only when its file is in the
agent's own scratchpad folder. Then the guard reads only the words of its command line for `git` and `gh`, never the
body nor the file's name, so a file that talks about git or GitHub can be written, while git or gh as the command is
still refused. A heredoc into any other file, or from a call that names no agent or no scratchpad, is read whole, as
before. A git call's subcommand must be one on the read-only guard's read list, such as
`status`, `diff`, `log` or `show`, plus `stash list`, `worktree list` and the reading forms of `branch`, `tag`,
`remote` and `config`. After `branch` or `tag` every word is checked against its listing forms, so
`git branch -v -D x` is refused although `-v` alone would list. `remote` takes `-v` and nothing after it, `config` may
only get or list values, and `ls-remote` is refused any option that names a program for it to run. Two exceptions
join the reading forms: the code, boundary and plan reviewers may run exactly `git fetch origin main`, and the plan
reviewer may also run exactly `git checkout --detach` and a commit, only inside its own worktree. A PowerShell command
that names git is refused with a note to read git from Bash, where the guard can parse it. The guard ends with code 2
when it fails itself, `test-agent-git-read-only.sh` holds its cases, and it stops an honest slip, not a command written
to hide git. The read-only guard keeps its own copy of the read list, and the two are held identical. Both judge a
word by the same lines, so an unquoted `$`, brace or wildcard is refused in a builder's command too. The agent's own
folder is judged by the same lines in both, and the git guard's suite holds them identical.

`agent-write-paths.sh`, the path guard, holds each builder to the files of its own craft, and the code and boundary
reviewers, the five planners and the graphic designer to their own scratchpad folder. It runs before every call of
Claude Code's Write and Edit tools, of Rider's four tools that write: `reformat_file`, `rename_refactoring`,
`safe_delete` and `move_type_to_namespace`, and of Bash and PowerShell. A call with no agent's name, the main session's, passes at once. A table in
the hook names each folder or file and who may write it, and the longest entry that holds a path decides, so
`docs/projects/` is the software engineer's although `docs/` is the technical writer's. A path in no entry is refused
for every agent, and `hardware/scripts/` and `hardware/print/` are written by nobody. The two reviewers, the five
planners and the graphic designer have no row in the table, so they write only in their own scratchpad folder. Outside the repository an agent
writes only in its own folder of the session's scratchpad, `<scratchpad>/agents/<agent-type>/`, named by Claude Code's `scratchpad_dir`, and with none named it writes nothing outside the repository.

The guard also reads every shell command of every agent for the files it writes, and judges each as a Write of that
file. In Bash it reads the redirections, `tee`, `rm`, `rmdir`, `unlink`, `touch`, `mkdir`, `truncate`, `sed -i`, `dd of=`,
`cp`, `mv` and `ln`, and the outputs of `openscad` (`-o`, `-d`) and `kicad-cli` (`-o`, `--output`); in PowerShell the
redirections and `Set-Content`, `Add-Content`, `Clear-Content`, `Out-File`, `Tee-Object`, `Remove-Item`, `New-Item`,
`Copy-Item`, `Move-Item` and `Rename-Item`. An agent with no row in the table writes through the shell only in its own
scratchpad folder. A write whose file it can't place is refused, even for the file's owner: a `$` variable, a
substitution, a wildcard, a brace, a `~`, a path rooted with no drive letter such as `/tmp`, or a relative path when
Claude Code named no folder for the call or the command changes folder. It can't see a script or a program that writes
for itself (`dotnet run`, `python`, a test, a build), a command handed to another shell (`bash -c`, `eval`, `xargs`),
`git`, a PowerShell write through .NET or a cmdlet it doesn't name, or the `.kicad_prl` that `kicad-cli` writes beside
a schematic. A folder removed or moved is judged by its own path, so one that holds another craft's folder passes for
the craft that owns the outer one. It doesn't see the other files that a rename or a move changes either, so the
session's diff check and the code review do. `test-agent-write-paths.sh` holds its cases, and
`test-agent-write-paths-shell.sh` the shell's.

The hooks for Louis's commit rule are extra safeguards and not where that rule lives. No hook of either kind runs in a cloud thread, which a
check on 5 December 2026 confirmed in a cloud session on Nagwag alone; that session's own instructions even asked
for the lines the rule forbids. Claude Code's guard does not run for Rider's own git window, though git's hook does.
Neither can see a pull request's body read from a file. If the guard fails to run, Claude Code blocks the call
(`"onFailure": "block"`). The scripts are Bash, so on Windows they need Git Bash. So `docs/CLAUDE.md` holds the rule,
and stays the real stop.

Every guard in `hooks/` refuses the call when it fails, so a broken one could refuse the main session's own calls.
There is a way back. Louis edits `settings.json` in Rider and takes out that guard's entry, and Claude Code's file
watcher picks the edit up in the running session, with no restart. Or he sets `"disableAllHooks": true` in
`.claude/settings.local.json`, which outranks the project's `settings.json`, or for one session starts
`claude --settings '{"disableAllHooks": true}'`, which outranks both files. Either switch turns off every hook of
Claude Code's, the commit guard too, so it comes out again as soon as the guard is fixed. `refuse-claude-lines.sh`
judges every caller, the main session as well, so a switch is its only way back. Git's own `commit-msg` hook isn't
one of Claude Code's, and keeps running. To catch a broken script before it reaches a session, the check on GitHub
reads every `hooks/*.sh` with `bash -n`, which parses a script without running it, before it runs any hook's cases.

## Beside the framework

In a thread with both repositories open, the framework's `CLAUDE.md`, its always-on rules and its skills load
beside these. Claude Code does not decide between two instructions that disagree, so nothing here may contradict
the framework's. A skill both repositories have keeps its name here, and Nagwag's copy is offered under the prefix
`louis-agent-nagwag:` for Nagwag's files. In Rider, opened on Nagwag alone, only this folder loads.

## The skills

The main session uses [specialist routing](skills/route-specialist-work/SKILL.md) to assign domain
work. Claude reads `.claude/agents` and Codex uses matching roles in `.codex/agents`. Only the main
session dispatches. A specialist returns a scoped result and the coordinator checks it before integration.

A file beside a `SKILL.md` is the skill's own, such as its test jobs in `tests.md`.

| Group | Skill | Its job |
|---|---|---|
| Plan | `put-a-finding` | A choice the plan or the brief doesn't settle takes its owner's pick, or goes to Louis on a hard stop or a tool, agent file or hook change |
| Plan | `investigate-a-finding` | Louis brings a finding, and it is researched in three layers before a pick |
| Plan | `plan-a-feature` | A plan is written, changed or finished |
| Plan | `review-a-plan` | A plan is reviewed before Louis approves it |
| Build | `do-a-step` | A step is built, test first |
| Build | `finish-a-step` | A built step goes from its passing test to a commit |
| Build | `fix-a-bug` | Something broke, and a fix starts |
| Build | `finish-a-feature` | A part, a cleanup or a child is closed on its last step |
| Write | `write-the-docs` | A doc is written, rewritten or reviewed for how it reads |
| Write | `check-a-doc` | A doc is checked claim by claim against the code, a test or the bench |
| Write | `draw-a-diagram` | A picture in the docs is drawn or changed from its JSON, with Nagwag's own tool |
| Ship | `review-the-code` | Code is reviewed against Nagwag's rules and records before a merge, on Opus 5.6 at high |
| Ship | `review-a-boundary` | A change that reaches the siren, a relay, the armed state, a key or a tool is followed across every layer |
| Ship | `open-a-pull-request` | A pull request's title and body are written, and it is opened |
| Ship | `ship-it` | A commit, a push or a merge, on Louis's word, authored as him |
| Hardware | `review-the-electronics` | Review a circuit or a board revision |
| Hardware | `test-on-the-bench` | Compare a real device with its pretend twin |
| Hardware | `test-the-environment` | Check an enclosure against its intended conditions |
| Hardware | `run-a-field-trial` | Run an agreed home or farm trial |
| Hardware | `prepare-for-manufacturing` | Repeat a build from a released set of files |
| Hardware | `buy-the-hardware` | Check South African parts, availability and delivered cost |
| Hardware | `design-a-printed-part` | Design or correct a printed part and verify fit |
| Plan | `route-specialist-work` | Assign substantive work to the right specialist |
| Plan | `design-a-system` | Define boundaries, requirements and ownership |
| Plan | `plan-verification` | Choose evidence for a requirement or failure case |
| Hardware | `design-a-circuit` | Draft a circuit for independent review |
| Maintain | `write-a-skill` | A skill is written or changed |

---
[The development guide](../docs/CLAUDE.md) · [Docs index](../docs/README.md)
