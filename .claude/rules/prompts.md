---
paths: ["src/**/agents/**/*.md", "src/**/skills/**/SKILL.md", "**/*ToolMessage.cs", "src/**/Tools/*.cs", "src/**/*Tools.cs", "src/**/*Resource.cs"]
---

# Prompts and tool texts: the how of every rule

Loaded when a prompt file, a tool's message enum, a tool class or a resource class is read or
edited. These are the texts a model reads: the watcher's voice, its subagents and its skills in
`Nagwag.Identities.Watcher`, the bench's voice, `src/Nagwag.Bench.Cli/agents/bench/voice.md`, the guide of an Eye that
can't turn, `src/Nagwag.Packs.Watch/skills/eye-that-cant-turn/SKILL.md`, and the texts the tools of
`Nagwag.Packs.Watch`, `Nagwag.Devices.Service` and `Nagwag.Devices.Emulators` answer with. The why:
[the framework's ADR 0011][f0011] (prompts are content), [the framework's ADR 0018][f0018] (built-in prompts are
embedded) and [the framework's ADR 0063][f0063] (a prompt says what it is).

The framework's `**/shared/**/*.md` pattern is left out: Nagwag ships no shared prompt, and a part that adds one
adds the pattern. An agent's prompt and a skill load this file only under `src/`, so Claude Code's own
agents and skills in `.claude/`, which are instructions for Claude and not for Nagwag's agent, never do; a skill's
header and words follow `write-a-skill`.

- **Only what the model needs to read.** Louis, 2026-11-04, of a name and a date in a line of Puls's voice: "this
  should never happen". A prompt goes to the model on every request, so a developer's note in it costs tokens
  every time and tells the model nothing. Never "(Louis, 2026-11-04)" or the like in a prompt, in a tool's
  description or in a tool's message. Who decided, and when, goes in the plan, a decision record or the commit
  message.
- **A text the model reads names a role, never a person.**
- **A setting's word that is also an English word goes in quotes.**
- **A limit in a tool's description is a hole**, such as `{LargestPage}`, never a number typed by hand. This holds for a
  tool of our agent's own, one a pack offers. Its class implements the framework's `IToolDescriptionValues`
  explicitly, so the property isn't taken for a tool, and gives each hole its value from the limit itself.
  **A parameter's description holds no hole and no limit**, since the framework fills only the method's. A hole left
  there, or one with no value, reaches the model as it is written. Nothing fills the texts of the device service's MCP
  tools, so a changed limit there is searched for in each tool's texts and changed in the same step.
- **Every prompt opens with its header** ([the framework's ADR 0063][f0063]). `name` is the file's own name
  without `.md`. `description` says what it is and when it is loaded, in at most 1024 characters. A mode, a
  subagent or a lookup agent names its `metadata.level`, and a role may name its `metadata.toolsets`. The reader
  is strict: an unknown key, a name that isn't the file's, or a missing description refuses the file and says
  what to change. The framework's code reads Nagwag's prompts, so its reader is strict here too. The framework's
  `PromptHeadersTests` holds it there, and here `PromptHeaderTests`, in `tests/Nagwag.Rules.Tests`, reads every
  prompt in `src/` with that reader. It fails on a prompt with no header, on one the reader refuses, and on a level
  that isn't its folder's, so an agent's own voice names `agent` and a skill or a shared prompt names none.
- **A prompt's example numbers differ from the numbers in its test cases**, so a model that copies the example is
  seen.
- **A changed prompt or tool text changes a golden file.** What the model reads is pinned. So regenerate the
  golden files, by running their tests with `LOUIS_UPDATE_GOLDEN=1`, and review their diff before the step is shown.
  In PowerShell, clear the variable after the run. The commands are in
  [Regenerate a golden file](../../docs/guides/regenerate-a-golden-file.md).
- **A changed prompt closes the talks that began with the old one.** A saved talk keeps the words it began with, so a
  mended sentence never reaches it: it can still be read, but not continued. *Not built yet:* no program of Nagwag's
  saves a talk today, and N16.3, in the web app's plan, builds both.
- **A built-in prompt is read only from the assembly** ([the framework's ADR 0018][f0018]). A host or a container
  that is running shows a changed prompt only after a build.

[f0011]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0011-prompts-are-content.md
[f0018]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0018-built-in-prompts-embedded.md
[f0063]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0063-a-prompt-says-what-it-is.md
