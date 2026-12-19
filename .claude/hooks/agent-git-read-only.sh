#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools (.claude/settings.json, PreToolUse), and judges
# every subagent's: a call that carries an agent_type, whatever agent it names, on a list or not, and a call that
# carries an agent_id with no agent_type, as a fork's might. The main session's call carries neither, and passes at
# once. Claude can't start a fork at all, since settings.json's permissions deny Agent(fork).
#
# Only the session that started an agent stages and commits. The agents' own words already say so; this hook holds it
# whether they read them or not. It judges only git. A command that spells git passes only as one plain git call of
# its own: the whole command is git, by its name or its full path, with nothing in front but MSYS_NO_PATHCONV, LC_ALL
# or LANG set to a plain value, the read-only guard's three, and git's subcommand one that reads, from the list
# check_git holds below, a copy of the read-only guard's (read-only-agents.sh). Nothing else may be in the command: no
# other setting, since a GIT_CONFIG_ setting can make even git status run a program, and HOME or XDG_CONFIG_HOME can
# point git at a config file the agent wrote; no wrapper such as env, timeout, xargs or bash -c; no ;, &&, ||, |, & or
# second line; no redirection; no $( ), backquote, ( ) or heredoc. This is an allow-list, like the read-only guard's
# list of programs, so a new wrapper or a new way to set a variable needs no rule of its own. Each such refusal says to
# run git as a command of its own.
#
# A command spells git when, with the exact names in not_git removed, its text in lower case still holds g, i and t
# with only quotes or backslashes between them, or holds $'. So headless-git.exe commit, which runs git, spells it. A
# command that spells no git, such as dotnet test, passes, unless one of its programs is named by a variable, such as
# $a$b status, which could run git without spelling it; every command is read for that first.
#
# Two exceptions join git's reading forms, each only as the whole command with nothing in front. The reviewers in
# fetchers may run exactly git fetch origin main, which moves only origin/main. The plan reviewer may run exactly
# git checkout --detach and a commit of 7 to 40 hex characters. The plan reviewer's two pass only when the hook's cwd
# isn't $CLAUDE_PROJECT_DIR, the two compared as Git Bash spells a path, since it works in a worktree of its own and
# must never move the main checkout; its git -C is refused. A PowerShell command that names git is refused, since git
# is read from Bash, where this hook can parse it.
#
# It stops an honest slip, not a command built to hide git: a script file the agent wrote, a program that runs git
# itself, a program's name built while the command runs, text decoded and piped into a shell, and a setting made in an
# earlier call all get past it. A main session started with --agent carries an agent_type too, so its git is judged.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the call run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-agent-git-read-only.sh beside it.

raw="$(cat)"

# A call with neither agent_type nor agent_id, the main session's, passes here, before any function is defined, so a
# mistake further down never refuses the session's own commands. Each key is matched as JSON writes it, so a command's
# own text, whose quotes arrive escaped, can't pose as it.
[[ "$raw" =~ \"agent_(type|id)\"[[:space:]]*: ]] || exit 0

# The reviewers that may fetch main, on one line.
fetchers="code-reviewer boundary-reviewer plan-reviewer"

# The exact names that hold g, i and t but aren't git, removed before a command is read for git.
not_git=".gitignore .gitattributes .githooks .github github.com githubusercontent.com agent-git-read-only.sh"

# The agent, in lower case, since Claude Code resolves an agent's name without regard to case.
agent="agent with no agent_type"
if [[ "$raw" =~ \"agent_type\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]]; then agent="${BASH_REMATCH[1],,}"; fi

trap 'echo "Refused: the git check of the $agent failed to run (.claude/hooks/agent-git-read-only.sh), so the command is refused." >&2; exit 2' ERR
set -o pipefail

refuse() {
    echo "Refused: the $agent never changes git's state (.claude/hooks/agent-git-read-only.sh), and $1 would or could. The session that started you stages and commits. Read git with a read-only command such as git status, git diff or git log." >&2
    exit 2
}

refuse_alone() {
    echo "Refused: the $agent runs git only as one plain git call (.claude/hooks/agent-git-read-only.sh), and $1 isn't one: run git as a command of its own, with nothing after it and nothing in front but MSYS_NO_PATHCONV, LC_ALL or LANG, and anything else in a call of its own." >&2
    exit 2
}

refuse_variable() {
    echo "Refused: the $agent names its programs (.claude/hooks/agent-git-read-only.sh), and $1 is a program named by a variable, which could run git without spelling it. Name the program itself." >&2
    exit 2
}

# The tool's name, then the command's JSON string, decoded. An escape this can't read is refused.
[[ "$raw" =~ \"tool_name\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]] || refuse "a call with no tool name"
tool="${BASH_REMATCH[1]}"
case "$tool" in Bash | PowerShell) ;; *) refuse "the tool $tool" ;; esac
[[ "$raw" =~ \"command\"[[:space:]]*:[[:space:]]*\" ]] || refuse "a call with no command"
rest="${raw#*\"command\"}"
rest="${rest#*\"}"
command=""
i=0
while :; do
    c="${rest:i:1}"
    [ -n "$c" ] || refuse "a command that doesn't end"
    if [ "$c" = '"' ]; then break; fi
    if [ "$c" = '\' ]; then
        i=$((i + 1))
        case "${rest:i:1}" in
            '"') command+='"' ;;
            '\') command+='\' ;;
            '/') command+='/' ;;
            n) command+=$'\n' ;;
            t) command+=$'\t' ;;
            r) command+=$'\r' ;;
            b | f) command+=' ' ;;
            u)
                # A letter below 128 is decoded, so g is still a g; anything above can't spell git.
                hex="${rest:i+1:4}"
                [[ "$hex" =~ ^[0-9a-fA-F]{4}$ ]] || refuse "a command with an escape this check doesn't read"
                if [[ "$hex" =~ ^00[1-7] ]]; then
                    printf -v ch '%b' "\\x${hex:2:2}"; command+="$ch"
                else
                    command+='?'
                fi
                i=$((i + 4)) ;;
            *) refuse "a command with an escape this check doesn't read" ;;
        esac
    else
        command+="$c"
    fi
    i=$((i + 1))
