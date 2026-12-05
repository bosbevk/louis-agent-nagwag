#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools, and before the GitHub tools that open, change
# or merge a pull request or write a commit (.claude/settings.json, PreToolUse).
#
# Louis, 2026-11-17, of "Co-Authored-By: Claude": "make a rule to take this out of commits and PR's". A skill's
# words only hold when the skill is loaded, so this holds the rule whether it is or not. It refuses two things:
# a commit made while this repository's own author, name and email, is not exactly Louis's, or with an author set in
# the command that is not exactly Louis's; and a commit or a pull request whose text names Claude. One line is let
# through: a commit's "Co-Authored-By: Claude <noreply@anthropic.com>" trailer, which says Claude wrote it (his pick,
# 2026-11-30).
#
# It starts from the framework's hook of the same name. Nagwag's copy was hardened on 5 December 2026, on Louis's
# "continue with all" and his reviews of N0.1's pull request, after N0.1's two boundary reviews. What it now covers
# is in .claude/README.md.
#
# Claude Code hands the call over as JSON on standard input, and the command's own text is in it, so plain matching
# on that text is enough. A refusal ends with code 2, and its message goes back to Claude to act on.
# What it can't see: a message or a body read from a file (-F, --body-file, --input, $(cat …)). docs/CLAUDE.md holds
# the rule for that, and for a cloud thread and Rider's own git window, where no hook runs, and for a git alias that
# hides the verb. settings.json sets "onFailure": "block", so if this script fails to run the call is blocked.

input="$(cat)"

refuse() {
    echo "$1" >&2
    exit 2
}

# The text matches a pattern, as an extended regular expression, with case or without it.
has() { printf '%s' "$input" | grep -Eq -- "$1"; }
has_i() { printf '%s' "$input" | grep -Eiq -- "$1"; }

# A git setting inherited from the shell must not point this at another repository.
unset GIT_DIR GIT_WORK_TREE

# The repo is two folders up from this file, wherever the session was started from.
repo="$(cd "$(dirname "$0")/../.." && pwd)"
louis="84603591+bosbevk@users.noreply.github.com"
sq="'"

# A command that writes a commit: git, any arguments within the same shell segment, then the verb. So `git -C path`,
# `git -c key="a b"`, `git --no-pager` and `git -P` count, and so does a verb on a line of its own. Git may be
# `git.exe`, or a full path in quotes, as PowerShell runs it, and the verb may be quoted.
commits=false
has "(^|[^[:alnum:]_.-])git(\\.exe)?(\\\\\"|${sq})?([[:space:]][^;&|]*)?[[:space:]](\\\\\"|${sq})?(commit|merge|pull|cherry-pick|revert|rebase|am)([[:space:]\"${sq};&|)\\\\]|\$)" \
    && commits=true

# A value set in the command after a key: quoted as \"…\" in the JSON, quoted as '…', or bare. One value a line,
# without its key and its quotes.
value_re="(\\\\\"[^\"\\\\]*\\\\\"|${sq}[^${sq}]*${sq}|[^[:space:]\"\\\\${sq};&|]+)"
values_after() {
    printf '%s' "$input" | grep -oE -- "$1$value_re" \
        | sed -E "s/^$1//" | sed -E "s/^\\\\\"//; s/\\\\\"\$//; s/^${sq}//; s/${sq}\$//"
}

# Every value the command sets after a key is exactly the one wanted. With "@" as the third argument, a value with
# no "@" in it is a mention in prose, not a setting, and is passed over.
sets_only() {
    has "$1" || return 0
    local value
    while IFS= read -r value; do
        [ "$3" = "@" ] && [[ "$value" != *@* ]] && continue
        [ "$value" = "$2" ] || return 1
    done < <(values_after "$1")
    return 0
}

