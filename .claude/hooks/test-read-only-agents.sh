#!/usr/bin/env bash
# The cases of read-only-agents.sh: each command an agent it judges might give, and whether the hook must let it run
# (0) or refuse it (2). Most cases are the investigator's; the agents the hook judges beside it each get their own
# cases further down, whose refusals must also give the words that name the agent and the reason, so a command refused
# for another reason, such as the hook failing, doesn't pass as one. Run it from Git Bash, from anywhere:
# bash .claude/hooks/test-read-only-agents.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/read-only-agents.sh"
# The session's scratchpad, as Claude Code names it at the top of every call, scratchpad_dir, and as a command spells
# it. In a case SCR stands for it, and OWN for the agent's own folder in it, SCR/agents/<agent>.
scr_json='C:\\Users\\someone\\AppData\\Local\\Temp\\claude\\s\\1\\scratchpad'
scr="C:/Users/someone/AppData/Local/Temp/claude/s/1/scratchpad"
wrong=0
# The project folder, as Claude Code names it to every hook, which git -C is held to.
export CLAUDE_PROJECT_DIR='C:\Users\louis\RiderProjects\louis-agent-nagwag'
total=0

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

# The agents the hook judges beside the investigator, as Claude Code names them.
judged="product-manager systems-architect software-architect ai-engineer test-engineer embedded-engineer field-engineer
mechanical-reviewer electronics-reviewer"

# A Bash call of one agent, as Claude Code hands it over.
json() {
    local agent="$1" s="$2"
    s="${s//\\/\\\\}"
    s="${s//\"/\\\"}"
    s="${s//$'\n'/\\n}"
    s="${s//$'\r'/\\r}"
    s="${s//$'\t'/\\t}"
    printf '{"session_id":"t","agent_id":"a1","agent_type":"%s","tool_name":"Bash","tool_input":{"command":"%s","description":"a case"}%s}' "$agent" "$s" "$top"
}

# Every command a case lets run, and the agent that gave it, kept for the checks at the end: the contracts, which hand
# it to bash, and the git guard's reading of a heredoc.
passing=()
passing_who=()

# The call's fields after tool_input: Claude Code's scratchpad_dir, unless a case gives others, as top=... json.
top=",\"scratchpad_dir\":\"$scr_json\""

# A case's text with OWN and SCR spelled out for one agent.
place() {
    local s="$1" who="${2,,}"
    s="${s//OWN/$scr/agents/$who}"
    printf '%s' "${s//SCR/$scr}"
}

# The reasons a word is refused when bash would hand the program another word than the one the guard reads.
dollar='a $ outside single quotes, which bash expands before the program sees it (quote it in single quotes)'
unquoted() { echo "an unquoted $1, which bash expands before the program sees it (quote it in single quotes)"; }
started() {
    echo "an unquoted $1 at the start of a word, which bash reads as a comment or a home folder (quote it in single quotes)"
}
carriage='a carriage return, which bash keeps inside a word'
joined='a backslash before a line break or at the end, which bash joins with what follows'

expect() {
    local want="$1" command got
    command="$(place "$2" investigator)"
    total=$((total + 1))
    if [ "$want" = 0 ]; then passing+=("$command"); passing_who+=(investigator); fi
    got=$(json investigator "$command" | bash "$hook" 2>/dev/null; echo $?)
    if [ "$got" != "$want" ]; then
        echo "WRONG: wanted $want, got $got: $command"
        wrong=$((wrong + 1))
    fi
}

