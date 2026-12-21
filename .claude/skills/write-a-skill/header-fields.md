# The header's fields

Claude Code reads more fields in a skill's header than `name` and `description`, for
[`/write-a-skill`](SKILL.md). Use one only when the job needs it.

| Field | Use it when |
|---|---|
| `paths` | The skill is wanted only once a matching file is open. It stays out of the list until then, so never use it for a job that starts before its file exists |
| `disable-model-invocation: true` | Only a person should start it, with `/name`, never Claude on its own |
| `argument-hint` | It takes what it works on after the command, as `[part number]` |
