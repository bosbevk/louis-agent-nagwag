#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools (.claude/settings.json, PreToolUse), and acts
# only on the investigator agent's: a subagent's call carries its agent_type, and every other call passes at once.
#
# The investigator runs in the main checkout, so it sees the branch and a plan not yet committed. Taking its Write
# and Edit tools away doesn't stop a shell command from writing there, so this hook judges every command before it
# runs. A command passes only when each of its parts is a program on the read list below, used in a way that reads.
# The one place it may write is the session's scratchpad, for a page or a data sheet it downloads. It runs no code:
# no interpreter, no build, no test, no probe.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the call run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-investigator-read-only.sh beside it.

trap 'echo "Refused: the investigator read-only check failed to run, so the command is refused." >&2; exit 2' ERR
set -o pipefail

refuse() {
    echo "Refused: the investigator only reads (.claude/hooks/investigator-read-only.sh), and $1 could change something. Read with Read, Grep or a read-only git command; a download goes only into the scratchpad your brief names; a probe that runs code is named in your report for the session to run." >&2
    exit 2
}

raw="$(cat)"

# Only the investigator's calls are judged. Its name is matched as JSON writes it, so a command's own text, whose
# quotes arrive escaped, can't pose as it.
[[ "$raw" =~ \"agent_type\"[[:space:]]*:[[:space:]]*\"investigator\" ]] || exit 0

# The tool's name, then the command's JSON string, decoded. An escape this can't read is refused.
[[ "$raw" =~ \"tool_name\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]] || refuse "a call with no tool name"
[ "${BASH_REMATCH[1]}" = "Bash" ] || refuse "the tool ${BASH_REMATCH[1]}"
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
            *) refuse "a command with an escape this check doesn't read" ;;
        esac
    else
        command+="$c"
    fi
    i=$((i + 1))
done

# Nothing that runs a second command inside the first, or writes from a heredoc.
case "$command" in
    *'`'* | *'$('* | *'<('* | *'>('*) refuse "a command or process substitution" ;;
esac
heredoc="${command//<<</}"
[[ "$heredoc" != *'<<'* ]] || refuse "a heredoc"

# Split the command into words and operators, the way the shell does: quotes keep their contents together.
tokens=()
kinds=()
word=""
have=false
quote=""
n=${#command}
i=0
flush() { if $have; then tokens+=("$word"); kinds+=(w); fi; word=""; have=false; }
while [ $i -lt $n ]; do
    c="${command:i:1}"
    if [ "$quote" = "'" ]; then
        if [ "$c" = "'" ]; then quote=""; else word+="$c"; fi
    elif [ "$quote" = '"' ]; then
        if [ "$c" = '"' ]; then
            quote=""
        elif [ "$c" = '\' ] && [ $((i + 1)) -lt $n ]; then
            i=$((i + 1)); word+="${command:i:1}"
        else
            word+="$c"
        fi
    else
        case "$c" in
            "'" | '"') quote="$c"; have=true ;;
            '\') i=$((i + 1)); word+="${command:i:1}"; have=true ;;
            ' ' | $'\t' | $'\r') flush ;;
            $'\n') flush; tokens+=(";"); kinds+=(o) ;;
            ';' | '|' | '&' | '<' | '>')
                flush
                op="$c"
                while [ $((i + 1)) -lt $n ] && [[ "${command:i+1:1}" == [\;\|\&\<\>] ]]; do
                    i=$((i + 1)); op+="${command:i:1}"
                done
                tokens+=("$op"); kinds+=(o) ;;
            *) word+="$c"; have=true ;;
        esac
    fi
    i=$((i + 1))
done
[ -z "$quote" ] || refuse "a command with an open quote"
flush