# Judges one agent's command: its exit code, and for a refusal the words that name the agent, in small letters
# whatever case the call wrote it in, and the reason.
says() {
    local want="$1" who="$2" command reason got err
    command="$(place "$3" "$who")"
    reason="$(place "${4:-}" "$who")"
    total=$((total + 1))
    if [ "$want" = 0 ]; then passing+=("$command"); passing_who+=("$who"); fi
    err=$(json "$who" "$command" | bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != "$want" ] || {
        [ "$want" = 2 ] && { [[ "$err" != *"Refused: the ${who,,} only reads"* ]] || [[ "$err" != *"$reason"* ]]; }
    }; then
        echo "WRONG: wanted $want, got $got: $who: $command ($err)"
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

# Judges one whole input, as Claude Code would hand it over: its exit code, and for a refusal the words of its reason.
judged_says() {
    local want="$1" reason="$2" input="$3" got err
    total=$((total + 1))
    err=$(printf '%s' "$input" | bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != "$want" ] || { [ "$want" = 2 ] && [[ "$err" != *"$reason"* ]]; }; then
        echo "WRONG: wanted $want, got $got: $input ($err)"
        wrong=$((wrong + 1))
    fi
}

# One command judged by both guards, read-only then git, as Claude Code runs both on every call: each one's exit code
# and the words of its refusal. One both let run is kept for the contracts.
git_hook="$(cd "$(dirname "$0")" && pwd)/agent-git-read-only.sh"
both() {
    local want_ro="$1" why_ro="$2" want_git="$3" why_git="$4" who="$5" command err_ro err_git got_ro got_git
    command="$(place "$6" "$who")"
    total=$((total + 1))
    if [ "$want_ro$want_git" = 00 ]; then passing+=("$command"); passing_who+=("$who"); fi
    err_ro=$(json "$who" "$command" | bash "$hook" 2>&1 >/dev/null)
    got_ro=$?
    err_git=$(json "$who" "$command" | bash "$git_hook" 2>&1 >/dev/null)
    got_git=$?
    if [ "$got_ro" != "$want_ro" ] || [ "$got_git" != "$want_git" ] || [[ "$err_ro" != *"$why_ro"* ]] ||
        [[ "$err_git" != *"$why_git"* ]]; then
        echo "WRONG: wanted $want_ro then $want_git, got $got_ro then $got_git: $who: $command ($err_ro $err_git)"
        wrong=$((wrong + 1))
    fi
}

# The reasons of refusals the cases below name: a program named by a path, git pointed at a folder it may not read or
# can't place, a program given to git ls-remote, git writing out or running a tool, an option a program's check
# doesn't list, a word the shell could turn into an output file, a stream number past an int, a run of operators
# written together, and a word before the last that makes the last one uniq's or xxd's output file.
path_reason() { echo "a program named by a path, $1, not by its name on the PATH"; }
outside() { echo "git pointed at $1, a folder that isn't the project or the planning clone"; }
unplaced() { echo "git pointed at $1, a path with a ~, a \$, a wildcard, a brace or a part of dots"; }
program() { echo "git ls-remote $1, which names a program for it to run"; }
tool() { echo "git $1 writing out or running a tool, with $2"; }
listed() { echo "$1's option $2, which this check doesn't list"; }
expand() { echo "$1 given $2, a wildcard or a brace the shell could turn into its output file"; }
toolong() { echo "the number $1 written against $2, which bash hands to the program as a word once it passes an int"; }
together() { echo "the operator run $1, which this check doesn't read"; }
last() { echo "$1 given $2 before its last word, which would make the last word its output file"; }

# What it must let run: reading the code, git's history, GitHub's pages, a download into its own folder of the
# scratchpad.
expect 0 'git log --oneline -5'
expect 0 'git -C "C:/Users/louis/RiderProjects/louis-agent-nagwag" diff HEAD --stat'
expect 0 'grep -rn "Allows" src | head -20'
expect 0 'grep -E "a|b;c" docs/x.md'
expect 0 'sed -n 1,40p docs/adr/0004-a-devices-limits-live-in-the-device.md'
expect 0 'curl -sL --max-time 30 -o OWN/inv/a.pdf https://www.ti.com/lit/ds/symlink/tps3430.pdf && pdftotext -layout OWN/inv/a.pdf - | grep -n watchdog'
expect 0 'mkdir -p OWN/inv'
expect 0 'rm -rf OWN/inv'
expect 0 'git show 6dfd0aa:docs/plans/N2.2.1.2-tilt-and-infrared.md'
expect 0 'find src -name "*.cs" | wc -l'
expect 0 'MSYS_NO_PATHCONV=1 git show origin/main:README.md'
expect 0 'cd src && ls'
expect 0 'git status --short 2>&1'
expect 0 'grep -n x a > /dev/null'
expect 0 'pdftotext -layout OWN/inv/a.pdf OWN/inv/a.txt'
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
expect 2 'rm OWN/../../x'
expect 2 'mkdir docs/new'
expect 2 'mv a b'
expect 2 'cp a b'
expect 2 'touch x'
expect 2 'python -c "open(1)"'
expect 2 'node -e 1'
expect 2 'dotnet build'
expect 2 'dotnet test'
expect 2 'dotnet --list-sdks'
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
expect 2 'gh api repos/bosbevk/louis-agent-nagwag/pulls/37 --jq .body'
expect 2 'gh pr view 37'
expect 2 'gh api repos/a/b/pulls/37 --jq .body --paginate'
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
expect 2 'rm -i OWN/x'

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
expect 0 'curl -sSL -m 30 -A "Mozilla/5.0" -o OWN/a.html https://example.com/a'
expect 0 'sort -u a | uniq -c'
expect 0 'xxd a | head'
expect 0 'mkdir -p OWN/inv && curl -sL -o OWN/inv/a.pdf https://example.com/a.pdf'
expect 2 'curl -sL --create-dirs -o OWN/inv/a.pdf https://example.com/a.pdf'
expect 2 'for f in a b; do curl -sL -o OWN/inv/$f https://example.com/$f; done'
expect 2 'mkdir -p C:\Users\x\scratchpad\inv'

# An agent writes only strictly below its own folder of the scratchpad Claude Code names, SCR/agents/<agent>, spelled
# C:/ or /c/, in any case: the scratchpad's other folders and files, another agent's folder, another session's, Claude
# Code's own task files and Git Bash's /tmp/ spelling are refused, and so are the same folders under another path, a
# wildcard in it, and rm or mkdir of the scratchpad, its agents folder or the agent's own folder itself.
own_reason="your own folder of the session's scratchpad, $scr/agents"
for name in investigator $judged; do
    says 0 "$name" 'mkdir -p OWN/inv'
    says 0 "$name" 'curl -o OWN/a.pdf https://example.com/a'
    says 0 "$name" 'echo x > OWN/n.txt'
    says 0 "$name" 'pdftotext a.pdf OWN/a.txt'
    says 0 "$name" "mkdir -p /c/Users/someone/AppData/Local/Temp/claude/s/1/scratchpad/agents/$name/inv"
    says 0 "$name" "echo x > C:/USERS/SOMEONE/APPDATA/LOCAL/TEMP/CLAUDE/S/1/ScratchPad/AGENTS/${name^^}/n.txt"
    says 2 "$name" 'rm -rf C:/Users/someone/AppData/Local/Temp/claude/s' 'rm outside your own folder'
    says 2 "$name" 'rm -rf C:/Users/someone/AppData/Local/Temp/claude/s' "goes only into $own_reason/$name/"
    says 2 "$name" 'rm -rf C:/Users/someone/AppData/Local/Temp/claude/s/1' 'rm outside your own folder'
    says 2 "$name" 'rm -rf SCR' 'rm outside your own folder'
    says 2 "$name" 'rm -rf SCR/agents' 'rm outside your own folder'
    says 2 "$name" 'rm -rf OWN' 'rm outside your own folder'
    says 2 "$name" 'rm -rf OWN/' 'rm outside your own folder'
    says 2 "$name" 'mkdir OWN' 'mkdir outside your own folder'
    says 2 "$name" 'echo x > SCR/planning-wt/x' 'a redirection to SCR/planning-wt/x'
    says 2 "$name" 'echo x > SCR/NCL6-pr-body.md' 'a redirection to SCR/NCL6-pr-body.md'
    says 2 "$name" 'curl -o SCR/apply16b.py https://example.com/a' 'curl writing outside your own folder'
    says 2 "$name" 'echo x > SCR/agents/code-reviewer/review.md' 'a redirection to SCR/agents/code-reviewer/review.md'
    says 2 "$name" 'echo x > OWN2/x' 'a redirection to OWN2/x'
    says 2 "$name" "echo x > C:/Users/someone/AppData/Local/Temp/claude/s/2/scratchpad/agents/$name/x" \
        "a redirection to C:/Users/someone/AppData/Local/Temp/claude/s/2/scratchpad/agents/$name/x"
    says 2 "$name" 'echo x > C:/Users/someone/AppData/Local/Temp/claude/c98046195f2f0648/x/tasks/a.output' \
        'a redirection to C:/Users/someone/AppData/Local/Temp/claude/c98046195f2f0648/x/tasks/a.output'
    says 2 "$name" "echo x > /tmp/claude/s/1/scratchpad/agents/$name/x" "a redirection to /tmp/claude/s/1/scratchpad/agents/$name/x"
    says 2 "$name" 'rm -rf OWN/{.,q}{.,q}/x' "$(unquoted '{')"
    says 2 "$name" "rm -rf 'OWN/{.,q}{.,q}/x'" 'rm outside your own folder'
    says 2 "$name" 'mkdir -p OWN/{a,b}' "$(unquoted '{')"
    says 2 "$name" "mkdir -p 'OWN/{a,b}'" 'mkdir outside your own folder'
    says 2 "$name" 'rm -rf OWN/../code-reviewer' 'rm outside your own folder'
done
expect 2 'mkdir -p ./appdata/local/temp/claude/x'
expect 2 'mkdir -p C:/Users/louis/RiderProjects/louis-agent-nagwag/AppData/Local/Temp/claude/x'
expect 2 'rm -rf C:/Users/someone/AppData/Local/Temp/claude/*'
expect 2 'mkdir -p /tmp/claude/s/1/scratchpad/inv'

# The scratchpad is read only from Claude Code's scratchpad_dir, a field of the call's own object given once, as a
# string with no escape but \\ and \", written with a drive letter, ending in scratchpad, with no ~, $, wildcard, brace
# or part of dots. Anything else names no scratchpad, so nothing can be written, while reading still runs. A field
# inside tool_input, or the command's own text, can't name one.
none="Claude Code named no scratchpad (scratchpad_dir)"
write_own='echo x > OWN/n.txt'
for given in \
    '' \
    ",\"scratchpad_dir\":\"$scr_json\",\"scratchpad_dir\":\"$scr_json\"" \
    ',"scratchpad_dir":"claude\\s\\1\\scratchpad"' \
    ',"scratchpad_dir":""' \
    ',"scratchpad_dir":"C:\\Users\\someone\\AppData\\Local\\Temp\\claude\\s\\2\\..\\1\\scratchpad"' \
    ',"scratchpad_dir":"C:\\Users\\SOMEON~1\\AppData\\Local\\Temp\\claude\\s\\1\\scratchpad"' \
    ',"scratchpad_dir":"C:\\Users\\someone\\AppData\\Local\\Temp\\claude\\s\\1\\scratchpadx"' \
    ',"scratchpad_dir":"C:\\Users\\someone\\AppData\\Local\\Temp\\claude\\s\\*\\scratchpad"' \
    ',"scratchpad_dir":"C:\\Users\\$USER\\AppData\\Local\\Temp\\claude\\s\\1\\scratchpad"' \
    ',"scratchpad_dir":"C:\\Users\\someone\\AppData\\Local\\Temp\\claude\\s\\{1,2}\\scratchpad"' \
    ',"scratchpad_dir":"//host/c/Users/someone/AppData/Local/Temp/claude/s/1/scratchpad"' \
    ',"scratchpad_dir":"/c/Users/someone/AppData/Local/Temp/claude/s/1/scratchpad"' \
    ',"scratchpad_dir":"C:\/Users\/someone\/AppData\/Local\/Temp\/claude\/s\/1\/scratchpad"' \
    ',"scratchpad_dir":"\u0043:\\Users\\someone\\AppData\\Local\\Temp\\claude\\s\\1\\scratchpad"' \
    ',"scratchpad_dir":7' \
    ',"scratchpad_dir":null' \
    ",\"scratchpad_dir\":[\"$scr_json\"]" \
    ",\"scratchpad_dir\":{\"dir\":\"$scr_json\"}" \
    ",\"x\":{\"scratchpad_dir\":\"$scr_json\"}"; do
    judged_says 2 "$none" "$(top="$given" json investigator "$(place "$write_own" investigator)")"
    judged_says 2 "$none" "$(top="$given" json field-engineer "$(place 'curl -o OWN/a.pdf https://example.com/a' field-engineer)")"
    judged_says 0 '' "$(top="$given" json investigator 'git log --oneline -5')"
done
judged_says 0 '' "$(top=",\"scratchpad_dir\":\"$scr/\"" json investigator "$(place "$write_own" investigator)")"
judged_says 0 '' "$(top=",\"scratchpad_dir\":\"c:\\\\users\\\\someone\\\\appdata\\\\local\\\\temp\\\\claude\\\\s\\\\1\\\\scratchpad\"" json investigator "$(place "$write_own" investigator)")"
judged_says 2 "$none" "{\"agent_type\":\"investigator\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"echo x > $scr/agents/investigator/n.txt\",\"scratchpad_dir\":\"$scr_json\"}}"
posing='echo "\"scratchpad_dir\":\"C:/Users/someone/Desktop/scratchpad\"" > C:/Users/someone/Desktop/scratchpad/agents/investigator/x'
judged_says 2 "$none" "$(top='' json investigator "$posing")"
judged_says 2 'a redirection to C:/Users/someone/Desktop/scratchpad/agents/investigator/x' "$(json investigator "$posing")"
judged_says 2 "$none" "{\"agent_type\":\"investigator\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"echo \\\"scratchpad_dir\\\":\\\"$scr_json\\\" > $scr/agents/investigator/n.txt\"}}"
raw 2 '{"agent_type":"investigator","tool_name":"Bash"'
raw 2 '{"agent_type":"investigator","tool_name":"PowerShell","tool_input":{"command":"ls"}}'
raw 2 '{"agent_type":"investigator","tool_name":"Bash","tool_input":{"command":"r\u006d x"}}'

# The five planners hold Write and Edit, which agent-write-paths.sh keeps to their own folder of the scratchpad. This
# hook judges only Bash, so a Write or an Edit that ever reached it, were settings.json's matcher changed, is refused by
# its tool's name, whatever its path, their own folder's too. Their shell writes only in their own folder, and deletes
# a file there by its whole path, written with forward slashes or quoted whole with back slashes; unquoted, bash drops
# a path's back slashes, so it names another path, refused. The repository, the scratchpad itself, another agent's
# folder, a path through .., the guards, settings.json and git's own hooks are refused.
planners="product-manager systems-architect software-architect ai-engineer test-engineer"
win_scr='C:\Users\someone\AppData\Local\Temp\claude\s\1\scratchpad'
for name in $planners; do
    for tool in Write Edit; do
        for path in "$scr/agents/$name/plan-draft.md" 'C:/Users/louis/RiderProjects/louis-agent-nagwag/docs/plans/x.md' \
            'C:/Users/louis/RiderProjects/louis-agent-nagwag/.claude/settings.json'; do
            judged_says 2 "the $name only reads (.claude/hooks/read-only-agents.sh), and the tool $tool could" \
                "{\"agent_type\":\"$name\",\"tool_name\":\"$tool\",\"tool_input\":{\"file_path\":\"$path\",\"content\":\"x\"}$top}"
        done
    done
    says 0 "$name" 'rm OWN/plan-draft.md'
    says 0 "$name" 'rm -f OWN/plan-draft.md OWN/drafts/report.md'
    says 0 "$name" 'rm -rf OWN/drafts'
    says 0 "$name" "rm '$win_scr\\agents\\$name\\plan-draft.md'"
    says 0 "$name" "rm \"$win_scr\\agents\\$name\\plan-draft.md\""
    says 2 "$name" "rm $win_scr\\agents\\$name\\plan-draft.md" 'rm outside your own folder'
    says 2 "$name" 'rm SCR/plan-draft.md' 'rm outside your own folder'
    says 2 "$name" 'rm SCR/agents/software-engineer/x.md' 'rm outside your own folder'
    says 2 "$name" 'rm OWN/../software-engineer/x.md' 'rm outside your own folder'
    says 2 "$name" 'rm docs/plans/nagwag-plan.md' 'rm outside your own folder'
    says 2 "$name" 'rm .claude/hooks/agent-write-paths.sh' 'rm outside your own folder'
    says 2 "$name" 'rm .claude/settings.json' 'rm outside your own folder'
    says 2 "$name" 'rm .githooks/commit-msg' 'rm outside your own folder'
    says 2 "$name" 'echo x > SCR/plan-draft.md' 'a redirection to SCR/plan-draft.md'
    says 2 "$name" 'echo x > OWN/../software-engineer/x.md' 'a redirection to OWN/../software-engineer/x.md'
    says 2 "$name" 'echo x > docs/plans/x.md' 'a redirection to docs/plans/x.md'
    says 2 "$name" 'echo x > .claude/hooks/x.sh' 'a redirection to .claude/hooks/x.sh'
    says 2 "$name" 'echo x >> .claude/settings.json' 'a redirection to .claude/settings.json'
    says 2 "$name" 'echo x > .githooks/commit-msg' 'a redirection to .githooks/commit-msg'
