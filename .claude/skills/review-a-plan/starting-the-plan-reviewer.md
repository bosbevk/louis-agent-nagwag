# Starting the plan reviewer

Detail for [`/review-a-plan`](SKILL.md), stop 3. Read it before you start the plan reviewer, or review a plan of your own
thread.

When the plan is this thread's own or was filed by it, start the [plan reviewer](../../agents/plan-reviewer.md). It
works in a worktree of its own and replies with the review file's text for the thread to save. It is started
[like the code reviewer](../review-the-code/check-in.md), with `opus` and `high` passed on the start.

## A plan that touches a boundary

Start `boundary-reviewer` instead, as the plan's one review. Its brief holds the list below, names [the skill](SKILL.md)
and [what-pass-two-asks.md](what-pass-two-asks.md) for it to read, and asks the plan's questions beside its own. It
writes its file in its own scratchpad folder, so give the whole path. It has no worktree, so it reads the code at the
commit with `git show <hash>:<path>`.

## What the brief holds

Go through this list before every start, a second review's too. The reviewer stops at once, with no review, when the
first line, the plan with its pictures or the code's commit is missing.

1. **The first line**, word for word as [check-in.md](../review-the-code/check-in.md) gives it.
2. **The code's commit**, by its full hash. This is Nagwag's code, never the plan's own commit. When the code is on a
   branch still being built, give the full hash of its tip at the start, never the branch alone, and say that the review
   holds for that hash.
3. **The whole planning file**, its URL and the planning commit. Beside that commit, give the first characters of each
   file's SHA-256, so the reviewer can see it read the same file.
4. **The pictures**, which are beside the plan in the planning repository's `nagwag/docs/diagrams/`, checked from Nagwag
   with `-- --docs ../louis-planning/nagwag/docs --check`.
5. **Whether a name found only on an unmerged branch counts as existing**, and which branch, since the reviewer checks
   names in `origin/main`.
6. **How to run git**: as plain, separate commands, since the worktree guard refuses a loop that calls git. In Git Bash,
   put `MSYS_NO_PATHCONV=1` before `git show origin/main:<path>`, or the path is turned into a Windows one and the read
   fails (the plan reviewer of N2.2.1.2.2, 2026-12-08).
7. **Four words to keep out of its Bash commands' descriptions**: commit, merge, pull and rebase. The commit guard,
   `.claude/hooks/refuse-claude-lines.sh`, reads the whole call, so a read-only git command with one of those words in
   its description is judged as that verb, and refused while git's hook isn't on.

## A plan that isn't pushed yet

A plan committed in the local `C:/Users/louis/RiderProjects/louis-planning` clone but not pushed has no URL yet. Save its
plan and pictures from that commit into a folder of this session's scratchpad outside `agents/`. The brief names the
folder, the full hash and that it is unpushed. The reviewer reads that copy, never GitHub and never through `git -C`,
which the git guard refuses it, and names the hash (N2.2.1.2.4's plan, 2026-12-12).

## When it stops, or can't be started

A reviewer that stopped is started fresh with the full corrected brief, never resumed by a message, since its worktree is
removed when it hands back. Where no agent can be started, ask Louis for a fresh thread. If he wants it reviewed here
anyway, say so in the file's first paragraph, and run the pre-mortem twice as hard.