in_scratchpad() {
    local p="${1//\\//}"
    p="${p,,}"
    case "$p" in *..* | *'$'* | *'~'*) return 1 ;; esac
    case "$p" in */appdata/local/temp/claude/* | /tmp/claude/*) return 0 ;; esac
    return 1
}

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
        case "$x" in --output* | -O | --open-files-in-pager* | --ext-diff) refuse "git $sub writing out or running a tool" ;; esac
    done
    case "$sub" in
        log | show | diff | status | grep | ls-files | ls-tree | ls-remote | rev-parse | rev-list | blame | cat-file | \
            merge-base | describe | shortlog | for-each-ref | name-rev | show-ref | whatchanged) return 0 ;;
    esac
    local first="${o[0]:-}"
    case "$sub:$first" in
        branch:--list | branch:-l | branch:-a | branch:-r | branch:-v | branch:-vv | branch:--show-current | \
            branch:--contains | branch:--merged | tag:--list | tag:-l | tag:--contains | tag:--points-at | \
            remote:-v | remote:--verbose | config:--get | config:--get-all | config:--get-regexp | config:--list | \
            config:-l | worktree:list | stash:list) return 0 ;;
    esac
    refuse "git $sub"
}

check_gh() {
    local -a a=("$@")
    [ ${#a[@]} -gt 0 ] || refuse "gh with no command"
    if [ "${a[0]}" = "api" ]; then
        local k
        for ((k = 0; k < ${#a[@]}; k++)); do
            case "${a[k]}" in
                -f | -F | --field | --raw-field | --input | --field=* | --raw-field=* | --input=*) refuse "gh api sending data" ;;
                -X | --method) [ "${a[k+1]^^}" = "GET" ] || refuse "gh api with a method other than GET" ;;
                --method=*) [ "${a[k]#--method=}" = "GET" ] || refuse "gh api with a method other than GET" ;;
            esac
        done
        return 0
    fi
    case "${a[0]}:${a[1]:-}" in
        pr:view | pr:list | pr:diff | pr:checks | issue:view | issue:list | run:view | run:list | repo:view | \
            release:view | release:list | search:*) return 0 ;;
    esac
    refuse "gh ${a[0]} ${a[1]:-}"
}

check_curl() {
    local -a a=("$@")
    local k
    for ((k = 0; k < ${#a[@]}; k++)); do
        case "${a[k]}" in
            -d | --data* | -F | --form* | -T | --upload-file* | -K | --config* | -O | --remote-name* | -J | \
                --remote-header-name) refuse "curl ${a[k]}" ;;
            -X | --request) [ "${a[k+1]^^}" = "GET" ] || refuse "curl with a method other than GET" ;;
            -o | --output | -D | --dump-header | -c | --cookie-jar | --trace | --trace-ascii | --stderr)
                k=$((k + 1))
                [ "${a[k]:-}" = "-" ] || in_scratchpad "${a[k]:-}" || refuse "curl writing outside the scratchpad" ;;
        esac
    done
}

check_segment() {
    local -a w=("$@")
    while [ ${#w[@]} -gt 0 ] && [[ "${w[0]}" =~ ^(MSYS_NO_PATHCONV|LC_ALL|LANG)=[A-Za-z0-9_.-]*$ ]]; do
        w=("${w[@]:1}")
    done
    [ ${#w[@]} -gt 0 ] || return 0
    case "${w[0]}" in *=* | *'$'*) refuse "a program named by a variable or an assignment, ${w[0]}" ;; esac
    local p="${w[0]//\\//}"
    p="${p##*/}"
    p="${p,,}"
    p="${p%.exe}"
    local -a a=("${w[@]:1}")
    local x files
    case "$p" in
        cat | head | tail | grep | egrep | fgrep | rg | ls | wc | sort | uniq | cut | tr | nl | column | diff | cmp | \
            comm | file | stat | basename | dirname | realpath | pwd | echo | printf | date | true | false | test | '[' | \
            which | type | fold | sha256sum | md5sum | od | xxd | strings | cd | jq) return 0 ;;
        sed)
            for x in "${a[@]}"; do
                case "$x" in -i* | --in-place*) refuse "sed -i" ;; esac
                if [[ "$x" != -* && "$x" =~ (^|[\;\}[:space:]/])[wWeR][[:space:]]*[^[:space:]] ]]; then
                    refuse "sed writing a file or running a command"
                fi
            done
            return 0 ;;
        awk)
            for x in "${a[@]}"; do
                if [[ "$x" =~ \>|\||system|getline ]]; then refuse "awk writing, piping or running a command"; fi
            done
            return 0 ;;
        find)
            for x in "${a[@]}"; do
                case "$x" in -delete | -exec | -execdir | -ok | -okdir | -fprint | -fprint0 | -fprintf | -fls)
                    refuse "find that deletes, writes or runs a command" ;;
                esac
            done
            return 0 ;;
        git) check_git "${a[@]}" ;;
        gh) check_gh "${a[@]}" ;;
        curl) check_curl "${a[@]}" ;;
        pdftotext)
            files=()
            for x in "${a[@]}"; do [[ "$x" == -* ]] || files+=("$x"); done
            if [ ${#files[@]} -ge 2 ] && [ "${files[1]}" != "-" ]; then
                in_scratchpad "${files[1]}" || refuse "pdftotext writing outside the scratchpad"
            fi
            return 0 ;;
        mkdir | rm)
            files=()
            for x in "${a[@]}"; do [[ "$x" == -* ]] || files+=("$x"); done
            [ ${#files[@]} -gt 0 ] || refuse "$p with nothing named"
            for x in "${files[@]}"; do in_scratchpad "$x" || refuse "$p outside the scratchpad"; done
            return 0 ;;
        dotnet)
            case "${a[0]:-}" in --info | --version | --list-sdks | --list-runtimes) return 0 ;; esac
            refuse "dotnet ${a[0]:-}" ;;
        *) refuse "the program $p" ;;
    esac
}

segment=()
for ((t = 0; t < ${#tokens[@]}; t++)); do
    tok="${tokens[t]}"
    if [ "${kinds[t]}" = w ]; then
        # A lone digit before a redirection is the stream it redirects, not a word of the command.
        if [[ "$tok" =~ ^[0-9]$ && "${kinds[t+1]:-}" = o && "${tokens[t+1]}" == *'>'* ]]; then
            continue
        fi
        segment+=("$tok")
        continue
    fi
    case "$tok" in
        ';' | '|' | '&&' | '||')
            check_segment "${segment[@]}"
            segment=() ;;
        *)
            if [[ "$tok" == *'>'* ]]; then
                target="${tokens[t+1]:-}"
                if [[ "$tok" == *'&' && "$target" =~ ^[0-9-]$ ]] || [ "$target" = "/dev/null" ] || in_scratchpad "$target"; then
                    :
                else
                    refuse "a redirection to ${target:-nothing}"
                fi
                t=$((t + 1))
            elif [ "$tok" = '<' ] || [ "$tok" = '<<<' ]; then
                t=$((t + 1))
            else
                refuse "the operator $tok, such as a command sent to the background"
            fi ;;
    esac
done
check_segment "${segment[@]}"
exit 0