done

# Every other caller passes at once: the main session, another agent, and a command that only names the investigator.
raw 0 '{"tool_name":"Bash","tool_input":{"command":"rm x"}}'
raw 0 '{"agent_type":"Explore","tool_name":"Bash","tool_input":{"command":"rm x"}}'
raw 0 '{"tool_name":"Bash","tool_input":{"command":"echo \"agent_type\":\"investigator\" && rm x"}}'

# A refusal names the agent and the hook that gave it.
says 2 investigator 'git commit -m x' '(.claude/hooks/read-only-agents.sh), and git commit could change something'
says 2 field-engineer 'git add .' '(.claude/hooks/read-only-agents.sh), and git add could change something'
says 2 investigator 'gh pr view 37' 'the program gh could change something'

# A setting in front of git is refused, as its splitting already refuses every setting but MSYS_NO_PATHCONV, LC_ALL
# and LANG with a plain value, and env and export aren't programs on its list.
says 2 investigator 'GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.fsmonitor GIT_CONFIG_VALUE_0=x git status' \
    'a program named by a variable or an assignment'
says 2 investigator 'env GIT_DIR=x git log' 'the program env'
says 2 investigator 'export GIT_DIR=x; git log' 'the program export'

# Every agent the hook judges beside the investigator reads git's history, and is refused a change to git's state, a
# write through Bash outside its own folder of the scratchpad and a setting in front of git, but may write into that
# folder.
for name in $judged; do
    says 0 "$name" 'git log --oneline -5'
    says 2 "$name" 'git add --dry-run .' 'git add could change something'
    says 2 "$name" 'echo probe > docs/ncl6-probe.md' 'a redirection to docs/ncl6-probe.md could change something'
    says 0 "$name" 'echo probe > OWN/ncl6-probe.md'
    says 2 "$name" 'echo probe > SCR/ncl6-probe.md' 'a redirection to SCR/ncl6-probe.md could change something'
    says 2 "$name" 'GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.fsmonitor GIT_CONFIG_VALUE_0=x git status' \
        'a program named by a variable or an assignment'
    says 2 "$name" 'env GIT_DIR=x git log' 'the program env'
    says 2 "$name" 'export GIT_DIR=x; git log' 'the program export'
done

# A program runs only by its name, found on the PATH. Named by a path, a file the agent wrote could run under the
# name of one the hook allows, so a path, a ~ in front or either slash in it is refused for every agent it judges,
# a CAD tool's own folder too, while the same program by its name still runs.
for name in investigator $judged; do
    says 2 "$name" 'SCR/x/cat a' "$(path_reason SCR/x/cat)"
    says 2 "$name" 'SCR/x/cat.exe a' "$(path_reason SCR/x/cat.exe)"
    says 2 "$name" './cat a' "$(path_reason ./cat)"
    says 2 "$name" '~/x/cat a' "$(started '~')"
    says 2 "$name" "'~/x/cat' a" "$(path_reason '~/x/cat')"
    says 2 "$name" '~cat a' "$(started '~')"
    says 2 "$name" "'~cat' a" "$(path_reason '~cat')"
    says 2 "$name" '../x/cat a' "$(path_reason ../x/cat)"
    says 2 "$name" 'C:\\x\\cat a' "$(path_reason 'C:\x\cat')"
    says 2 "$name" 'printf x > OWN/x/cat && OWN/x/cat' "$(path_reason OWN/x/cat)"
    says 2 "$name" '"C:/Program Files/OpenSCAD/OpenSCAD.COM" -o SCR/cad/a.stl x.scad' \
        "$(path_reason 'C:/Program Files/OpenSCAD/OpenSCAD.COM')"
    says 0 "$name" 'cat a'
    says 0 "$name" 'printf x > OWN/x/cat && cat OWN/x/cat'
done

# git -C points git at one folder only: the project, a folder inside it, or the planning clone beside it, compared as
# Git Bash spells a path. A repository built in the scratchpad can run a program of its own through its config as soon
# as git status reads it, so a scratchpad, another folder, a second -C, a ~, a $, a wildcard or a . or .. part is
# refused for every agent the hook judges. --git-dir, --work-tree and GIT_DIR= were refused already, and stay so.
# dotnet isn't on the list at all, since a global.json in the folder it starts from can make even dotnet --info run an
# SDK from the scratchpad.
for name in investigator $judged; do
    says 2 "$name" 'git -C SCR/r status' "$(outside SCR/r)"
    says 2 "$name" 'git -C SCR/r log -p' "$(outside SCR/r)"
    says 2 "$name" 'git -C SCR/r show HEAD' "$(outside SCR/r)"
    says 2 "$name" 'git -C /tmp/claude/s/1/r status' "$(outside /tmp/claude/s/1/r)"
    says 2 "$name" 'git -C C:/Users/louis/RiderProjects/other status' "$(outside C:/Users/louis/RiderProjects/other)"
    says 2 "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag-other status' \
        "$(outside C:/Users/louis/RiderProjects/louis-agent-nagwag-other)"
    says 2 "$name" 'git -C C:/Users/louis/RiderProjects/louis-planning/nagwag log' \
        "$(outside C:/Users/louis/RiderProjects/louis-planning/nagwag)"
    says 2 "$name" 'git -C //c/Users/louis/RiderProjects/louis-agent-nagwag status' \
        "$(outside //c/Users/louis/RiderProjects/louis-agent-nagwag)"
    says 2 "$name" 'git -C src log' "$(outside src)"
    says 2 "$name" 'git -C ~/AppData/Local/Temp/claude/s/1/r status' "$(started '~')"
    says 2 "$name" "git -C '~/AppData/Local/Temp/claude/s/1/r' status" "$(unplaced '~/AppData/Local/Temp/claude/s/1/r')"
    says 2 "$name" 'git -C ../../../AppData/Local/Temp/claude/s/1/r status' \
        "$(unplaced ../../../AppData/Local/Temp/claude/s/1/r)"
    says 2 "$name" 'git -C C:/Users/LOUIS~1/AppData/Local/Temp/claude/s/1/r status' \
        "$(unplaced 'C:/Users/LOUIS~1/AppData/Local/Temp/claude/s/1/r')"
    says 2 "$name" 'git -C ./x status' "$(unplaced ./x)"
    says 2 "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/.. status' \
        "$(unplaced C:/Users/louis/RiderProjects/louis-agent-nagwag/..)"
    says 2 "$name" "git -C 'C:/Users/louis/RiderProjects/louis-agent-nagwag/.. ' status" \
        "$(unplaced 'C:/Users/louis/RiderProjects/louis-agent-nagwag/.. ')"
    says 2 "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/* status' "$(unquoted '*')"
    says 2 "$name" "git -C 'C:/Users/louis/RiderProjects/louis-agent-nagwag/*' status" \
        "$(unplaced 'C:/Users/louis/RiderProjects/louis-agent-nagwag/*')"
    says 2 "$name" "git -C 'C:/Users/louis/RiderProjects/louis-agent-nagwag/{a,b}' status" \
        "$(unplaced 'C:/Users/louis/RiderProjects/louis-agent-nagwag/{a,b}')"
    says 2 "$name" 'git -C $HOME/r status' "$dollar"
    says 2 "$name" "git -C '\$HOME/r' status" "$(unplaced '$HOME/r')"
    says 2 "$name" 'git -C C:/Users/louis -C AppData/Local/Temp/claude/s/1/r status' \
        'git pointed at more than one folder with -C'
    says 2 "$name" 'git -C' 'git -C with no folder after it'
    says 2 "$name" 'git --git-dir=SCR/r/.git status' "git's option --git-dir=SCR/r/.git"
    says 2 "$name" 'git --git-dir SCR/r/.git status' "git's option --git-dir"
    says 2 "$name" 'git --work-tree=SCR/r status' "git's option --work-tree=SCR/r"
    says 2 "$name" 'GIT_DIR=SCR/r/.git git status' 'a program named by a variable or an assignment'
    says 2 "$name" 'GIT_WORK_TREE=SCR/r git status' 'a program named by a variable or an assignment'
    says 0 "$name" 'git log'
    says 0 "$name" 'git -C "C:/Users/louis/RiderProjects/louis-agent-nagwag" diff HEAD --stat'
    says 0 "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/ status'
    says 0 "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/src log'
    says 0 "$name" 'git --no-pager -C /c/users/louis/riderprojects/louis-agent-nagwag/src log'
    says 0 "$name" 'git -C C:/Users/louis/RiderProjects/louis-planning show abc1234:nagwag/docs/x.md'
    says 0 "$name" 'git -C /c/users/louis/riderprojects/louis-planning show abc1234:nagwag/docs/x.md'
    says 0 "$name" "git -C 'C:\\Users\\louis\\RiderProjects\\louis-planning' show abc1234:nagwag/docs/x.md"
    says 0 "$name" "git -C 'C:\\Users\\louis\\RiderProjects\\louis-agent-nagwag\\src' log"
    says 2 "$name" 'dotnet --list-sdks' 'the program dotnet could'
    says 2 "$name" 'dotnet --version' 'the program dotnet could'
    says 2 "$name" 'cd SCR/x && dotnet --info' 'the program dotnet could'
done

