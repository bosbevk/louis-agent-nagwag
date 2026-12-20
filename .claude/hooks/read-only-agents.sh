#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools (.claude/settings.json, PreToolUse), and acts
# only on the commands of the agents in the list judged, below: the investigator, the product manager, both
# architects, the AI, test, embedded and field engineers, and the mechanical and electronics reviewers. A subagent's
# call carries its agent_type, and every other call passes at once. Claude Code resolves an agent's name without
# regard to case, so the hook does too.
#
# These agents run in the main checkout, so they see the branch and a plan not yet committed. Five of them, the product
# manager, both architects and the AI and test engineers, hold Write and Edit, which agent-write-paths.sh keeps to their
# own folder of the scratchpad; this hook judges only Bash, and a Write or an Edit that ever reached it is refused by its
# tool's name. Neither that nor taking the tools away stops a shell command from writing in the checkout, so this hook
# judges every command before it runs.
# A command passes only when each of its parts is a program on the read list below, used in a way that reads. The one
# place they may write is strictly below their own folder of the session's scratchpad, <scratchpad>/agents/<agent>/,
# for a page or a data sheet they download. The scratchpad is the one Claude Code names in scratchpad_dir, a field of
# the call's own object read as JSON, so a field inside tool_input or a command's own text can't name another. It
# counts only given once, as a string, written with a drive letter, ending in scratchpad, with no ~, $, wildcard, brace
# or part of dots; with none named that way, they write nothing. They run no code: no interpreter, no build, no test,
# no probe. The two craft reviewers alone may also run the CAD tools, found on the PATH by their names: openscad, to
# render a part, with every output into their own folder or to stdout, and kicad-cli's sch erc and sch export, with
# every output into their own folder; neither with an option that writes elsewhere or runs a program. kicad-cli also
# writes the project's .kicad_prl beside the schematic it reads, whatever -o says, so the schematic it reads is a copy
# in their own folder, copied there with cat from the checked-out commit. Every program is
# named by its name alone, never a path, so a file written into the scratchpad can't run under the name of one on the
# list. The hook reads only a command's words, though, so a program found on the PATH that runs a file the agent wrote
# into the scratchpad still gets past it. A program reads its options in more spellings than a word check sees: getopt
# takes letters in a cluster, a value attached and a long name by any unique start of it, so sort, file and date take
# only the options their own --help names as reading, each long one whole, and a cluster's letters are read one by one,
# rg's and git grep's too. git may name one folder with -C, and only the project, a folder inside it, or the planning
# clone beside it, louis-planning, compared as Git Bash spells a path, and git never runs after a cd, which would point
# it at a folder that check never placed, since a repository built in the scratchpad runs a program of its own, through
# its core.fsmonitor, as soon as git status reads it; a word check still can't see a link inside those folders that
# leads elsewhere, nor a git subcommand that reaches another repository through its own argument.
#
# A word is judged only as bash will hand it to the program, since a check of a word bash then changes judges another
# word than the one that runs. So a $ outside single quotes, an unquoted brace, wildcard or parenthesis, and an
# unquoted # or ~ that starts a word, each of which bash expands or drops first, are refused, and so are a carriage
# return and a backslash before a line break or at the end; quoted in single quotes each is passed as written. Inside
# double quotes a backslash is dropped only before ", \ or $, as bash drops it, so a\..\x keeps its backslashes and its
# parts of dots; outside any quote it keeps the next character and is dropped. One to nine unquoted digits written
# straight against < or > name the stream the redirection takes, never a word; a longer run is refused, since bash
# hands a number past an int to the program as a word. Only bash's operators ; | && || > >> >& &> >| < and <<< are
# read, each written apart from the next: a run written together, such as |>, which bash reads as a pipe and then a
# redirection that starts the next command, is refused. check_shell_char judges each character, the same lines as
# the git guard's. A program that reads a word otherwise than its place suggests is read as it reads it:
# uniq and xxd write their last word when anything but an option stands before it, so only options may; rg reads a --
# given as an option's value and reads on, so every word of it is judged; bash's printf sets a variable with -v, so it
# takes no option; and curl fills a # in a file's name from the address and turns a { or [ in an address into several
# unless -g is given, so neither passes. bash's own tilde after an = in a word that looks like a setting, such as
# x=~/y, is beyond this check.
#
# A heredoc is read as bash reads it, and bash expands nothing in one whose delimiter is one plain word quoted whole, as
# <<'EOF', <<"EOF" or <<\EOF. So its body, every line after the command line up to the one that is exactly the
# delimiter, is data, set aside unjudged, and a draft's backquotes, $, braces and wildcards pass. Only cat or tee alone,
# with no option or other word, may take it, writing it with one plain > or >> into the agent's own folder, and nothing
# may follow the closing line but one line break. Every other heredoc is refused: one whose delimiter isn't quoted,
# whose body bash expands, <<-, a second heredoc or a here-string beside it, a delimiter beyond a plain word, a command
# line bash carries on to the next line, with a comment after the heredoc or with a $' quote, inside which bash reads \'
# as a quote, a stream number before the > or >>, which sends the body elsewhere than the file, 2> to the output with
# the file left empty, and no closing line. read_heredoc, check_heredoc_feed and the own folder's functions,
# read_scratchpad_dir, place_own_folder, in_own_folder and git_bash_path, are the same lines as the git guard's. Each
# guard still splits a command line its own way, so the guarantee runs one way, and test-read-only-agents.sh holds it:
# a heredoc this guard lets through, the git guard reads by its command line alone too.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the call run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-read-only-agents.sh beside it.

raw="$(cat)"

