#!/usr/bin/env bash
# The cases of refuse-claude-lines.sh's check that git's own hook is switched on: which hooks paths let a commit
# through (0) and which refuse it (2). Run it from Git Bash or Linux, from anywhere:
# bash .claude/hooks/test-refuse-claude-lines.sh
# It copies the guard into a throwaway repository of its own, so the real one's settings are never touched, prints
# every case that answers wrongly, and ends with code 1 if there is one.

here="$(cd "$(dirname "$0")" && pwd)"
scratch="$(mktemp -d)"
trap 'rm -rf "$scratch"' EXIT
repo="$scratch/repo"
mkdir -p "$repo/.claude/hooks" "$repo/.githooks" "$scratch/other/.githooks"
cp "$here/refuse-claude-lines.sh" "$repo/.claude/hooks/"
touch "$repo/.githooks/commit-msg" "$scratch/other/.githooks/commit-msg"
git -C "$repo" init -q
repo="$(cd "$repo" && pwd)"

wrong=0
total=0
commit='{"tool_name":"Bash","tool_input":{"command":"git commit -m x"}}'

# Sets the throwaway repository's hooks path (none when empty), then runs the guard on a commit.
expect() {
    local want="$1" path="$2" got
    total=$((total + 1))
    if [ -z "$path" ]; then
        git -C "$repo" config --local --unset core.hooksPath
    else
        git -C "$repo" config --local core.hooksPath "$path"
    fi
    got=$(printf '%s' "$commit" | bash "$repo/.claude/hooks/refuse-claude-lines.sh" 2>/dev/null; echo $?)
    if [ "$got" != "$want" ]; then
        echo "WRONG: wanted $want, got $got: '$path'"
        wrong=$((wrong + 1))
    fi
}

expect 0 ".githooks"
expect 0 "$repo/.githooks"
expect 0 "$repo/.githooks/"
expect 2 "$scratch/other/.githooks"
expect 2 "$repo/.githooks-off"
expect 2 "$repo"
expect 2 ""
expect 2 ".git/hooks"

# On Windows, the spellings Claude Code's worktree writes: a drive letter, backslashes, another case.
if command -v cygpath > /dev/null 2>&1; then
    windows="$(cygpath -w "$repo")"
    mixed="$(cygpath -m "$repo")"
    expect 0 "$windows\\.githooks"
    expect 0 "$mixed/.githooks"
    expect 0 "$(printf '%s' "$mixed/.githooks" | tr '[:lower:]' '[:upper:]')"
    expect 2 "$(cygpath -w "$scratch/other")\\.githooks"
fi

# A commit-msg hook that is gone refuses whatever the path says.
git -C "$repo" config --local core.hooksPath .githooks
rm "$repo/.githooks/commit-msg"
total=$((total + 1))
got=$(printf '%s' "$commit" | bash "$repo/.claude/hooks/refuse-claude-lines.sh" 2>/dev/null; echo $?)
[ "$got" = "2" ] || { echo "WRONG: wanted 2, got $got: commit-msg gone"; wrong=$((wrong + 1)); }

echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