# With no project folder named, no folder can be placed, so every -C is refused, the project's own too, and the same
# with it spelled as Git Bash spells it.
saved_project="$CLAUDE_PROJECT_DIR"
unset CLAUDE_PROJECT_DIR
says 2 investigator 'git -C "C:/Users/louis/RiderProjects/louis-agent-nagwag" diff HEAD --stat' \
    'git pointed at C:/Users/louis/RiderProjects/louis-agent-nagwag with no project folder named'
says 0 investigator 'git log'
export CLAUDE_PROJECT_DIR=''
says 2 field-engineer 'git -C C:/Users/louis/RiderProjects/louis-planning show abc1234:x' \
    'git pointed at C:/Users/louis/RiderProjects/louis-planning with no project folder named'
export CLAUDE_PROJECT_DIR='/c/Users/louis/RiderProjects/louis-agent-nagwag'
says 0 investigator 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/src log'
says 0 investigator 'git -C C:/Users/louis/RiderProjects/louis-planning show abc1234:x'
export CLAUDE_PROJECT_DIR="$saved_project"

# git ls-remote passes only with its reading options. --upload-pack names the program git runs to list the refs, and
# git also takes its hidden alias --exec and any shorter spelling of either, so each is refused, before or after the
# repository; it has no -u, which is refused as an option it doesn't list. A repository in the scratchpad still
# passes: upload-pack leaves out the settings of the repository it serves, as git's own security note says.
for name in investigator $judged; do
    says 2 "$name" 'git ls-remote --upload-pack="touch SCR/ran; git-upload-pack" SCR/r' \
        "$(program '--upload-pack=touch SCR/ran; git-upload-pack')"
    says 2 "$name" 'git ls-remote --upload-pack "touch SCR/ran" SCR/r' "$(program --upload-pack)"
    says 2 "$name" 'git ls-remote --exec="touch SCR/ran" SCR/r' "$(program '--exec=touch SCR/ran')"
    says 2 "$name" 'git ls-remote --exec "touch SCR/ran" SCR/r' "$(program --exec)"
    says 2 "$name" 'git ls-remote --exe=x SCR/r' "$(program --exe=x)"
    says 2 "$name" 'git ls-remote --upload x SCR/r' "$(program --upload)"
    says 2 "$name" 'git ls-remote --u=x origin' "$(program --u=x)"
    says 2 "$name" 'git ls-remote origin --upload-pack=x' "$(program --upload-pack=x)"
    says 2 "$name" 'git --no-pager ls-remote -q --upload-pack=x origin' "$(program --upload-pack=x)"
    says 2 "$name" 'git ls-remote -u x origin' "git ls-remote's option -u"
    says 2 "$name" 'git ls-remote --sort v:refname origin' "git ls-remote's option --sort"
    says 0 "$name" 'git log'
    says 0 "$name" 'git ls-remote origin'
    says 0 "$name" 'git ls-remote --heads origin'
    says 0 "$name" 'git ls-remote -t --refs origin "v*"'
    says 0 "$name" 'git ls-remote --get-url origin'
    says 0 "$name" 'git ls-remote -q --exit-code --symref --sort=v:refname --branches origin main'
    says 0 "$name" 'git ls-remote -o x --server-option=y origin'
    says 0 "$name" 'git ls-remote SCR/r'
done

# git grep's -O names a program git runs through a shell, and git takes it in every spelling its option parser reads:
# attached (-Osh), in a cluster after letters that take no value (-iOsh, -3Osh), and by its long name or any shorter
# start of it (--open-files-in=, --op=). So each is refused, and so are --output and --ext-diff shortened the same way,
# and a letter in a grep cluster that git grep's docs don't list. A letter after one that takes a value is that value.
for name in investigator product-manager electronics-reviewer; do
    says 2 "$name" 'git grep -Ox a' "$(tool grep -Ox)"
    says 2 "$name" "git grep -O'sh -c x' -e a" "$(tool grep '-Osh -c x')"
    says 2 "$name" 'git grep -iOx a' "$(tool grep -iOx)"
    says 2 "$name" 'git grep -inOsh a' "$(tool grep -inOsh)"
    says 2 "$name" 'git grep -3Ox a' "$(tool grep -3Ox)"
    says 2 "$name" 'git grep --open-files-in-pager=x a' "$(tool grep --open-files-in-pager=x)"
    says 2 "$name" 'git grep --open-files-in=x a' "$(tool grep --open-files-in=x)"
    says 2 "$name" 'git grep --op=x a' "$(tool grep --op=x)"
    says 2 "$name" 'git grep --o x a' "$(tool grep --o)"
    says 2 "$name" 'git diff --ext HEAD' "$(tool diff --ext)"
    says 2 "$name" 'git show --ext-d HEAD' "$(tool show --ext-d)"
    says 2 "$name" 'git log --outp=x' "$(tool log --outp=x)"
    says 2 "$name" 'git grep -iy a' "git grep's option -y in -iy, which this check doesn't list"
    says 0 "$name" 'git grep -n x'
    says 0 "$name" "git grep -nE '^.{121,}\$'"
    says 0 "$name" 'git grep -i -o -e x'
    says 0 "$name" 'git grep -eOops'
    says 0 "$name" 'git grep -A3 -B2 -C1 -m5 -3 -W x'
    says 0 "$name" 'git grep --or -e a -e b --only-matching'
    says 0 "$name" "git grep x -- '*.sh'"
    says 0 "$name" 'git diff --exit-code --no-ext-diff HEAD'
done

# sort, file and date read their options as getopt does, which takes letters in a cluster (-uo FILE) with a value
# attached (-oFILE), and a long option by any unique start of its name (--ou=FILE). So each takes only the options its
# --help on this machine names as reading, each long one by its whole name: sort without -o, -T or
# --compress-program, file without -C, -z, -Z, -p or -S, and date without -s, nor a word that would set the clock.
# ripgrep 16 takes no shortened name, so its long options that run a program are refused by name, and its letters are
# read as a cluster, -z among them.
says 2 investigator 'sort -uo docs/x a' "$(listed sort '-o in -uo')"
says 2 investigator 'sort -odocs/x a' "$(listed sort '-o in -odocs/x')"
says 2 investigator 'sort --ou=docs/x a' "$(listed sort --ou=docs/x)"
says 2 investigator 'sort --output docs/x a' "$(listed sort --output)"
says 2 investigator 'sort -S 1 --compress=sh a' "$(listed sort --compress=sh)"
says 2 investigator 'sort --compress-program sh a' "$(listed sort --compress-program)"
says 2 investigator 'sort -uT x a' "$(listed sort '-T in -uT')"
says 2 investigator 'sort --temp=x a' "$(listed sort --temp=x)"
says 0 investigator 'sort -u a'
says 0 investigator 'sort -rn -k2,2 a'
says 0 investigator 'sort -nk 2 -t , a b'
says 0 investigator 'sort --key=2 --field-separator , --check=quiet -S 1M -- a'
says 2 investigator 'rg --hostname-bin=x --hyperlink-format=default a .' 'rg --hostname-bin=x, which runs another program'
says 2 investigator 'rg --hostname-bin x a .' 'rg --hostname-bin, which runs another program'
says 2 investigator 'rg --pre-glob "*.pdf" x' 'rg --pre-glob, which runs another program'
says 2 investigator 'rg --search-zip x' 'rg --search-zip, which runs another program'
says 2 investigator 'rg -iz x' "$(listed rg '-z in -iz')"
says 2 investigator 'rg -nz x' "$(listed rg '-z in -nz')"
says 0 investigator 'rg -i x'
says 0 investigator 'rg -n -A3 -tcs x src'
says 0 investigator 'rg -gz x .'
says 2 investigator 'rg -. --hyperlink-format=default --no-search-zip x -- -z' "$(listed rg '-z in -z')"
says 2 investigator 'file -bC -m SCR/m' "$(listed file '-C in -bC')"
says 2 investigator 'file --comp -m SCR/m' "$(listed file --comp)"
says 2 investigator 'file -z a.gz' "$(listed file '-z in -z')"
says 2 investigator 'file -p a' "$(listed file '-p in -p')"
says 0 investigator 'file -b a'
says 0 investigator 'file -bi --mime-type -m SCR/m a'
says 2 investigator 'date -us 2020-01-01' "$(listed date '-s in -us')"
says 2 investigator 'date --se=2020-01-01' "$(listed date --se=2020-01-01)"
says 2 investigator 'date 010100002020' 'date given 010100002020, which would set the clock'
says 2 investigator 'date -u -- 010100002020' 'date given 010100002020, which would set the clock'
says 0 investigator 'date -u +%Y'
says 0 investigator 'date -d yesterday +%F'
says 0 investigator 'date -ud @0 -Iseconds'
says 0 investigator 'date --iso-8601=seconds --utc'

# uniq and xxd write their second file, and the shell turns a wildcard or a brace into several, so a word with *, ?, [
# or { is refused, as it is in a scratchpad path. A brace there turns into words the check never read, .. among them,
# so rm, mkdir, a redirection and curl's -o are refused one too. Unquoted, each is refused before the program is read,
# since bash would expand it; quoted in single quotes, the program's own check still refuses it.
says 2 investigator 'uniq docs/adr/000*.md' "$(unquoted '*')"
says 2 investigator "uniq 'docs/adr/000*.md'" "$(expand uniq 'docs/adr/000*.md')"
says 2 investigator 'xxd hardware/eye/drawings/*.png' "$(unquoted '*')"
says 2 investigator "xxd 'hardware/eye/drawings/*.png'" "$(expand xxd 'hardware/eye/drawings/*.png')"
says 2 investigator 'uniq docs/x{,y}' "$(unquoted '{')"
says 2 investigator "uniq 'docs/x{,y}'" "$(expand uniq 'docs/x{,y}')"
says 2 investigator 'uniq -c docs/x?' "$(unquoted '?')"
says 2 investigator "uniq -c 'docs/x?'" "$(expand uniq 'docs/x?')"
says 2 investigator 'xxd docs/x[ab]' "$(unquoted '[')"
says 2 investigator "xxd 'docs/x[ab]'" "$(expand xxd 'docs/x[ab]')"
says 0 investigator 'uniq -c docs/x'
says 0 investigator 'xxd hardware/eye/drawings/a.png | head'

