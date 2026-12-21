#!/usr/bin/env bash
# The cases of agent-git-read-only.sh: each command an agent might give, and whether the hook must let it run (0) or
# refuse it (2). A refusal must also give the hook's own words, naming the agent and the reason, so a command refused
# for another reason, such as the hook failing, doesn't pass as one. Run it from Git Bash, from anywhere:
# bash .claude/hooks/test-agent-git-read-only.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/agent-git-read-only.sh"
wrong=0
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

# The project folder as the hook's environment names it, a worktree inside it where the plan reviewer works, and the
# session's scratchpad.
export CLAUDE_PROJECT_DIR='C:\Users\louis\RiderProjects\louis-agent-nagwag'
project='C:\Users\louis\RiderProjects\louis-agent-nagwag'
worktree='C:\Users\louis\RiderProjects\louis-agent-nagwag\.claude\worktrees\agent-a1'
scratch='C:/Users/louis/AppData/Local/Temp/claude/s/1/scratchpad'

# The agents: the builders, the reviewers, and the others, untyped standing for a call with an agent_id and no
# agent_type, as a fork's might be.
builders="software-engineer technical-writer mechanical-engineer electronics-engineer"
reviewers="code-reviewer boundary-reviewer plan-reviewer mechanical-reviewer electronics-reviewer"
others="Explore general-purpose untyped"
everyone="$builders $reviewers $others"
fetchers="code-reviewer boundary-reviewer plan-reviewer"
sample="software-engineer technical-writer code-reviewer plan-reviewer Explore general-purpose untyped"

escape() {
    local s="$1"
    s="${s//\\/\\\\}"
    s="${s//\"/\\\"}"
    s="${s//$'\n'/\\n}"
    s="${s//$'\r'/\\r}"
    s="${s//$'\t'/\\t}"
    printf '%s' "$s"
}

# Every Bash command a case lets run, and the agent that gave it, kept for the contracts at the end, which hand it to
# bash.
passing=()
passing_who=()

# The scratchpad Claude Code names in every call, scratchpad_dir; a case that empties pad gives none.
pad="$scratch"

# The hook's input: the command as a JSON string, the cwd, the agent's fields, agent_type only when it has one, and the
# scratchpad.
json() {
    local cmd="$1" tool="$2" who="$3" cwd="$4" agent=',"agent_id":"a1"'
    [ "$who" = untyped ] || agent+=",\"agent_type\":\"$who\""
    [ -z "$pad" ] || agent+=",\"scratchpad_dir\":\"$pad\""
    printf '{"session_id":"t","cwd":"%s","hook_event_name":"PreToolUse","tool_name":"%s","tool_input":{"command":"%s","description":"a case"}%s}' \
        "$(escape "$cwd")" "$tool" "$(escape "$cmd")" "$agent"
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

# The agent as a refusal names it.
named() { if [ "$1" = untyped ]; then printf 'agent with no agent_type'; else printf '%s' "${1,,}"; fi; }

# A refusal's reason: git's state changed, git beside something else, the plan reviewer's git outside its own
# worktree, git from PowerShell, gh from either shell.
state() { printf "the %s never changes git's state" "$(named "$1")"; }
alone="run git as a command of its own"
elsewhere="outside its own worktree"
powershell="reads git only from the Bash tool"
gh_words="never runs gh"

# One Bash command from one agent, with its cwd the worktree unless a case gives another: allowed (0), refused for
# changing git's state (2), refused as git beside something else (alone), or refused as the plan reviewer's git
# outside its own worktree (elsewhere).
expect() {
    local who="$1" want="$2" cmd="$3" cwd="${4:-$worktree}" words
    case "$want" in
        2) words="$(state "$who")" ;;
        alone) want=2; words="$alone" ;;
        elsewhere) want=2; words="$elsewhere" ;;
    esac
    if [ "$want" = 0 ]; then passing+=("$cmd"); passing_who+=("$who"); fi
    judge "$want" "$words" "$(json "$cmd" Bash "$who" "$cwd")" "$who in ${cwd##*\\}: $cmd"
}
expect_ps() { judge "$2" "$powershell" "$(json "$3" PowerShell "$1" "$worktree")" "$1, PowerShell: $3"; }
expect_gh() { judge 2 "$gh_words" "$(json "$3" "$2" "$1" "$worktree")" "$1, $2: $3"; }
raw() { judge "$1" "Refused: the $2" "$3" "$3"; }

# One Bash command from one agent, in the worktree, judged by the words its refusal must hold; one it lets run is kept
# for the contracts.
says() {
    if [ "$1" = 0 ]; then passing+=("$3"); passing_who+=("$2"); fi
    judge "$1" "$4" "$(json "$3" Bash "$2" "$worktree")" "$2: $3"
}

# A refusal's reason: git ls-remote given a program to run, git writing out or running a tool, and a word bash would
# expand or drop before git sees it.
program() { echo "git ls-remote $1, which names a program for it to run"; }
tool() { echo "git $1 writing out or running a tool, with $2"; }
unquoted() { echo "an unquoted $1, which bash expands before the program sees it (quote it in single quotes)"; }
started() {
    echo "an unquoted $1 at the start of a word, which bash reads as a comment or a home folder (quote it in single quotes)"
}

# The main session, with neither agent_type nor agent_id, passes before any parsing: even input that isn't JSON, an
# escape the hook can't read, and a command whose own text names both keys.
raw 0 - 'not json at all'
raw 0 - '{"tool_name":"Bash","tool_input":{"command":"git commit -m x"}}'
raw 0 - '{"tool_name":"Bash","tool_input":{"command":"git add \q"}}'
raw 0 - '{"tool_name":"PowerShell","tool_input":{"command":"git commit -m x"}}'
raw 0 - '{"tool_name":"Bash","tool_input":{"command":"echo \"agent_type\":\"software-engineer\" \"agent_id\":\"a1\" && git commit -m x"}}'

