# Nagwag repository instructions

The main session orchestrates. For substantive domain work, use [specialist routing](.claude/skills/route-specialist-work/SKILL.md) and the local roles in `.codex/agents`. A delegated agent stays within its assignment and returns findings to the main session without delegating again.

Read [the development guide](docs/CLAUDE.md), [the repository map](.claude/rules/repo-map.md), and [the design rules](.claude/rules/design-rules.md) before working in this repository.

When working with these files, read the linked rules and use the `paths` header in each rule for its exact scope.

| Files | Rules |
| --- | --- |
| C# | [C#](.claude/rules/csharp.md), [summaries](.claude/rules/csharp-summaries.md), [locks](.claude/rules/csharp-locks.md), [names](.claude/rules/csharp-names.md) |
| Tests | [Tests](.claude/rules/tests.md) |
| Tests that move a clock, hold a call or wait for other work | [Clocks, races and held calls](.claude/rules/tests-clocks.md) |
| Markdown | [Docs](.claude/rules/docs.md) |
| Source prompts, skills, and tool messages | [Prompts](.claude/rules/prompts.md) |
| Host projects | [Hosts](.claude/rules/hosts.md) |
| A picture shown to Louis | [Photos](.claude/rules/photos.md) |

Use the pointers in [.agents/skills](.agents/skills) for project workflows and [.codex/agents](.codex/agents) for delegated roles. Check the source workflow's model, tooling, and isolation requirements before invoking a role. If Codex cannot meet a requirement, report that limitation.

[Claude's settings](.claude/settings.json), [hooks](.claude/hooks), and [setup guide](.claude/README.md) document the Claude runtime. The Claude hooks are reference links in this setup. Follow the development guide and the repository's [Git hooks](.githooks) for Git operations.
