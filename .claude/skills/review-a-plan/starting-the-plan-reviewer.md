# Starting the plan reviewer

Detail for [`/review-a-plan`](SKILL.md), stop 3. Read it before you start the plan reviewer, or review a plan of your own
thread.

When the plan is this thread's own or was filed by it, start the [plan reviewer](../../agents/plan-reviewer.md) with the full
planning file, URL, commit, pictures (beside the plan in the planning repository's `nagwag/docs/diagrams/`,
checked from Nagwag with `-- --docs ../louis-planning/nagwag/docs --check`) and exact code commit. Beside the commit,
the brief gives the first characters of each file's SHA-256, so the reviewer can see it read the same file. A plan
committed in the local `C:/Users/louis/RiderProjects/louis-planning` clone but not pushed has no URL yet: save its
plan and pictures from that commit into a folder of this session's scratchpad outside `agents/`, and the brief names the folder, the
full hash and that it is unpushed. The reviewer reads that copy, never GitHub and never through `git -C`, which the
git guard refuses it, and names the hash (N2.2.1.2.4's plan, 2026-12-12). It works in a worktree of its own and
replies with the review file's text for the thread to save. It is started [like the code reviewer](../review-the-code/check-in.md),
with `opus` and `high` passed on the start and the brief's first line saying so. Its brief tells it to keep the words commit, merge, pull and rebase out of its Bash commands'
descriptions: the commit guard,
`.claude/hooks/refuse-claude-lines.sh`, reads the whole call, so a read-only git command with one of those words
in its description is judged as that verb, and refused while git's hook isn't on. It also tells it to run git
as plain, separate commands, since the worktree guard refuses a loop that calls git, and in Git Bash to put
`MSYS_NO_PATHCONV=1` before `git show origin/main:<path>`, or the path is turned into a Windows one and the
read fails (the plan reviewer of N2.2.1.2.2, 2026-12-08). Where no agent can be
started, ask Louis for a fresh thread. If he wants it reviewed here anyway, say so in the file's first paragraph,
and run the pre-mortem twice as hard.
