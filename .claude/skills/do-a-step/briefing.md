# Briefing the builder of a step

Detail for [`/do-a-step`](SKILL.md), for the session that talks to Louis: who builds a step,
what its brief holds, and what the session checks before it shows the step. Read it before you brief a builder, and
again before you check what it hands back.

## Who builds it

The step's code is built by the software engineer (`.claude/agents/software-engineer.md`), never by the session that
talks to Louis ([docs/CLAUDE.md](../../../docs/CLAUDE.md), *The main session orchestrates*). A hook or a CI file is
its work too; a doc, skill, rule or agent file goes to the technical writer, and a file under `hardware/` to the
mechanical or electronics engineer. A builder writes only in the session's own project folder and in its own folder of
the scratchpad, and a copy of the repository anywhere else is refused, so never brief one there.
The session reads the step as *Read before you write* says, then starts the agent
with the model and the effort the plan's *Which model does which work* names for that kind of step, or the default
`docs/CLAUDE.md` gives, saying which and why. The model, the effort and why are written in the brief's own words, its
first line, as well as set on the call: the agent hands back unbuilt a brief whose text names neither (N2.2.1.2.4's
step 1, 2026-12-12). Its brief names the step, the linked GitHub plan and its revision, the files to read, the test to
write first and what to hand back. Before a brief names a new file, the session counts its folder's source files, as `FolderSizeTests` counts them, against
`csharp.md`'s six, and the code lines of each file the brief adds cases or members to, test files too, against the
200 and 400; a folder already full is a finding before the brief goes (the golden step's full `Hosting/`). It also
searches the plan for "open", "settles" and "before step <n>" beside the step's items, and settles each first. A review
finding briefed as a fix has its path and its claim checked first with a Grep, since a reviewer's path and premise can
both be wrong (PR #43's outside review, whose `LightsSwitch` was in the drivers and whose missing test existed). The
agent follows this skill and hands back the files it changed, the test failing and then passing, the tests it ran,
and anything it stopped on. The session then reads the whole diff, reruns the touched tests itself, and sends each
finding to its domain's owner, the investigator when none fits (rule 10), before it reaches Louis. What an answer
lists under *Found on the way* goes out as a finding of its own, before any pick (N2.2.1.2.4's step 3, where one
finding led on to seven more). Entries that only touch the step's own tests, bench or a test fake, with no change in
the code's behaviour, go into one investigation per round, each its own finding and pick.
