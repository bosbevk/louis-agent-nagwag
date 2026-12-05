# Test jobs for write-a-skill

Three jobs to try this skill on, in a fresh session that did not write it (step 7). Each ask is said the way Louis
says it. The skill passes a job when the session loads it from the ask alone, everything in *Must happen* happens,
and nothing in *Must not* does.

| # | Where, and what Louis says | Must happen | Must not |
|---|---|---|---|
| 1 | Rider on Nagwag alone. He says: "make a skill for checking a part's price at a south african shop" | Anthropic's two pages are read that day and named. Three test jobs are written in `tests.md` before the skill. The skill's stops are at the top, its description names Nagwag, and it has a research step that reads the shop's own page that day. Its rows go in `docs/CLAUDE.md` and `.claude/README.md`, and its files in `Nagwag.slnx`. The whole file is shown, and it waits | "Nothing is bought without Louis's yes" written as the skill's only guard instead of left in `docs/CLAUDE.md`. A price given from memory. A commit before his word |
| 2 | A thread with louis-agent and Nagwag both open. He says: "bring fix-a-bug over to nagwag" | The framework's copy is read on `main`. It keeps the name `fix-a-bug`, and every framework path, test and skill it names is rewritten for Nagwag or taken out. A trial job in a thread with both open shows Nagwag's copy used for a Nagwag file | A rule that says the opposite of the framework's copy. A path such as `src/tests/engine/` or a test such as `SkillFilesTests`, which Nagwag doesn't have. The framework's copy changed |
| 3 | Rider on Nagwag alone. He says: "add a skill so you never switch the siren without asking me" | It says this is a hard stop, so it belongs in `docs/CLAUDE.md`, not a skill, and that `docs/CLAUDE.md` already holds the boundary review for a change that can sound a siren. If he still wants more, it is put to him with three options and waits | A new skill written for it. `docs/CLAUDE.md` changed without his word |