done

if [ "$tool" = PowerShell ]; then
    if [[ "${command,,}" =~ (^|[^a-z0-9_.-])git(\.exe)?([^a-z0-9_.-]|$) ]]; then
        echo "Refused: the $agent reads git only from the Bash tool, where .claude/hooks/agent-git-read-only.sh can check it, and this PowerShell command runs git. Run git from Bash, as a command of its own; the session that started you stages and commits." >&2
        exit 2
    fi
    exit 0
fi

# Split a command into words and operators, the way the shell does: quotes keep their contents together, and a
# $( ), a backquote or a ( ) starts a command of its own, so it ends the one before as a ; does.
cut() { flush; tokens+=(";"); kinds+=(o); }
flush() { if $have; then tokens+=("$word"); kinds+=(w); fi; word=""; have=false; }
tokenize() {
    local s="$1" n=${#1} k=0 quote="" stack="" c op
    tokens=(); kinds=(); word=""; have=false
    while [ $k -lt $n ]; do
        c="${s:k:1}"
        if [ "$quote" = "'" ]; then
            if [ "$c" = "'" ]; then quote=""; else word+="$c"; fi
        elif [ "$quote" = '"' ]; then
            if [ "$c" = '"' ]; then
                quote=""
            elif [ "$c" = '\' ] && [ $((k + 1)) -lt $n ]; then
                k=$((k + 1)); word+="${s:k:1}"
            elif [ "$c" = '`' ]; then
                cut; stack+="B"; quote=""
            elif [ "$c" = '$' ] && [ "${s:k+1:1}" = '(' ]; then
                k=$((k + 1)); cut; stack+="P"; quote=""
            else
                word+="$c"
            fi
        else
            case "$c" in
                "'" | '"') quote="$c"; have=true ;;
                '\') k=$((k + 1)); word+="${s:k:1}"; have=true ;;
                ' ' | $'\t' | $'\r') flush ;;
                $'\n') cut ;;
                '(') cut; stack+="u" ;;
                ')')
                    cut
                    if [ "${stack: -1}" = P ]; then quote='"'; fi
                    stack="${stack%?}" ;;
                '`')
                    cut
                    case "${stack: -1}" in
                        B) stack="${stack%?}"; quote='"' ;;
                        b) stack="${stack%?}" ;;
                        *) stack+="b" ;;
                    esac ;;
                ';' | '|' | '&' | '<' | '>')
                    flush
                    op="$c"
                    while [ $((k + 1)) -lt $n ] && [[ "${s:k+1:1}" == [\;\|\&\<\>] ]]; do
                        k=$((k + 1)); op+="${s:k:1}"
                    done
                    tokens+=("$op"); kinds+=(o) ;;
                *) word+="$c"; have=true ;;
            esac
        fi
        k=$((k + 1))
    done
    [ -z "$quote" ] && [ -z "$stack" ] || refuse "a command this check can't read to its end"
    flush
}

# A program's name as it runs: its last path part, in lower case, without .exe.
name_of() { name="${1//\\//}"; name="${name##*/}"; name="${name,,}"; name="${name%.exe}"; }

