---
name: review-a-boundary
description: Reviews a change in Nagwag's repository that touches a boundary, by following it across every layer it crosses (untrusted input, the agent, a tool, the device service, the broker and its topics, the token server, the siren's board and the armed state, the siren and the relays, a device's key, the relay to the app) and what a power cut, a restart or a dead model leaves behind, and reports each finding with its evidence, the decision record it weakens and the test that would hold the fix. Use when a commit, a branch or a pull request in Nagwag can sound the siren, switch a relay, arm or disarm, or changes a tool, a topic, a key, a token, a fetch, a process or an approval, as that change's one review, code questions included, or when a plan touches one of them. Holds the stops on gathering evidence, the layers in order, the lifecycle, the guards as Nagwag's records name them, the code questions, the severity scale and the report. An ordinary code change is review-the-code's alone.
---

# Review a boundary

A boundary review follows one change through every layer it crosses and asks what an attacker, a crash or a
confused model could do with it. Each part can hold its own limit and the whole can still leak: a verdict that is
right, on a topic any camera can write, still sounds the siren. Seven stops come first.

1. **It reports, and never fixes.** The review reads, runs and reports. The thread that built the work fixes, as
   [`/review-the-code`](../review-the-code/SKILL.md) holds (Louis, 2026-11-29). From the main session, it starts
   the `boundary-reviewer` agent with [model and effort passed on the start](../review-the-code/check-in.md), `opus`
   and `high`, and the brief's first line says so; on any other pair, no review, not even a first look. The report's
   first line records the pair as the brief gave it. Running as that agent, review directly, and never start another.
   The brief carries the plan's path or text, the pull request's body and CI's result, since its guard refuses `gh`.
2. **Gathering evidence changes nothing.** No edit to source, configuration or a board. No program started,
   rebuilt or stopped unless Louis asked. No untrusted code run just to look at it.
3. **No secret's value, ever.** A finding names a key, a token or a password by its name or its path. A command
   that would print one is not run.
4. **Risky behaviour is tried only on a pretend device**, the emulators in `src/Nagwag.Devices.Emulators`, never
   on a real siren, relay, camera or lamp, and never on the house's armed state.
5. **Confirmed means evidence.** A finding is confirmed only by something seen: a command and its output, a file
   and line read, a test that fails. Anything else is marked a hypothesis, with what would confirm it.
6. **"No finding" is an answer.** A clean change gets a short report that says so and what was checked. A known
   limit is named as known, with the record that writes it down, never as a new hole. Nothing is padded.
7. **What a test can hold, a test holds.** The skill is judgement; each finding names the regression test that
   would hold its fix, and the guard it belongs to.

## The steps

1. **Say what is reviewed**: the commit or the range, its base, and why it is a boundary change. Read it as
   `git show <commit>` or `git diff origin/main...HEAD`, never from a summary. A commit already merged is reviewed
   as it was, with `git show <commit>:<path>`, then said to be still open on `origin/main` after
   `git fetch origin main`, or closed by the commit that closed it.
2. **Read the guards** (*The guards*), as they are at the commit reviewed, and each guard the change touches in its
   code too.
3. **Follow the change across the layers**, in order (*The layers*). At each, ask the four questions of threat
   modelling: what are we working on, what can go wrong, what are we going to do about it, did we do a good job.
4. **Look at what it leaves behind** ([lifecycle.md](lifecycle.md), read every time).
5. **Hold it to Nagwag's design** (*The second lens*).
6. **Hold every list to its own parser.** A list of what is allowed or refused, such as a topic's writers or a
   tool's options, is checked against the broker or the tool as it runs, not its docs (*The list it keeps*).
7. **Gather the evidence** for each finding, within the stops: read files with their lines, run `git ls-files`, or
   run a test against a pretend device, as stop 4 allows. When a sentence says "the file", check that only one file fits.
   For a test that says nothing acts, first see that the part would act in that very scene.
   A rule you propose that measures from the last value is repeated ten times with one small error, to see where it ends.
   Built code can be tried with no build: PowerShell 7 on this PC runs on .NET 11 and loads our built files. Call only
   what reaches no network and no real part. Where a text says no test can show a lock, race it with the lock out first.
8. **Ask the code questions**, since this is the change's one review: [`/review-the-code`](../review-the-code/SKILL.md)'s
   *What pass one asks*, *What pass two checks* and *What is run*. For a plan, `/review-a-plan`'s two passes.
9. **Write the report** (*The report*), rank each finding, and hand it over.

## The guards

Nagwag has no safety page. Its guards are the hard stops in [docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops),
and the records in [guards.md](guards.md), each cited by its number, one row a record with the guard it holds. A row
is a short form, so read the record itself at the commit reviewed before a finding leans on it. A circuit that reaches
the siren, a relay or the armed state gets the electronics reviewer and the boundary reviewer, each on its own layer,
plus a qualified human before power.