# Every agent, named or not, on a list or not: git that changes git's state is refused, and git status and a command
# that spells no git pass.
for who in $everyone; do
    expect "$who" 2 'git add .'
    expect "$who" 2 'git commit -m x'
    expect "$who" 2 'git push'
    expect "$who" 0 'git status'
    expect "$who" 0 'dotnet test tests/Nagwag.Rules.Tests'
done

# git fetch origin main: for the code, boundary and plan reviewers only, the plan reviewer's only in its own worktree,
# and only as the whole command.
for who in $fetchers; do
    expect "$who" 0 'git fetch origin main'
    expect "$who" 2 'git fetch'
    expect "$who" 2 'git fetch origin'
    expect "$who" 2 'git fetch origin main --prune'
    expect "$who" alone 'git fetch origin main && git log'
    expect "$who" alone 'GIT_DIR=x git fetch origin main'
    expect "$who" alone 'env GIT_DIR=x git fetch origin main'
    expect "$who" alone 'timeout 60 git fetch origin main'
    expect "$who" alone 'git fetch origin main > f'
    expect "$who" alone 'MSYS_NO_PATHCONV=1 git fetch origin main'
done
for who in $everyone; do
    [[ " $fetchers " == *" $who "* ]] || expect "$who" 2 'git fetch origin main'
done
expect plan-reviewer elsewhere 'git fetch origin main' "$project"
expect Code-Reviewer 0 'git fetch origin main'

# The plan reviewer's git checkout --detach, a commit of 7 to 40 hex characters, only in a worktree and only as the
# whole command. The project folder is caught however its path is spelt.
hash=0123abc
long=0123456789abcdef0123456789abcdef01234567
expect plan-reviewer 0 "git checkout --detach $hash"
expect plan-reviewer 0 "git checkout --detach $long"
expect PLAN-REVIEWER 0 "git checkout --detach $hash"
expect plan-reviewer elsewhere "git checkout --detach $hash" "$project"
expect plan-reviewer elsewhere "git checkout --detach $hash" 'c:\Users\louis\RiderProjects\louis-agent-nagwag'
expect plan-reviewer elsewhere "git checkout --detach $hash" 'C:/Users/louis/RiderProjects/louis-agent-nagwag'
expect plan-reviewer elsewhere "git checkout --detach $hash" '/c/Users/louis/RiderProjects/louis-agent-nagwag'
expect plan-reviewer elsewhere "git checkout --detach $hash" 'C:\Users\louis\RiderProjects\louis-agent-nagwag\'
expect plan-reviewer elsewhere "git checkout --detach $hash" 'C:\Users\louis\RiderProjects\louis-agent-nagwag\.claude\..'
expect plan-reviewer elsewhere "git checkout --detach $hash" 'relative\folder'

# Only a worktree of its own counts, a folder inside the project's .claude\worktrees: any other folder of the project,
# that folder itself, one whose name only starts the same, and a folder outside the project, the planning clone's too,
# are refused for both forms, and a worktree spelt another way passes.
for cwd in "$project\\src" "$project\\.claude\\worktrees" "$project\\.claude\\worktrees\\" \
    "$project\\.claude\\worktreesx\\a" "$project\\.claude\\x\\worktrees\\a" 'C:\Users\louis\RiderProjects\louis-planning' \
    'C:\Users\louis\RiderProjects\louis-agent-nagwag2\.claude\worktrees\a'; do
    expect plan-reviewer elsewhere "git checkout --detach $hash" "$cwd"
    expect plan-reviewer elsewhere 'git fetch origin main' "$cwd"
done
expect plan-reviewer 0 "git checkout --detach $hash" "$worktree\\"
expect plan-reviewer 0 "git checkout --detach $hash" '/c/users/louis/riderprojects/louis-agent-nagwag/.claude/worktrees/b'
expect plan-reviewer 0 'git fetch origin main' "$worktree\\src"
expect plan-reviewer 2 'git checkout --detach zzzzzzz'
expect plan-reviewer 2 'git checkout --detach 012345'
expect plan-reviewer 2 "git checkout --detach ${long}8"
expect plan-reviewer 2 'git checkout --detach HEAD'
expect plan-reviewer 2 "git checkout $hash --detach"
expect plan-reviewer 2 "git checkout --detach $hash -- f"
expect plan-reviewer 2 "git checkout $hash"
expect plan-reviewer alone "cd x && git checkout --detach $hash"
expect plan-reviewer alone "pushd x; git checkout --detach $hash"
expect plan-reviewer alone "env -C x git checkout --detach $hash"
expect plan-reviewer alone "find x -execdir git checkout --detach $hash \\;"
expect plan-reviewer alone "GIT_WORK_TREE=x git checkout --detach $hash"
expect plan-reviewer alone "LANG=C git checkout --detach $hash"
expect plan-reviewer 2 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag status'
expect plan-reviewer 2 'git --no-pager -C x log'
for who in $everyone; do
    [ "$who" = plan-reviewer ] || expect "$who" 2 "git checkout --detach $hash"
done

