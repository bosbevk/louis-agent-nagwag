#!/usr/bin/env bash
# The cases of refuse-claude-lines.sh's check that git's own hook is switched on: which hooks paths let a commit
# through (0) and which refuse it (2). Run it from Git Bash or Linux, from anywhere:
# bash .claude/hooks/test-refuse-claude-lines.sh
# It copies the guard into a throwaway repository of its own, so the real one's settings are never touched, prints
# every case that answers wrongly, and ends with code 1 if there is one.

here="$(cd "$(dirname "$0")" && pwd)"

# The suite's own errors go to a file and are shown on the stderr they were taken from, kept as stream 3, once, when
# the suite ends, at its last line or part-way. bash only reports a command it can't find, such as a helper called
# before it is defined, and runs on, so the case it was given never runs and is never counted; a "command not found"
# among them fails the suite.
errors="$(mktemp)"

# Shows the suite's errors not yet shown on the saved stderr, then removes their file.
show_errors() {
    cat "$errors" >&3 2>/dev/null
    rm -f "$errors"
}
trap 'show_errors' EXIT
exec 3>&2 2>"$errors"

scratch="$(mktemp -d)"
trap 'show_errors; rm -rf "$scratch"' EXIT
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

# Runs the guard on one command, with the tools a folder of the scratch holds planted first on the PATH when one is
# named, and judges its exit code and the words of its refusal.
guarded() {
    local want="$1" words="$2" tools="$3" command="$4" path="$PATH" got err
    [ -z "$tools" ] || path="$scratch/$tools:$PATH"
    total=$((total + 1))
    err=$(printf '{"tool_name":"Bash","tool_input":{"command":"%s"}}' "$command" |
        PATH="$path" bash "$repo/.claude/hooks/refuse-claude-lines.sh" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != "$want" ] || [[ "$err" != *"$words"* ]]; then
        echo "WRONG: wanted $want, got $got: ${tools:-the real tools}: $command ($err)"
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

# The guard's own tools failing stops it with its own refusal, rather than passing a command it could no longer read:
# grep or sed answering 2, as a broken one would, planted first on the PATH. With the real ones each command passes,
# or is refused for its own reason.
git -C "$repo" config --local core.hooksPath .githooks
mkdir -p "$scratch/broken-grep" "$scratch/broken-sed"
printf '#!/bin/sh\nexit 2\n' > "$scratch/broken-grep/grep"
printf '#!/bin/sh\nexit 2\n' > "$scratch/broken-sed/sed"
chmod +x "$scratch/broken-grep/grep" "$scratch/broken-sed/sed"
failed="Refused: the commit guard failed to run (.claude/hooks/refuse-claude-lines.sh)"
guarded 2 "$failed" broken-grep 'git commit --no-verify -m x'
guarded 2 "$failed" broken-grep 'git commit -m x'
guarded 2 "$failed" broken-grep 'ls'
guarded 2 "$failed" broken-sed 'git commit --no-verify -m x'
guarded 2 "$failed" broken-sed 'ls'
guarded 2 "skips git's own hook" '' 'git commit --no-verify -m x'
guarded 0 '' '' 'git commit -m x'
guarded 0 '' '' 'ls'

# A pull request's body that names Claude is refused, but for the one co-author line allowed, with the real tools.
body="a pull request's body, its merge message, or a commit made on GitHub has a line that names Claude"
guarded 2 "$body" '' "gh pr create --body 'Co-Authored-By: Claude Bot <x@example.com>'"
guarded 2 "$body" '' "gh pr create --body 'Generated with Claude Code'"
guarded 2 "$failed" broken-grep "gh pr create --body 'Co-Authored-By: Claude <noreply@anthropic.com>'"
guarded 0 '' '' "gh pr create --body 'Co-Authored-By: Claude <noreply@anthropic.com>'"
guarded 0 '' '' "gh pr create --body 'Fixes the guard.'"

# A commit-msg hook that is gone refuses whatever the path says.
git -C "$repo" config --local core.hooksPath .githooks
rm "$repo/.githooks/commit-msg"
total=$((total + 1))
got=$(printf '%s' "$commit" | bash "$repo/.claude/hooks/refuse-claude-lines.sh" 2>/dev/null; echo $?)
[ "$got" = "2" ] || { echo "WRONG: wanted 2, got $got: commit-msg gone"; wrong=$((wrong + 1)); }

# The suite's own errors, shown again, and a command bash couldn't find among them fails it. The file is emptied
# after, so the exit shows nothing twice.
exec 2>&3
cat "$errors" >&2
if grep -q 'command not found' "$errors"; then
    echo "WRONG: the suite called a command it doesn't have, so a case it was given never ran (its errors are above)"
    wrong=$((wrong + 1))
fi
: > "$errors"
echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
