#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools, and before the GitHub tools that open, change
# or merge a pull request or write a commit or a file (.claude/settings.json, PreToolUse).
#
# Louis, 2026-11-17, of "Co-Authored-By: Claude": "make a rule to take this out of commits and PR's". Every commit
# here is authored as exactly Louis, and only a commit's "Co-Authored-By: Claude <noreply@anthropic.com>" line may
# name Claude (his pick, 2026-11-30). A skill's words only hold when the skill is loaded, so the hooks hold the rule
# whether it is or not.
#
# Since 5 December 2026 (Louis's pick, "Git's own hooks + a small guard") the commit itself is judged by git's own
# hook, .githooks/commit-msg, which sees the author, the committer and the message git will really write. Reading a
# command's text for those had no end of spellings. So this hook is the small guard around it. Before a git command
# it refuses:
# - a commit, a merge, a pull or a rebase while git's own hook is not switched on (core.hooksPath leads to this
#   repository's .githooks, as .githooks or as the absolute path a Claude Code worktree writes);
# - what makes a commit without git's hook: cherry-pick, revert, am, commit-tree, fast-import, filter-branch,
#   --no-verify or commit's -n;
# - what could switch git's hook off or hide a verb: a mention of hooksPath, git configuration from the environment
#   (GIT_CONFIG_COUNT, GIT_CONFIG_KEY_n, GIT_CONFIG_PARAMETERS), an included config file, or an alias.
# And it refuses a pull request's body, its merge message, or a commit made through GitHub's API or a GitHub tool,
# none of which pass through git on this machine, when its text names Claude.
#
# Claude Code hands the call over as JSON on standard input. A refusal ends with code 2, and its message goes back to
# Claude to act on. settings.json sets "onFailure": "block", so if this script fails to run the call is blocked. A
# tool it uses that fails while it runs, grep or sed among them, refuses the call too, since a command it could no
# longer read would otherwise pass. What it can't see: a body read from a file (--body-file, --input, $(cat …)).
# docs/CLAUDE.md holds the rule for that, and for a cloud thread, where no hook of either kind runs.

# Stops the guard when one of its own tools fails, so a command it could no longer read is refused, not passed.
failed() {
    echo "Refused: the commit guard failed to run (.claude/hooks/refuse-claude-lines.sh)${1:+, as $1}, so the command is refused." >&2
    exit 2
}
# -E carries the trap into every function, so a command that fails inside one refuses the call too.
trap failed ERR
set -E

raw="$(cat)"
# The JSON's own escapes for a line break and a tab become real ones, so a command on its second line is seen.
input="$(printf '%s' "$raw" | sed -E 's/\\[nr]/\n/g; s/\\t/ /g')"

refuse() {
    echo "$1" >&2
    exit 2
}

# A path in one spelling, no slash at the end. On Windows, Git Bash's own cygpath writes it as Git Bash does (C:\ and
# C:/ are /c/, and a mount such as /tmp is its folder), lowercase, since Windows' paths ignore case; elsewhere case is
# kept, since there it names another folder.
one_spelling() {
    case "$(uname -s)" in
        MINGW* | MSYS* | CYGWIN*)
            cygpath -u -- "$1" | sed -E 's#/+$##' | tr '[:upper:]' '[:lower:]' ;;
        *) printf '%s' "$1" | sed -E 's#/+$##' ;;
    esac
}

# Whether git's hooks path leads to this repository's own .githooks: as .githooks, or as the absolute path Claude Code
# writes when it makes a worktree for an agent (Louis's pick, 8 December 2026). Any other folder, or none, doesn't.
leads_to_our_hooks() {
    [ "$1" = ".githooks" ] && return 0
    [ -n "$1" ] && [ "$(one_spelling "$1")" = "$(one_spelling "$repo/.githooks")" ]
}

# Whether a text matches, by grep's answer: 0 a match, 1 none, and anything else grep failing, which stops the guard,
# since every grep here runs as a condition, where the trap doesn't reach.
matches() {
    local text="$1" status=0
    shift
    printf '%s' "$text" | grep "$@" || status=$?
    [ "$status" -le 1 ] || failed "grep answered $status"
    return "$status"
}
has() { matches "$input" -Eq -- "$1"; }
has_i() { matches "$input" -Eiq -- "$1"; }

unset GIT_DIR GIT_WORK_TREE
repo="$(cd "$(dirname "$0")/../.." && pwd)"
sq="'"
rule="Every commit here is authored as exactly Louis Marais <84603591+bosbevk@users.noreply.github.com>, and git's own hook in .githooks checks it (docs/CLAUDE.md, Hard stops)."

# Git, as git, git.exe or a full path in quotes, then any arguments in the same shell segment, then a verb.
git_then="(^|[^[:alnum:]_.-])git(\\.exe)?(\\\\\"|\"|${sq})?([[:space:]][^;&|]*)?[[:space:]](\\\\\"|\"|${sq})?"
verb_end="([[:space:]\"${sq};&|)\\\\]|\$)"
runs_git=false
has "(^|[^[:alnum:]_.-])git(\\.exe)?(\\\\\"|\"|${sq})?([[:space:]]|\$)" && runs_git=true

