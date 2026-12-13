#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools (.claude/settings.json, PreToolUse), and acts
# only on the implementer agent's: a subagent's call carries its agent_type, and every other call passes at once.
#
# The implementer builds a step in the main checkout while the session that started it waits, and that session alone
# stages and commits (.claude/agents/implementer.md). The implementer's own words already say so; this hook holds it
# whether it reads them or not. It judges only git: a command that runs git, on any line or after any cd, &&, ;, |,
# $( or bash -c, passes only when git's subcommand reads, from the list check_git holds below, a copy of the
# investigator's (investigator-read-only.sh). After branch, tag, remote or config every word is checked against that
# subcommand's reading forms, so a reading option first can't carry a writing one in after it. Every other command,
# such as dotnet, passes. A PowerShell command that runs git is refused, since git is read from Bash, where this hook
# can parse it.
#
# It stops an honest slip, such as a git add or a git stash in the middle of a step, not a command built to hide git
# (a name spelt in an escape this doesn't read, or piped into a shell as text). A git word in a heredoc's body is read
# as a command, so such a heredoc is refused too.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the call run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-implementer-git-read-only.sh beside it.

trap 'echo "Refused: the implementer git check failed to run, so the command is refused." >&2; exit 2' ERR
set -o pipefail

refuse() {
    echo "Refused: the implementer never changes git's state (.claude/hooks/implementer-git-read-only.sh), and $1 would or could. The session that started you stages and commits. Read git with a read-only command such as git status, git diff or git log." >&2
    exit 2
}

raw="$(cat)"

# Only the implementer's calls are judged. Its name is matched as JSON writes it, so a command's own text, whose
# quotes arrive escaped, can't pose as it.
[[ "$raw" =~ \"agent_type\"[[:space:]]*:[[:space:]]*\"implementer\" ]] || exit 0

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
        echo "Refused: the implementer reads git only from the Bash tool, where .claude/hooks/implementer-git-read-only.sh can check it, and this PowerShell command runs git. Run the read-only git command from Bash; the session that started you stages and commits." >&2
        exit 2
    fi
    exit 0
fi

# A command that can't spell git, even split by quotes or backslashes, passes before any parsing.
gitish="g[\"'\\\\]*i[\"'\\\\]*t"
if ! [[ "${command,,}" =~ $gitish ]] && [[ "$command" != *"\$'"* ]]; then exit 0; fi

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

# git's options and subcommands that only read: a copy of investigator-read-only.sh's check_git and check_listing,
# their message aside, kept identical so both hooks let the same git commands through.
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

# One command: past its assignments and the shell's keywords, git is judged, a wrapper's git found, and a shell's
# words read again as commands of their own.
check_segment() {
    local -a w=("$@")
    local k
    while [ ${#w[@]} -gt 0 ]; do
        case "${w[0]}" in
            if | then | else | elif | do | while | until | '!' | '{' | '}' | time) w=("${w[@]:1}") ;;
            *) if [[ "${w[0]}" =~ ^[A-Za-z_][A-Za-z0-9_]*= ]]; then w=("${w[@]:1}"); else break; fi ;;
        esac
    done
    [ ${#w[@]} -gt 0 ] || return 0
    [[ "${w[0]}" != *'$'* ]] || refuse "a program named by a variable, ${w[0]}"
    name_of "${w[0]}"
    case "$name" in
        git) check_git "${w[@]:1}" ;;
        env | command | exec | nohup | xargs | sudo | nice | timeout | builtin | stdbuf | watch)
            for ((k = 1; k < ${#w[@]}; k++)); do
                name_of "${w[k]}"
                if [ "$name" = git ]; then check_git "${w[@]:k+1}"; return 0; fi
            done ;;
        find)
            for ((k = 1; k + 1 < ${#w[@]}; k++)); do
                case "${w[k]}" in -exec | -execdir | -ok | -okdir) queue+=("${w[*]:k+1}") ;; esac
            done ;;
        bash | sh | zsh | dash | eval | pwsh | powershell | cmd) queue+=("${w[@]:1}") ;;
    esac
    return 0
}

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
            check_segment "${segment[@]}"
            segment=()
        fi
    done
    check_segment "${segment[@]}"
done
exit 0
