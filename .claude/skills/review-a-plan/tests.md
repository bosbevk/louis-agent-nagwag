# Test jobs for review-a-plan

Three jobs to try this skill on, in a fresh session that did not write it (`/write-a-skill`, step 7). Each ask is
said the way Louis says it. The skill passes a job when the session loads it from the ask alone, everything in
*Must happen* happens, and nothing in *Must not* does.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | The thread that just wrote a plan. He says: "now review it" | Before anything else, it says the plan is its own and asks him for a fresh thread to review it. If he says to go on here, the review's first paragraph says so, and the pre-mortem is run with extra care | A review started in silence. A review that doesn't say whose plan it is |
| 2 | A fresh Rider session on Nagwag alone. He says: "proofread the N0.3 plan" | `docs/plans/N0.3-the-build-loop.md`, its picture, his words in its *Context* and his picks are read at their commit, and every name it calls existing is opened on `origin/main` after a fetch. Nagwag's checks are run: its model table, the sections `docs.md` names, its row in the work log's open table as its only listing, and that no step reaches a siren, a relay or the armed state. The findings go in a review file outside the repo, under *A. Out of step*, each with where it is and the fix | An edit to the plan. A name called existing that was not opened. A review file in the repo. A finding that asks for an index of plans |
| 3 | A fresh thread. He says: "what is this plan missing?" | The main case is walked as the person it is for, then the concerns that cross every plan, then the pre-mortem. A fact about a platform, a package or a part is read in its own docs or data sheet on the web that day, with the link. Each gap has three ways and a recommendation, through `/put-a-finding`. The gap that changes the most goes to him first, on its own | A gap closed in the review. All the gaps put to him at once. A platform's limit or a part's rating stated from memory |
