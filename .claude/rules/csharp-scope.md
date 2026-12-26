---
paths: ["**/*.cs"]
---

# C#: which code these rules cover

Loaded when a `.cs` file is read or edited. The four C# rules files (`csharp.md`, `csharp-summaries.md`,
`csharp-names.md` and `csharp-locks.md`) hold Nagwag's own code, the projects in `src/` and `tests/` that the solution
builds, and the rule tests read only those. A C# tool under `hardware/<device>/tools/` that checks or draws a printed
part ships nowhere, is in no solution and is referenced by no project, so it keeps the safety rules of
`design-rules.md`, a tool's arguments never through a shell and no secret in the repository, but not those files'
size, layout, summary, message-text, regular-expression or naming rules. A draft's copy under
`hardware/<device>/history/` is a record no rule reads, as record 0001's line on historical design artifacts says.

## What "fix as you touch" covers

Several rules in those files say that existing code changes as it is touched. That means only the files in the step's
own commit (`git diff --name-only`). Each is fixed whole, the parts the step didn't change too. A file the step only
read waits. It is never a big refactor of its own: a fix that would spread into many untouched files, such as a
helper's name used all over, is a planned sweep of its own, and the step says so.

---
[Docs index](../../docs/README.md) · Related: [C#: the how of every rule](csharp.md), [the design rules](design-rules.md)