A finding names its guard by the record's number, or says "none names it" and proposes the guard, as a rule in
the record that owns that part. A new record or rule is Louis's to approve.

## The layers

| Layer | What to ask |
|---|---|
| Untrusted input | What reaches the model from outside (a camera's picture, an event, a person on the app), and is it framed as data? |
| The agent | What can the model now ask for that it couldn't before, and does it stay a verdict code checks (0006)? |
| A tool | Does it take its arguments as data ([the framework's ADR 0004][f0004]), and does the device hold its limit (0004)? |
| A client of ours that uses another program's tools, such as the bench's command line | Who decides that a tool needs no yes: a list in our own code, or what the other program says of its own tools? Does a remembered yes outlive the thing it was given for, such as the device behind an address? |
| The device service | Is the token checked before the tool runs (0007), and the limit checked whoever asks (0004)? |
| The broker and its topics | Who may write and read each topic, and does that follow from who the device proved to be (0008)? |
| The token server | Who gets a token, how long it lasts, and what a backup unit needs (0007)? |
| The siren's board and the armed state | Is every change one at a time, by a proven caller with the right, and saved whole (0010)? Do the keypad and the app still arm and disarm with the main board down, with nothing on their path through it (0011)? |
| The siren and the relays | Does anything but the board's own checked code switch them (0014)? Is each output's limit held there (0004)? |
| A device's key | Is a key or its check value anywhere in the repository, a log or a message (0008)? |
| A file that holds a secret or a right | Is the file itself closed to others, or only its folder? What comes back when an old copy is put back, such as an old password or a right taken away? |
| A secret shown once on a screen | Who else reads that screen? A shell that an AI runs is one |
| The relay to the app | Does it only pass messages on, and does a farm open no port ([record 0013][n0013])? |
| A web call we make ourselves | What does .NET's connection add by itself, such as tracing headers, seen by a real socket and not by a fake? Who in the program is handed the request, its key included? Is what comes back bounded in bytes and in time? |
| A web door a person signs in at | What answers before the check, such as an address with .NET's [short-circuit mark][short]? What answers without being on the program's list? Who on the same machine can make himself that person? |
| The browser at that door | Which other ports and names get the cookie, which [no port keeps apart][cookie]? What does the browser hand over by itself before he types, and to whom when our program isn't there? |
| A signal sent only once | Every path that can swallow it: a cancel, a timeout, a failed read, a dropped link, a catch. Is it settled inside the call, so no path loses it? |
| A wall that moved inward | When a check moves from an outer part to an inner one, who may call the new chokepoint, and what holds that list: a wall test of its callers, or a check inside it? (N2.2.1.2.4's lights turn, whose callers nothing held) |
| A circuit's wire to a Pi pin | For each wire that meets a pin, which reading proves its row and its voltage before power can reach it? |
| A check made once, or one that passes | Is it still true when the thing it guards is used, and can an answer land on another question? What does a pass look like with the part unplugged or refused? (A presence check passed over a sensor nobody could read) |
| A file that holds answers or yeses | Which of the framework's choices can it name, and does each still go through the check before a yes? |
| The process and the host | What a program runs as, its environment, its settings and their defaults (`hosts.md`), and what a container mounts, where one runs |
| A program's log | What holds a writer when nobody reads it: the queue, a failed write, and .NET's own last words as the program ends? |
| An agent guard | For a change to `.claude/hooks/`: what may an agent now run or write, and where; what later runs what it wrote; does it still pass only what [record 0020][n0020] lets that agent do? A file in `.githooks/`, `.claude/hooks/` or `.claude/settings*.json` is run later by git or Claude Code, so a path an agent can write that reaches one is a finding. Which of the agent's allowed programs read a file as a script or a config (`sed -f`, `awk -f`, `curl -K`, `jq -f`, a `.gitconfig`)? There a write into a scratchpad folder turns into code running |

## The list it keeps

A list built from a tool's docs misses what the docs hide: a hidden option or an old alias still works. Read how
the list was made and try what you suspect on a pretend device or with a command that starts nothing. A list that
names what is refused is open to whatever it forgot; one that names what is allowed refuses the rest, and is the one
to propose. And ask whether the check reads the same thing the broker or the tool does.

## Probing a guard from inside one

A guard is probed by feeding its hook the call as JSON on its standard input, and reading its exit code and message,
never by running the command it judges. The reviewer runs under the same guards, so expect them to refuse a probe
that spells git or holds `$'`. Writing the `g` as `\u0067` in the JSON works only against the git guard, which
decodes it itself; the read-only guard does not. A probe of both hooks builds the word with `printf` instead. Say in
the report which way each probe was written. A probe the guard refuses is not a finding about the change. A change
that narrows or loosens a guard is probed against the old guard's answers, from the diff's removed lines or
`git show <base>:<hook>`, with names built while the command runs and each shell's own escapes (bash's `$'…'` and a
`printf '\n…'` piped to a shell, PowerShell's `` `n `` and `` `u{…} ``), in every shell the guard judges. The hook
suites take about ten minutes together, so start them in the background, with their output in a file in your own
folder, before reading the change.

## The second lens

Nagwag is a guard people trust at night. Ask whether the change opens what should fail shut: an unreadable state
read as disarmed (0010), no model taken as "all clear" when the house must be woken ([record 0005][n0005]), or a
framework part copied in instead of taken as a released package ([record 0015][n0015]). For each limit told to Louis,
try the strongest person or program it names against it, and say whether its words still hold.

## Checking proposed record words, or a design on paper

Before you check a record's new words, a claim that no record changes, or a design with nothing built yet, read
[record-words.md](record-words.md). The words stay Louis's to approve.

## The report

Each finding holds, in this order:

| Part | What it says |
|---|---|
| Where | A file and line, or a setting's path, as `{program}/appsettings.json: {section}:{key}` |
| Guard | The record it weakens, by number, or "none names it", with the guard that should be added |
| Severity | One of the four below |
| Scenario | The attack or the failure, step by step, as it would happen |
| Evidence | What was seen, and the command or the file that shows it; or *hypothesis*, with what would confirm it |
| Test | The regression test that would hold the fix, by what it asserts, run on a pretend device, and why it fails on today's code |

| Severity | It is |
|---|---|
| Critical | The siren, a relay, the armed state or a key reachable now by someone or something that shouldn't, with no other guard in the way |
| High | A guard weakened, with a plausible path to harm |
| Medium | Harm only under an unlikely condition, or a guard that holds by accident |
| Low | Hardening: a second wall where one already holds |

A Critical or High finding blocks the merge, as a safety hole does in `/review-the-code`. A code finding takes that
skill's rank, and a change's report ends with *Resolved*
([review-file.md](../review-the-code/review-file.md#before-a-merge)).

In a project thread the report goes in the project's files, `/mnt/project-files/reviews/{id}-boundary-review.md`;
in Rider where Louis says, and in a subagent it is the reply, or its file in its own folder of the scratchpad,
`<scratchpad>/agents/boundary-reviewer/`, at the path the brief names. Its first paragraph says what was reviewed and at
which commit, then *Checked* with a line per layer and per guard touched, the *Findings* by severity, *Known
limits*, and *Could not check*.

## Checks before it is shown

- The first line names Opus 5.6 at high, as the brief's first line gave it.
- No secret's value anywhere in it, nothing changed to gather it, and nothing tried on a real siren, relay, camera,
  lamp or armed state.
- Every confirmed finding has its evidence; every other is marked a hypothesis.
- Every finding names a place, a guard by its record (or "none names it") and a regression test.
- Every layer is in *Checked*, even when it says "not touched".

## Handing it over

Post the report with a few plain lines: how many findings block the merge, and the one that matters most,
explained as a friend would. A choice goes to its owner on its own through
[`/put-a-finding`](../put-a-finding/SKILL.md), and to Louis on a card when it is a hard stop, such as what can sound
a siren, switch a relay or disarm, or when its fix changes a guard, a hook or an agent file, which changes only on
his word ([docs/CLAUDE.md](../../../docs/CLAUDE.md), rule 10). The fixes go to the thread that built the work.

## An example

The framework's own, until Nagwag has one: FX337. The change laid a volume over `src/site/config`. Where: the demo's
compose file, the API's volumes. Guard: none named it, so the report proposed one, "a container's `/workspace` shows
the repository's tracked files as git does". Severity: High, since an agent's commit there would delete three tracked
files. Evidence: `git status --short` in the container printed ` D src/site/config/README.md` and two more. Test: one
that reads the compose file and fails when a folder laid over holds a file `git ls-files` knows.

## References

- [docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops), the hard stops, and the records in *The guards*
- OWASP, [Threat Modeling Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Threat_Modeling_Cheat_Sheet.html):
  the four questions, and a model kept current as the system changes
- Trail of Bits, [The call for invariant-driven development](https://blog.trailofbits.com/2025/02/12/the-call-for-invariant-driven-development/):
  invariants with an id and a testing strategy, tested on every change
- OWASP, [LLM01:2025 Prompt Injection](https://genai.owasp.org/llmrisk/llm01-prompt-injection/), for the first layer
- The framework's [review-a-boundary](https://github.com/bosbevk/louis-agent/blob/main/.claude/skills/review-a-boundary/SKILL.md),
  at `d4f13bda`, rewritten here

[short]: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/routing?view=aspnetcore-10.0
[cookie]: https://www.rfc-editor.org/rfc/rfc6265.html#section-8.5
[n0005]: ../../../docs/adr/0005-a-filter-in-code-then-the-agent-judges.md
[n0013]: ../../../docs/adr/0013-no-port-is-opened-on-a-farm.md
[n0015]: ../../../docs/adr/0015-the-framework-only-as-released-packages.md
[n0020]: ../../../docs/adr/0020-each-craft-builds-its-own-files.md
[f0004]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md