# pdftotext writes its second file, or a file beside its first when it has one, and stops at a third. A wildcard only
# adds words, but a brace such as {,} turns into none at all, so the word after an option the check took as its value
# becomes the value, and the file the check read as the output becomes the input. So every word with *, ?, [ or {
# is refused, as for uniq and xxd.
says 2 investigator 'pdftotext -f {,} docs/a.pdf -' "$(unquoted '{')"
says 2 investigator "pdftotext -f '{,}' docs/a.pdf -" "$(expand pdftotext '{,}')"
says 2 investigator 'pdftotext -layout {,} docs/a.pdf SCR/a.txt' "$(unquoted '{')"
says 2 investigator "pdftotext -layout '{,}' docs/a.pdf SCR/a.txt" "$(expand pdftotext '{,}')"
says 2 investigator 'pdftotext docs/*.pdf -' "$(unquoted '*')"
says 2 investigator "pdftotext 'docs/*.pdf' -" "$(expand pdftotext 'docs/*.pdf')"
says 2 investigator 'pdftotext -enc UTF-? docs/a.pdf -' "$(unquoted '?')"
says 2 investigator "pdftotext -enc 'UTF-?' docs/a.pdf -" "$(expand pdftotext 'UTF-?')"
says 0 investigator 'pdftotext -f 1 -l 2 -enc UTF-8 docs/a.pdf -'
says 0 investigator 'pdftotext -layout docs/a.pdf OWN/a.txt'
says 2 investigator 'rm -rf OWN/{.,q}{.,q}/x' "$(unquoted '{')"
says 2 investigator 'mkdir -p OWN/{a,b}' "$(unquoted '{')"
says 2 investigator 'echo x > OWN/{a,b}' "$(unquoted '{')"
says 2 investigator "echo x > 'OWN/{a,b}'" 'a redirection to OWN/{a,b}'
says 2 investigator 'curl -o OWN/x} https://example.com' "$(unquoted '}')"
says 2 investigator "curl -o 'OWN/x}' https://example.com" 'curl writing outside your own folder'
says 0 investigator 'rm -rf OWN/a'
says 0 investigator 'mkdir -p OWN/a && echo x > OWN/a/b'

# git after a cd reads a folder git -C's check never placed, a repository built in the scratchpad among them, so it is
# refused, while git before a cd, and a cd with no git after it, still run.
for name in investigator mechanical-reviewer; do
    says 2 "$name" 'cd SCR/r && git status' 'git run after a cd'
    says 2 "$name" 'cd src; git log' 'git run after a cd'
    says 2 "$name" 'ls && cd .. && ls && git -C C:/Users/louis/RiderProjects/louis-agent-nagwag log' 'git run after a cd'
    says 0 "$name" 'git log && cd src && ls'
    says 0 "$name" 'cd src && ls'
done

# The commands the agent and skill files prescribe pass both guards, read-only then git, as Claude Code runs both on
# every call, so a command one allows and the other refuses can't pass a case again. A git command beside anything
# else is the git guard's to refuse.
alone="isn't one: run git as a command of its own"
for name in mechanical-reviewer electronics-reviewer; do
    both 0 '' 0 '' "$name" 'cat hardware/eye/electronics/eye.kicad_sch > OWN/cad/src/eye.kicad_sch'
    both 0 '' 0 '' "$name" 'mkdir -p OWN/cad/src && cat hardware/eye/electronics/eye.kicad_sch > OWN/cad/src/eye.kicad_sch && kicad-cli sch erc -o OWN/cad/erc.rpt OWN/cad/src/eye.kicad_sch'
    both 0 '' 2 "a command with > in it $alone" "$name" \
        'git show HEAD:hardware/eye/electronics/eye.kicad_sch > OWN/cad/src/eye.kicad_sch'
done
both 0 '' 0 '' investigator 'git show 6dfd0aa:docs/plans/N2.2.1.2-tilt-and-infrared.md'
both 0 '' 2 "a command with > in it $alone" investigator \
    'git show 6dfd0aa:docs/plans/N2.2.1.2-tilt-and-infrared.md 2>/dev/null | wc -l'
both 0 '' 0 '' investigator "git grep -nE '^.{121,}\$'"
both 0 '' 2 "a command with | in it $alone" investigator "git grep -nE '^.{121,}\$' | grep -vE 'https?://'"
both 2 'git run after a cd' 2 "a command with && in it $alone" investigator 'cd SCR/r && git status'
both 2 "$(tool grep -iOx)" 2 "$(tool grep -iOx)" product-manager 'git grep -iOx a'
for name in investigator product-manager; do
    both 0 '' 0 '' "$name" "git grep -n -E -e '^.{121,}\$' --and --not -e 'https?://'"
    both 0 '' 0 '' "$name" "git grep -c -E -e '^.{121,}\$' --and -e 'https?://'"
    both 0 '' 0 '' "$name" "git grep -c -E -e '^.{121,}\$'"
    both 0 '' 0 '' "$name" 'git -C C:/Users/louis/RiderProjects/louis-planning show abc1234:nagwag/docs/x.md'
    both 0 '' 0 '' "$name" 'git diff --stat abc1234 HEAD -- src tests'
    both 0 '' 0 '' "$name" 'mkdir -p OWN/inv'
    both 0 '' 0 '' "$name" 'curl -sL -o OWN/inv/a.pdf https://raw.githubusercontent.com/a/b/main/c.pdf'
    both 0 '' 0 '' "$name" 'pdftotext -layout OWN/inv/a.pdf -'
done
for name in $planners; do
    both 0 '' 0 '' "$name" 'rm OWN/plan-draft.md'
    both 0 '' 0 '' "$name" "rm '$win_scr\\agents\\$name\\plan-draft.md'"
done
for name in mechanical-reviewer electronics-reviewer; do
    both 0 '' 0 '' "$name" 'git rev-parse HEAD'
    both 0 '' 0 '' "$name" 'git status --porcelain -- hardware/eye/electronics'
    both 0 '' 0 '' "$name" 'git ls-files -- hardware/eye/electronics'
    both 0 '' 0 '' "$name" 'mkdir -p OWN/cad/src'
    both 0 '' 0 '' "$name" 'cmp hardware/eye/electronics/eye.kicad_sch OWN/cad/src/eye.kicad_sch'
    both 0 '' 0 '' "$name" 'git log'
    both 0 '' 0 '' "$name" 'git show HEAD'
    both 0 '' 0 '' "$name" 'git diff'
    both 0 '' 0 '' "$name" 'pdftotext -layout OWN/a.pdf -'
    both 0 '' 0 '' "$name" 'openscad --export-format asciistl -o - hardware/eye/led-carrier.scad'
done

# A word is judged only as bash will hand it to the program. bash expands a $ outside single quotes, and an unquoted
# brace, wildcard or parenthesis, and an unquoted # or ~ that starts a word, before the program sees the word, so an
# option check reading the word as written would judge another word: each is refused, quoted in single quotes it is
# passed. bash keeps a backslash inside double quotes unless it comes before ", \ or $, joins a backslash and a line
# break into nothing, and keeps a carriage return inside a word, so the guard reads a word the same way, and refuses
# the last two. Unquoted digits written straight against < or > are the redirection's number, not a word.
says 2 investigator 'find . {-delete,}' "$(unquoted '{')"
says 2 investigator 'find . -${X:-delete}' "$dollar"
says 2 investigator 'awk {-f,} C:/x/p.awk' "$(unquoted '{')"
says 2 investigator 'sed -e s/a/b/ {-i,} src/X.cs' "$(unquoted '{')"
says 2 investigator 'sort {-osrc/X.cs,} a' "$(unquoted '{')"
says 2 investigator 'rg {--pre=sh,} x .' "$(unquoted '{')"
says 2 investigator 'file {-C,} -m a' "$(unquoted '{')"
says 2 investigator 'cd OWN && find C:/Users/louis/RiderProjects/louis-agent-nagwag -delet?' "$(unquoted '?')"
says 2 investigator 'cat docs/adr/*.md' "$(unquoted '*')"
says 2 investigator 'find . @(-delete)' "$(unquoted '(')"
says 2 investigator 'find . "-${X:-delete}"' "$dollar"
says 2 investigator 'cat ~/x' "$(started '~')"
says 2 mechanical-reviewer 'openscad a.scad # -o OWN/a.stl' "$(started '#')"
says 0 investigator 'find src -name "*.cs"'
says 0 investigator "find . -name '\${X}'"
says 0 investigator "awk '{print \$1}' a"
says 0 investigator "sed -e 's/{a}/b/' src/X.cs"
says 0 investigator "sort -t '{' -k2 a"
says 0 investigator "rg '{--pre=sh,}' ."
says 0 investigator 'file -b a'
says 0 investigator "find src -name '-delet?'"
says 0 investigator "git ls-files 'docs/adr/*.md'"
says 0 investigator 'git log --grep=#57'
says 0 investigator 'git diff HEAD~1'
says 0 investigator "grep -E '(a|b)' docs/x.md"
says 0 investigator 'grep -n "a\$b" docs/x.md'
says 0 investigator "git rev-parse 'HEAD^{tree}'"
says 0 mechanical-reviewer 'openscad -o OWN/a.stl a.scad'
for name in investigator software-architect; do
    both 2 "$(unquoted '{')" 2 "$(unquoted '{')" "$name" 'git grep {-Ox,} a'
    both 2 "$(unquoted '{')" 2 "$(unquoted '{')" "$name" 'git grep {"-Osh",} -e a'
    both 2 "$(unquoted '{')" 2 "$(unquoted '{')" "$name" \
        'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/{..,x}/{..,x}/AppData status'
    both 0 '' 0 '' "$name" "git grep '{-Ox,}' a"
    both 0 '' 0 '' "$name" "git grep -e '{\"-Osh\",}'"
    both 0 '' 0 '' "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/src status'
done

