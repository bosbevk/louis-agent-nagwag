#!/usr/bin/env bash
# Runs when a Claude Code session starts (.claude/settings.json, SessionStart).
#
# Louis, 2026-10-19: "when you make a commit, commit as https://github.com/bosbevk". A fresh clone has no author of
# its own, and a cloud thread's machine says the author is Claude. So where this repository's own config sets no
# author that is exactly Louis's, name and email, this sets Louis in it. Every commit here is his (Louis's pick,
# 5 December 2026: "Only the noreply address"), so anyone else's, his own personal address too, is replaced.
#
# It starts from the framework's hook of the same name. Nagwag's copy was changed on 5 December 2026, on Louis's
# "continue with all", after N0.1's boundary review: it reads the repository's own config, not the global one, since
# a global personal address had become the committer of commits on a public branch. And it acts only on the
# repository it sits in, never a parent one.
#
# It also switches on git's own hook in .githooks, which judges each commit as git will write it.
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
# Name and email are judged together, and only Louis's exact pair is kept.
set_louis=false
{ [ "$email" = "$louis" ] && [ "$name" = "Louis Marais" ]; } || set_louis=true
if $set_louis; then
    git config --local user.name "Louis Marais"
    git config --local user.email "$louis"
fi

# Git's own hook in .githooks checks every commit's author, committer and message (Louis's pick, 5 December 2026:
# "Git's own hooks + a small guard"). It runs only while core.hooksPath points at it, so that is set here too.
[ "$(git config --local core.hooksPath || true)" = ".githooks" ] || git config --local core.hooksPath .githooks

echo "Commits in this repo are authored as $(git config user.name) <$(git config user.email)>." \
    "A commit Claude wrote ends with Co-Authored-By: Claude <noreply@anthropic.com>, and no other line in a" \
    "commit or a pull request names Claude (docs/CLAUDE.md, Hard stops)."