# A call with no agent_type, the main session's, passes here, before any function is defined, so a mistake further
# down never refuses the session's own commands. The key is matched as JSON writes it, so a command's own text, whose
# quotes arrive escaped, can't pose as it.
[[ "$raw" =~ \"agent_type\"[[:space:]]*: ]] || exit 0

# The agents this hook judges, on one line.
judged="investigator product-manager systems-architect software-architect ai-engineer test-engineer embedded-engineer field-engineer mechanical-reviewer electronics-reviewer"

# Only a judged agent's calls are judged, its name in any case of its letters and matched as JSON writes it, like the
# key above.
shopt -s nocasematch
[[ "$raw" =~ \"agent_type\"[[:space:]]*:[[:space:]]*\"(${judged// /|})\" ]] || exit 0
shopt -u nocasematch
agent="${BASH_REMATCH[1],,}"

# The judged agents that may also run the CAD tools, on one line.
cad_reviewers="mechanical-reviewer electronics-reviewer"

trap 'echo "Refused: the read-only check of the $agent failed to run (.claude/hooks/read-only-agents.sh), so the command is refused." >&2; exit 2' ERR
# -E carries the trap into every function, so a command that fails inside one refuses the call too.
set -Eo pipefail

# The agent's own folder of the session's scratchpad, spelled as Git Bash spells a path, and as Claude Code wrote it;
# both empty until it is read below, and when Claude Code named none this check can place.
own=""
own_shown=""

refuse() {
    local where="Claude Code named no scratchpad (scratchpad_dir), so no file can be written"
    if [ -n "$own" ]; then
        where="a download or any file goes only into your own folder of the session's scratchpad, $own_shown"
    fi
    echo "Refused: the $agent only reads (.claude/hooks/read-only-agents.sh), and $1 could change something. Read with Read, Grep or a read-only git command; $where; a probe that runs code is named in your report for the session to run." >&2
    exit 2
}

# A path as Git Bash spells it, in lower case: forward slashes, a drive letter as /c, and no slash at the end. Two
# slashes in a row stay, so a UNC path, \\host\share, never matches a folder on a drive. agent-git-read-only.sh holds
# the same lines.
git_bash_path() {
    local p="${1//\\//}"
    if [[ "$p" =~ ^([A-Za-z]):(/.*)?$ ]]; then p="/${BASH_REMATCH[1]}${BASH_REMATCH[2]}"; fi
    while [ ${#p} -gt 1 ] && [ "${p: -1}" = / ]; do p="${p%/}"; done
    path="${p,,}"
}

# A part of a path made only of dots and spaces, such as . or .., or .. with a space after it, which Windows trims, so
# a word check can't tell where it leads.
dot_part='/[. ]*\.[. ]*/'

# Claude Code's scratchpad_dir, into named, decoded, or left empty unless it is a field of the call's own object, given
# once, as a string whose only escapes are \\ and \". The input is walked a token at a time, as
# agent-model-by-difficulty.sh walks it, so a field inside tool_input, or a command's own text, can't pose as it.
# Inside a string \\ and \" are set aside first as bytes JSON never carries raw, so every quote left opens or closes a
# string. agent-git-read-only.sh holds the same lines.
read_scratchpad_dir() {
    local bs=$'\x01' q=$'\x02' rest stack="" expect=value key="" c s body lit count=0 kind="" value=""
    named=""
    [[ "$raw" != *"$bs"* && "$raw" != *"$q"* ]] || return 0
    rest="${raw//\\\\/$bs}"
    rest="${rest//\\\"/$q}"
    while [ -n "$rest" ]; do
        c="${rest:0:1}"
        case "$c" in
            ' ' | $'\t' | $'\n' | $'\r') rest="${rest:1}" ;;
            '{' | '[')
                case "$expect" in value | value_or_end) ;; *) return 0 ;; esac
                [ -n "$stack" ] || [ "$c" = '{' ] || return 0
                if [ "$stack" = '{' ] && [ "$key" = scratchpad_dir ]; then count=$((count + 1)); kind=other; fi
                stack+="$c"
                if [ "$c" = '{' ]; then expect=key_or_end; else expect=value_or_end; fi
                rest="${rest:1}" ;;
            '}' | ']')
                case "$c${stack: -1}$expect" in
                    '}{key_or_end' | '}{comma_or_end' | '][value_or_end' | '][comma_or_end') ;;
                    *) return 0 ;;
                esac
                stack="${stack%?}"
                expect=comma_or_end
                rest="${rest:1}" ;;
            ',')
                [ "$expect" = comma_or_end ] && [ -n "$stack" ] || return 0
                if [ "${stack: -1}" = '{' ]; then expect=key; else expect=value; fi
                rest="${rest:1}" ;;
            ':')
                [ "$expect" = colon ] || return 0
                expect=value
                rest="${rest:1}" ;;
            '"')
                s="${rest:1}"
                [[ "$s" == *'"'* ]] || return 0
                body="${s%%\"*}"
                rest="${s:${#body}+1}"
                case "$expect" in
                    key | key_or_end)
                        # A field of the call's own spelt in an escape could hide a second scratchpad_dir.
                        if [ "$stack" = '{' ] && [[ "$body" == *'\'* || "$body" == *"$bs"* || "$body" == *"$q"* ]]; then
                            return 0
                        fi
                        key="$body"
                        expect=colon ;;
                    value | value_or_end)
                        if [ "$stack" = '{' ] && [ "$key" = scratchpad_dir ]; then
                            count=$((count + 1)); kind=string; value="$body"
                        fi
                        expect=comma_or_end ;;
                    *) return 0 ;;
                esac ;;
            *)
                # true, false, null or a number.
                lit="${rest%%[!A-Za-z0-9.+-]*}"
                [[ "$lit" =~ ^(true|false|null|-?[0-9]+(\.[0-9]+)?([eE][+-]?[0-9]+)?)$ ]] || return 0
                case "$expect" in value | value_or_end) ;; *) return 0 ;; esac
                if [ "$stack" = '{' ] && [ "$key" = scratchpad_dir ]; then count=$((count + 1)); kind=other; fi
                expect=comma_or_end
                rest="${rest:${#lit}}" ;;
        esac
    done
    [ -z "$stack" ] && [ "$expect" = comma_or_end ] && [ "$count" -eq 1 ] && [ "$kind" = string ] || return 0
    [[ "$value" != *'\'* && "$value" != *"$q"* ]] || return 0
    named="${value//$bs/\\}"
}

# The agent's own folder of the scratchpad named, into own, spelled by git_bash_path, and into own_shown, as Claude
# Code wrote it with forward slashes; both stay empty unless the scratchpad is written with a drive letter, ends in
# scratchpad and holds no ~, $, wildcard, brace or part of dots. agent-git-read-only.sh holds the same lines.
place_own_folder() {
    local p="${named//\\//}" last
    [[ "$p" =~ ^[A-Za-z]:/ ]] || return 0
    case "$p" in *'~'* | *'$'* | *'*'* | *'?'* | *'['* | *'{'* | *'}'*) return 0 ;; esac
    [[ ! "/$p/" =~ $dot_part ]] || return 0
    while [ "${p: -1}" = / ]; do p="${p%/}"; done
    last="${p##*/}"
    [ "${last,,}" = scratchpad ] || return 0
    git_bash_path "$p"
    own="$path/agents/$agent"
    own_shown="$p/agents/$agent/"
}