if $commits; then
    # The author must be set in this repository's own config, and be exactly Louis's, name and email (his pick,
    # 5 December 2026: "Only the noreply address"). A global one is not enough.
    email="$(git -C "$repo" config --local user.email || true)"
    name="$(git -C "$repo" config --local user.name || true)"
    fix="Run: git config --local user.name \"Louis Marais\" && git config --local user.email \"$louis\", then run the command again."
    if [ "$email" != "$louis" ] || [ "$name" != "Louis Marais" ]; then
        refuse "Refused: this repository's own git author is '${name:-unset} <${email:-unset}>'. Every commit here is authored as exactly Louis Marais <$louis> (docs/CLAUDE.md, Hard stops). $fix"
    fi
    # An author or a committer set in the command itself must be exactly Louis's, name and email. The value each
    # setting gives is what is judged, never other text in the command.
    config_key="config([[:space:]]+-[^[:space:]]+([[:space:]]+[^-[:space:]][^[:space:]]*)?)*[[:space:]]+user\\."
    if ! sets_only '--author[=[:space:]]+' "Louis Marais <$louis>" @ \
        || ! sets_only 'GIT_(AUTHOR|COMMITTER)_NAME[[:space:]]*=[[:space:]]*' "Louis Marais" \
        || ! sets_only 'GIT_(AUTHOR|COMMITTER)_EMAIL[[:space:]]*=[[:space:]]*' "$louis" @ \
        || ! sets_only 'user\.name=' "Louis Marais" \
        || ! sets_only 'user\.email=' "$louis" @ \
        || ! sets_only "${config_key}name[[:space:]]+" "Louis Marais" \
        || ! sets_only "${config_key}email[[:space:]]+" "$louis" @; then
        refuse "Refused: the command sets an author or a committer that is not exactly Louis Marais <$louis>. Every commit here is authored as Louis (docs/CLAUDE.md, Hard stops). Take the setting out, or set exactly that, and run the command again."
    fi
    # Configuration from the environment (GIT_CONFIG_COUNT with GIT_CONFIG_KEY_n and GIT_CONFIG_VALUE_n, or git's
    # own GIT_CONFIG_PARAMETERS), an included file, or an environment variable set by .NET can each give another
    # author while the config read above still says Louis. None is needed for a commit here, so each is refused,
    # in the command and in the environment this hook inherits.
    if has 'GIT_CONFIG_(COUNT|KEY_|VALUE_|PARAMETERS)|include(If)?[.][^[:space:]]*path|SetEnvironmentVariable' \
        || [ -n "${GIT_CONFIG_COUNT:-}${GIT_CONFIG_PARAMETERS:-}${GIT_AUTHOR_NAME:-}${GIT_AUTHOR_EMAIL:-}${GIT_COMMITTER_NAME:-}${GIT_COMMITTER_EMAIL:-}" ]; then
        refuse "Refused: the commit would take git configuration from the environment or an included file (GIT_CONFIG_COUNT, GIT_CONFIG_KEY_n, GIT_CONFIG_PARAMETERS, include.path, SetEnvironmentVariable, or an author set in the session's environment), which could give another author. Every commit here is authored as Louis Marais <$louis> (docs/CLAUDE.md, Hard stops). Commit without it."
    fi
fi

# The lines that name Claude: a session trailer, a "Generated with Claude Code" footer, a session link, and any
# co-author line that names Claude or Anthropic other than the one allowed.
names_claude=false
has_i 'claude-session:|generated (with|by) \[?claude code|claude\.ai/code/session' && names_claude=true
while IFS= read -r line; do
    line="${line%"${line##*[![:space:]]}"}"
    if printf '%s' "$line" | grep -qiE 'claude|anthropic' && [ "$line" != "Co-Authored-By: Claude <noreply@anthropic.com>" ]; then
        names_claude=true
    fi
done < <(printf '%s' "$input" | grep -oiE "co-authored-by:[^\\\\\"${sq}]*")
$names_claude || exit 0

put_in_a_file="To write about these lines, as a doc or this hook does, put the text in a file and pass the file."

# In a commit's message.
$commits && refuse "Refused: the commit message has a line that names Claude (a Claude-Session trailer, a 'Generated with Claude Code' line, a session link, or a co-author line other than 'Co-Authored-By: Claude <noreply@anthropic.com>'). Louis's rule is that only that line does (docs/CLAUDE.md, Hard stops). Take the line out and commit again. $put_in_a_file"

# Through a GitHub tool of an MCP server, which settings.json sends here only for a pull request or a commit.
has '"tool_name"[[:space:]]*:[[:space:]]*"mcp__' \
    && refuse "Refused: the pull request or the commit has a line that names Claude. Louis's rule is that only a commit's 'Co-Authored-By: Claude <noreply@anthropic.com>' line does (docs/CLAUDE.md, Hard stops). Take the line out and send it again. $put_in_a_file"

# A pull request's body or its merge commit. A comment, a review or a reply under it is not.
pr_refusal="Refused: the pull request's body or its merge commit has a line that names Claude (a 'Generated with/by Claude Code' footer, a session link or a co-author line). Louis's rule is that no line names Claude (docs/CLAUDE.md, Hard stops). Take the line out and send it again. The 'Requested by Louis' lines of a project thread stay. $put_in_a_file"
# Through gh, with or without a repository named.
has 'gh([[:space:]]+(-R|--repo)[[:space:]=]+[^[:space:]]+)?[[:space:]]+pr[[:space:]]+(create|new|edit|merge)' && refuse "$pr_refusal"
# Through GitHub's API, by gh or curl: a pull request's or an issue's own body, or a merge's message. An issue's body
# counts because it is a pull request's body too.
if has 'repos/[^[:space:]]*/(pulls|issues)(/[0-9]+)?(/merge)?([[:space:]"'"'"'?\\]|$)' \
    && has 'body=|body(\\)?"?[[:space:]]*:|commit_(message|title)(=|(\\)?"?[[:space:]]*:)'; then
    refuse "$pr_refusal"
fi
if has 'graphql' && has '(create|update|merge)PullRequest'; then
    refuse "$pr_refusal"
fi

exit 0
