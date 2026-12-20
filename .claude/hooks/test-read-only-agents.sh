#!/usr/bin/env bash
# The cases of read-only-agents.sh: each command an agent it judges might give, and whether the hook must let it run
# (0) or refuse it (2). Most cases are the investigator's; the agents the hook judges beside it each get their own
# cases further down, whose refusals must also give the words that name the agent and the reason, so a command refused
# for another reason, such as the hook failing, doesn't pass as one. Run it from Git Bash, from anywhere:
# bash .claude/hooks/test-read-only-agents.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/read-only-agents.sh"
scr="C:/Users/someone/AppData/Local/Temp/claude/s/1/scratchpad"
wrong=0
# The project folder, as Claude Code names it to every hook, which git -C is held to.
export CLAUDE_PROJECT_DIR='C:\Users\louis\RiderProjects\louis-agent-nagwag'
total=0

# The agents the hook judges beside the investigator, as Claude Code names them.
judged="product-manager systems-architect software-architect ai-engineer test-engineer embedded-engineer field-engineer
mechanical-reviewer electronics-reviewer"

# A Bash call of one agent, as Claude Code hands it over.
json() {
    local agent="$1" s="$2"
    s="${s//\\/\\\\}"
    s="${s//\"/\\\"}"
    s="${s//$'\n'/\\n}"
    s="${s//$'\t'/\\t}"
    printf '{"session_id":"t","agent_id":"a1","agent_type":"%s","tool_name":"Bash","tool_input":{"command":"%s","description":"a case"}}' "$agent" "$s"
}

expect() {
    local want="$1" command="${2//SCR/$scr}" got
    total=$((total + 1))
    got=$(json investigator "$command" | bash "$hook" 2>/dev/null; echo $?)
    if [ "$got" != "$want" ]; then
        echo "WRONG: wanted $want, got $got: $command"
        wrong=$((wrong + 1))
    fi
}