# Whether a path is strictly below the agent's own folder of the scratchpad, so not the folder itself, the scratchpad
# or its agents folder. A $, a ~ or a wildcard could reach past it, and so could a brace, which the shell turns into
# words this check never read, .. among them, or a part of dots. agent-git-read-only.sh holds the same lines.
in_own_folder() {
    [ -n "$own" ] || return 1
    local p="${1//\\//}"
    case "$p" in *'~'* | *'$'* | *'*'* | *'?'* | *'['* | *'{'* | *'}'*) return 1 ;; esac
    [[ ! "/$p/" =~ $dot_part ]] || return 1
    git_bash_path "$p"
    [[ "$path" == "$own"/?* ]]
}

# The agent's own folder, read once, before any refusal names it.
read_scratchpad_dir
place_own_folder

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

# A heredoc read as bash reads it. Its command line is the first line, whose << stands outside any quote and before any
# # that starts a word, where bash's comment begins; its delimiter is one plain word quoted whole, as 'EOF', "EOF" or
# \EOF, so bash expands nothing in its body; and its body is every line after, up to the line that is exactly the
# delimiter, which ends the command but for one line break. It puts the command line, with the heredoc taken out, in
# here_line, left empty when the first line holds no <<, and names in here_fault what this check doesn't read: a $'
# quote, inside which bash reads \' as a quote where this check would read its end, a delimiter not quoted, whose body
# bash expands, <<-, a second heredoc or a here-string beside it, a delimiter beyond a plain word, a command line bash
# carries on to the next line or one with a comment after the heredoc, no closing line, or a line after it. The body is
# never judged, since bash hands it over as written. agent-git-read-only.sh holds the same lines.
read_heredoc() {
    local s="$1" first rest after word body k=0 c quote="" at=-1 count=0 carried=false commented=false ansi=false
    local quoted_word="^('([A-Za-z_][A-Za-z0-9_]*)'|\"([A-Za-z_][A-Za-z0-9_]*)\"|\\\\([A-Za-z_][A-Za-z0-9_]*))(.*)\$"
    local apart='^[[:blank:];|&<>]'
    here_line=""
    here_fault=""
    first="${s%%$'\n'*}"
    while [ $k -lt ${#first} ]; do
        c="${first:k:1}"
        if [ "$quote" = "'" ]; then
            [ "$c" != "'" ] || quote=""
        elif [ "$c" = '\' ]; then
            [ $((k + 1)) -lt ${#first} ] || carried=true
            k=$((k + 1))
        elif [ "$quote" = '"' ]; then
            [ "$c" != '"' ] || quote=""
        elif [ "$c" = '$' ] && [ "${first:k+1:1}" = "'" ]; then
            ansi=true
        elif [ "$c" = "'" ] || [ "$c" = '"' ]; then
            quote="$c"
        elif [ "$c" = '#' ] && [[ $k -eq 0 || "${first:k-1:1}" == [[:blank:]\;\|\&\<\>\(\)] ]]; then
            commented=true
            break
        elif [ "${first:k:3}" = '<<<' ]; then
            count=$((count + 1))
            k=$((k + 2))
        elif [ "${first:k:2}" = '<<' ]; then
            count=$((count + 1))
            at=$k
            k=$((k + 1))
        fi
        k=$((k + 1))
    done
    [ $at -ge 0 ] || return 0
    if $ansi; then
        here_fault="a heredoc's command line with a \$' quote, inside which bash reads \\' as a quote, not its end"
        return 0
    fi
    if [ $count -gt 1 ]; then
        here_fault="more than one heredoc, or a here-string beside one"
        return 0
    fi
    if [ -n "$quote" ] || $carried; then
        here_fault="a heredoc's command line that bash carries on to the next line, through an open quote or a backslash at its end"
        return 0
    fi
    if $commented; then
        here_fault="a heredoc's command line with a comment after it"
        return 0
    fi
    rest="${first:at+2}"
    if [ "${rest:0:1}" = - ]; then
        here_fault="a heredoc with <<-, whose tabs this check doesn't strip"
        return 0
    fi
    [[ "$rest" =~ ^[[:blank:]]*(.*)$ ]]
    rest="${BASH_REMATCH[1]}"
    if [[ "$rest" =~ ^[A-Za-z0-9_] ]]; then
        here_fault="a heredoc whose delimiter isn't quoted, so bash expands its body (quote it whole, as <<'EOF')"
        return 0
    fi
    word=""
    after=""
    if [[ "$rest" =~ $quoted_word ]]; then
        word="${BASH_REMATCH[2]}${BASH_REMATCH[3]}${BASH_REMATCH[4]}"
        after="${BASH_REMATCH[5]}"
    fi
    if [ -z "$word" ] || { [ -n "$after" ] && ! [[ "$after" =~ $apart ]]; }; then
        here_fault="a heredoc whose delimiter is more than one plain word, quoted whole as <<'EOF'"
        return 0
    fi
    # The lines after the command line, each behind its line break, with one line break at the end let go.
    body=""
    [ "$first" = "$s" ] || body=$'\n'"${s#*$'\n'}"
    body="${body%$'\n'}"
    if [[ "$body"$'\n' != *$'\n'"$word"$'\n'* ]]; then
        here_fault="a heredoc with no closing line $word"
        return 0
    fi
    if [[ "$body" != *$'\n'"$word" ]] || [[ "${body%$'\n'"$word"}"$'\n' == *$'\n'"$word"$'\n'* ]]; then
        here_fault="a line after the heredoc's closing $word"
        return 0
    fi
    here_line="${first:0:at} $after"
}

# A heredoc's command line, split into tokens and kinds once read_heredoc has taken the heredoc out: only cat or tee,
# by its name alone with no option or other word, and one > or >> with its file, which it puts in here_target.
# Anything else it names in here_fault. agent-git-read-only.sh holds the same lines.
check_heredoc_feed() {
    local k words=""
    here_target=""
    here_fault=""
    for ((k = 0; k < ${#tokens[@]}; k++)); do
        if [ "${kinds[k]}" = w ]; then
            words+="${words:+ }${tokens[k]}"
            continue
        fi
        case "${tokens[k]}" in
            '>' | '>>') ;;
            *) here_fault="a heredoc's command line with ${tokens[k]} in it"; return 0 ;;
        esac
        if [ -n "$here_target" ]; then
            here_fault="a heredoc's command line with more than one > or >>"
            return 0
        fi
        k=$((k + 1))
        here_target="${tokens[k]:-}"
        if [ "${kinds[k]:-}" != w ] || [ -z "$here_target" ]; then
            here_fault="a heredoc's command line with ${tokens[k - 1]} and no file after it"
            return 0
        fi
    done
    case "$words" in
        cat | tee) ;;
        *) here_fault="a heredoc fed to ${words:-nothing}, where only cat or tee alone, with no option, may take it"; return 0 ;;
    esac
    [ -n "$here_target" ] || here_fault="a heredoc fed to $words with no > or >> into a file"
}

# A heredoc whose delimiter is quoted is data bash hands over as written, so its body is set aside unjudged, and only
# its command line is read from here on, as the whole command. Anything about a heredoc this check doesn't read is
# refused.
read_heredoc "$command"
[ -z "$here_fault" ] || refuse "$here_fault"
fed=false
if [ -n "$here_line" ]; then
    command="$here_line"
    fed=true
fi

# Nothing that runs a second command inside the first, or holds a << that read_heredoc didn't take out.
case "$command" in
    *'`'* | *'$('* | *'<('* | *'>('*) refuse "a command or process substitution" ;;
esac
heredoc="${command//<<</}"
[[ "$heredoc" != *'<<'* ]] || refuse "a heredoc"

# One character of a command, judged as bash reads it before the program sees the word: given the quote it stands in
# (none, ' or "), whether its word has begun, and the character after it, it names in unsafe what would make bash hand
# over another word than the one this check reads, and leaves unsafe empty otherwise. A carriage return, which bash
# keeps inside a word, is named anywhere. Outside single quotes, so are a backslash before a line break or at the end,
# which bash joins with what follows, and a $, which bash expands. Outside any quote, so are a brace, a wildcard and a
# parenthesis, which bash expands, and a # or a ~ that starts a word, which bash reads as a comment or a home folder.
# A character a backslash keeps literal is never handed to it. agent-git-read-only.sh holds the same lines.
check_shell_char() {
    local c="$1" quote="$2" begun="$3" after="$4"
    unsafe=""
    if [ "$c" = $'\r' ]; then
        unsafe="a carriage return, which bash keeps inside a word"
        return 0
    fi
    [ "$quote" != "'" ] || return 0
    if [ "$c" = '\' ]; then
        case "$after" in
            '' | $'\n' | $'\r') unsafe="a backslash before a line break or at the end, which bash joins with what follows" ;;
        esac
        return 0
    fi
    if [ "$c" = '$' ]; then
        unsafe="a \$ outside single quotes, which bash expands before the program sees it (quote it in single quotes)"
        return 0
    fi
    [ -z "$quote" ] || return 0
    case "$c" in
        '{' | '}' | '*' | '?' | '[' | '(' | ')')
            unsafe="an unquoted $c, which bash expands before the program sees it (quote it in single quotes)" ;;
        '#' | '~')
            [ "$begun" = true ] ||
                unsafe="an unquoted $c at the start of a word, which bash reads as a comment or a home folder (quote it in single quotes)" ;;
    esac
    return 0
}

# Split the command into words and operators, the way the shell does: quotes keep their contents together, a
# backslash inside double quotes is dropped only before ", \ or $, and each character is judged by check_shell_char
# first. One to nine unquoted digits written straight against < or > are the stream the redirection names, so they are
# no word, and numbered says one was seen; a longer run is refused. A run of operator characters is one token here,
# judged whole below.
tokens=()
kinds=()
word=""
have=false
digits=true
numbered=false
quote=""
n=${#command}
i=0
flush() { if $have; then tokens+=("$word"); kinds+=(w); fi; word=""; have=false; digits=true; }
while [ $i -lt $n ]; do
    c="${command:i:1}"
    check_shell_char "$c" "$quote" "$have" "${command:i+1:1}"
    [ -z "$unsafe" ] || refuse "$unsafe"
    if [ "$quote" = "'" ]; then
        if [ "$c" = "'" ]; then quote=""; else word+="$c"; fi
    elif [ "$quote" = '"' ]; then
        if [ "$c" = '"' ]; then
            quote=""
        elif [ "$c" = '\' ] && [[ "${command:i+1:1}" == [\"\\\$] ]]; then
            i=$((i + 1)); word+="${command:i:1}"
        else
            word+="$c"
        fi
    else
        case "$c" in
            "'" | '"') quote="$c"; have=true; digits=false ;;
            '\') i=$((i + 1)); word+="${command:i:1}"; have=true; digits=false ;;
            ' ' | $'\t') flush ;;
            $'\n') flush; tokens+=(";"); kinds+=(o) ;;
            [0-9]) word+="$c"; have=true ;;
            ';' | '|' | '&' | '<' | '>')
                if $have && $digits && [[ "$c" == [\<\>] ]]; then
                    [ ${#word} -le 9 ] ||
                        refuse "the number $word written against $c, which bash hands to the program as a word once it passes an int"
                    word=""; have=false; numbered=true
                fi
                flush
                op="$c"
                while [ $((i + 1)) -lt $n ] && [[ "${command:i+1:1}" == [\;\|\&\<\>] ]]; do
                    i=$((i + 1)); op+="${command:i:1}"
                done
                tokens+=("$op"); kinds+=(o) ;;
            *) word+="$c"; have=true; digits=false ;;
        esac
    fi
    i=$((i + 1))
done
[ -z "$quote" ] || refuse "a command with an open quote"
flush

# git's -C, at most once, and only into the project, a folder inside it, or the planning clone beside it. A path with
# a ~, a $, a wildcard, a brace or a part of dots could lead past them, so it is refused before it is compared, and
# with no project folder named none can be placed. It walks git's options as check_git does, which judges the rest.
check_git_folder() {
    local -a a=("$@")
    local k=0 folder="" folders=0 slashed unplaced project planning
    while [ $k -lt ${#a[@]} ] && [[ "${a[k]}" == -* ]]; do
        if [ "${a[k]}" != -C ]; then k=$((k + 1)); continue; fi
        [ $((k + 1)) -lt ${#a[@]} ] || refuse "git -C with no folder after it"
        folder="${a[k + 1]}"
        folders=$((folders + 1))
        k=$((k + 2))
    done
    [ $folders -gt 0 ] || return 0
    [ $folders -eq 1 ] || refuse "git pointed at more than one folder with -C"
    slashed="/${folder//\\//}/"
    unplaced="git pointed at $folder, a path with a ~, a \$, a wildcard, a brace or a part of dots"
    case "$slashed" in *'~'* | *'$'* | *'*'* | *'?'* | *'['* | *'{'* | *'}'*) refuse "$unplaced" ;; esac
    [[ ! "$slashed" =~ $dot_part ]] || refuse "$unplaced"
    [ -n "${CLAUDE_PROJECT_DIR:-}" ] ||
        refuse "git pointed at $folder with no project folder named, since Claude Code set no CLAUDE_PROJECT_DIR"
    git_bash_path "$CLAUDE_PROJECT_DIR"
    project="$path"
    [[ "$project" == /?*/?* ]] || refuse "git pointed at $folder beside a project folder that isn't a whole path"
    planning="${project%/*}/louis-planning"
    git_bash_path "$folder"
    [ "$path" = "$project" ] || [[ "$path" == "$project"/* ]] || [ "$path" = "$planning" ] ||
        refuse "git pointed at $folder, a folder that isn't the project or the planning clone"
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
    for x in "${o[@]}"; do check_git_option "$sub" "$x"; done
    [ "$sub" != ls-remote ] || check_ls_remote "${o[@]}"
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

# One word after git's subcommand, refused when it could write a file or run a program in any spelling git's option
# parser takes: --output, --open-files-in-pager or --ext-diff by its whole name, by a longer name that starts with it,
# or by any shorter start of it, since git takes a long option by a unique start of its name; -O on its own; and, in a
# cluster of git grep's letters, -O, which runs its value through a shell, or a letter git grep's docs don't list. A
# grep letter that takes a value ends the cluster, the rest of the word being that value.
check_git_option() {
    local sub="$1" x="$2" name d j
    [ "$x" != -O ] || refuse "git $sub writing out or running a tool, with $x"
    if [[ "$x" == --?* ]]; then
        name="${x#--}"
        name="${name%%=*}"
        for d in output open-files-in-pager ext-diff; do
            if [[ "$d" == "$name"* || "$name" == "$d"* ]]; then refuse "git $sub writing out or running a tool, with $x"; fi
        done
        return 0
    fi
    if [ "$sub" != grep ] || [[ "$x" != -[!-]* ]]; then return 0; fi
    for ((j = 1; j < ${#x}; j++)); do
        case "${x:j:1}" in
            [aiIrwvhHEGPFnlLzocpWq0-9]) ;;
            [ABCefm]) return 0 ;;
            O) refuse "git $sub writing out or running a tool, with $x" ;;
            *) refuse "git $sub's option -${x:j:1} in $x, which this check doesn't list" ;;
        esac
    done
    return 0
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

# git ls-remote only with its reading options, each as its docs write it, the server option's value after -o. Its
# --upload-pack names the program git runs to list the refs, and git takes its hidden alias --exec, and any shorter
# spelling of either, as the same, so each is refused with every option this doesn't list.
check_ls_remote() {
    local -a w=("$@")
    local k x
    for ((k = 0; k < ${#w[@]}; k++)); do
        x="${w[k]}"
        case "$x" in
            --u* | --exe*) refuse "git ls-remote $x, which names a program for it to run" ;;
            -b | --branches | -t | --tags | -h | --heads | --refs | -q | --quiet | --exit-code | --get-url | --symref | \
                --sort=* | --server-option=*) ;;
            -o) k=$((k + 1)) ;;
            -*) refuse "git ls-remote's option $x" ;;
        esac
    done
}

check_curl() {
    # Only a plain download: these options and nothing else, each address an http or https one, and a file written
    # only into the agent's own folder. Any other option, such as --json, --libcurl or --write-out, is refused. curl
    # fills a # in a file's name from the address, so a name holds none, and it turns a { or [ in an address into
    # several addresses, so an address holds neither unless -g or --globoff, as a word of its own, turns that off.
    local -a a=("$@") addresses=()
    local k x globbed=true
    for ((k = 0; k < ${#a[@]}; k++)); do
        x="${a[k]}"
        case "$x" in
            --silent | --show-error | --location | --fail | --fail-with-body | --head | --compressed) ;;
            -g | --globoff) globbed=false ;;
            -m | --max-time | --connect-timeout | --max-filesize | --retry | --max-redirs)
                k=$((k + 1)); [[ "${a[k]:-}" =~ ^[0-9]+$ ]] || refuse "curl $x without a number" ;;
            -A | --user-agent) k=$((k + 1)) ;;
            -o | --output)
                k=$((k + 1))
                [[ "${a[k]:-}" != *'#'* ]] || refuse "curl writing to ${a[k]}, a name whose # curl fills in from the address"
                [ "${a[k]:-}" = "-" ] || in_own_folder "${a[k]:-}" || refuse "curl writing outside your own folder" ;;
            -[sSLfI]*) [[ "$x" =~ ^-[sSLfI]+$ ]] || refuse "curl's option $x" ;;
            -*) refuse "curl's option $x" ;;
            *)
                [[ "$x" =~ ^https?:// ]] || refuse "curl given $x, which isn't an http or https address"
                addresses+=("$x") ;;
        esac
    done
    $globbed || return 0
    for x in "${addresses[@]}"; do
        [[ "$x" != *[\{\[]* ]] || refuse "curl given $x, whose { or [ curl turns into several addresses without -g"
    done
}

# One sed command that only reads and prints: an address or a range, then p, d, q, = or a substitution whose flags are
# g, p, I or a number. No e, w, r, R or W, so nothing is run, written or read in.
sed_addr='([0-9]+|\$|/([^/\\]|\\.)*/)'
sed_cmd="^[[:space:]]*(${sed_addr}(,${sed_addr})?)?!?(p|d|q[0-9]*|=|s/([^/\\\\]|\\\\.)*/([^/\\\\]|\\\\.)*/[gpI0-9]*)[[:space:]]*(;|\$)"

check_sed_script() {
    local rest="$1"
    [ -n "$rest" ] || refuse "sed with an empty script"
    while [ -n "$rest" ]; do
        [[ "$rest" =~ $sed_cmd ]] || refuse "sed's script $1, which does more than read and print"
        [ ${#BASH_REMATCH[0]} -gt 0 ] || refuse "sed's script $1"
        rest="${rest:${#BASH_REMATCH[0]}}"
    done
}

check_sed() {
    local -a a=("$@")
    local k x scripted=false
    local -a files=()
    for ((k = 0; k < ${#a[@]}; k++)); do
        x="${a[k]}"
        case "$x" in
            -n | -E | -r | -s | -u | -z | --quiet | --silent | --regexp-extended | --posix | --separate) ;;
            -e | --expression) k=$((k + 1)); check_sed_script "${a[k]:-}"; scripted=true ;;
            --expression=*) check_sed_script "${x#--expression=}"; scripted=true ;;
            -*) refuse "sed's option $x" ;;
            *) files+=("$x") ;;
        esac
    done
    if ! $scripted; then
        [ ${#files[@]} -gt 0 ] || refuse "sed with no script"
        check_sed_script "${files[0]}"
    fi
}

check_awk() {
    # The program only: no -f program file, no extension loaded, and nothing in it that writes, pipes or runs.
    local -a a=("$@")
    local k x program=""
    for ((k = 0; k < ${#a[@]}; k++)); do
        x="${a[k]}"
        case "$x" in
            -F?*) ;;
            -F | -v) k=$((k + 1)) ;;
            -*) refuse "awk's option $x" ;;
            *) program="$x"; break ;;
        esac
    done
    [ -n "$program" ] || refuse "awk with no program"
    if [[ "$program" =~ \>|\||system|getline|@|close|fflush ]]; then refuse "awk writing, piping or running a command"; fi
}

# A word of short options read as getopt reads it: each letter one that takes no value, until a letter that takes one,
# whose value is the rest of the word or, with nothing left, the next word, or an attached one, whose value is only the
# rest. Any other letter is refused, so a cluster can't carry an option this check doesn't name. It sets takes_next
# when the value is the next word.
check_cluster() {
    local p="$1" x="$2" flags="$3" valued="$4" attached="$5" j c
    takes_next=false
    for ((j = 1; j < ${#x}; j++)); do
        c="${x:j:1}"
        if [ -n "$flags" ] && [[ "$flags" == *"$c"* ]]; then continue; fi
        if [ -n "$attached" ] && [[ "$attached" == *"$c"* ]]; then return 0; fi
        if [ -z "$valued" ] || [[ "$valued" != *"$c"* ]]; then refuse "$p's option -$c in $x, which this check doesn't list"; fi
        if [ $((j + 1)) -eq ${#x} ]; then takes_next=true; fi
        return 0
    done
    return 0
}

# A program's words read as getopt reads them, given only the options its --help on this machine names as reading: its
# letters with no value, with a value and with an attached value, then its long names, each whole, a name ending = taking
# a value after = or as the next word, and one ending =? only after =. getopt also takes a long name by any unique start
# of it, so a shortened name is refused with any it doesn't list. Every other word, and every word after --, is an
# operand, kept in operands.
check_options() {
    local p="$1" flags="$2" valued="$3" attached="$4" longs=" $5 " k x name
    local -a w=("${@:6}")
    operands=()
    for ((k = 0; k < ${#w[@]}; k++)); do
        x="${w[k]}"
        case "$x" in
            --) operands+=("${w[@]:k+1}"); return 0 ;;
            --?*)
                name="${x#--}"
                name="${name%%=*}"
                if [[ "$longs" == *" $name= "* ]]; then
                    if [[ "$x" != *=* ]]; then k=$((k + 1)); fi
                elif [[ "$longs" != *" $name "* && "$longs" != *" $name=? "* ]]; then
                    refuse "$p's option $x, which this check doesn't list"
                fi ;;
            -?*)
                check_cluster "$p" "$x" "$flags" "$valued" "$attached"
                if $takes_next; then k=$((k + 1)); fi ;;
            *) operands+=("$x") ;;
        esac
    done
    return 0
}

# Whether the agent is one of the two craft reviewers.
is_cad_reviewer() {
    [[ " $cad_reviewers " == *" $agent "* ]]
}

check_openscad() {
    # Every output named with -o, into the agent's own folder or as -, which its --help gives for stdout; with none it
    # opens its window instead. Only these options, each written as its --help writes it: -m runs a program, -d, -s and
    # -x write a file, and --animate writes its frames, so they are refused with every other option.
    local -a a=("$@")
    local k x outputs=0
    for ((k = 0; k < ${#a[@]}; k++)); do
        x="${a[k]}"
        case "$x" in
            -q | --quiet | --autocenter | --viewall | --render | --preview | --hardwarnings) ;;
            -o | --o)
                k=$((k + 1))
                outputs=$((outputs + 1))
                [[ "${a[k]:-}" != -?* ]] || refuse "openscad $x given ${a[k]}"
                [ "${a[k]:-}" = "-" ] || in_own_folder "${a[k]:-}" || refuse "openscad writing outside your own folder" ;;
            -D | --D | -p | --p | -P | --P | --export-format | --camera | --imgsize | --view | --projection | --csglimit | \
                --colorscheme | --check-parameters | --check-parameter-ranges)
                k=$((k + 1))
                [[ "${a[k]:-}" != -* ]] || refuse "openscad $x given ${a[k]}" ;;
            -*) refuse "openscad's option $x" ;;
        esac
    done
    [ $outputs -gt 0 ] || refuse "openscad without its output named as - or a file in your own folder"
}

check_kicad() {
    # Only sch erc and the sch export formats its --help lists, every output named by -o or --output as a path in the
    # agent's own folder: with none the report lands in the folder the command runs from, and its - is a file of that
    # name there, not stdout. Every other word, the schematic it reads, is a path in that folder too, since kicad-cli
    # writes the project's .kicad_prl beside it. Only these options, each a word of its own as its --help writes it.
    local -a a=("$@")
    local k=2 x outputs=0
    [ "${a[0]:-}" = sch ] || refuse "kicad-cli ${a[0]:-with nothing}"
    case "${a[1]:-}:${a[2]:-}" in
        erc:*) ;;
        export:bom | export:dxf | export:hpgl | export:netlist | export:pdf | export:ps | export:python-bom | export:svg) k=3 ;;
        export:*) refuse "kicad-cli sch export ${a[2]:-with nothing}" ;;
        *) refuse "kicad-cli sch ${a[1]:-with nothing}" ;;
    esac
    for (( ; k < ${#a[@]}; k++)); do
        x="${a[k]}"
        case "$x" in
            --severity-all | --severity-error | --severity-warning | --severity-exclusions | --exit-code-violations | \
                -b | --black-and-white | -e | --exclude-drawing-sheet | --draw-hop-over | -n | --no-background-color | \
                --exclude-pdf-property-popups | --exclude-pdf-hierarchical-links | --exclude-pdf-metadata | --exclude-dnp | \
                --include-excluded-from-bom | --keep-tabs | --keep-line-breaks) ;;
            -o | --output)
                k=$((k + 1))
                outputs=$((outputs + 1))
                [[ "${a[k]:-}" != -?* ]] || refuse "kicad-cli $x given ${a[k]}"
                in_own_folder "${a[k]:-}" || refuse "kicad-cli writing outside your own folder" ;;
            -D | --define-var | --format | --units | --drawing-sheet | --variant | -t | --theme | --default-font | --pages | \
                -p | --pen-size | -r | --origin | --preset | --format-preset | --fields | --labels | --group-by | \
                --sort-field | --sort-asc | --filter | --field-delimiter | --string-delimiter | --ref-delimiter | \
                --ref-range-delimiter)
                k=$((k + 1))
                [[ "${a[k]:-}" != -?* ]] || refuse "kicad-cli $x given ${a[k]}" ;;
            -*) refuse "kicad-cli's option $x" ;;
            *) in_own_folder "$x" || refuse "kicad-cli reading a schematic outside your own folder" ;;
        esac
    done
    [ $outputs -gt 0 ] || refuse "kicad-cli without its output named as a file in your own folder"
}

check_segment() {
    local -a w=("$@")
    while [ ${#w[@]} -gt 0 ] && [[ "${w[0]}" =~ ^(MSYS_NO_PATHCONV|LC_ALL|LANG)=[A-Za-z0-9_.-]*$ ]]; do
        w=("${w[@]:1}")
    done
    [ ${#w[@]} -gt 0 ] || return 0
    case "${w[0]}" in *=* | *'$'*) refuse "a program named by a variable or an assignment, ${w[0]}" ;; esac
    # Named by a path, a file written into the scratchpad would run under the name of a program on the list.
    case "${w[0]}" in */* | *\\* | '~'*) refuse "a program named by a path, ${w[0]}, not by its name on the PATH" ;; esac
    local p="${w[0],,}"
    p="${p%.exe}"
    p="${p%.com}"
    local -a a=("${w[@]:1}")
    local x k
    local -a files=()
    for x in "${a[@]}"; do [[ "$x" == -* ]] || files+=("$x"); done
    case "$p" in
        # Programs with no option that writes a file or runs another program.
        cat | head | tail | grep | egrep | fgrep | ls | wc | cut | tr | nl | column | diff | cmp | comm | stat | \
            basename | dirname | realpath | pwd | echo | true | false | test | '[' | which | type | fold | \
            sha256sum | md5sum | od | strings | jq) return 0 ;;
        # A cd points a git after it at a folder git -C's check never placed.
        cd) moved=true ;;
        # Without -o, -T and --compress-program, which write a file or run a program.
        sort)
            check_options sort bdfgiMhnRrVcCmsuz ktS "" "ignore-leading-blanks dictionary-order ignore-case \
general-numeric-sort ignore-nonprinting month-sort human-numeric-sort numeric-sort random-sort random-source= reverse \
sort= version-sort batch-size= check=? debug files0-from= key= merge stable buffer-size= field-separator= parallel= \
unique zero-terminated help version" "${a[@]}" ;;
        # Each writes its last word when a word before it is a file, - or anything after --, so every word but the
        # last is an option word, and the last is never --.
        uniq | xxd)
            for x in "${files[@]}"; do
                case "$x" in
                    *'*'* | *'?'* | *'['* | *'{'*) refuse "$p given $x, a wildcard or a brace the shell could turn into its output file" ;;
                esac
            done
            for ((k = 0; k + 1 < ${#a[@]}; k++)); do
                [[ "${a[k]}" == -?* && "${a[k]}" != -- ]] ||
                    refuse "$p given ${a[k]} before its last word, which would make the last word its output file"
            done
            [ ${#a[@]} -eq 0 ] || [ "${a[${#a[@]} - 1]}" != -- ] || refuse "$p given -- as its last word" ;;
        # bash's printf sets a variable with -v, PATH or HOME among them, which would steer a later program, so it takes
        # no option but --.
        printf)
            [[ "${a[0]:-}" != -* || "${a[0]}" = -- ]] ||
                refuse "printf's option ${a[0]}, which could set a variable a later program reads" ;;
        # ripgrep 16 takes no shortened long name, so these are refused by name; its letters are read as a cluster.
        # It reads a -- given as an option's value as that value and reads on, so every word is judged.
        rg)
            for x in "${a[@]}"; do
                case "$x" in
                    --pre* | --search-zip* | --hostname-bin*) refuse "rg $x, which runs another program" ;;
                    --*) ;;
                    -?*) check_cluster rg "$x" sFivxUPSawL.ubnNopqHIclhV0 efEmjgGdtTABCMr "" ;;
                esac
            done ;;
        # Without -C, which writes a compiled magic file, -z and -Z, which can run a decompressor, -p, which sets a
        # file's times, and -S.
        file)
            check_options file bcdhiklLnNrsv0 efFmP "" "help version magic-file= brief checking-printout exclude= \
exclude-quiet= files-from= separator= mime apple extension mime-type mime-encoding keep-going list dereference \
no-dereference no-buffer no-pad print0 parameter= raw special-files debug" "${a[@]}" ;;
        # Without -s, and with every other word a format, since one that isn't would set the clock.
        date)
            check_options date Ru dfr I "date= debug file= iso-8601=? rfc-email rfc-3339= reference= utc universal help \
version" "${a[@]}"
            for x in "${operands[@]}"; do [[ "$x" == +* ]] || refuse "date given $x, which would set the clock"; done ;;
        sed) check_sed "${a[@]}" ;;
        awk) check_awk "${a[@]}" ;;
        find)
            for x in "${a[@]}"; do
                case "$x" in -delete | -exec | -execdir | -ok | -okdir | -fprint | -fprint0 | -fprintf | -fls)
                    refuse "find that deletes, writes or runs a command" ;;
                esac
            done ;;
        git)
            ! $moved || refuse "git run after a cd, in a folder git -C's check never placed"
            check_git_folder "${a[@]}"
            check_git "${a[@]}" ;;
        curl) check_curl "${a[@]}" ;;
        pdftotext)
            # Given only the PDF, pdftotext writes its text beside it, so the output is always named: - or a file in the
            # agent's own folder.
            # A brace that turns into no word at all would move which word is the output, so no word may hold one, nor
            # a wildcard.
            for x in "${a[@]}"; do
                case "$x" in
                    *'*'* | *'?'* | *'['* | *'{'*) refuse "$p given $x, a wildcard or a brace the shell could turn into its output file" ;;
                esac
            done
            files=()
            for ((k = 0; k < ${#a[@]}; k++)); do
                case "${a[k]}" in
                    -layout | -raw | -nopgbrk | -q) ;;
                    -f | -l | -enc) k=$((k + 1)) ;;
                    -?*) refuse "pdftotext's option ${a[k]}" ;;
                    *) files+=("${a[k]}") ;;
                esac
            done
            [ ${#files[@]} -eq 2 ] || refuse "pdftotext without its output named as - or a file in your own folder"
            [ "${files[1]}" = "-" ] || in_own_folder "${files[1]}" || refuse "pdftotext writing outside your own folder" ;;
        mkdir | rm)
            for x in "${a[@]}"; do
                case "$x" in -p | -r | -f | -rf | -fr | -R) ;; -*) refuse "$p $x" ;; esac
            done
            [ ${#files[@]} -gt 0 ] || refuse "$p with nothing named"
            for x in "${files[@]}"; do in_own_folder "$x" || refuse "$p outside your own folder"; done ;;
        openscad)
            is_cad_reviewer || refuse "the program $p"
            check_openscad "${a[@]}" ;;
        kicad-cli)
            is_cad_reviewer || refuse "the program $p"
            check_kicad "${a[@]}" ;;
        *) refuse "the program $p" ;;
    esac
    return 0
}

# A heredoc's command line: cat or tee alone, writing it with one plain > or >> into the agent's own folder, and nothing
# else. A stream number before the > or >> sends the body elsewhere, 2> to the output with the file left empty, so it
# is refused, and the git guard, which reads the number as a word, reads such a heredoc whole.
if $fed; then
    check_heredoc_feed
    [ -z "$here_fault" ] || refuse "$here_fault"
    ! $numbered || refuse "a heredoc's command line with a stream number before its > or >>, where only a plain > or >> writes the body into the file"
    in_own_folder "$here_target" || refuse "a heredoc written to $here_target, outside your own folder"
    exit 0
fi

segment=()
moved=false
for ((t = 0; t < ${#tokens[@]}; t++)); do
    tok="${tokens[t]}"
    if [ "${kinds[t]}" = w ]; then
        segment+=("$tok")
        continue
    fi
    case "$tok" in
        ';' | '|' | '&&' | '||')
            check_segment "${segment[@]}"
            segment=() ;;
        '>' | '>>' | '>&' | '&>' | '>|')
            target="${tokens[t+1]:-}"
            if [[ "$tok" == '>&' && "$target" =~ ^[0-9-]$ ]] || [ "$target" = "/dev/null" ] || in_own_folder "$target"; then
                :
            else
                refuse "a redirection to ${target:-nothing}"
            fi
            t=$((t + 1)) ;;
        '<' | '<<<') t=$((t + 1)) ;;
        '&') refuse "the operator &, which sends a command to the background" ;;
        *) refuse "the operator run $tok, which this check doesn't read; it reads only ; | && || > >> >& &> >| < and <<<, each written apart from the next" ;;
    esac
done
check_segment "${segment[@]}"
exit 0