if $runs_git; then
    if has_i 'hookspath' && ! has_i "hookspath[=[:space:]]+\\.githooks([[:space:]\"${sq};&|]|\$)"; then
        refuse "Refused: the command names core.hooksPath, which decides whether git's own hook in .githooks runs. $rule Leave it as .githooks."
    fi
    if has_i 'GIT_CONFIG_(COUNT|KEY_|VALUE_|PARAMETERS)|include(if)?[^[:space:]]*\.path|alias\.'; then
        refuse "Refused: the command gives git configuration from the environment, an included file or an alias, which could switch git's own hook off or hide what the command does. $rule Run the git command plainly."
    fi
    if has "${git_then}(cherry-pick|revert|am|commit-tree|fast-import|filter-branch|filter-repo)${verb_end}"; then
        refuse "Refused: cherry-pick, revert, am, commit-tree, fast-import and filter-branch make commits without git's own hook, so nothing checks their author or message. $rule Use commit, merge or rebase, or ask Louis to run it himself."
    fi
    if has_i '[-]-no-verify' || has "${git_then}commit([[:space:]][^;&|]*)?[[:space:]]-[a-zA-Z]*n[a-zA-Z]*([[:space:]\"]|\$)"; then
        refuse "Refused: --no-verify (or commit's -n) skips git's own hook. $rule Commit without it."
    fi
    if has "${git_then}(commit|merge|pull|rebase)${verb_end}"; then
        hooks="$(git -C "$repo" config --local core.hooksPath || true)"
        if ! leads_to_our_hooks "$hooks" || [ ! -f "$repo/.githooks/commit-msg" ]; then
            refuse "Refused: git's own hook is not switched on here (core.hooksPath is '${hooks:-unset}', not this repository's .githooks, by that name or its absolute path), so nothing would check this commit's author and message. $rule Run: git config --local core.hooksPath .githooks, then run the command again."
        fi
    fi
fi

# The lines that name Claude: a session trailer, a "Generated with Claude Code" footer, a session link, and any
# co-author line that names Claude or Anthropic other than the one allowed.
names_claude=false
has_i 'claude-session[[:space:]]*[:=]|generated[[:space:]]+(with|by)[[:space:]]+\[?[[:space:]]*claude|claude\.ai/code/session' && names_claude=true
# The co-author lines are read into a value first, so grep or sed failing stops the guard, as it can't from inside a
# process substitution.
status=0
coauthors="$(printf '%s' "$input" | grep -oiE 'co-authored-by[[:space:]]*[:=].*')" || status=$?
[ "$status" -le 1 ] || failed "grep answered $status"
coauthors="$(printf '%s' "$coauthors" | sed -E 's/^([Cc][Oo]-[Aa][Uu][Tt][Hh][Oo][Rr][Ee][Dd]-[Bb][Yy])[[:space:]]*[:=][[:space:]]*/\1: /')"
while IFS= read -r line; do
    line="$(printf '%s' "$line" | sed -E "s/([[:space:]]|\\\\|\"|${sq}|[]),}])+\$//")"
    if matches "$line" -qiE 'claude|anthropic' && [ "$line" != "Co-Authored-By: Claude <noreply@anthropic.com>" ]; then
        names_claude=true
    fi
done <<< "$coauthors"
$names_claude || exit 0

put_in_a_file="To write about these lines, as a doc or this hook does, put the text in a file and pass the file."

# Through a GitHub tool of an MCP server, which settings.json sends here only for one that writes.
has '"tool_name"[[:space:]]*:[[:space:]]*"mcp__' \
    && refuse "Refused: what the GitHub tool would write has a line that names Claude. Louis's rule is that only a commit's 'Co-Authored-By: Claude <noreply@anthropic.com>' line does (docs/CLAUDE.md, Hard stops). Take the line out and send it again. $put_in_a_file"

github_refusal="Refused: a pull request's body, its merge message, or a commit made on GitHub has a line that names Claude. Louis's rule is that only a commit's 'Co-Authored-By: Claude <noreply@anthropic.com>' line does (docs/CLAUDE.md, Hard stops). Take the line out and send it again. The 'Requested by Louis' lines of a project thread stay. $put_in_a_file"
# Through gh, with or without a repository named, before or after "pr".
repo_flag="([[:space:]]+(-R|--repo)[[:space:]=]+[^[:space:]]+)?"
has "gh(\\.exe)?${repo_flag}[[:space:]]+pr${repo_flag}[[:space:]]+(create|new|edit|merge)" && refuse "$github_refusal"
# Through GitHub's API, by gh or curl: a pull request's or an issue's body, a merge's message, or a commit's message
# (a file's contents, a commit object, a merge of branches). A comment, a review or a reply is not.
if has 'repos/[^[:space:]]*/(pulls|issues|contents|git/commits|merges)(/[^[:space:]]*)?' \
    && has_i '(body|message|commit_message|commit_title)[[:space:]]*=|(body|message|commit_message|commit_title)(\\)?"?[[:space:]]*:' \
    && ! has 'repos/[^[:space:]]*/(comments|reviews|replies)([[:space:]/"'"'"'?\\]|$)|/(comments|reviews)(/[0-9]+)?(/replies)?([[:space:]"'"'"'?\\]|$)'; then
    refuse "$github_refusal"
fi
if has 'graphql' && has '(create|update|merge)PullRequest|createCommitOnBranch|enablePullRequestAutoMerge|mergeBranch'; then
    refuse "$github_refusal"
fi

exit 0