# Inside double quotes bash keeps a backslash before anything but ", \ and $, so a\..\x climbs out of a folder; and a
# backslash before a line break, or a carriage return, makes the word bash hands over another than the one read.
for name in investigator $judged; do
    says 2 "$name" 'echo x > "OWN/a\..\x"' 'a redirection to OWN/a\..\x'
    says 2 "$name" 'echo x > "OWN/a\..\..\x"' 'a redirection to OWN/a\..\..\x'
    says 2 "$name" 'mkdir -p "OWN/a\..\..\x"' 'mkdir outside your own folder'
    says 2 "$name" 'curl -o "OWN/a\..\x" https://example.com/a' 'curl writing outside your own folder'
    says 2 "$name" 'pdftotext a.pdf "OWN/a\..\x"' 'pdftotext writing outside your own folder'
    says 2 "$name" 'git -C "C:/Users/louis/RiderProjects/louis-agent-nagwag/a\..\..\x" status' \
        "$(unplaced 'C:/Users/louis/RiderProjects/louis-agent-nagwag/a\..\..\x')"
    says 2 "$name" $'echo x > OWN/a/.\\\n./x' "$joined"
    says 2 "$name" $'echo x > OWN/a\r/../../x' "$carriage"
    says 0 "$name" 'echo x > "OWN/n.txt"'
    says 0 "$name" 'echo x > OWN/a\\b'
    says 0 "$name" 'echo x > "OWN/a\b.txt"'
    says 0 "$name" 'grep -n "a\.b" docs/x.md'
done
for name in mechanical-reviewer electronics-reviewer; do
    says 2 "$name" 'openscad -o "OWN/a\..\x" a.scad' 'openscad writing outside your own folder'
    says 2 "$name" 'kicad-cli sch erc -o "OWN/r" "OWN/a\..\..\x.kicad_sch"' \
        'kicad-cli reading a schematic outside your own folder'
done
both 2 "$(unplaced 'C:/Users/louis/RiderProjects/louis-agent-nagwag/a\..\..\x')" 0 '' investigator \
    'git -C "C:/Users/louis/RiderProjects/louis-agent-nagwag/a\..\..\x" status'

# Unquoted digits written straight against < or > are the stream the redirection names, so the word after them is
# the program's next word; and a lone digit with a space before > is a word of the command.
says 2 investigator "awk 10>OWN/x 'BEGIN{system(\"x\")}'" 'awk writing, piping or running a command'
says 2 investigator "awk 0<docs/x 'BEGIN{system(\"x\")}'" 'awk writing, piping or running a command'
says 0 investigator "awk '{print}' 0<docs/x"
says 0 investigator 'cat a 2>&1'
says 0 investigator 'uniq -c a 2>/dev/null'
says 0 investigator 'echo x > OWN/a'

# bash reads a number as the stream only while it fits an int, and hands a longer one to the program as a word, so
# only one to nine digits name the stream, and a longer run written against < or > is refused.
says 2 investigator 'uniq docs/CLAUDE.md 99999999999>/dev/null' "$(toolong 99999999999 '>')"
says 2 investigator 'xxd -r -p OWN/p.hex 99999999999>/dev/null' "$(toolong 99999999999 '>')"
says 2 investigator 'cat a 1234567890<docs/x' "$(toolong 1234567890 '<')"
says 0 investigator 'uniq -c a 123456789>/dev/null'
says 0 investigator 'cat a 2>/dev/null'

# Only bash's own operators are read, each written apart. A run written together, such as |>, is a control operator
# and then a redirection to bash, which starts the next command, so it is refused, whatever follows it.
says 2 investigator 'cat docs/CLAUDE.md |>/dev/null bash x.sh' "$(together '|>')"
says 2 product-manager 'cat docs/CLAUDE.md |>&1 node x.js' "$(together '|>&')"
says 2 software-architect 'echo a > OWN/x.sh ;>&1 bash OWN/x.sh' "$(together ';>&')"
for name in investigator $judged; do
    says 2 "$name" 'cat a &&>/dev/null bash x' "$(together '&&>')"
    says 2 "$name" 'cat a ||>/dev/null bash x' "$(together '||>')"
    says 2 "$name" 'cat a ;>/dev/null bash x' "$(together ';>')"
    says 2 "$name" 'cat a |>/dev/null cat b' "$(together '|>')"
    says 2 "$name" 'cat a 2>&|cat b' "$(together '>&|')"
    says 2 "$name" 'cat a |& cat b' "$(together '|&')"
    says 2 "$name" 'cat a &>> OWN/x' "$(together '&>>')"
    says 0 "$name" 'cat a | head'
    says 0 "$name" 'cat a > OWN/x'
    says 0 "$name" 'cat a >> OWN/x'
    says 0 "$name" 'cat a 2>&1 | head'
    says 0 "$name" 'cat a 2>&1|head'
    says 0 "$name" 'cat a && cat b'
    says 0 "$name" 'cat a || cat b'
    says 0 "$name" 'cat a; cat b'
    says 0 "$name" 'cat a &> OWN/x'
    says 0 "$name" 'cat a >| OWN/x'
    says 0 "$name" 'cat a 2>/dev/null'
    says 0 "$name" 'cat <<< a'
done

# A heredoc whose delimiter is quoted whole, as <<'EOF', <<"EOF" or <<\EOF, is data bash never expands, so its body is
# never judged, and cat or tee alone may write it with one > or >> into the agent's own folder. Anything else about a
# heredoc is refused, each for its own reason: an unquoted delimiter, whose body bash expands, <<-, a second heredoc or
# a here-string, a delimiter beyond a plain word, a command line bash carries on to the next line or that holds a $'
# quote, which bash reads otherwise than a plain one, no closing line, a line after it, another program, word or
# operator, a stream number before the > or >>, which sends the body elsewhere than the file, and a file outside the
# agent's own folder.
note=$'# N7 draft\nRun `git add .`, $(rm x), ${HOME}, {a,b}, *stars*, ? and [x], ~/y, \'quoted\' "words" \\\nEOFX\n  EOF\nEOF \nthe session runs gh pr create on GitHub, a digit\n'
unquoted_heredoc="a heredoc whose delimiter isn't quoted, so bash expands its body"
plain_word='a heredoc whose delimiter is more than one plain word'
carried="a heredoc's command line that bash carries on to the next line"
ansi="a heredoc's command line with a \$' quote"
numbered="a heredoc's command line with a stream number before its > or >>"
for name in investigator $judged; do
    says 0 "$name" "cat > OWN/N7-draft.md <<'EOF'"$'\n'"${note}EOF"
    says 0 "$name" "cat >> OWN/N7-draft.md <<\"EOF\""$'\n'"${note}EOF"$'\n'
    says 0 "$name" "tee > OWN/N7-draft.md <<\\EOF"$'\n'"${note}EOF"
    says 0 "$name" "cat <<'N7_PLAN' >OWN/plans/N7-draft.md"$'\n'"${note}N7_PLAN"
    says 2 "$name" "cat > docs/plans/N7-draft.md <<'EOF'"$'\n'"${note}EOF" \
        'a heredoc written to docs/plans/N7-draft.md, outside your own folder'
    says 2 "$name" "cat > SCR/agents/someone-else/N7.md <<'EOF'"$'\n'"${note}EOF" \
        'a heredoc written to SCR/agents/someone-else/N7.md, outside your own folder'
    says 2 "$name" "cat > OWN/N7.md <<EOF"$'\n'"${note}EOF" "$unquoted_heredoc"
    says 2 "$name" "cat > OWN/N7.md <<-'EOF'"$'\n'"${note}EOF" 'a heredoc with <<-'
    says 2 "$name" "cat > OWN/N7.md <<'EOF'; bash x"$'\n'"${note}EOF" "a heredoc's command line with ; in it"
    says 2 "$name" "cat > OWN/N7.md <<'EOF'"$'\n'"${note}EOF"$'\nbash OWN/N7.md' "a line after the heredoc's closing EOF"
    says 2 "$name" "cat > OWN/N7.md <<'EOF'"$'\n'"${note}" 'a heredoc with no closing line EOF'
    says 2 "$name" "cat -n > OWN/N7.md <<'EOF'"$'\n'"${note}EOF" 'a heredoc fed to cat -n,'
    says 2 "$name" "sh > OWN/N7.md <<'EOF'"$'\n'"${note}EOF" 'a heredoc fed to sh,'
    says 2 "$name" "<<'EOF' bash"$'\n'"${note}EOF" 'a heredoc fed to bash,'
done
for name in investigator product-manager; do
    says 2 "$name" "cat <<'EOF' | bash"$'\n'"${note}EOF" "a heredoc's command line with | in it"
    says 2 "$name" "cat > OWN/a 2>&1 <<'EOF'"$'\n'"${note}EOF" "a heredoc's command line with >& in it"
    says 2 "$name" "cat >| OWN/a <<'EOF'"$'\n'"${note}EOF" "a heredoc's command line with >| in it"
    says 2 "$name" "cat > OWN/a > OWN/b <<'EOF'"$'\n'"${note}EOF" "a heredoc's command line with more than one > or >>"
    says 2 "$name" "cat <<'EOF'"$'\n'"${note}EOF" 'a heredoc fed to cat with no > or >> into a file'
    says 2 "$name" "LC_ALL=C cat > OWN/a <<'EOF'"$'\n'"${note}EOF" 'a heredoc fed to LC_ALL=C cat,'
    says 2 "$name" "tee OWN/b > OWN/a <<'EOF'"$'\n'"${note}EOF" 'a heredoc fed to tee OWN/b,'
    says 2 "$name" "cat > OWN/a <<'EOF' <<'END'"$'\n'"${note}EOF"$'\nEND' 'more than one heredoc, or a here-string beside one'
    says 2 "$name" "cat <<< a > OWN/a <<'EOF'"$'\n'"${note}EOF" 'more than one heredoc, or a here-string beside one'
    says 2 "$name" "cat > OWN/a <<'E OF'"$'\n'"${note}E OF" "$plain_word"
    says 2 "$name" "cat > OWN/a <<'EOF'x"$'\n'"${note}EOFx" "$plain_word"
    says 2 "$name" "cat > OWN/a <<''"$'\n'"${note}" "$plain_word"
    says 2 "$name" "cat > OWN/a <<'EOF'"$'\r\n'"${note}EOF" "$plain_word"
    says 2 "$name" "cat > OWN/a <<'EOF' \\"$'\n'"; bash x"$'\n'"EOF" "$carried"
    says 2 "$name" "cat > OWN/a <<'EOF' 'a"$'\n'"'; bash x"$'\n'"EOF" "$carried"
    says 2 "$name" "cat > OWN/a <<'EOF' # don't"$'\n'"${note}EOF" "a heredoc's command line with a comment after it"
    says 2 "$name" "cat >#<<'EOF'"$'\nhi\nEOF' 'and a heredoc could change something'
    says 2 "$name" "cat > OWN/a\$X <<'EOF'"$'\n'"${note}EOF" "$dollar"
    says 2 "$name" "cat > \"OWN/a<<'EOF' \""$'\nhi\nEOF' 'and a heredoc could change something'
    says 2 "$name" "cat > OWN/a\$'x' <<'EOF'"$'\n'"${note}EOF" "$ansi"
    says 2 "$name" "cat > OWN/a\$'\\'<<'EOF'"$'\n'"';bash x"$'\n'"EOF" "$ansi"
    says 2 "$name" "cat 1> OWN/a <<'EOF'"$'\n'"${note}EOF" "$numbered"
    says 2 "$name" "cat 2>> OWN/a <<'EOF'"$'\n'"${note}EOF" "$numbered"
    says 0 "$name" "cat > OWN/a <<'EOF'"$'\nhi\nEOF'
    says 0 "$name" "cat > 'OWN/N7 draft.md' <<'EOF'"$'\n'"${note}EOF"
