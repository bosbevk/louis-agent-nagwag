# The review file, and the review before a merge

How a code review is written down and closed, for [`/review-the-code`](SKILL.md). The skill says when a review runs
and what it checks; this file says what the review file holds and how a second review adds to it.

## The review file

In a project thread it goes in the project's files, `/mnt/project-files/reviews/{id}-review.md`, never in the
repository. In Rider it goes where Louis says; ask him if he hasn't. As a subagent it writes it in
`<scratchpad>/agents/code-reviewer/`, at the path the brief names. It talks, as every doc here does.

Its first line is the model and the effort. Then one paragraph: what was reviewed, at which commit, against which
base, whether the work is this thread's own, and the name of the agent that wrote the review, so the session can
resume that same agent for a second review. Then *What it does* in a few plain lines, *Checked* with a line per
record and rule (pass, finding or does not apply), *What was run* with the numbers, the *Findings* by rank, *Could
not check*, *The picks* with the date and whose each is, his in his words, and last *Resolved*.

A finding about what a library does is tried on the very type our code uses, before it is written down. A type beside
it, or a likely method, can behave differently.

## When the brief says to read in place, with no fetch

When the brief says to read the change in place, with no fetch, the base is the commit's own parent, `<commit>^`, and the review says so in its opening paragraph: the change is the commit's
own diff, not its distance from `origin/main`, and what a later commit on the branch did to it is not read.

## Before a merge

The review is of the last push, once. A second review of the fixes runs only on Louis's yes. A finding that blocks
the merge is fixed and its check passes. A choice has its pick, its owner's or on a hard stop his, built or put in
the work log. A nit is fixed, or he said to leave it. The review file ends with *Resolved*: a row per finding, with fixed and its commit,
or left and his words. A finding with no row means no merge.

A second review fills the first review's *Resolved* table and adds no table of its own. It adds a row for each of its
own findings, and a row for each finding of another review it was shown too, marked with the review it came from, so
one table answers for the whole merge.

## What a review of an amended record or a dropped page checks

An amended record is compared with the words Louis approved, sentence by sentence: a rule the approval doesn't hold is
a blocker, however sensible it reads. The status line, a link and a true "Not built yet" marker are expected, and the
marker is checked against `src/`. The review also searches `hardware/` for sentences the amendment makes false, and
checks a new or changed row of the runtime view's table against the promise the quality page makes for that table.
Pass two also checks every short form of the amended record, its summary in `design-rules.md` first, against the
record condition by condition, since a summary that drops one is read in every session. A page marked "not used" or
retired is searched for a buying line left live (a shop link, a price, "order") and any is a finding. The review's
pass two points here, since `SKILL.md` is full.

When a rule's words change, the review searches every skill, rule and page for the old words and for the list they held (a list of shops, domains or states), since a copy of the old list is the usual leftover.
