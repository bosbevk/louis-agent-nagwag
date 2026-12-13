#!/usr/bin/env bash
# The cases of implementer-git-read-only.sh: each command the implementer might give, and whether the hook must let it
# run (0) or refuse it (2). A refusal must also give the hook's own words, so a command refused for another reason,
# such as the hook failing, doesn't pass as one. Run it from Git Bash, from anywhere:
# bash .claude/hooks/test-implementer-git-read-only.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/implementer-git-read-only.sh"
wrong=0
total=0

json() {
    local s="$1" tool="$2"
    s="${s//\\/\\\\}"
    s="${s//\"/\\\"}"
    s="${s//$'\n'/\\n}"
    s="${s//$'\t'/\\t}"
    printf '{"session_id":"t","agent_id":"a1","agent_type":"implementer","tool_name":"%s","tool_input":{"command":"%s","description":"a case"}}' "$tool" "$s"
}

# Judges one input: its exit code, and for a refusal the words that name the reason.
judge() {
    local want="$1" words="$2" input="$3" shown="$4" got err
    total=$((total + 1))
    err=$(printf '%s' "$input" | bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != "$want" ] || { [ "$want" = 2 ] && [[ "$err" != *"$words"* ]]; }; then
        echo "WRONG: wanted $want, got $got: $shown ($err)"
        wrong=$((wrong + 1))
    fi
}

git_words="the implementer never changes git's state"
bash_words="reads git only from the Bash tool"

expect() { judge "$1" "$git_words" "$(json "$2" Bash)" "$2"; }
expect_ps() { judge "$1" "$bash_words" "$(json "$2" PowerShell)" "PowerShell: $2"; }
raw() { judge "$1" "Refused: the implementer" "$2" "$2"; }

# What it must let run: git's reading commands, on any line or after a cd, and every command that isn't git.
expect 0 'git status'
expect 0 'git diff --stat'
expect 0 'git -C x log -1'
expect 0 'dotnet test x'
expect 0 'dotnet test tests/Nagwag.Devices.Service.Tests --filter "FullyQualifiedName~ReadGateTests"'
expect 0 'cd C:/Users/louis/RiderProjects/louis-agent-nagwag && git status --short 2>&1'
expect 0 'git log --oneline -5 | head'
expect 0 $'git log -1\ngit status'
expect 0 'git branch --show-current'
expect 0 'git stash list'
expect 0 'git worktree list'
expect 0 'grep -rn "git add" docs'
expect 0 'ls .git && echo digit'
expect 0 'echo "$(git rev-parse HEAD)"'
expect_ps 0 'dotnet test x'

# What it must refuse: every git command that changes the index, the tree, a branch, a stash or a remote.
expect 2 'git add .'
expect 2 'git add --dry-run -- x'
expect 2 'git commit -m x'
expect 2 'git stash'
expect 2 'git stash push -m x'
expect 2 'git stash pop'
expect 2 'git reset --hard'
expect 2 'git switch main'
expect 2 'git checkout -- f'
expect 2 'git restore f'
expect 2 'git clean -fd'
expect 2 'git rm f'
expect 2 'git mv a b'
expect 2 'git merge main'
expect 2 'git pull'
expect 2 'git push'
expect 2 'git fetch origin'
expect 2 'git rebase main'
expect 2 'git apply x.patch'
expect 2 'git update-index --assume-unchanged f'
expect 2 'git update-ref refs/heads/x HEAD'
expect 2 'git worktree add ../x'
expect 2 'git branch -d x'
expect 2 'git -c user.name=x log'
expect 2 'cd x && git add y'
expect 2 'git status; git add y'
expect 2 $'git status\ngit add y'
expect 2 '"C:/Program Files/Git/cmd/git.exe" add y'
expect 2 'C:\\Program\ Files\\Git\\cmd\\git.EXE add y'
expect 2 'echo "$(git add y)"'
expect 2 'echo `git add y`'
expect 2 '(git add y)'
expect 2 'bash -c "git add y"'
expect 2 'ls | xargs git add'
expect 2 'find . -name x -exec git add {} ;'
expect 2 "g''it add y"
expect 2 'GIT_DIR=x git commit -m y'
expect 2 'g=git; $g add y'
expect_ps 2 'git status'
expect_ps 2 '& "C:/Program Files/Git/cmd/git.exe" add y'

# branch, tag, remote and config pass only when every word after them is one of their reading forms, so a reading
# option first doesn't carry a writing one in after it.
expect 2 'git branch -v -D x'
expect 2 'git branch -r -d origin/x'
expect 2 'git branch -v newbranch'
expect 2 'git branch -vv -m renamed'
expect 2 'git branch -v -f other HEAD~1'
expect 2 'git branch -v -u origin/x'
expect 2 'git branch -v --unset-upstream'
expect 2 'git branch -v --edit-description'
expect 2 'git branch -v --del x'
expect 2 'git branch -vD x'
expect 2 'git remote -v remove origin'
expect 2 'git remote -v update'
expect 2 'git remote -v add x url'
expect 2 'git remote --verbose rename a b'
expect 2 'git tag -l -d v1'
expect 2 'git config -l --unset x'
expect 0 'git branch -v'
expect 0 'git branch -vv'
expect 0 'git branch -a'
expect 0 'git branch -r'
expect 0 'git branch --list "feat*"'
expect 0 'git branch --show-current'
expect 0 'git branch --contains HEAD'
expect 0 'git remote -v'
expect 0 'git tag -l "v*"'
expect 0 'git config --get user.email'
expect 0 'git config --list'

# A call this hook can't read is refused.
raw 2 '{"agent_type":"implementer","tool_name":"Bash"'
raw 2 '{"agent_type":"implementer","tool_name":"Bash","tool_input":{"command":"git add \q"}}'
raw 2 '{"agent_type":"implementer","tool_name":"Bash","tool_input":{"command":"echo \"open && git add y"}}'
raw 2 '{"agent_type":"implementer","tool_name":"Bash","tool_input":{"command":"\u0067it add y"}}'

# Every other caller passes at once: the main session, another agent, and a command that only names the implementer.
raw 0 '{"tool_name":"Bash","tool_input":{"command":"git commit -m x"}}'
raw 0 '{"agent_type":"Explore","tool_name":"Bash","tool_input":{"command":"git commit -m x"}}'
raw 0 '{"tool_name":"Bash","tool_input":{"command":"echo \"agent_type\":\"implementer\" && git commit -m x"}}'

echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