done

# rg reads every word as an option or a value, a -- too, since -e -- takes -- as its pattern and reads on, so every
# word is judged, whatever stands before it.
says 2 investigator 'rg -e -- --hostname-bin=pwd --hyperlink-format=default x .' \
    'rg --hostname-bin=pwd, which runs another program'
says 2 investigator 'rg --regexp -- --pre=sh x .' 'rg --pre=sh, which runs another program'
says 2 investigator 'rg -f -- --search-zip x .' 'rg --search-zip, which runs another program'
says 2 product-manager 'rg -e -- --pre=C:/x/e.exe x .' 'rg --pre=C:/x/e.exe, which runs another program'
says 0 investigator 'rg -e -- .'
says 0 investigator 'rg -e x -- src'

# uniq and xxd write their last word when a word before it is a file, - or anything after --, so every word but the
# last is an option word, and the last is never --.
says 2 investigator 'uniq -- a.txt -evil' "$(last uniq --)"
says 2 investigator 'xxd -- a.bin -out' "$(last xxd --)"
says 2 investigator 'echo payload | uniq - src/X.cs' "$(last uniq -)"
says 2 investigator 'uniq - docs/x' "$(last uniq -)"
says 2 investigator 'uniq -c - docs/x' "$(last uniq -)"
says 2 investigator 'echo 41 | xxd -r -p - docs/x' "$(last xxd -)"
says 2 investigator 'echo 41 | xxd -r -p - .claude/hooks/read-only-agents.sh' "$(last xxd -)"
says 2 investigator 'uniq -- OWN/payload -x/../src/X.cs' "$(last uniq --)"
says 2 investigator 'xxd -r -p -- OWN/payload.hex -x/../src/X.cs' "$(last xxd --)"
says 2 investigator 'xxd a -x' "$(last xxd a)"
says 2 investigator 'uniq a 1 > OWN/x' "$(last uniq a)"
says 2 investigator 'uniq --' 'uniq given -- as its last word'
says 0 investigator 'uniq -c docs/x'
says 0 investigator 'sort -u a | uniq -c'
says 0 investigator 'xxd a | head'
says 0 investigator 'printf hi | xxd -'
says 0 investigator 'uniq -'
says 0 investigator 'xxd -c16 a'

# bash's printf sets a variable with -v, PATH or HOME among them, which steers a later program, so printf takes no
# option but --. curl fills a # in its output's name from the address, and turns a { or [ in an address into several
# unless -g is given.
says 2 investigator 'printf -v PATH x' "printf's option -v, which could set a variable a later program reads"
says 2 investigator 'printf -vHOME x' "printf's option -vHOME, which could set a variable a later program reads"
says 2 investigator 'curl -o "OWN/#1" "https://example.com/{a,b}"' 'curl writing to OWN/#1, a name whose # curl fills in from the address'
says 2 investigator 'curl -o OWN/x "https://example.com/[1-2]"' \
    'curl given https://example.com/[1-2], whose { or [ curl turns into several addresses without -g'
says 0 investigator "printf '%s\\n' x"
says 0 investigator 'printf -- -v'
says 0 investigator 'curl -g -o OWN/x "https://example.com/[1]"'
says 0 investigator 'curl -o OWN/x https://example.com/a'

# The two craft reviewers may run openscad, found on the PATH by its name, .com or .exe too, never by its path, with
# every output into its own folder of the scratchpad or to stdout, which its --help names as -o -. With no -o it starts
# its window instead, so that form is refused, and so are its options that write elsewhere or run a program, and an
# option this hook doesn't know.
for name in mechanical-reviewer electronics-reviewer; do
    says 0 "$name" 'openscad -o OWN/cad/led-carrier.stl hardware/eye/led-carrier.scad'
    says 0 "$name" 'openscad --export-format asciistl -o - hardware/eye/led-carrier.scad | head -5'
    says 0 "$name" 'openscad.com -q -o OWN/cad/a.png --imgsize 800,600 --viewall --render hardware/eye/led-carrier.scad'
    says 2 "$name" '"C:/Program Files/OpenSCAD/OpenSCAD.COM" -o OWN/cad/a.stl hardware/eye/led-carrier.scad' \
        "$(path_reason 'C:/Program Files/OpenSCAD/OpenSCAD.COM')"
    says 0 "$name" 'openscad.exe -D '\''$fn=64'\'' -o OWN/cad/a.stl -o OWN/cad/a.3mf hardware/eye/led-carrier.scad'
    says 2 "$name" 'openscad hardware/eye/led-carrier.scad' \
        'openscad without its output named as - or a file in your own folder'
    says 2 "$name" 'openscad -o hardware/eye/led-carrier.stl hardware/eye/led-carrier.scad' \
        'openscad writing outside your own folder'
    says 2 "$name" 'openscad.com -o OWN/cad/a.stl -o hardware/eye/a.stl hardware/eye/led-carrier.scad' \
        'openscad writing outside your own folder'
    says 2 "$name" 'openscad -o SCR/cad/a.stl hardware/eye/led-carrier.scad' 'openscad writing outside your own folder'
    says 2 "$name" 'openscad -o --render hardware/eye/led-carrier.scad' 'openscad -o given --render'
    says 2 "$name" 'openscad -m make -o OWN/cad/a.stl hardware/eye/led-carrier.scad' "openscad's option -m"
    says 2 "$name" 'openscad -d hardware/eye/a.deps -o OWN/cad/a.stl hardware/eye/led-carrier.scad' "openscad's option -d"
    says 2 "$name" 'openscad -s hardware/eye/a.stl hardware/eye/led-carrier.scad' "openscad's option -s"
    says 2 "$name" 'openscad --animate 5 -o OWN/cad/a.png hardware/eye/led-carrier.scad' "openscad's option --animate"
    says 2 "$name" 'openscad -ohardware/eye/a.stl hardware/eye/led-carrier.scad' "openscad's option -ohardware/eye/a.stl"
    says 2 "$name" 'openscad --o=hardware/eye/a.stl hardware/eye/led-carrier.scad' "openscad's option --o=hardware/eye/a.stl"
    says 2 "$name" 'openscad --exp asciistl -o - hardware/eye/led-carrier.scad' "openscad's option --exp"
done

# They may also run kicad-cli, by its name and never its path, for sch erc and its sch export formats, with every
# output named by -o or --output as a path in its own folder of the scratchpad: with none the report lands in the
# folder the command runs from, and its - is a file of that name there, not stdout. The schematic it reads is a copy
# in that folder too, since kicad-cli writes the project's .kicad_prl beside it whatever -o says; cat copies it there
# from the checked-out commit. Its other commands, and an option this hook doesn't know, are refused.
sch="OWN/cad/src/eye.kicad_sch"
for name in mechanical-reviewer electronics-reviewer; do
    says 0 "$name" 'mkdir -p OWN/cad/src'
    says 0 "$name" 'cat hardware/eye/electronics/eye.kicad_sch > OWN/cad/src/eye.kicad_sch'
    says 0 "$name" "mkdir -p OWN/cad/src && cat hardware/eye/electronics/eye.kicad_sch > $sch && kicad-cli sch erc -o OWN/cad/erc.rpt $sch"
    says 2 "$name" 'kicad-cli sch erc -o OWN/cad/erc.rpt hardware/eye/electronics/eye.kicad_sch' \
        'kicad-cli reading a schematic outside your own folder'
    says 2 "$name" 'kicad-cli sch export pdf -o OWN/cad/eye.pdf OWN/../../eye.kicad_sch' \
        'kicad-cli reading a schematic outside your own folder'
    says 2 "$name" "kicad-cli sch erc -o OWN/cad/erc.rpt $sch hardware/eye/electronics/eye.kicad_sch" \
        'kicad-cli reading a schematic outside your own folder'
    says 2 "$name" 'kicad-cli sch erc -o OWN/cad/erc.rpt SCR/cad/src/eye.kicad_sch' \
        'kicad-cli reading a schematic outside your own folder'
    says 2 "$name" "kicad-cli sch erc -o SCR/cad/erc.rpt $sch" 'kicad-cli writing outside your own folder'
    says 0 "$name" "kicad-cli sch erc -o OWN/cad/erc.rpt $sch"
    says 0 "$name" "kicad-cli.exe sch erc --output OWN/cad/erc.json --format json --severity-all --exit-code-violations $sch"
    says 0 "$name" "kicad-cli sch export netlist -o OWN/cad/eye.net $sch"
    says 0 "$name" "KiCad-Cli.EXE sch export svg -o OWN/cad/svg -b -e $sch"
    says 0 "$name" "kicad-cli sch export pdf --output OWN/cad/eye.pdf -D VERSION=1 $sch"
    says 2 "$name" "\"C:/Users/louis/AppData/Local/Programs/KiCad/10.0/bin/kicad-cli.exe\" sch export bom -o OWN/cad/bom.csv --fields Reference,Value $sch" \
        "$(path_reason C:/Users/louis/AppData/Local/Programs/KiCad/10.0/bin/kicad-cli.exe)"
    says 2 "$name" "kicad-cli sch erc $sch" 'kicad-cli without its output named as a file in your own folder'
    says 2 "$name" "kicad-cli sch export svg $sch" 'kicad-cli without its output named as a file in your own folder'
    says 2 "$name" "kicad-cli sch erc --output - $sch" 'kicad-cli writing outside your own folder'
    says 2 "$name" "kicad-cli sch erc -o hardware/eye/electronics/erc.rpt $sch" 'kicad-cli writing outside your own folder'
    says 2 "$name" "kicad-cli sch export pdf -o OWN/cad/a.pdf -o docs/a.pdf $sch" 'kicad-cli writing outside your own folder'
    says 2 "$name" "kicad-cli sch export pdf --variant a -o OWN/cad/\${VARIANT}.pdf $sch" "$dollar"
    says 2 "$name" "kicad-cli sch export pdf --variant a -o 'OWN/cad/\${VARIANT}.pdf' $sch" 'kicad-cli writing outside your own folder'
    says 2 "$name" "kicad-cli sch erc -o --format json $sch" 'kicad-cli -o given --format'
    says 2 "$name" "kicad-cli sch erc --units -o OWN/cad/erc.rpt $sch" 'kicad-cli --units given -o'
    says 2 "$name" "kicad-cli sch erc --output=hardware/a.rpt $sch" "kicad-cli's option --output=hardware/a.rpt"
    says 2 "$name" "kicad-cli sch erc -ohardware/a.rpt $sch" "kicad-cli's option -ohardware/a.rpt"
    says 2 "$name" "kicad-cli sch erc --help" "kicad-cli's option --help"
    says 2 "$name" "kicad-cli sch upgrade $sch" 'kicad-cli sch upgrade'
    says 2 "$name" "kicad-cli sch export gerbers -o OWN/cad/g $sch" 'kicad-cli sch export gerbers'
    says 2 "$name" 'kicad-cli pcb drc -o OWN/cad/drc.rpt hardware/eye/electronics/eye.kicad_pcb' 'kicad-cli pcb'
    says 2 "$name" 'kicad-cli version' 'kicad-cli version'
