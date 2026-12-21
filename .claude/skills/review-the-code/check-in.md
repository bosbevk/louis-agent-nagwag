# The check-in before a formal review

How a thread starts the `code-reviewer`, `boundary-reviewer`, `plan-reviewer`, `mechanical-reviewer` or
`electronics-reviewer` agent, for [`/review-the-code`](SKILL.md), [`/review-a-boundary`](../review-a-boundary/SKILL.md),
[`/review-a-plan`](../review-a-plan/SKILL.md), [`/review-the-electronics`](../review-the-electronics/SKILL.md) and the
mechanical reviewer's checks of [`/design-a-printed-part`](../design-a-printed-part/SKILL.md) and
[`/test-the-environment`](../test-the-environment/SKILL.md) alike.

An agent's file pins Opus 5.5 at high, but a pin is what was asked for, not what ran. `CLAUDE_CODE_EFFORT_LEVEL`
overrides it when it is set, and neither the agent nor the thread that starts it can read the effort it runs at.
Louis can: `/tasks` shows each subagent's model and effort, from Claude Code v2.1.242. So a formal review starts
in two turns, and the reviewer reads nothing until he has seen the pair (Louis's pick, 7 December 2026: "It is the
only option that verifies the runtime settings before the reviewer is allowed to inspect the change").

1. **Start the check-in.** Start the named agent in the background, passing no model and no effort, with only this
   brief: "This is a pre-review check-in. Do not read repository files, inspect the diff, call Rider, run commands
   or use any tool but SubagentHandback. Confirm that you are ready through SubagentHandback." Keep its agent id.
   SubagentHandback is the one call the check-in makes: a subagent's reply reaches the session only through it, and
   it ends the run.
2. **Louis reads `/tasks` at once.** A finished agent stays listed as done for 30 seconds, longer once it has been
   messaged. Ask him for its row's model and effort. It passes only on exactly `claude-opus-5-5` and `high`; a
   missing or unclear effort fails. No tool used is read from the task's own record, the `tool_uses` count its
   notification carries, or else in its activity nothing but the SubagentHandback call, never from what the agent
   says. The SubagentHandback reply is not counted there, so a pass shows zero tool uses, and anything above zero
   fails.
3. **On a pass, resume that same agent.** After Louis has read the pair in `/tasks`, the session resumes that same
   agent with SendMessage to its agent id, never a new agent, since a resumed agent keeps its effort. The review
   brief's first line names the pair the agent's file pins, Opus 5.5 at high, which holds because the model hook
   refuses a reviewer started with any pair of its own, and the pair Louis read; the review's first line records
   the pair as read by him in `/tasks`, never from the agent's file. The brief also gives the pull request's CI
   result on its last push, with its commit, and whether a boundary review runs beside it.
4. **On a fail, no review.** The brief is never sent. Say what failed, look at what set the effort
   (`CLAUDE_CODE_EFFORT_LEVEL`, an effort passed at the start, the agent's file), and start a new check-in only
   once it is put right.

**A review in an unattended run waits for his read.** "Finish unattended" is Louis's yes to the review, never to its
check-in, which only he can do: nobody else can read `/tasks`. So the check-in is started, the review waits for his
`/tasks` read, and the rest of the work that doesn't depend on it carries on.