# The plan reviewer's two, where the hook can't tell its folder: no project folder in the environment, or no cwd.
CLAUDE_PROJECT_DIR='' expect plan-reviewer elsewhere "git checkout --detach $hash"
unset CLAUDE_PROJECT_DIR
expect plan-reviewer elsewhere 'git fetch origin main'
export CLAUDE_PROJECT_DIR='/c/Users/louis/RiderProjects/louis-agent-nagwag'
expect plan-reviewer elsewhere "git checkout --detach $hash" "$project"
expect plan-reviewer 0 "git checkout --detach $hash"
export CLAUDE_PROJECT_DIR="$project"
raw 2 plan-reviewer '{"tool_name":"Bash","tool_input":{"command":"git checkout --detach 0123abc"},"agent_id":"a1","agent_type":"plan-reviewer"}'

# A command that spells git passes only as one plain git call, for every agent the hook judges.
for who in $sample; do
    expect "$who" alone "env bash -c 'git commit -m x'"
    expect "$who" alone "timeout 60 sh -c 'git commit -m x'"
    expect "$who" alone "echo x | xargs sh -c 'git commit -m x'"
    expect "$who" alone "env -S 'git commit -m x'"
    expect "$who" alone 'declare -x GIT_DIR=x; git log'
    expect "$who" alone 'git log | head'
    expect "$who" alone 'git status && git diff'
    expect "$who" alone 'git diff > f'
    expect "$who" alone 'GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.fsmonitor GIT_CONFIG_VALUE_0=x git status'
    expect "$who" alone 'env GIT_EXTERNAL_DIFF=x git diff'
    expect "$who" alone 'export GIT_DIR=x; git log'
    expect "$who" alone "HOME=$scratch git status"
    expect "$who" alone "XDG_CONFIG_HOME=$scratch git log"
    expect "$who" alone 'LC_ALL=a/b git log'
    expect "$who" alone 'headless-git.exe commit -m x'
    expect "$who" alone 'ls .github; git commit -m x'
    expect "$who" alone 'g=git; $g add y'
    expect "$who" alone '$GIT status'
    expect "$who" 0 'git log -n 5'
    expect "$who" 0 '/usr/bin/git status'
    expect "$who" 0 'MSYS_NO_PATHCONV=1 git log'
    expect "$who" 0 'FOO=1 dotnet test'
    expect "$who" 0 'dotnet test | tail'
    expect "$who" 0 'bash .claude/hooks/test-agent-git-read-only.sh'
    expect "$who" 0 'cat .gitignore'
    expect "$who" 0 'ls .github/workflows'
done

# A command that spells no git passes unread, a program named by a variable too, $a$b status among them: that is a
# name built while the command runs, one of the hook's stated limits. So a quote the shell would read across lines, or
# a program named by a variable, never refuses an honest command.
for who in $sample; do
    expect "$who" 0 'a=g; b=it; $a$b status'
    expect "$who" 0 $'cat <<EOF\ndon\'t\nEOF'
    expect "$who" 0 "ls # don't"
    expect "$who" 0 '"$CLAUDE_PROJECT_DIR"/x.sh'
    expect "$who" 0 "bash -c '\$X'"
    expect "$who" 0 'bash -c "\$a\$b status"'
done

# The same, in the forms a guard easily lets through or refuses for another reason: git beside a cd, a pipe, a
# second line, a substitution, a subshell or a heredoc, and a word that only holds g, i and t.
expect software-engineer alone 'cd C:/Users/louis/RiderProjects/louis-agent-nagwag && git status --short 2>&1'
expect software-engineer alone 'git log --oneline -5 | head'
expect software-engineer alone $'git log -1\ngit status'
expect software-engineer alone 'grep -rn "git add" docs'
expect software-engineer alone 'ls .git && echo digit'
expect software-engineer alone 'echo "$(git rev-parse HEAD)"'
expect software-engineer alone 'echo `git status`'
expect software-engineer alone '(git status)'
expect software-engineer alone $'cat <<EOF\ngit add y\nEOF'
expect software-engineer alone 'cd x && git add y'
expect software-engineer alone 'git status; git add y'
expect software-engineer alone 'echo "$(git add y)"'
expect software-engineer alone 'bash -c "git add y"'
expect software-engineer alone 'ls | xargs git add'
expect software-engineer alone 'find . -name x -exec git add {} ;'
expect software-engineer alone 'GIT_DIR=x git commit -m y'
expect software-engineer alone '"$GIT" status'
expect software-engineer 2 "g''it add y"
expect software-engineer 2 '"C:/Program Files/Git/cmd/git.exe" add y'
expect software-engineer 2 'C:\\Program\ Files\\Git\\cmd\\git.EXE add y'
expect software-engineer 0 '"C:/Program Files/Git/cmd/git.exe" status'
expect software-engineer 0 'LC_ALL=C LANG=en_US.UTF-8 git status'
expect software-engineer 0 'git diff --stat'
expect software-engineer 0 'git -C x log -1'

