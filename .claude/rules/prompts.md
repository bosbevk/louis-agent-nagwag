---
paths: ["**/agents/**/*.md", "**/skills/**/SKILL.md", "**/*ToolMessage.cs"]
---

# Prompts and tool texts: the how of every rule

Loaded when a prompt file or a tool's message enum is read or edited. These are the texts a model reads: the
watcher's voice and its subagents in `Nagwag.Identities.Watcher`, the skills, and the texts the tools of
`Nagwag.Packs.Watch`, `Nagwag.Devices.Service` and `Nagwag.Devices.Emulators` answer with. The why:
[the framework's ADR 0011][f0011] (prompts are content), [the framework's ADR 0018][f0018] (built-in prompts are
embedded) and [the framework's ADR 0063][f0063] (a prompt says what it is).

The framework's `**/shared/**/*.md` pattern is left out: Nagwag ships no shared prompt, and a part that adds one
adds the pattern.

- **Only what the model needs to read.** Louis, 2026-11-04, of a name and a date in a line of Puls's voice: "this
  should never happen". A prompt goes to the model on every request, so a developer's note in it costs tokens
  every time and tells the model nothing. Never "(Louis, 2026-11-04)" or the like in a prompt, in a tool's
  description or in a tool's message. Who decided, and when, goes in the plan, a decision record or the commit
  message. This rule applies to text read by Nagwag's own agent: the watcher's voice, its subagents, its skills and
  its tool texts. It does not apply to Claude Code's development skills in `.claude/skills/`, which may retain
  Louis's dated words as required by `write-a-skill`.
- **Every prompt opens with its header** ([the framework's ADR 0063][f0063]). `name` is the file's own name
  without `.md`. `description` says what it is and when it is loaded, in at most 1024 characters. A mode, a
  subagent or a lookup agent names its `metadata.level`, and a role may name its `metadata.toolsets`. The reader
  is strict: an unknown key, a name that isn't the file's, or a missing description refuses the file and says
  what to change. The framework's code reads Nagwag's prompts, so its reader is strict here too. The framework's
  `PromptHeadersTests` holds it there; here it is checked by hand in each review until part 2 brings the tests.
- **A changed prompt or tool text changes a golden file.** What the model reads is pinned. So regenerate the
  golden files and review their diff before the step is shown. How one is regenerated here is settled in the part
  that adds the first.
- **A built-in prompt is read only from the assembly** ([the framework's ADR 0018][f0018]). A host or a container
  that is running shows a changed prompt only after a build.

[f0011]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0011-prompts-are-content.md
[f0018]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0018-built-in-prompts-embedded.md
[f0063]: https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0063-a-prompt-says-what-it-is.md
