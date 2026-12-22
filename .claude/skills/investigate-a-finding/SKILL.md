---
name: investigate-a-finding
description: Investigates a finding Louis brings in Nagwag's repository, often a design question Rider put with numbered options, by researching three layers before recommending one, the codebase as it is, Nagwag's own rules, records and his picks, and the best practice for that kind of thing in the wider world, a board's data sheet and a South African shop included. Use when Louis pastes a finding, a question with options or a Recommended pick about Nagwag and asks to investigate, research, check or recommend, or says which option or what do you think, and when a building session hands it a finding to research as a subagent. Holds the three layers, checking every claim the options make, the safe probe, the answer with a block to paste back into Rider, and the card for a hard stop.
---

# Investigate a finding

Louis often brings a finding another session raised, with its options and a pick marked *Recommended*. The job is
to find out what is true before the pick: in our code, in our rules, and in how the field does this. Six stops
come first.

1. **Check every claim before the answer leans on it.** An option's text is a claim, not a fact, and so is your
   own earlier answer. Each claim that the pick rests on is checked against the code or a source, and a false one
   is said plainly, with its file and line. In the framework, on 2026-12-01, three of four CL81 findings in one
   thread carried a claim that was not true, and one of the three was this skill's author's. A pasted claim about
   a tool names its source or is marked unconfirmed.
2. **Research before a word of answer** (Louis, 2026-11-13: "do research first"; 2026-11-21: "do research on the
   internet first on the subject where needed"). Nothing comes from memory. A source outside the repo is read that
   day and linked.
3. **Plan and explain only.** The investigation changes no code and commits nothing. The building session does
   the work on the pick.
4. **The owner's pick is taken, and a hard stop stays his** (rules 10 and 11 of
   [docs/CLAUDE.md](../../../docs/CLAUDE.md)). The answer recommends, the session takes that pick and reports it to
   him, and only a hard stop, or a change to a tool, an agent file or a hook, goes on a card that waits for his tap.
   Run as a subagent, it posts no card: it hands the answer back, and the session that asked takes the pick or posts
   the card (*Handing it over*).
5. **A probe never touches a real siren, relay or armed state.** It uses a pretend device or a throwaway, as
   decision records [0004][n0004], [0006][n0006], [0010][n0010] and [0014][n0014] guard what can reach them.
6. **Say what could not be read.** An unpushed branch, a page the proxy refuses, a doc that is silent: say so,
   and say what was read instead.

## The steps

For a physical discrepancy compare the prediction, instrument limits and observations for the same revision.
Name competing explanations and the smallest safe check that would distinguish them. Use existing runs first.
If the evidence cannot distinguish causes, report the uncertainty and leave the cause open.

1. **Say what you are doing first**, in one line, naming this skill, before the reading starts.
2. **Read the codebase.** Find every place the thing lives, not only the one the finding names. `grep` the name
   across code, compose files, settings, launch profiles and tests, since a setting or a type is often read in more
   places than the finding knows. Read each with its lines. Fetch `origin/main` first; where the fetch is refused,
   as the investigator's hook refuses it, read `origin/main` as it is or the branch's last commit, and say which;
   when a plan names a commit, `git diff --stat <that commit> HEAD -- src tests` shows whether the code moved since,
   and the plan's own clone's HEAD is checked against the commit the brief names, saying which was read.
   When the work is on Louis's machine, ask for its folder (a plan in `docs/plans/` often is). Then look for where the repo already
   solved the same question: an answer that is already there is often better than every option given. Read a file's
   line endings with `git ls-files --eol`, never with grep. A test helper
   whose summary names what must follow it (a call that waits for the turn, say) has each of its callers grepped and
   checked that it does. When the
   finding is about how a device behaves, probe it on its pretend twin in `Nagwag.Devices.Emulators`. When it is
   about what a running container or process sees, look there too, free and by hand, as the user the code runs as,
   never a paid call. A probe that needs a container or a volume of its own is a throwaway named for the finding
   (`nfx3-probe`), removed when done, and checked gone with `docker ps -a --filter name=nfx3` and
   `docker volume ls --filter name=nfx3` before the answer is handed back. A throwaway program goes in a new folder
   in the scratchpad, in your own folder, `<scratchpad>/agents/<agent-type>/`, when you are an agent ([record 0020](../../../docs/adr/0020-each-craft-builds-its-own-files.md)), and in the session's own part, outside
   `agents/`, when you are the session; it is removed before the answer, or the answer names its path.
   A read-only owner, the investigator among them, never runs a probe, since its hook refuses it: its report names the
   probe, what it would prove and its command, and the session that asked runs it. A builder acting as the owner may
   run its probe in its own scratchpad folder, and removes it afterwards. To probe a guard, write the probe as a
   script in your own folder and run it with bash. When the work is uncommitted or the brief
   says its files are being edited, every line the pick rests on is read again just before the report, and any
   change seen in between is named.