# A heredoc whose delimiter is quoted whole, fed to cat or tee alone with one > or >> into the agent's own folder of the
# scratchpad, is data bash never runs, so only its command line, without the file it writes, is read for git and gh:
# a body that names them passes, and so does a file whose name holds either. Any other heredoc is read whole, as
# before, so git or gh in it is refused: one into any other file, the hooks and settings git and Claude Code run among
# them, or into another agent's folder, or from a call that names no scratchpad or no agent; an unquoted one, one fed to
# a shell, a pipe or git, one with a stream number before its >, one whose command line bash carries on to the next
# line, one with no closing line or a line after it. And git or gh as the command is refused.
note=$'Run `git add .` and git commit, on GitHub, with gh pr create and GH_TOKEN, a digit\n$(git push)\n'
said=$'Run git add . on GitHub, a digit\n'
pushed=$'#!/bin/sh\ngit push origin HEAD\n'
for who in ${sample% untyped}; do
    own="$scratch/agents/${who,,}"
    expect "$who" 0 "cat > $own/N7.md <<'EOF'"$'\n'"${note}EOF"
    expect "$who" 0 "tee >> $own/N7.md <<\"EOF\""$'\n'"${note}EOF"$'\n'
    expect "$who" 0 "cat <<\\EOF > $own/plans/N7.md"$'\n'"${note}EOF"
    expect "$who" 0 "cat > $own/git-notes.md <<'EOF'"$'\n'"hi"$'\n'"EOF"
    expect "$who" 0 "cat > '$own/gh/N7 draft.md' <<'EOF'"$'\n'"${note}EOF"
    expect "$who" alone "cat <<\\EOF > docs/N7.md"$'\n'"${said}EOF"
    expect "$who" alone "cat > docs/git-notes.md <<'EOF'"$'\n'"hi"$'\n'"EOF"
    for target in .githooks/pre-commit .claude/hooks/x.sh .claude/settings.json "$scratch/agents/someone-else/N7.md" \
        "$own" "$own/../x/N7.md" "$scratch/N7.md" "$own/\$X" "$own/*.md"; do
        expect "$who" alone "cat > $target <<'EOF'"$'\n'"${pushed}EOF"
    done
    expect "$who" alone "cat 1> $own/N7.md <<'EOF'"$'\n'"${said}EOF"
    expect "$who" alone "git > $own/N7.md <<'EOF'"$'\n'"${said}EOF"
    expect_gh "$who" Bash "gh > $own/N7.md <<'EOF'"$'\n'"hi"$'\n'"EOF"
done
expect untyped alone "cat > $scratch/agents/untyped/N7.md <<'EOF'"$'\n'"${said}EOF"
pad='' expect software-engineer alone "cat > $scratch/agents/software-engineer/N7.md <<'EOF'"$'\n'"${said}EOF"
for who in $sample; do
    expect "$who" alone "cat > $scratch/N7.md <<EOF"$'\n'"${said}EOF"
    expect "$who" alone "bash <<'EOF'"$'\n'"${said}EOF"
    expect "$who" alone "cat <<'EOF' | bash"$'\n'"${said}EOF"
    expect "$who" alone "cat -n > x <<'EOF'"$'\n'"${said}EOF"
    expect "$who" alone "cat > x <<'EOF'"$'\n'"hi"$'\n'"EOF"$'\n'"git add ."
    expect "$who" alone "cat > x <<'EOF' \\"$'\n'"; git add ."$'\n'"EOF"
    expect "$who" alone "cat > x <<'EOF' 'a"$'\n'"'; git add ."$'\n'"EOF"
    expect "$who" alone "cat > x <<'EOF'"$'\n'"${said}"
    expect "$who" alone "cat >#<<'EOF'"$'\n'"${said}EOF"
    expect "$who" 2 "cat > x <<'EOF' # don't"$'\n'"${said}EOF"
    expect "$who" alone "cat > .git/config <<'EOF'"$'\n'"[core]"$'\n'"EOF"
    expect_gh "$who" Bash "cat > x <<EOF"$'\n'"the session runs gh pr create"$'\n'"EOF"
    expect_gh "$who" Bash "gh api x > y <<'EOF'"$'\n'"hi"$'\n'"EOF"
done

# A heredoc whose command line this check can't read to its end, through an open ( or backquote, is read whole, as
# every command is: one that spells no git passes unread, as bash refuses it as a syntax error and runs nothing, and
# one that spells git is refused as a command this check can't read.
expect software-engineer 0 "cat > x( <<'EOF'"$'\n'"hi"$'\n'"EOF"
expect software-engineer 0 'echo $(cat <<'"'EOF'"$'\n'"hi"$'\n'"EOF"
expect software-engineer 0 'echo `cat <<'"'EOF'"$'\n'"hi"$'\n'"EOF"
expect software-engineer 2 "cat > x( <<'EOF'"$'\n'"git add ."$'\n'"EOF"

# Bash reads a $' quote otherwise than a plain one, \' inside it standing for a quote, so read_heredoc never takes a
# command line that holds one, and such a heredoc is read whole: here this check reads a quote that never ends, and
# refuses it as a command it can't read. It gets that far only because the hook reads every command with a $' in it as
# one that spells git, at the end of its gitish check, and that rule alone refuses $'\147it' push, git spelt in the
# quote's escapes, and the heredoc whose $'\' hides the line after it, ;$'\147it' push, which bash runs.
for who in software-engineer technical-writer; do
    expect "$who" alone "\$'\\147it' push"
    expect "$who" 2 "cat > a\$'\\'<<'EOF'"$'\n'"';git push"$'\n'"EOF"
    expect "$who" 2 "cat > a\$'\\'<<'EOF'"$'\n'"';\$'\\147it' push"$'\n'"EOF"
    expect "$who" alone "cat > $scratch/agents/$who/a\$'x' <<'EOF'"$'\n'"${said}EOF"
done
expect software-engineer 0 'cat .gitattributes && ls .githooks'
expect software-engineer 0 'curl -s https://github.com/x https://raw.githubusercontent.com/y'
expect software-engineer 0 'for f in a b; do bash "$f"; done'
expect software-engineer 0 'echo "$HOME" > out.txt'
expect Software-Engineer 2 'git add .'