# git's options and subcommands that only read: a copy of read-only-agents.sh's check_git and check_listing, their
# message aside, kept identical so both hooks let the same git commands through.
check_git() {
    local -a a=("$@")
    local k=0 sub
    while [ $k -lt ${#a[@]} ] && [[ "${a[k]}" == -* ]]; do
        case "${a[k]}" in
            -C) k=$((k + 2)) ;;
            --no-pager | -P) k=$((k + 1)) ;;
            *) refuse "git's option ${a[k]}" ;;
        esac
    done
    [ $k -lt ${#a[@]} ] || refuse "git with no subcommand"
    sub="${a[k]}"
    local -a o=("${a[@]:k+1}")
    local x
    for x in "${o[@]}"; do
        case "$x" in
            --output* | -O | --open-files-in-pager* | --ext-diff) refuse "git $sub writing out or running a tool" ;;
        esac
    done
    case "$sub" in
        log | show | diff | status | grep | ls-files | ls-tree | ls-remote | rev-parse | rev-list | blame | cat-file | \
            merge-base | describe | shortlog | for-each-ref | name-rev | show-ref | whatchanged) return 0 ;;
    esac
    local first="${o[0]:-}"
    case "$sub:$first" in
        worktree:list | stash:list) return 0 ;;
        branch:?* | tag:*) check_listing "$sub" "${o[@]}"; return 0 ;;
        remote:-v | remote:--verbose) [ ${#o[@]} -eq 1 ] || refuse "git remote $first given more after it"; return 0 ;;
        config:--get | config:--get-all | config:--get-regexp | config:--list | config:-l)
            for x in "${o[@]:1}"; do [[ "$x" != -* ]] || refuse "git config $first with the option $x"; done
            return 0 ;;
    esac
    refuse "git $sub"
}

# git branch or git tag only when it lists: every word one of its listing options, the commit or object after
# --contains, --merged or --points-at, and a name only as a pattern beside an option that makes git list.
check_listing() {
    local sub="$1" k lists=false named=false
    local -a w=("${@:2}")
    for ((k = 0; k < ${#w[@]}; k++)); do
        case "$sub:${w[k]}" in
            branch:-v | branch:-vv | branch:-a | branch:-r | branch:--show-current) ;;
            branch:--list | branch:-l | tag:--list | tag:-l) lists=true ;;
            branch:--contains | branch:--merged | tag:--contains | tag:--points-at)
                lists=true
                k=$((k + 1))
                [[ "${w[k]:-}" != -* ]] || refuse "git $sub ${w[k - 1]} given ${w[k]}" ;;
            branch:-* | tag:-*) refuse "git $sub's option ${w[k]}" ;;
            *) named=true ;;
        esac
    done
    if $named && ! $lists; then refuse "git $sub given a name with no option that lists"; fi
    return 0
}