# Judges one agent's command: its exit code, and for a refusal the words that name the agent, in small letters
# whatever case the call wrote it in, and the reason.
says() {
    local want="$1" who="$2" command="${3//SCR/$scr}" reason="${4//SCR/$scr}" got err
    total=$((total + 1))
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

# What it must let run: reading the code, git's history, GitHub's pages, a download into the scratchpad.
expect 0 'git log --oneline -5'
expect 0 'git -C "C:/Users/louis/RiderProjects/louis-agent-nagwag" diff HEAD --stat'
expect 0 'grep -rn "Allows" src | head -20'
expect 0 'grep -E "a|b;c" docs/x.md'
expect 0 'sed -n 1,40p docs/adr/0004-a-devices-limits-live-in-the-device.md'
expect 0 'curl -sL --max-time 30 -o SCR/inv/a.pdf https://www.ti.com/lit/ds/symlink/tps3430.pdf && pdftotext -layout SCR/inv/a.pdf - | grep -n watchdog'
expect 0 'mkdir -p SCR/inv'
expect 0 'rm -rf SCR/inv'
expect 0 'git show 6dfd0aa:docs/plans/N2.2.1.2-tilt-and-infrared.md 2>/dev/null | wc -l'
expect 0 'find src -name "*.cs" | wc -l'
expect 0 'MSYS_NO_PATHCONV=1 git show origin/main:README.md'
expect 0 'cd src && ls'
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
expect 0 'sort -u a | uniq -c'
expect 0 'xxd a | head'
expect 0 'mkdir -p SCR/inv && curl -sL -o SCR/inv/a.pdf https://example.com/a.pdf'
expect 2 'curl -sL --create-dirs -o SCR/inv/a.pdf https://example.com/a.pdf'
expect 2 'for f in a b; do curl -sL -o SCR/inv/$f https://example.com/$f; done'
expect 2 'mkdir -p C:\Users\x\scratchpad\inv'

# The scratchpad is one user's AppData/Local/Temp/claude/, written C:/ or /c/, or Git Bash's /tmp/claude/: the same
# folders under another path, or a wildcard in it, are refused.
expect 2 'mkdir -p ./appdata/local/temp/claude/x'
expect 2 'mkdir -p C:/Users/louis/RiderProjects/louis-agent-nagwag/AppData/Local/Temp/claude/x'
expect 2 'rm -rf C:/Users/someone/AppData/Local/Temp/claude/*'
expect 0 'mkdir -p /c/Users/someone/AppData/Local/Temp/claude/s/1/scratchpad/inv'
expect 0 'mkdir -p /tmp/claude/s/1/scratchpad/inv'
raw 2 '{"agent_type":"investigator","tool_name":"Bash"'
raw 2 '{"agent_type":"investigator","tool_name":"PowerShell","tool_input":{"command":"ls"}}'
raw 2 '{"agent_type":"investigator","tool_name":"Bash","tool_input":{"command":"r\u006d x"}}'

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
# write through Bash outside the scratchpad and a setting in front of git, but may write into the scratchpad.
for name in $judged; do
    says 0 "$name" 'git log --oneline -5'
    says 2 "$name" 'git add --dry-run .' 'git add could change something'
    says 2 "$name" 'echo probe > docs/ncl6-probe.md' 'a redirection to docs/ncl6-probe.md could change something'
    says 0 "$name" 'echo probe > SCR/ncl6-probe.md'
    says 2 "$name" 'GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.fsmonitor GIT_CONFIG_VALUE_0=x git status' \
        'a program named by a variable or an assignment'
    says 2 "$name" 'env GIT_DIR=x git log' 'the program env'
    says 2 "$name" 'export GIT_DIR=x; git log' 'the program export'
done

# A program runs only by its name, found on the PATH. Named by a path, a file the agent wrote could run under the
# name of one the hook allows, so a path, a ~ in front or either slash in it is refused for every agent it judges,
# a CAD tool's own folder too, while the same program by its name still runs.
path_reason() { echo "a program named by a path, $1, not by its name on the PATH"; }
for name in investigator $judged; do
    says 2 "$name" 'SCR/x/cat a' "$(path_reason SCR/x/cat)"
    says 2 "$name" 'SCR/x/cat.exe a' "$(path_reason SCR/x/cat.exe)"
    says 2 "$name" './cat a' "$(path_reason ./cat)"
    says 2 "$name" '~/x/cat a' "$(path_reason '~/x/cat')"
    says 2 "$name" '~cat a' "$(path_reason '~cat')"
    says 2 "$name" '../x/cat a' "$(path_reason ../x/cat)"
    says 2 "$name" 'C:\\x\\cat a' "$(path_reason 'C:\x\cat')"
    says 2 "$name" 'printf x > SCR/x/cat && SCR/x/cat' "$(path_reason SCR/x/cat)"
    says 2 "$name" '"C:/Program Files/OpenSCAD/OpenSCAD.COM" -o SCR/cad/a.stl x.scad' \
        "$(path_reason 'C:/Program Files/OpenSCAD/OpenSCAD.COM')"
    says 0 "$name" 'cat a'
    says 0 "$name" 'printf x > SCR/x/cat && cat SCR/x/cat'
done

# git -C points git at one folder only: the project, a folder inside it, or the planning clone beside it, compared as
# Git Bash spells a path. A repository built in the scratchpad can run a program of its own through its config as soon
# as git status reads it, so a scratchpad, another folder, a second -C, a ~, a $, a wildcard or a . or .. part is
# refused for every agent the hook judges. --git-dir, --work-tree and GIT_DIR= were refused already, and stay so.
# dotnet isn't on the list at all, since a global.json in the folder it starts from can make even dotnet --info run an
# SDK from the scratchpad.
outside() { echo "git pointed at $1, a folder that isn't the project or the planning clone"; }
unplaced() { echo "git pointed at $1, a path with a ~, a \$, a wildcard or a part of dots"; }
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
    says 2 "$name" 'git -C ~/AppData/Local/Temp/claude/s/1/r status' "$(unplaced '~/AppData/Local/Temp/claude/s/1/r')"
    says 2 "$name" 'git -C ../../../AppData/Local/Temp/claude/s/1/r status' \
        "$(unplaced ../../../AppData/Local/Temp/claude/s/1/r)"
    says 2 "$name" 'git -C C:/Users/LOUIS~1/AppData/Local/Temp/claude/s/1/r status' \
        "$(unplaced 'C:/Users/LOUIS~1/AppData/Local/Temp/claude/s/1/r')"
    says 2 "$name" 'git -C ./x status' "$(unplaced ./x)"
    says 2 "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/.. status' \
        "$(unplaced C:/Users/louis/RiderProjects/louis-agent-nagwag/..)"
    says 2 "$name" "git -C 'C:/Users/louis/RiderProjects/louis-agent-nagwag/.. ' status" \
        "$(unplaced 'C:/Users/louis/RiderProjects/louis-agent-nagwag/.. ')"
    says 2 "$name" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/* status' \
        "$(unplaced 'C:/Users/louis/RiderProjects/louis-agent-nagwag/*')"
    says 2 "$name" 'git -C $HOME/r status' "$(unplaced '$HOME/r')"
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
program() { echo "git ls-remote $1, which names a program for it to run"; }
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

# The two craft reviewers may run openscad, found on the PATH by its name, .com or .exe too, never by its path, with
# every output into the scratchpad or to stdout, which its --help names as -o -. With no -o it starts its window
# instead, so that form is refused, and so are its options that write elsewhere or run a program, and an option this
# hook doesn't know.
for name in mechanical-reviewer electronics-reviewer; do
    says 0 "$name" 'openscad -o SCR/cad/led-carrier.stl hardware/eye/led-carrier.scad'
    says 0 "$name" 'openscad --export-format asciistl -o - hardware/eye/led-carrier.scad | head -5'
    says 0 "$name" 'openscad.com -q -o SCR/cad/a.png --imgsize 800,600 --viewall --render hardware/eye/led-carrier.scad'
    says 2 "$name" '"C:/Program Files/OpenSCAD/OpenSCAD.COM" -o SCR/cad/a.stl hardware/eye/led-carrier.scad' \
        "$(path_reason 'C:/Program Files/OpenSCAD/OpenSCAD.COM')"
    says 0 "$name" 'openscad.exe -D '\''$fn=64'\'' -o SCR/cad/a.stl -o SCR/cad/a.3mf hardware/eye/led-carrier.scad'
    says 2 "$name" 'openscad hardware/eye/led-carrier.scad' \
        'openscad without its output named as - or a file in the scratchpad'
    says 2 "$name" 'openscad -o hardware/eye/led-carrier.stl hardware/eye/led-carrier.scad' \
        'openscad writing outside the scratchpad'
    says 2 "$name" 'openscad.com -o SCR/cad/a.stl -o hardware/eye/a.stl hardware/eye/led-carrier.scad' \
        'openscad writing outside the scratchpad'
    says 2 "$name" 'openscad -o --render hardware/eye/led-carrier.scad' 'openscad -o given --render'
    says 2 "$name" 'openscad -m make -o SCR/cad/a.stl hardware/eye/led-carrier.scad' "openscad's option -m"
    says 2 "$name" 'openscad -d hardware/eye/a.deps -o SCR/cad/a.stl hardware/eye/led-carrier.scad' "openscad's option -d"
    says 2 "$name" 'openscad -s hardware/eye/a.stl hardware/eye/led-carrier.scad' "openscad's option -s"
    says 2 "$name" 'openscad --animate 5 -o SCR/cad/a.png hardware/eye/led-carrier.scad' "openscad's option --animate"
    says 2 "$name" 'openscad -ohardware/eye/a.stl hardware/eye/led-carrier.scad' "openscad's option -ohardware/eye/a.stl"
    says 2 "$name" 'openscad --o=hardware/eye/a.stl hardware/eye/led-carrier.scad' "openscad's option --o=hardware/eye/a.stl"
    says 2 "$name" 'openscad --exp asciistl -o - hardware/eye/led-carrier.scad' "openscad's option --exp"
done

# They may also run kicad-cli, by its name and never its path, for sch erc and its sch export formats, with every
# output named by -o or --output as a path in the scratchpad: with none the report lands in the folder the command
# runs from, and its - is a file of that name there, not stdout. The schematic it reads is a copy in the scratchpad
# too, since kicad-cli writes the project's .kicad_prl beside it whatever -o says; git show puts the copy there. Its
# other commands, and an option this hook doesn't know, are refused.
sch="SCR/cad/src/eye.kicad_sch"
for name in mechanical-reviewer electronics-reviewer; do
    says 0 "$name" 'mkdir -p SCR/cad/src'
    says 0 "$name" 'git show HEAD:hardware/eye/electronics/eye.kicad_sch > SCR/cad/src/eye.kicad_sch'
    says 0 "$name" "mkdir -p SCR/cad/src && git show HEAD:hardware/eye/electronics/eye.kicad_sch > $sch && kicad-cli sch erc -o SCR/cad/erc.rpt $sch"
    says 2 "$name" 'kicad-cli sch erc -o SCR/cad/erc.rpt hardware/eye/electronics/eye.kicad_sch' \
        'kicad-cli reading a schematic outside the scratchpad'
    says 2 "$name" 'kicad-cli sch export pdf -o SCR/cad/eye.pdf SCR/../../eye.kicad_sch' \
        'kicad-cli reading a schematic outside the scratchpad'
    says 2 "$name" "kicad-cli sch erc -o SCR/cad/erc.rpt $sch hardware/eye/electronics/eye.kicad_sch" \
        'kicad-cli reading a schematic outside the scratchpad'
    says 0 "$name" "kicad-cli sch erc -o SCR/cad/erc.rpt $sch"
    says 0 "$name" "kicad-cli.exe sch erc --output SCR/cad/erc.json --format json --severity-all --exit-code-violations $sch"
    says 0 "$name" "kicad-cli sch export netlist -o SCR/cad/eye.net $sch"
    says 0 "$name" "KiCad-Cli.EXE sch export svg -o SCR/cad/svg -b -e $sch"
    says 0 "$name" "kicad-cli sch export pdf --output SCR/cad/eye.pdf -D VERSION=1 $sch"
    says 2 "$name" "\"C:/Users/louis/AppData/Local/Programs/KiCad/10.0/bin/kicad-cli.exe\" sch export bom -o SCR/cad/bom.csv --fields Reference,Value $sch" \
        "$(path_reason C:/Users/louis/AppData/Local/Programs/KiCad/10.0/bin/kicad-cli.exe)"
    says 2 "$name" "kicad-cli sch erc $sch" 'kicad-cli without its output named as a file in the scratchpad'
    says 2 "$name" "kicad-cli sch export svg $sch" 'kicad-cli without its output named as a file in the scratchpad'
    says 2 "$name" "kicad-cli sch erc --output - $sch" 'kicad-cli writing outside the scratchpad'
    says 2 "$name" "kicad-cli sch erc -o hardware/eye/electronics/erc.rpt $sch" 'kicad-cli writing outside the scratchpad'
    says 2 "$name" "kicad-cli sch export pdf -o SCR/cad/a.pdf -o docs/a.pdf $sch" 'kicad-cli writing outside the scratchpad'
    says 2 "$name" "kicad-cli sch export pdf --variant a -o SCR/cad/\${VARIANT}.pdf $sch" 'kicad-cli writing outside the scratchpad'
    says 2 "$name" "kicad-cli sch erc -o --format json $sch" 'kicad-cli -o given --format'
    says 2 "$name" "kicad-cli sch erc --units -o SCR/cad/erc.rpt $sch" 'kicad-cli --units given -o'
    says 2 "$name" "kicad-cli sch erc --output=hardware/a.rpt $sch" "kicad-cli's option --output=hardware/a.rpt"
    says 2 "$name" "kicad-cli sch erc -ohardware/a.rpt $sch" "kicad-cli's option -ohardware/a.rpt"
    says 2 "$name" "kicad-cli sch erc --help" "kicad-cli's option --help"
    says 2 "$name" "kicad-cli sch upgrade $sch" 'kicad-cli sch upgrade'
    says 2 "$name" "kicad-cli sch export gerbers -o SCR/cad/g $sch" 'kicad-cli sch export gerbers'
    says 2 "$name" 'kicad-cli pcb drc -o SCR/cad/drc.rpt hardware/eye/electronics/eye.kicad_pcb' 'kicad-cli pcb'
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
for name in implementer software-engineer technical-writer electronics-engineer mechanical-engineer code-reviewer \
    boundary-reviewer plan-reviewer Explore general-purpose ai-engineer-x x-ai-engineer reviewer; do
    raw 0 "{\"agent_type\":\"$name\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"rm x\"}}"
done

# A call with no agent_type, the main session's, passes before the hook reads anything else, so a call that isn't
# JSON, or holds an escape the hook doesn't read, still runs.
raw 0 '{"tool_name":"PowerShell","tool_input":{"command":"r\u006d x"'
raw 0 'not a call at all'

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

echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