# The rest of git's state-changing commands, and branch, tag, remote and config, which pass only when every word after
# them is one of their reading forms, so a reading option first doesn't carry a writing one in after it.
for cmd in 'git add --dry-run -- x' 'git stash' 'git stash push -m x' 'git stash pop' 'git reset --hard' \
    'git switch main' 'git checkout -- f' 'git restore f' 'git clean -fd' 'git rm f' 'git mv a b' 'git merge main' \
    'git pull' 'git rebase main' 'git apply x.patch' 'git update-index --assume-unchanged f' \
    'git update-ref refs/heads/x HEAD' 'git worktree add ../x' 'git branch -d x' 'git -c user.name=x log' \
    'git branch -v -D x' 'git branch -r -d origin/x' 'git branch -v newbranch' 'git branch -vv -m renamed' \
    'git branch -v -f other HEAD~1' 'git branch -v -u origin/x' 'git branch -v --unset-upstream' \
    'git branch -v --edit-description' 'git branch -v --del x' 'git branch -vD x' 'git remote -v remove origin' \
    'git remote -v update' 'git remote -v add x url' 'git remote --verbose rename a b' 'git tag -l -d v1' \
    'git config -l --unset x' 'git diff --ext-diff' 'git log --output=f'; do
    expect software-engineer 2 "$cmd"
done
for cmd in 'git branch -v' 'git branch -vv' 'git branch -a' 'git branch -r' 'git branch --list "feat*"' \
    'git branch --show-current' 'git branch --contains HEAD' 'git remote -v' 'git tag -l "v*"' \
    'git config --get user.email' 'git config --list' 'git stash list' 'git worktree list'; do
    expect software-engineer 0 "$cmd"
done

# git ls-remote passes only with its reading options. --upload-pack names the program git runs to list the refs, and
# git also takes its hidden alias --exec and any shorter spelling of either, so each is refused, before or after the
# repository; it has no -u, which is refused as an option it doesn't list. A repository in the scratchpad still
# passes: upload-pack leaves out the settings of the repository it serves, as git's own security note says.
for who in $sample; do
    says 2 "$who" "git ls-remote --upload-pack=\"touch $scratch/ran; git-upload-pack\" $scratch/r" \
        "$(program "--upload-pack=touch $scratch/ran; git-upload-pack")"
    says 2 "$who" "git ls-remote --upload-pack \"touch $scratch/ran\" $scratch/r" "$(program --upload-pack)"
    says 2 "$who" "git ls-remote --exec=\"touch $scratch/ran\" $scratch/r" "$(program "--exec=touch $scratch/ran")"
    says 2 "$who" "git ls-remote --exec \"touch $scratch/ran\" $scratch/r" "$(program --exec)"
    says 2 "$who" "git ls-remote --exe=x $scratch/r" "$(program --exe=x)"
    says 2 "$who" "git ls-remote --upload x $scratch/r" "$(program --upload)"
    says 2 "$who" 'git ls-remote --u=x origin' "$(program --u=x)"
    says 2 "$who" 'git ls-remote origin --upload-pack=x' "$(program --upload-pack=x)"
    says 2 "$who" 'git --no-pager ls-remote -q --upload-pack=x origin' "$(program --upload-pack=x)"
    says 2 "$who" 'git ls-remote -u x origin' "git ls-remote's option -u"
    says 2 "$who" 'git ls-remote --sort v:refname origin' "git ls-remote's option --sort"
    says 0 "$who" 'git log'
    says 0 "$who" 'git ls-remote origin'
    says 0 "$who" 'git ls-remote --heads origin'
    says 0 "$who" 'git ls-remote -t --refs origin "v*"'
    says 0 "$who" 'git ls-remote --get-url origin'
    says 0 "$who" 'git ls-remote -q --exit-code --symref --sort=v:refname --branches origin main'
    says 0 "$who" 'git ls-remote -o x --server-option=y origin'
    says 0 "$who" "git ls-remote $scratch/r"
done

# git grep's -O names a program git runs through a shell, and git takes it in every spelling its option parser reads:
# attached (-Osh), in a cluster after letters that take no value (-iOsh, -3Osh), and by its long name or any shorter
# start of it (--open-files-in=, --op=). So each is refused, and so are --output and --ext-diff shortened the same way,
# and a letter in a grep cluster that git grep's docs don't list. A letter after one that takes a value is that value.
for who in software-engineer code-reviewer; do
    says 2 "$who" 'git grep -Ox a' "$(tool grep -Ox)"
    says 2 "$who" "git grep -O'git commit -am x' -e a" "$(tool grep '-Ogit commit -am x')"
    says 2 "$who" 'git grep -iOx a' "$(tool grep -iOx)"
    says 2 "$who" 'git grep -inOsh a' "$(tool grep -inOsh)"
    says 2 "$who" 'git grep -3Ox a' "$(tool grep -3Ox)"
    says 2 "$who" 'git grep --open-files-in-pager=x a' "$(tool grep --open-files-in-pager=x)"
    says 2 "$who" 'git grep --open-files-in=x a' "$(tool grep --open-files-in=x)"
    says 2 "$who" 'git grep --op=x a' "$(tool grep --op=x)"
    says 2 "$who" 'git grep --o x a' "$(tool grep --o)"
    says 2 "$who" 'git diff --ext HEAD' "$(tool diff --ext)"
    says 2 "$who" 'git show --ext-d HEAD' "$(tool show --ext-d)"
    says 2 "$who" 'git log --outp=x' "$(tool log --outp=x)"
    says 2 "$who" 'git grep -iy a' "git grep's option -y in -iy, which this check doesn't list"
    says 0 "$who" 'git grep -n x'
    says 0 "$who" "git grep -nE '^.{121,}\$'"
    says 0 "$who" 'git grep -i -o -e x'
    says 0 "$who" 'git grep -eOops'
    says 0 "$who" 'git grep -A3 -B2 -C1 -m5 -3 -W x'
    says 0 "$who" 'git grep --or -e a -e b --only-matching'
    says 0 "$who" "git grep x -- '*.sh'"
    says 0 "$who" 'git diff --exit-code --no-ext-diff HEAD'
