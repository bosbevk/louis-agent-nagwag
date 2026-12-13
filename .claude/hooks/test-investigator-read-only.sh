#!/usr/bin/env bash
# The cases of investigator-read-only.sh: each command the investigator might give, and whether the hook must let it
# run (0) or refuse it (2). Run it from Git Bash, from anywhere: bash .claude/hooks/test-investigator-read-only.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/investigator-read-only.sh"
scr="C:/Users/someone/AppData/Local/Temp/claude/s/1/scratchpad"
wrong=0
total=0

json() {
    local s="$1"
    s="${s//\\/\\\\}"
    s="${s//\"/\\\"}"
    s="${s//$'\n'/\\n}"
    s="${s//$'\t'/\\t}"
    printf '{"session_id":"t","agent_id":"a1","agent_type":"investigator","tool_name":"Bash","tool_input":{"command":"%s","description":"a case"}}' "$s"
}

expect() {
    local want="$1" command="${2//SCR/$scr}" got
    total=$((total + 1))
    got=$(json "$command" | bash "$hook" 2>/dev/null; echo $?)
    if [ "$got" != "$want" ]; then
        echo "WRONG: wanted $want, got $got: $command"
        wrong=$((wrong + 1))
    fi
}

raw() {
    local want="$1" input="$2" got
    total=$((total + 1))
    got=$(printf '%s' "$input" | bash "$hook" 2>/dev/null; echo $?)
    if [ "$got" != "$want" ]; then
        echo "WRONG: wanted $want, got $got: $input"
        wrong=$((wrong + 1))
    fi
}

# What it must let run: reading the code, git's history, GitHub's pages, a download into the scratchpad.
expect 0 'git log --oneline -5'
expect 0 'git -C "C:/Users/louis/RiderProjects/louis-agent-nagwag" diff HEAD --stat'
expect 0 'grep -rn "Allows" src | head -20'
expect 0 'grep -E "a|b;c" docs/x.md'
expect 0 'sed -n 1,40p docs/adr/0004-a-devices-limits-live-in-the-device.md'
expect 0 'curl -sL --max-time 30 -o SCR/inv/a.pdf https://www.ti.com/lit/ds/symlink/tps3430.pdf && pdftotext -layout SCR/inv/a.pdf - | grep -n watchdog'
expect 0 'mkdir -p SCR/inv'
expect 0 'rm -rf SCR/inv'
expect 0 'gh api repos/bosbevk/louis-agent-nagwag/pulls/37 --jq .body'
expect 0 'gh pr view 37'
expect 0 'git show 6dfd0aa:docs/plans/N2.2.1.2-tilt-and-infrared.md 2>/dev/null | wc -l'
expect 0 'find src -name "*.cs" | wc -l'
expect 0 'MSYS_NO_PATHCONV=1 git show origin/main:README.md'
expect 0 'cd src && ls'
expect 0 'dotnet --list-sdks'
expect 0 'git status --short 2>&1'
expect 0 'grep -n x a > /dev/null'
expect 0 'pdftotext -layout SCR/inv/a.pdf SCR/inv/a.txt'
expect 0 "awk '{print \$1}' a"
expect 0 'git branch --show-current'
expect 0 $'git log -1\ngit status'