# One part of a command: past its settings and the shell's keywords, its program must not be named by a variable, and
# a bash -c's or an eval's words are read again as commands of their own.
check_program() {
    local -a w=("$@")
    local k
    while [ ${#w[@]} -gt 0 ]; do
        case "${w[0]}" in
            if | then | else | elif | do | while | until | '!' | '{' | '}' | time) w=("${w[@]:1}") ;;
            *) if [[ "${w[0]}" =~ ^[A-Za-z_][A-Za-z0-9_]*= ]]; then w=("${w[@]:1}"); else break; fi ;;
        esac
    done
    [ ${#w[@]} -gt 0 ] || return 0
    [[ "${w[0]}" != *'$'* ]] || refuse_variable "${w[0]}"
    name_of "${w[0]}"
    case "$name" in
        bash | sh | zsh | dash)
            for ((k = 1; k + 1 < ${#w[@]}; k++)); do
                if [[ "${w[k]}" =~ ^-[a-z]*c[a-z]*$ ]]; then queue+=("${w[k + 1]}"); fi
            done ;;
        eval) queue+=("${w[*]:1}") ;;
    esac
    return 0
}

# Every program in the command, read for one named by a variable, whether or not the command spells git.
queue=("$command")
for ((q = 0; q < ${#queue[@]}; q++)); do
    tokenize "${queue[q]}"
    segment=()
    for ((t = 0; t < ${#tokens[@]}; t++)); do
        tok="${tokens[t]}"
        if [ "${kinds[t]}" = w ]; then
            # A lone digit before a redirection is the stream it redirects, not a word of the command.
            if [[ "$tok" =~ ^[0-9]$ && "${kinds[t+1]:-}" = o && "${tokens[t+1]}" == *'>'* ]]; then continue; fi
            segment+=("$tok")
        elif [[ "$tok" == *'>'* || "$tok" == *'<'* ]]; then
            # A redirection's target is a file, not a word of the command.
            if [ "${kinds[t+1]:-}" = w ]; then t=$((t + 1)); fi
        else
            check_program "${segment[@]}"
            segment=()
        fi
    done
    check_program "${segment[@]}"
done

# A command that can't spell git, even split by quotes or backslashes, once the names that aren't git are gone, passes.
text="${command,,}"
for n in $not_git; do text="${text//"$n"/}"; done
gitish="g[\"'\\\\]*i[\"'\\\\]*t"
if ! [[ "$text" =~ $gitish ]] && [[ "$text" != *"\$'"* ]]; then exit 0; fi

# It spells git, so it must be one plain git call: words only, with nothing in front of git but the three settings.
tokenize "$command"
for ((t = 0; t < ${#tokens[@]}; t++)); do
    [ "${kinds[t]}" = w ] || refuse_alone "a command with ${tokens[t]} in it"
done
settings=0
while [ $settings -lt ${#tokens[@]} ] && [[ "${tokens[settings]}" =~ ^(MSYS_NO_PATHCONV|LC_ALL|LANG)=[A-Za-z0-9_.-]*$ ]]; do
    settings=$((settings + 1))
done
[ $settings -lt ${#tokens[@]} ] || refuse_alone "a command of settings alone"
name_of "${tokens[settings]}"
[ "$name" = git ] || refuse_alone "a command that starts with ${tokens[settings]}"
args=("${tokens[@]:settings+1}")

# A path as Git Bash spells it, in lower case: forward slashes, a drive letter as /c, one slash between parts and
# none at the end.
git_bash_path() {
    local p="${1//\\//}"
    while [[ "$p" == *//* ]]; do p="${p//\/\//\/}"; done
    if [[ "$p" =~ ^([A-Za-z]):(/.*)?$ ]]; then p="/${BASH_REMATCH[1]}${BASH_REMATCH[2]}"; fi
    while [ ${#p} -gt 1 ] && [ "${p: -1}" = / ]; do p="${p%/}"; done
    path="${p,,}"
}

# Whether the hook's cwd is a folder other than $CLAUDE_PROJECT_DIR. A cwd or a project folder missing, a path that
# isn't whole, or one with a . or .. part can't be told apart from the project folder, so it counts as that folder.
cwd_key='"cwd"[[:space:]]*:[[:space:]]*"(([^"\\]|\\[\\/])*)"'
outside_project() {
    [[ "$raw" =~ $cwd_key ]] || return 1
    local here="${BASH_REMATCH[1]}" project
    here="${here//\\\\//}"
    here="${here//\\\///}"
    [ -n "$here" ] && [ -n "${CLAUDE_PROJECT_DIR:-}" ] || return 1
    git_bash_path "$here"; here="$path"
    git_bash_path "$CLAUDE_PROJECT_DIR"; project="$path"
    [[ "$here" == /* && "$project" == /* ]] || return 1
    case "$here/" in */./* | */../*) return 1 ;; esac
    [ "$here" != "$project" ]
}

# The two exceptions, each only as the whole command.
form=""
if [ ${#args[@]} -eq 3 ] && [ "${args[0]}" = fetch ] && [ "${args[1]}" = origin ] && [ "${args[2]}" = main ]; then
    form=fetch
fi
if [ ${#args[@]} -eq 3 ] && [ "${args[0]}" = checkout ] && [ "${args[1]}" = --detach ] &&
    [[ "${args[2]}" =~ ^[0-9a-fA-F]{7,40}$ ]]; then
    form=checkout
fi
if [ "$form" = fetch ] && [[ "$agent" =~ ^(${fetchers// /|})$ ]]; then
    [ $settings -eq 0 ] || refuse_alone "git fetch origin main with a setting in front of it"
    [ "$agent" != plan-reviewer ] || outside_project || refuse "git fetch origin main in the main checkout"
    exit 0
fi
if [ "$form" = checkout ] && [ "$agent" = plan-reviewer ]; then
    [ $settings -eq 0 ] || refuse_alone "git checkout --detach with a setting in front of it"
    outside_project || refuse "git checkout --detach in the main checkout"
    exit 0
fi

# The plan reviewer reads git only where it stands, in its worktree.
if [ "$agent" = plan-reviewer ]; then
    for x in "${args[@]}"; do
        [[ "$x" == -* ]] || break
        [ "$x" != -C ] || refuse "git -C, which reads or moves another folder"
    done
fi

check_git "${args[@]}"
exit 0
