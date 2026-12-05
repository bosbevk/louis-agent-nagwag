#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools, and before the GitHub tools that open a pull
# request or write a commit (.claude/settings.json, PreToolUse).
#
# Louis, 2026-11-17, of "Co-Authored-By: Claude": "make a rule to take this out of commits and PR's". A skill's
# words only hold when the skill is loaded, so this holds the rule whether it is or not. It refuses two things:
# a commit made while this repository's own author is unset or is Claude, or with an author set in the command that
# is not Louis's; and a commit or a pull request whose text names Claude. One line is let through: a commit's
# "Co-Authored-By: Claude <noreply@anthropic.com>" trailer, which says Claude wrote it (his pick, 2026-11-30).
#
# It starts from the framework's hook of the same name. Nagwag's copy was hardened on 5 December 2026, on Louis's
# "continue with all", after N0.1's boundary review: the author is read from this repository's own config, since
# a global one would let a personal address into a public history; `git -C` and `git -c` forms count as commits;
# a co-author line that names a model, `gh pr new` and `gh pr merge`, an issue's body, a GraphQL pull request and
# the GitHub tools of an MCP server are refused too.
#
# Claude Code hands the call over as JSON on standard input, and the command's own text is in it, so plain matching
# on that text is enough. A refusal ends with code 2, and its message goes back to Claude to act on.
# What it can't see: a message or a body read from a file. docs/CLAUDE.md holds the rule for that, and for a cloud
# thread and Rider's own git window, where no hook runs.

input="$(cat)"

refuse() {
    echo "$1" >&2
    exit 2
}

# The text matches a pattern, as an extended regular expression.
has() { printf '%s' "$input" | grep -Eq -- "$1"; }
has_i() { printf '%s' "$input" | grep -Eiq -- "$1"; }
# The text holds a string, as it is.
has_text() { printf '%s' "$input" | grep -Fq -- "$1"; }

# A git setting inherited from the shell must not point this at another repository.
unset GIT_DIR GIT_WORK_TREE

# The repo is two folders up from this file, wherever the session was started from.
repo="$(cd "$(dirname "$0")/../.." && pwd)"
louis="84603591+bosbevk@users.noreply.github.com"

# A command that makes a commit, as `git commit`, `git -C path commit` or `git -c key=value commit`.
commits=false
has 'git([[:space:]]+-[cC][[:space:]]+[^[:space:]]+)*[[:space:]]+(commit|merge|pull|cherry-pick|revert)([[:space:]"'"'"';&|]|$)' \
    && commits=true

# The author must be set in this repository's own config, and not be Claude. A global one is not enough.
if $commits; then
    email="$(git -C "$repo" config --local user.email || true)"
    case "$email" in
        "" | *@anthropic.com)
            refuse "Refused: this repository's own git author is '${email:-unset}'. Every commit here is authored as Louis (docs/CLAUDE.md, Hard stops). Run: git config --local user.name \"Louis Marais\" && git config --local user.email \"$louis\", then run the command again."
            ;;
    esac
    # An author or a committer set in the command itself must be Louis's. Only a setting counts, never a mention.
    if has '--author[[:space:]=]|GIT_(AUTHOR|COMMITTER)_(NAME|EMAIL)=|user\.(name|email)='; then
        has_text "$louis" || refuse "Refused: the command sets an author or a committer that is not Louis's. Every commit here is authored as Louis (docs/CLAUDE.md, Hard stops). Take the setting out and run the command again."
    fi
fi

# The lines that name Claude, as a commit's trailer or a pull request's footer. The plain co-author trailer is not one,
# and a co-author line with a model's name in it is.
names_claude=false
has 'Claude-Session:|Generated (with|by) \[Claude Code\]|claude\.ai/code/session' && names_claude=true
has_i 'Co-Authored-By:[[:space:]]*Claude[[:space:]]+[^<[:space:]]' && names_claude=true
$names_claude || exit 0

# In a commit's message.
$commits && refuse "Refused: the commit message has a line that names Claude (a Claude-Session trailer, a 'Generated with Claude Code' line, a session link, or a co-author line with a model's name). Louis's rule is that only 'Co-Authored-By: Claude <noreply@anthropic.com>' does (docs/CLAUDE.md, Hard stops). Take the line out and commit again."

# Through a GitHub tool of an MCP server, which settings.json sends here only for a pull request or a commit.
has '"tool_name"[[:space:]]*:[[:space:]]*"mcp__' \
    && refuse "Refused: the pull request or the commit has a line that names Claude. Louis's rule is that only a commit's 'Co-Authored-By: Claude <noreply@anthropic.com>' line does (docs/CLAUDE.md, Hard stops). Take the line out and send it again."

# A pull request's body or its merge commit, through gh. A comment or a review is not a pull request's body.
pr_refusal="Refused: the pull request's body has a line that names Claude (a 'Generated with/by Claude Code' footer or a session link). Louis's rule is that no line names Claude (docs/CLAUDE.md, Hard stops). Take the line out and send it again. The 'Requested by Louis' lines of a project thread stay."
has 'gh[[:space:]]+pr[[:space:]]+(create|new|edit|merge)' && refuse "$pr_refusal"

# Through GitHub's API: a pull request's or an issue's own body, never a comment, a review or a reply under it.
if has 'repos/[^[:space:]]*/(pulls|issues)(/[0-9]+)?([[:space:]"'"'"'?]|$)' && has 'body='; then
    refuse "$pr_refusal"
fi
if has 'graphql' && has '(create|update)PullRequest'; then
    refuse "$pr_refusal"
fi

exit 0
