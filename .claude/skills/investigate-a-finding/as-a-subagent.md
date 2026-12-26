# Run as a subagent

Detail for [`/investigate-a-finding`](SKILL.md): how a domain owner or the `investigator` answers a finding that a session
building the work sent it. Read it before the first step.

## The answer

It has no card to post and no Louis to tap one, so its final report is the whole answer, in the same order: the pick,
why, the claims checked, the three options each with its pro and its con, the paste block, the sources.

Its model and effort are picked by the finding's difficulty and passed as rule 10 of
[docs/CLAUDE.md](../../../docs/CLAUDE.md) says, and `.claude/hooks/agent-model-by-difficulty.sh` refuses any other start.
The report's first line names the model it runs on.

A point this agent already answered is named, saying only what the new text changes. Evidence that reaches it after its
report, such as a run's result, goes back as a short addendum that names the report it extends and says what it settles
and what it doesn't.

## What its guards let it do

A domain owner's Bash runs under guards that let no agent of its kind fetch. Every subagent's runs under
`.claude/hooks/agent-git-read-only.sh`, which lets git run only as one plain call. A read-only owner's runs under
`.claude/hooks/read-only-agents.sh` as well, which runs no code, so its command must pass both. That one also refuses
an unquoted `*`, `?`, `[` or brace, a `$` outside single quotes, so a loop variable, and any `>` or `|` inside an awk
program. Name files whole, or use Grep, `find -name '*.cs'` or `grep --include='*.cs'`, with the pattern in quotes.

A planner (the product manager, both architects, the AI and test engineers) saves a draft into its own folder with Write
or Edit. An owner without them saves it as one command, `cat > <own folder>/name.md <<'EOF'`, with the delimiter quoted
whole; its body is data the guards never judge. Any other heredoc is refused, and a read-only owner writes nothing
outside its own folder.

What its guard refuses, such as [step 2](SKILL.md#the-steps)'s fetch, or a probe, it names in its report with the command
and what it would settle. The session runs it only when it is plainly its own work, else Louis is asked, and the result
goes back.

The investigator's own mechanics, its read-only hook and how it counts, are in
[as-the-investigator.md](as-the-investigator.md), which its agent file loads.

## What the session does with the answer

The session that asked takes the owner's pick under his rule of 2026-12-21
([`/put-a-finding`](../put-a-finding/SKILL.md)), and sends a point left open "for Louis" back to the owner for its pick.
Only a hard stop, or a tool, an agent file or a hook changed, goes to him on a card, and it is still his pick even in work
he left to finish unattended ([docs/CLAUDE.md](../../../docs/CLAUDE.md#hard-stops)).