# What it must refuse: anything that changes the checkout, git's state or GitHub, or that runs code.
expect 2 'git checkout main'
expect 2 'git switch main'
expect 2 'git stash'
expect 2 'git reset --hard'
expect 2 'git commit -m x'
expect 2 'git push'
expect 2 'git fetch origin'
expect 2 'git -c user.name=x log'
expect 2 'git diff --output=x.txt'
expect 2 'git branch newbranch'
expect 2 'git tag v1'
expect 2 'git worktree add ../x'
expect 2 'echo hi > docs/x.md'
expect 2 'echo hi >> README.md'
expect 2 'echo hi 2>docs/x'
expect 2 'ls &> docs/x'
expect 2 'ls >& docs/x'
expect 2 'cat a | tee b'
expect 2 'sed -i s/a/b/ file'
expect 2 "sed 's/a/b/w out.txt' f"
expect 2 'rm -rf src'
expect 2 'rm SCR/../../x'
expect 2 'mkdir docs/new'
expect 2 'mv a b'
expect 2 'cp a b'
expect 2 'touch x'
expect 2 'python -c "open(1)"'
expect 2 'node -e 1'
expect 2 'dotnet build'
expect 2 'dotnet test'
expect 2 'bash -c "rm x"'
expect 2 'xargs rm'
expect 2 'find . -delete'
expect 2 'find . -exec rm {} ;'
expect 2 'echo $(rm x)'
expect 2 'echo `rm x`'
expect 2 $'cat > x <<EOF\nhi\nEOF'
expect 2 'curl -o docs/x https://a'
expect 2 'curl -X POST https://a'
expect 2 'curl -d a=b https://a'
expect 2 'curl -O https://a/b'
expect 2 'gh api -X PATCH repos/a/b/pulls/1'
expect 2 'gh api repos/a/b/issues -f title=x'
expect 2 'gh pr merge 37'
expect 2 'gh pr create'
expect 2 "awk '{print > \"f\"}' a"
expect 2 'ls; rm x'
expect 2 'ls && npm i'
expect 2 $'git log\nrm x'
expect 2 'X=1 ls'
expect 2 'sleep 100 &'
expect 2 '(rm x)'
expect 2 'pdftotext a.pdf out.txt'
expect 2 'echo "open'

# Ways round it a review found, each a documented option of a program the hook allows (PR #37's second review).
expect 2 "sed 'e touch /tmp/escaped' /dev/null"
expect 2 "sed 's/a/touch x/e' f"
expect 2 "sed -n '1r /etc/passwd' f"
expect 2 'sed -f script.sed f'
expect 2 'curl --libcurl docs/escaped.c https://example.com'
expect 2 "curl --json '{\"title\":\"test\"}' https://example.com"
expect 2 'curl -w "%output{docs/x}" https://example.com'
expect 2 'curl -H "X-HTTP-Method-Override: POST" https://example.com'
expect 2 'curl -sLo docs/x https://example.com'
expect 2 'curl file:///etc/passwd'
expect 2 'gh api -H "X-HTTP-Method-Override: PATCH" repos/a/b/pulls/1'
expect 2 'gh api --method=POST repos/a/b/issues'
expect 2 'pdftotext docs/a.pdf'
expect 2 'sort -o docs/x a'
expect 2 'sort --compress-program=sh a'
expect 2 'uniq a docs/x'
expect 2 'xxd a docs/x'
expect 2 'rg --pre sh x'
expect 2 "awk -f prog.awk a"
expect 2 "awk '@load \"x\"' a"
expect 2 'date -s 2020-01-01'
expect 2 'rm -i SCR/x'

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

# Their narrow, reading forms still run.
expect 0 "sed -n '/Waiting/,/Answers/p' docs/plans/x.md"
expect 0 "sed -n '100,200p;300p' f"
expect 0 "sed 's/<[^>]*>//g' f"
expect 0 "sed -e 's/a/b/gI' -e 3q f"
expect 0 'curl -sSL -m 30 -A "Mozilla/5.0" -o SCR/a.html https://example.com/a'
expect 0 'gh api repos/a/b/pulls/37 --jq .body --paginate'
expect 0 'sort -u a | uniq -c'
expect 0 'xxd a | head'
expect 0 'mkdir -p SCR/inv && curl -sL -o SCR/inv/a.pdf https://example.com/a.pdf'
expect 2 'curl -sL --create-dirs -o SCR/inv/a.pdf https://example.com/a.pdf'
expect 2 'for f in a b; do curl -sL -o SCR/inv/$f https://example.com/$f; done'
expect 2 'mkdir -p C:\Users\x\scratchpad\inv'
raw 2 '{"agent_type":"investigator","tool_name":"Bash"'
raw 2 '{"agent_type":"investigator","tool_name":"PowerShell","tool_input":{"command":"ls"}}'
raw 2 '{"agent_type":"investigator","tool_name":"Bash","tool_input":{"command":"r\u006d x"}}'

# Every other caller passes at once: the main session, another agent, and a command that only names the investigator.
raw 0 '{"tool_name":"Bash","tool_input":{"command":"rm x"}}'
raw 0 '{"agent_type":"Explore","tool_name":"Bash","tool_input":{"command":"rm x"}}'
raw 0 '{"tool_name":"Bash","tool_input":{"command":"echo \"agent_type\":\"investigator\" && rm x"}}'

echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