done

# A word is judged only as bash will hand it to git. bash expands a $ outside single quotes, and an unquoted brace,
# wildcard or parenthesis, and an unquoted # or ~ that starts a word, before git sees the word, so git grep's -O
# hidden in a brace, or a -C folder a brace turns into another, would pass a check reading the word as written: each
# is refused, and quoted in single quotes it is passed. A carriage return, which bash keeps inside a word, and a
# backslash before a line break, which bash joins into nothing, are refused too. A $ or a brace in a command that is
# no plain git call is still refused as one.
dollar='a $ outside single quotes, which bash expands before the program sees it (quote it in single quotes)'
for who in software-engineer code-reviewer; do
    says 2 "$who" 'git grep {-Ox,} a' "$(unquoted '{')"
    says 2 "$who" 'git grep {"-Osh",} -e a' "$(unquoted '{')"
    says 2 "$who" 'git grep {-Osh,} a' "$(unquoted '{')"
    says 2 "$who" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/{..,x}/{..,x}/AppData status' "$(unquoted '{')"
    says 2 "$who" 'git log -${X:-p}' "$dollar"
    says 2 "$who" 'git show "$REV"' "$dollar"
    says 2 "$who" 'git ls-files docs/adr/*.md' "$(unquoted '*')"
    says 2 "$who" 'git status #x' "$(started '#')"
    says 2 "$who" 'git -C ~/x status' "$(started '~')"
    says 2 "$who" $'git log\r-1' 'a carriage return, which bash keeps inside a word'
    says 2 "$who" $'git log \\\n-1' 'a backslash before a line break or at the end, which bash joins with what follows'
    says 0 "$who" "git grep '{-Ox,}' a"
    says 0 "$who" "git grep -e '{\"-Osh\",}'"
    says 0 "$who" 'git -C C:/Users/louis/RiderProjects/louis-agent-nagwag/src status'
    says 0 "$who" 'git log --grep=#57'
    says 0 "$who" 'git diff HEAD~1'
    says 0 "$who" "git rev-parse 'HEAD^{tree}'"
    says 0 "$who" 'git grep -n "a\$b"'
    says 0 "$who" "git ls-files 'docs/adr/*.md'"
done
expect software-engineer alone 'git status; $X'
expect software-engineer alone '{git,} status'

# The git commands the agent and skill files prescribe still pass.
for who in software-engineer technical-writer code-reviewer boundary-reviewer plan-reviewer; do
    says 0 "$who" "git grep -l LOUIS_UPDATE_GOLDEN -- '*.cs'"
    says 0 "$who" 'git status --short --untracked-files=all'
    says 0 "$who" 'git diff --name-only'
    says 0 "$who" 'git diff origin/main...HEAD'
    says 0 "$who" 'git rev-parse HEAD'
    says 0 "$who" 'git show abc1234:docs/x.md'
    says 0 "$who" "git grep -n -E -e '^.{121,}\$' --and --not -e 'https?://'"
done
says 0 plan-reviewer 'git rev-parse --git-dir'
says 0 plan-reviewer 'git rev-parse --git-common-dir'
for who in mechanical-reviewer electronics-reviewer; do
    says 0 "$who" 'git status --porcelain -- hardware/eye/electronics'
    says 0 "$who" 'git ls-files -- hardware/eye/electronics'
done

# Both guards let the same git through: check_git and the functions it calls are the same lines in each, their message
# aside, which each guard's refuse holds, so a door closed in one is closed in the other. They read a word, a heredoc
# and the agent's own folder of the scratchpad by the same lines too. Each still splits a command line its own way, so
# what holds one way only is held by test-read-only-agents.sh: a heredoc the read-only guard lets through, this hook
# reads by its command line alone too.
read_only_hook="$(dirname "$hook")/read-only-agents.sh"
for f in check_shell_char read_heredoc check_heredoc_feed read_scratchpad_dir place_own_folder in_own_folder \
    git_bash_path check_git check_git_option check_listing check_ls_remote; do
    total=$((total + 1))
    mine=$(sed -n "/^$f() {\$/,/^}\$/p" "$hook")
    theirs=$(sed -n "/^$f() {\$/,/^}\$/p" "$read_only_hook")
    if [ -z "$mine" ] || [ "$mine" != "$theirs" ]; then
        echo "WRONG: $f isn't the same lines in agent-git-read-only.sh and read-only-agents.sh"
        wrong=$((wrong + 1))
    fi
done

# git from PowerShell is refused for every agent, and a PowerShell command that spells no git passes.
for who in software-engineer technical-writer general-purpose untyped; do
    expect_ps "$who" 0 'dotnet test x'
    expect_ps "$who" 0 'Get-Content .github/workflows/ci.yml'
    expect_ps "$who" 0 'Get-ChildItem .githooks'
    expect_ps "$who" 0 'Select-String -Path docs/x.md -Pattern high'
    expect_ps "$who" 2 'git status'
    expect_ps "$who" 2 '& "C:/Program Files/Git/cmd/git.exe" add y'
    expect_ps "$who" 2 'git-credential-manager get'
    expect_ps "$who" 2 'headless-git.exe commit -m x'
    expect_ps "$who" 2 '& "g`it" commit -m x'
    expect_ps "$who" 2 '$env:GITHUB_PACKAGES_TOKEN = "x"'
    expect_ps "$who" 2 'Get-Content "$env:APPDATA/GitHub CLI/hosts.yml"'
    expect_ps "$who" 2 'Get-ChildItem "C:/Program Files/GitHub CLI"'
done

# gh is refused for every agent the hook judges, from Bash or PowerShell, in every form, a reading one too, and a word
# that only holds g and h passes.
for who in $sample; do
    for tool in Bash PowerShell; do
        expect_gh "$who" "$tool" 'gh pr merge 5'
        expect_gh "$who" "$tool" 'gh pr view 5'
        expect_gh "$who" "$tool" 'gh auth token'
        expect_gh "$who" "$tool" 'gh.exe api -X PUT repos/a/b/pulls/5/merge'
        expect_gh "$who" "$tool" 'gh'
        expect_gh "$who" "$tool" "g''h pr checkout 5"
        expect_gh "$who" "$tool" 'GH_TOKEN=x curl -s https://api.github.com/user'
    done
    expect_gh "$who" Bash '"/c/Program Files/GitHub CLI/gh.exe" pr merge 5'
    expect_gh "$who" Bash 'C:\\Program\ Files\\GitHub\ CLI\\gh.EXE auth token'
    expect_gh "$who" PowerShell '& "C:/Program Files/GitHub CLI/gh.exe" pr checkout 5'
    expect_gh "$who" PowerShell '& "C:\Program Files\GitHub CLI\gh.exe" api -X PUT repos/a/b/pulls/5/merge'
    expect_gh "$who" PowerShell 'g`h pr merge 5'
    expect_gh "$who" PowerShell '$env:GH_TOKEN'
    expect "$who" 0 'grep -rn high docs'
    expect "$who" 0 'cat ghost.txt'
done

# A command that names GitHub, or the feed's two settings, spells git, so it passes only as one plain git call; and a
# backtick between git's letters still spells it, so the command is read, and its open backquote refuses it.
for who in $sample; do
    expect "$who" alone 'GITHUB_PACKAGES_TOKEN=x dotnet restore'
    expect "$who" alone 'export GITHUB_PACKAGES_USERNAME=x GITHUB_PACKAGES_TOKEN=y'
    expect "$who" alone 'cat "$APPDATA/GitHub CLI/hosts.yml"'
    expect "$who" alone 'ls "/c/Program Files/GitHub CLI"'
    expect "$who" 2 'g`it commit -m x'
done

# git counts only where no letter or digit stands right before its g, since bash joins that letter into the same word,
# and no such word is git: digital, digit, legit and Logitech, in a URL or a path, spell no git, so a command that holds
# nothing else passes unread, from Bash or PowerShell. A letter after it still counts, since gitk, git-upload-pack and
# GitHub's settings and paths start that way. So do a quote, a backslash or a backtick before the g, and a $ and one
# digit, each of which bash can turn into a word of its own or into nothing, and a word of no git beside one that is.
for who in $sample; do
    expect "$who" 0 'curl -s https://www.pishop.co.za/store/raspberry-pi-digital-camera'
    expect "$who" 0 'echo digit'
    expect "$who" 0 'ls /c/tools/kicad/legit/footprints'
    expect "$who" 0 'cat C:/Users/louis/Logitech/Notes.txt'
    expect_ps "$who" 0 'Invoke-WebRequest https://www.pishop.co.za/store/raspberry-pi-digital-camera'
    expect_ps "$who" 0 'Get-Content C:/tools/kicad/Logitech/legit.txt'
    expect "$who" 2 'g"i"t add y'
    expect "$who" 2 'g\it add y'
    expect "$who" 2 '/usr/bin/git commit -m x'
    expect "$who" alone 'gitk --all'
    expect "$who" alone 'git-upload-pack .'
    expect "$who" alone 'legit git push'
    expect "$who" alone 'curl -s https://www.pishop.co.za/store/digital; git push'
    expect "$who" alone '$1git commit -m x'
    expect "$who" alone 'env -u x$IFS"git" commit -m x'
    expect "$who" alone 'env -u x`echo " "`git commit -m x'
    expect_ps "$who" 2 '& "C:/tools/legit/git.exe" commit -m x'
done

# A refusal that comes from the command spelling git names where it does, in a short piece of the command around it,
# never the whole command: the word that holds it, at most twelve characters either side.
says 2 software-engineer 'ls .git && echo digital' 'The command counts as git because it spells git at ".git".'
says 2 software-engineer 'curl -s https://www.pishop.co.za/store/digital; git push' 'spells git at "git"'
says 2 software-engineer 'g"i"t add y' 'spells git at "g"i"t"'
says 2 software-engineer '$1git commit -m x' 'spells git at "$1git"'
says 2 software-engineer 'cat "$APPDATA/GitHub CLI/hosts.yml"' 'spells git at ""$APPDATA/GitHub"'
says 2 software-engineer 'curl -s https://www.pishop.co.za/store/camera-module-git-edition' \
    'spells git at "mera-module-git-edition"'
says 2 software-engineer "\$'\\147it' push" "holds a \$' quote at \"\$'\\147it'\""
judge 2 'this PowerShell command spells git, or GitHub, at "headless-git.exe"' \
    "$(json 'headless-git.exe commit -m x' PowerShell software-engineer "$worktree")" 'PowerShell: headless-git.exe'
judge 2 'this PowerShell command spells git, or GitHub, at "git"' \
    "$(json 'Invoke-WebRequest https://www.pishop.co.za/digital; git status' PowerShell software-engineer "$worktree")" \
    'PowerShell: digital; git status'

# A backslash or a backtick followed by letters or digits is an escape a program can decode, as printf, echo -e and
# PowerShell decode \n, \012, \x0a or `n, into a line break or a space, so it counts before the g as a quote does: its
# letters are never joined into git's word. A word after one that runs into git, as C:\tools\legit does, counts again,
# and an escape with no git after it still passes.
for who in $sample; do
    expect "$who" alone "printf 'x\\ngit commit -am y' | bash"
    expect "$who" alone "printf 'x\\tgit push' | sh"
    expect "$who" alone "printf 'x\\012git push' | sh"
    expect "$who" alone "echo -e 'x\\x0agit push' | bash"
    expect "$who" alone "printf 'x\\u000agit push' | bash"
    expect "$who" alone "printf 'a\\tdigital\\n'"
    expect "$who" 0 "printf 'a\\tdata\\n'"
    expect_ps "$who" 2 'Invoke-Expression "echo x`ngit commit -am y"'
    expect_ps "$who" 2 'iex "x`rgit push"'
    expect_ps "$who" 2 'iex "x`0git push"'
    expect_ps "$who" 2 'Get-Content C:\tools\kicad\legit.txt'
    expect_ps "$who" 0 'Write-Output "a`tdata"'
done
says 2 software-engineer "printf 'x\\ngit commit -am y' | bash" "spells git at \"'x\\ngit\""
says 2 software-engineer "sh -c \"\$(printf 'x\\ngit push')\"" "spells git at \"'x\\ngit\""
judge 2 'this PowerShell command spells git, or GitHub, at "x`ngit"' \
    "$(json 'Invoke-Expression "echo x`ngit commit -am y"' PowerShell software-engineer "$worktree")" \
    'PowerShell: echo x`ngit'

# PowerShell's own `u{..} escape spells any letter while the command is parsed, as bash's $' quote does, so a
# PowerShell command that holds one is refused, whether it spells git or a check mark; a u{ with no backtick passes.
for who in $sample; do
    expect_ps "$who" 2 '& "`u{67}it" status'
    expect_ps "$who" 2 '& "`u{67}it" commit -m x'
    expect_ps "$who" 2 'Write-Output "`u{2713}"'
    expect_ps "$who" 2 "& \"\`u{67}it\" status # \$'x'"
    expect_ps "$who" 0 'Write-Output "u{2713}"'
done
judge 2 'this PowerShell command holds a `u{ escape at ""`u{67}it"", whose code can spell git' \
    "$(json '& "`u{67}it" status' PowerShell software-engineer "$worktree")" 'PowerShell: `u{67}it status'

# A call this hook can't read is refused.
raw 2 software-engineer '{"agent_type":"software-engineer","tool_name":"Bash"'
raw 2 software-engineer '{"agent_type":"software-engineer","tool_name":"Bash","tool_input":{"command":"git add \q"}}'
raw 2 software-engineer '{"agent_type":"software-engineer","tool_name":"Bash","tool_input":{"command":"echo \"open && git add y"}}'
raw 2 software-engineer '{"agent_type":"software-engineer","tool_name":"Bash","tool_input":{"command":"\u0067it add y"}}'
raw 2 'agent with no agent_type' '{"agent_id":"a1","tool_name":"Bash"}'

# A command that fails inside one of the hook's functions stops it with the hook's own refusal, since its trap reaches
# into every function. Here bash starts with return switched off, through a BASH_ENV file, so a function's return
# fails: without the trap reaching in, the function ran on past it and refused for a reason of its own, or passed.
# The main session's call still passes, before any function runs.
broken="$(mktemp)"
trap 'show_errors; rm -f "$broken"' EXIT
printf 'enable -n return\n' > "$broken"
for cmd in 'git log' 'git status --short' 'git grep -n x'; do
    for who in software-engineer code-reviewer; do
        export BASH_ENV="$broken"
        says 2 "$who" "$cmd" "Refused: the git check of the $who failed to run"
        unset BASH_ENV
        says 0 "$who" "$cmd"
    done
done
export BASH_ENV="$broken"
raw 0 - '{"tool_name":"Bash","tool_input":{"command":"git commit -m x"}}'
unset BASH_ENV

# The contract: every git command a case lets run, with no operator in it, is handed to bash with printf in git's
# place, which only prints the words bash would pass, in two shell states: one with no expansion at all, X unset and
# an empty folder, and one with brace and wildcard expansion on, X set, another HOME, and a folder holding files named
# -delete and a, which a wildcard would match. A word the guard reads as written comes out the same in both, and a
# comment would drop the last word, =end=. Only printf runs, on the suite's own case text. A command that spells no
# git is never read by the hook, so it isn't held to this.
states="$(mktemp -d)"
trap 'show_errors; rm -f "$broken"; rm -rf "$states"' EXIT
mkdir "$states/plain" "$states/planted"
: > "$states/planted/-delete"
: > "$states/planted/a"
declare -A contracted=()
for command in "${passing[@]}"; do
    [ -z "${contracted[$command]:-}" ] || continue
    contracted[$command]=1
    [[ "${command,,}" == *git* ]] || continue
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

# The heredocs: every case the hook lets run that writes a heredoc into the agent's own folder is handed to bash, in a
# folder of its own put in the own folder's place, with PATH empty, so no program runs but the stand-in cat and tee,
# shell functions that say how many words they got and copy their input to the file. Bash must give them no word and
# say nothing else, the file must hold the case's lines between its first and its last, byte for byte, and no other
# file may appear. Only the stand-ins run, on the suite's own case text.
stand_in='cat() { printf "args=%s\n" "$#" >&2; local x; IFS= read -r -d "" x; printf "%s" "$x"; }; tee() { cat "$@"; }'
for ((p = 0; p < ${#passing[@]}; p++)); do
    command="${passing[p]}"
    own="$scratch/agents/${passing_who[p],,}"
    first="${command%%$'\n'*}"
    [[ "$first" == *'<<'* && "$first" == *"$own/"* && "$command" == *$'\n'* ]] || continue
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