done

# Every other agent the hook judges is refused both CAD tools, by any of their names.
for name in investigator $judged; do
    case "$name" in mechanical-reviewer | electronics-reviewer) continue ;; esac
    says 2 "$name" 'openscad -o SCR/cad/a.stl hardware/eye/led-carrier.scad' 'the program openscad could'
    says 2 "$name" 'openscad.com -o SCR/cad/a.stl hardware/eye/led-carrier.scad' 'the program openscad could'
    says 2 "$name" 'kicad-cli sch erc -o SCR/cad/erc.rpt a.kicad_sch' 'the program kicad-cli could'
    says 2 "$name" 'kicad-cli.exe sch erc -o SCR/cad/erc.rpt a.kicad_sch' 'the program kicad-cli could'
done

# An agent the hook judges, named in another case, is judged the same, and its PowerShell is refused.
says 2 Product-Manager 'git add .' 'git add could change something'
says 0 ELECTRONICS-REVIEWER 'git status'
raw 2 '{"agent_type":"test-engineer","tool_name":"PowerShell","tool_input":{"command":"ls"}}'

# Every agent it doesn't judge passes at once: the builders, the reviewers it leaves to the other guards, Claude Code's
# own agents, and names that only hold a judged one.
for name in software-engineer technical-writer electronics-engineer mechanical-engineer code-reviewer \
    boundary-reviewer plan-reviewer Explore general-purpose ai-engineer-x x-ai-engineer reviewer; do
    raw 0 "{\"agent_type\":\"$name\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"rm x\"}}"
done

# A call with no agent_type, the main session's, passes before the hook reads anything else, so a call that isn't
# JSON, or holds an escape the hook doesn't read, still runs.
raw 0 '{"tool_name":"PowerShell","tool_input":{"command":"r\u006d x"'
raw 0 'not a call at all'

# A command that fails inside one of the hook's functions stops it with the hook's own refusal, since its trap reaches
# into every function. Here bash starts with return switched off, through a BASH_ENV file, so a function's return
# fails: without the trap reaching in, the function ran on past it and refused for a reason of its own, or passed.
# The main session's call still passes, before any function runs.
broken="$(mktemp)"
trap 'show_errors; rm -f "$broken"' EXIT
printf 'enable -n return\n' > "$broken"
for c in 'git log' 'cat a' 'date +%F'; do
    total=$((total + 1))
    err=$(json investigator "$c" | BASH_ENV="$broken" bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != 2 ] || [[ "$err" != *"Refused: the read-only check of the investigator failed to run"* ]]; then
        echo "WRONG: wanted 2 from the trap, got $got, with return switched off: $c ($err)"
        wrong=$((wrong + 1))
    fi
    says 0 investigator "$c"
done
total=$((total + 1))
got=$(printf '%s' '{"tool_name":"Bash","tool_input":{"command":"rm x"}}' | BASH_ENV="$broken" bash "$hook" 2>/dev/null; echo $?)
[ "$got" = 0 ] || { echo "WRONG: wanted 0, got $got: the main session, with return switched off"; wrong=$((wrong + 1)); }

# That pass is the hook's first command after it reads its input, and no function is defined before it, so a mistake
# further down can't refuse the main session's commands.
total=$((total + 1))
before=$(sed -n '1,/^raw="\$(cat)"$/p' "$hook" | grep -cE '^[[:space:]]*(function[[:space:]]+)?[A-Za-z_][A-Za-z0-9_]*[[:space:]]*\(\)')
next=$(sed -n '/^raw="\$(cat)"$/,$p' "$hook" | sed -n '2,$p' | grep -vE '^[[:space:]]*(#|$)' | head -1)
if [ "$before" != 0 ] || [[ "$next" != *'\"agent_type\"'* ]] || [[ "$next" != *'|| exit 0' ]] ||
    [[ "$next" == *investigator* ]]; then
    echo "WRONG: the pass for a call with no agent_type isn't the first command after the input is read, before any function: $before function(s) before it, then: $next"
    wrong=$((wrong + 1))
fi

# The contract: every command a case lets run, with no operator in it, is handed to bash with printf in its program's
# place, which only prints the words bash would pass, in two shell states: one with no expansion at all, X unset and
# an empty folder, and one with brace and wildcard expansion on, X set, another HOME, and a folder holding files named
# -delete and a, which a wildcard would match. A word the guard reads as written comes out the same in both, and a
# comment would drop the last word, =end=. Only printf runs, on the suite's own case text.
states="$(mktemp -d)"
trap 'show_errors; rm -f "$broken"; rm -rf "$states"' EXIT
mkdir "$states/plain" "$states/planted"
: > "$states/planted/-delete"
: > "$states/planted/a"
declare -A contracted=()
for command in "${passing[@]}"; do
    [ -z "${contracted[$command]:-}" ] || continue
    contracted[$command]=1
    case "$command" in *[\;\|\&\<\>\`]* | *$'\n'* | *'$('*) continue ;; esac
    total=$((total + 1))
    script="printf '[%s]' $command =end="
    plain=$(cd "$states/plain" && env -u X HOME=/c/plain bash -c "set -f +B
$script" 2>&1)
    planted=$(cd "$states/planted" && X=-delete HOME=/c/planted bash -c "$script" 2>&1)
    if [ "$plain" != "$planted" ] || [[ "$plain" != *'[=end=]' ]]; then
        echo "WRONG: bash hands over other words in another shell state: $command ($plain, then $planted)"
        wrong=$((wrong + 1))
    fi
done

# A heredoc this guard lets through, the git guard reads by its command line alone too, so a body or a file name that
# names git or gh passes it: each guard splits a command line its own way, and this holds that their two ways agree on
# every heredoc this guard allows.
for ((p = 0; p < ${#passing[@]}; p++)); do
    command="${passing[p]}"
    [[ "${command%%$'\n'*}" == *'<<'* && "$command" == *$'\n'* ]] || continue
    total=$((total + 1))
    err=$(json "${passing_who[p]}" "$command" | bash "$git_hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != 0 ]; then
        echo "WRONG: the git guard refuses a heredoc this guard lets through: ${passing_who[p]}: $command ($err)"
        wrong=$((wrong + 1))
    fi
done

# The heredocs: every case this guard lets run that writes a heredoc is handed to bash, in a folder of its own put in
# the agent's own folder's place, with PATH empty, so no program runs but the stand-in cat and tee, shell functions
# that say how many words they got and copy their input to the file. Bash must give them no word and say nothing else,
# the file must hold the case's lines between its first and its last, byte for byte, and no other file may appear.
# Only the stand-ins run, on the suite's own case text.
stand_in='cat() { printf "args=%s\n" "$#" >&2; local x; IFS= read -r -d "" x; printf "%s" "$x"; }; tee() { cat "$@"; }'
for ((p = 0; p < ${#passing[@]}; p++)); do
    command="${passing[p]}"
    own="$scr/agents/${passing_who[p],,}"
    first="${command%%$'\n'*}"
    [[ "$first" == *'<<'* && "$command" == *$'\n'* ]] || continue
    total=$((total + 1))
    run="$states/heredoc"
    rm -rf "$run"
    mkdir "$run"
    if [[ "$first" =~ "$own"/(.+)/ ]]; then mkdir -p "$run/${BASH_REMATCH[1]}"; fi
    rest="${command#*$'\n'}"
    rest="${rest%$'\n'}"
    want=""
    if [[ "$rest" == *$'\n'* ]]; then want="${rest%$'\n'*}"$'\n'; fi
    heard=$(cd "$run" && env -i PATH=/nonexistent "$BASH" --norc --noprofile -c "$stand_in
${first//"$own"/$run}${command#"$first"}" </dev/null 2>&1)
    written=$(cd "$run" && find . -type f)
    got=""
    if [ -n "$written" ] && [[ "$written" != *$'\n'* ]]; then got="$(cat "$run/$written"; printf x)"; fi
    if [ "$heard" != "args=0" ] || [ "$got" != "${want}x" ]; then
        echo "WRONG: bash hands this heredoc's program other words or another body: $command ($heard; files: $written)"
        wrong=$((wrong + 1))
    fi
done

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