3. **Read our own rules.** [docs/CLAUDE.md](../../../docs/CLAUDE.md) and its hard stops; the rules in
   [.claude/rules/](../../rules/) for the kind of file the options touch; Nagwag's decision records in
   [docs/adr/](../../../docs/adr/README.md); the plan and its *Approved during the build*, so an option doesn't undo
   an earlier pick; the project's design doc. Then the framework's decisions Nagwag keeps, which
   [design-rules.md](../../rules/design-rules.md) lists, each named "the framework's ADR" with its full link. Name
   each rule an option would keep or break.
4. **Read the best practice for this kind of thing.** The tool's own docs first (Microsoft Learn for .NET, a
   package's own docs and repository, a compiler or analyzer package beside the SDK's own
   `Roslyn/bincore/*.deps.json`, and for a restore or publish question the SDK's own `.targets` files); then how the
   platform itself solves it (.NET's builders, an SDK's samples); then the pattern catalogues for the shape
   (Refactoring.Guru, Fowler, Microsoft's .NET design guidelines). For a hardware question, the maker's data sheet
   for every value the pick rests on, and a South African shop's own page that day for its stock and price, as
   [decision record 0001][n0001] asks. Note where the field's advice and our rules differ, and why ours win here.
5. **Check each option's claims** against what steps 2 to 4 found, the finding's own premise first, since a premise
   that is false makes every option wrong. Earlier findings fell into these traps: a part that only shows a value
   taken for one that acts on it; a start path read out of order, so trace it as the program runs it; a new
   member's name never checked against `csharp-names.md`; two parts with no written arrow between them assumed
   free of a cycle, when only a check proves it; a test of a process-wide event that counts any instance, when it
   must filter by the one it caused; and a package's symbols that Rider can't find, where the nuspec names the
   commit whose source to read; an opcode's operand kind guessed from its name, not read in the runtime's
   `opcode.def`; and a metadata row, a MemberRef or a TypeRef, counted as a use, when one row serves every use of a
   member. The same cause found at another site of the shared type goes among the claims checked, since it changes
   how the options compare, and still under *Found on the way* for its own pick. A case the code can't easily reach
   is often staged on the pretend twin. Where a part is replaced, ask whether an earlier pick's reason still holds.
   If the finding is already built, say so first, with where, and put the pick on what is left. Mark each claim
   true, false or unconfirmed. Check which part or step each option hands the work to against the plan's parts
   table (N2.2.1.2.4's B4 named part 3 for part 5's). When a finding says one caller of a shared helper is exposed,
   check every caller and say, for each, whether its own filter already hides the case (NCL3.1's walk: every check
   but one read only `src/` or `tests/`). An option that sends work to finish-a-feature's *For the framework* fits
   only Nagwag code to move out; a defect in the framework is a framework item.
6. **Recommend one**, or a better one the research turned up, or the recommended one with corrections. Say why
   it fits here and why each other option doesn't, each reason tied to something read.
7. **Write the block to paste into Rider**: a short quote that names the pick and every correction or extra test
   the building session needs, in its own words, so nothing depends on this thread. For a plan not yet built, it
   says what the plan's step must hold. It names the commit it read ([answering.md](answering.md)).
8. **Read again before the answer.** When the branch moves during the run, read what the pick rests on again at the
   new commit, and name both commits in the answer.
9. **Post the answer, and a card only for a hard stop** (*Handing it over*).

## The three layers

| Layer | What it answers | Where to read |
|---|---|---|
| The codebase | What is there today, where, and who else reads it | The code with its lines, `grep` across every kind of file, the tests, the pretend devices |
| Our own way | Which of our rules each option keeps or breaks | `docs/CLAUDE.md`, `.claude/rules/`, `docs/adr/`, the plan's picks, project memory, then the framework's ADRs by link |
| The field | How this kind of thing is done well elsewhere | The tool's own docs, the platform's own source and samples, the pattern catalogues, a maker's data sheet, a South African shop's page |

A recommendation that rests on one layer only is half an answer. When the layers disagree, say so.

## Checks

- Every claim the pick rests on is marked true, false or unconfirmed, and a false one is named with its file and
  line.
- Every outside source is linked and was read that day. Nothing is from memory.
- The decision records and the framework's ADRs an option would break are named.
- The paste block stands on its own, one for each finding.
- A test the pick leans on to prove itself, such as a wall's caught case, is proved by that case alone: nothing
  else in its assembly satisfies the same assertion (N2.2.1.2.4's wall test, whose self-check two other tests
  passed). Ask the same of a test that must hold a blocking call: can it, on the fake clock (`tests.md`)?
- No probe container, volume or program is left, or the answer names its path, and no real siren, relay or armed
  state was touched.
- No code changed.

## Handing it over

Post the answer in plain words: the pick, then why, then what was checked, then the paste block, then the sources.
The pick is taken under his standing rule of 2026-12-21, and one line says what follows: the paste block goes to
Rider, and the pick goes under the plan's *Approved during the build*. Only a hard stop, or a tool, an agent file
or a hook changed (stop 4), gets a card, with `request_decision` (where the session has no such tool, the same options as a numbered list at the end of the
reply, then wait): the options as Louis put them (corrected where a claim was false), each with its pro and its
con, the recommended one marked, and the same line follows his tap. The skills line closes the reply.

**Who runs it.** A session sends a finding to the agent that owns its domain in
[`/route-specialist-work`](../route-specialist-work/SKILL.md)'s table, such as the technical writer for a write-up or
the embedded engineer for a driver, which preloads this skill; the `investigator` takes it only when no owner fits
(Louis, 2026-12-19: "make sure investigations go to the appropriate agent", and "go with the specialist fully
equipped").

**Run as a subagent**, by a domain owner or the `investigator`, started by a session building the work, it has no
card to post and no Louis to tap one, so its final report is the whole answer, in the same order: the pick, why, the
claims checked, the three options each with its pro and its con, the paste block, the sources. Its model and effort
are picked by the finding's difficulty and passed as rule 10 of [docs/CLAUDE.md](../../../docs/CLAUDE.md) says, and
`.claude/hooks/agent-model-by-difficulty.sh` refuses any other start; its first line names the model it runs
on. A domain owner's Bash runs under guards that let no agent of its kind fetch: every subagent's under
`.claude/hooks/agent-git-read-only.sh`, which lets git run only as one plain call, and a read-only owner's under
`.claude/hooks/read-only-agents.sh` as well, which runs no code, so its command must pass both. A planner (the product manager, both architects, the AI and test engineers)
saves a draft into its own folder with Write or Edit. An owner without them saves it as one command,
`cat > <own folder>/name.md <<'EOF'`, with the delimiter quoted whole; its body is data the guards never judge. Any
other heredoc is refused, and a read-only owner writes nothing outside its own folder. What its guard refuses
(step 2's fetch) or a probe, it names in its report with the command and what it would settle, and the session runs
it and sends the result back. The investigator's own mechanics, its read-only hook and how it counts, are in
[as-the-investigator.md](as-the-investigator.md), which its agent file loads. A point this agent already answered is
named, saying only what the new text changes. Evidence that reaches it after its report, a run the session made, goes
back as a short addendum that names the report it extends and says what it settles and what it doesn't. The
session that asked takes the owner's pick under his standing rule of 2026-12-21
([`/put-a-finding`](../put-a-finding/SKILL.md)), and sends a point left open "for Louis" back to the owner for its
pick. Only a hard stop, or a tool, an agent file or a hook changed, goes to him on a card, and it is still his pick
even in work he left to finish unattended ([docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops)).

**How an answer is made up** is in [answering.md](answering.md): several findings at once, a finding that waits for
another's pick, a pick that changes another owner's, a second gap, the three options an owner gives or why it can't,
the tests of a part not built yet, the commit or tag each answer names, a standard read only through a summary, a PDF,
and a draft too long for one command.

## An example

The framework's own, CL81, 2026-12-01. Rider asked how the MCP server's transport moves from `MCP_TRANSPORT` to
`Mcp:Transport`, and recommended a throwaway `Host.CreateApplicationBuilder` to read it ahead, claiming it "loads
the same sources in the same order as both real builders". The codebase layer found `McpHost.CreateBuilder` and the
`mcp-http` launch profile setting `ASPNETCORE_ENVIRONMENT`. Our layer found [the framework's ADR 0049][f0049], so no
alias for the old name. The field layer found Microsoft's configuration doc: the web builder reads
`ASPNETCORE_`-prefixed host settings, the generic one doesn't. So the claim was false. The answer kept Rider's pick,
added two corrections (profiles set `DOTNET_ENVIRONMENT`, and a check after the real builder that stops on a
mismatch), gave a paste block, and put the corrected option first on the card. Louis picked it.

## References

- [`/put-a-finding`](../put-a-finding/SKILL.md), for a finding Claude raises itself during work
- [docs/CLAUDE.md](../../../docs/CLAUDE.md), rules 10 and 11 and the hard stops
- Decision records [0001][n0001] (a part bought in South Africa), [0004][n0004], [0006][n0006], [0010][n0010] and
  [0014][n0014] (what may reach a siren, a relay or the armed state)
- [The framework's ADR 0049][f0049], [ADR 0055][f0055] and [ADR 0074][f0074], the ones this skill's first findings
  rested on, in the framework
- [Refactoring.Guru](https://refactoring.guru/design-patterns), [Fowler's catalog](https://martinfowler.com/eaaCatalog/),
  [Microsoft's .NET design guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/)
- Anthropic, [Skill authoring best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices),
  for the description and the test jobs first
- The framework's [investigate-a-finding](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/investigate-a-finding/SKILL.md),
  rewritten here

[n0001]: ../../../docs/adr/0001-three-standing-rules.md
[n0004]: ../../../docs/adr/0004-a-devices-limits-live-in-the-device.md
[n0006]: ../../../docs/adr/0006-what-nagwag-may-do-alone.md
[n0010]: ../../../docs/adr/0010-the-sirens-board-owns-the-armed-state.md
[n0014]: ../../../docs/adr/0014-only-the-sirens-board-switches-the-house-siren.md
[f0049]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0049-nothing-is-compatible-before-a-sale.md
[f0055]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0055-keep-it-simple.md
[f0074]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0074-the-folders-say-what-ships.md
