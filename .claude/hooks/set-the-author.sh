#!/usr/bin/env bash
# Runs when a Claude Code session starts (.claude/settings.json, SessionStart).
#
# Louis, 2026-10-19: "when you make a commit, commit as https://github.com/bosbevk". A fresh clone has no author of
# its own, and a cloud thread's machine says the author is Claude. So where this repository's own config sets no
# author, or Claude, or Louis's email under another name, this sets Louis in it. Anyone else's own local name and
# email, set together, are left as they are.
#
# It starts from the framework's hook of the same name. Nagwag's copy was changed on 5 December 2026, on Louis's
# "continue with all", after N0.1's boundary review: it reads the repository's own config, not the global one, since
# a global personal address had become the committer of commits on a public branch. And it acts only on the
# repository it sits in, never a parent one.
#
# What it prints is added to what Claude reads at the start of the session.

# A git setting inherited from the shell must not point this at another repository.
unset GIT_DIR GIT_WORK_TREE

# The repo is two folders up from this file, wherever the session was started from.
repo="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$repo" || exit 0
# This folder must be a repository's own top, not a folder inside a parent one: then git gives no prefix.
git rev-parse --git-dir > /dev/null 2>&1 || exit 0
[ -z "$(git rev-parse --show-prefix 2> /dev/null)" ] || exit 0

louis="84603591+bosbevk@users.noreply.github.com"
email="$(git config --local user.email || true)"
name="$(git config --local user.name || true)"
# Name and email are judged together: Louis's email with another name, or a name that is Claude, is not his.
case "$email" in
    "" | *@anthropic.com) set_louis=true ;;
    *) set_louis=false ;;
esac
if [ -z "$name" ] || printf '%s' "$name" | grep -qi 'claude' || { [ "$email" = "$louis" ] && [ "$name" != "Louis Marais" ]; }; then
    set_louis=true
fi
if $set_louis; then
    git config --local user.name "Louis Marais"
    git config --local user.email "$louis"
fi

echo "Commits in this repo are authored as $(git config user.name) <$(git config user.email)>." \
    "A commit Claude wrote ends with Co-Authored-By: Claude <noreply@anthropic.com>, and no other line in a" \
    "commit or a pull request names Claude (docs/CLAUDE.md, Hard stops)."
