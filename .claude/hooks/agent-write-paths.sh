#!/usr/bin/env bash
# Runs before every call of Claude Code's Write and Edit tools, of Rider's four tools that write, reformat_file,
# rename_refactoring, safe_delete and move_type_to_namespace, and of the Bash and PowerShell tools
# (.claude/settings.json, PreToolUse), and holds each agent to the files of its own craft. A subagent's call carries
# its agent_type, and a call with none, the main session's, passes at once. settings.json's matcher, anchored, also
# names NotebookEdit, judged by its notebook_path; any other tool writes no file, and passes, should the matcher ever
# send one.
#
# The table, paths below, is the plan's: one line for each folder or file, then the agents that may write there. The
# longest entry that holds a path decides who writes it, counted in path parts, so docs/projects/ is the software
# engineer's although docs/ is the technical writer's, and hardware/eye/electronics/ the electronics engineer's
# although hardware/eye/ is the mechanical engineer's. A * stands for one device's folder in hardware/, any but
# scripts, print and pictures. An entry with no agent, such as hardware/scripts/, is written by nobody, and a path in
# no entry is refused for every agent. Through Write, Edit and Rider's tools, an agent not in writers writes nothing at
# all. Outside the repository, every agent in writers writes only strictly below its own folder of the session's
# scratchpad, <scratchpad>/agents/<agent>/: a reviewer its review file, a planner its draft or report, the graphic
# designer its pages and pictures, a builder a throwaway file. The reviewers, the planners and the graphic designer
# have no row in the table, so in the repository they write nothing. The scratchpad is the one Claude Code names in
# scratchpad_dir, a field of the call's own object read as JSON, so a field inside tool_input or a file's own text
# can't name another. It counts only given once, as a string, written with a drive letter, ending in scratchpad, with
# no ~, $, wildcard, brace or part of dots; with none named that way, nothing outside the repository can be written.
#
# A path is placed by its letters, in lower case, as Windows reads them: forward or back slashes and a drive letter;
# in a tool's path, Git Bash's /c/ and /tmp/ are refused, as names Claude Code's tools may resolve another way. A path
# that could name another file than the one it spells is refused: a . or .. part, a ~ as a short name has, a : past the
# drive, a part ending in a dot or a space, a wildcard, a whole path's // start, or a path that isn't whole. Write,
# Edit and NotebookEdit always carry a whole path. Rider's tools take one relative to the solution's root, Nagwag's,
# or a whole one: reformat_file a list of them, files, and the other three one, filePath. A rootFolder other than
# Nagwag's, or Nagwag's without its drive letter, is refused, since it would place every relative path elsewhere.
#
# A Bash or PowerShell command is read for the files it writes, and each is judged as a Write of that file would be, by
# the same table, for every agent with an agent_type, on the list of writers or not: one with no row writes through the
# shell only strictly below its own folder of the scratchpad. A command that writes no file passes. In Bash, the forms
# read as writes are the redirections >, >>, >|, &>, &>>, <> and >& into a file, wherever they stand, a heredoc's
# among them; each operand of tee, rm, rmdir, unlink, touch, mkdir and truncate; each file after sed's script, with -i
# or --in-place; dd's of=; cp, mv and ln, their target and, into a folder, each source's name in it, with mv's sources
# as well; and openscad's -o and -d and kicad-cli's -o and --output. In PowerShell they are the redirections >, >>,
# 2> and *> into a file; Set-Content, Add-Content, Clear-Content, Out-File, Tee-Object, Remove-Item, New-Item,
# Copy-Item, Move-Item and Rename-Item, by name or alias, each parameter named whole, shortened or with a colon, or
# given by its place; and openscad and kicad-cli as in Bash. A program is known by its name, after its folder and
# without .exe, and env, timeout, command, builtin, exec, nohup, nice and time in front of it are seen through. The
# inside of a $( ), a backquote, a <( ) or >( ), or a PowerShell ( ), $( ), @( ) or { }, and the $( ) in an unquoted
# heredoc's body, are read as commands of their own. A heredoc's body, a comment and the text in quotes are data and
# never judged.
#
# A write whose file this check can't place is refused, for its owner too: a word the shell works out as the command
# runs, through a $ outside single quotes, a backquote or a substitution, an unquoted wildcard or brace, or a ~ that
# starts a Bash word; a PowerShell writer given no path, which takes it from the pipeline; a redirection or an option
# with no file after it; a path rooted with no drive letter, such as /tmp, \share or, in PowerShell, ~; and a relative
# path when Claude Code named no folder for the call this check can place, its cwd, read from the call's own object as
# scratchpad_dir is, or when the command changes its folder anywhere in it, by cd, pushd, popd, env -C, Set-Location,
# sl, chdir, Push-Location or Pop-Location. In Bash, /c/... is read as C:/... . A relative path is read against cwd.
# /dev/null, /dev/stdout, /dev/stderr and a pipe of <( ) or >( ) pass in Bash, and $null and the env:, variable:,
# function: and alias: drives in PowerShell, as does a program's - for its output. A file copied into a folder under a
# name this check can't place passes only when that folder is inside the agent's own folder of the scratchpad.
#
# What it can't see: it reads the words of one command as an honest slip would spell them, and is no sandbox. A script
# or a program that writes for itself gets past it, dotnet run, python, node, a test and a build among them, and so does
# a command handed to another shell or reader: bash -c, sh -c, eval, source, xargs, find -delete or -exec, git, sed's
# w command and awk's redirections. So does a PowerShell write through .NET, such as [IO.File]::WriteAllText, or
# through a cmdlet not named above, such as Export-Csv, Set-Item or Invoke-WebRequest -OutFile, or through a hashtable
# splatted with @. A folder removed or moved is judged by its own path, so one that holds another craft's folder, as
# docs/ holds docs/projects/, passes for the craft that owns the outer one. rename_refactoring, safe_delete and
# move_type_to_namespace change every file that uses the symbol, not only the one they name, and this hook judges only
# the file named. A link or a junction inside the repository that points elsewhere gets past it too. The session's diff
# check and the code review see those.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the call run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-agent-write-paths.sh beside it, and the shell's in test-agent-write-paths-shell.sh.

raw="$(cat)"

# A call with no agent_type, the main session's, passes here, before any function is defined, so a mistake further
# down never refuses the session's own edits. The key is matched as JSON writes it, so a file's own text, whose quotes
# arrive escaped, can't pose as it.
[[ "$raw" =~ \"agent_type\"[[:space:]]*: ]] || exit 0

# The agents that write, each name between spaces: the four builders, each with its rows in the table, then the two
# reviewers, the five planners, the product manager, both architects and the AI and test engineers, and the graphic
# designer, who have no row and so write only in their own folder of the scratchpad.
writers="software-engineer technical-writer mechanical-engineer electronics-engineer"
writers+=" code-reviewer boundary-reviewer"
writers+=" product-manager systems-architect software-architect ai-engineer test-engineer"
writers+=" graphic-designer"

# Who writes what: a folder ends with /, a file doesn't, and the agents follow.
paths='
src/ software-engineer
tests/ software-engineer
.claude/hooks/ software-engineer
.githooks/ software-engineer
.github/ software-engineer
docs/projects/ software-engineer
.claude/settings.json software-engineer
Directory.Build.props software-engineer
Directory.Packages.props software-engineer
nuget.config software-engineer
.editorconfig software-engineer
.gitattributes software-engineer
.gitignore software-engineer
Nagwag.slnx software-engineer technical-writer
docs/ technical-writer
.claude/agents/ technical-writer
.claude/skills/ technical-writer
.claude/rules/ technical-writer
.codex/ technical-writer
.agents/ technical-writer
hardware/*/guides/ technical-writer
film/ technical-writer
.claude/README.md technical-writer
CLAUDE.md technical-writer
AGENTS.md technical-writer
README.md technical-writer
hardware/*/ mechanical-engineer
hardware/pictures/ mechanical-engineer
hardware/*/electronics/ electronics-engineer
hardware/scripts/
hardware/print/
'

# Every name is compared byte by byte, and only ASCII letters change case.
LC_ALL=C

# The agent, in lower case, since Claude Code resolves an agent's name without regard to case.
agent="agent with an unreadable agent_type"
if [[ "$raw" =~ \"agent_type\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]]; then agent="${BASH_REMATCH[1],,}"; fi

trap 'echo "Refused: the path check of the $agent failed to run (.claude/hooks/agent-write-paths.sh), so the write is refused." >&2; exit 2' ERR
# -E carries the trap into every function, so a command that fails inside one refuses the call too.
set -Eo pipefail

refuse() {
    echo "Refused: the $agent writes only in its own folders (.claude/hooks/agent-write-paths.sh), and $1. A file of another craft goes back to the session that started you, which hands it to that craft's builder." >&2
    exit 2
}
unread() { refuse "the call names no path this check can read"; }
unplaced() { refuse "$1 is a path this check can't place, since it could name another file than the one it spells"; }
unsure() { refuse "$1 the shell works out only as the command runs, so this check can't place it"; }
cant_read() { refuse "the command can't be read to its end, through an open quote, bracket or substitution, so this check can't tell what it writes"; }

# The tool, and which of its fields name the files it writes. Any other tool writes no file, and passes.
[[ "$raw" =~ \"tool_name\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]] || unread
tool="${BASH_REMATCH[1]}"
case "$tool" in
    Write | Edit) key=file_path ;;
    NotebookEdit) key=notebook_path ;;
    mcp__rider__reformat_file) key=files ;;
    mcp__rider__rename_refactoring | mcp__rider__safe_delete | mcp__rider__move_type_to_namespace) key=filePath ;;
    Bash | PowerShell) key=command ;;
    *) exit 0 ;;
esac
# Through a tool that writes, an agent with no row writes nothing. A shell command of its own is judged file by file
# below, so one that writes none passes, and one that writes only in its own folder of the scratchpad does too.
[ "$key" = command ] || [[ " $writers " == *" $agent "* ]] || refuse "it has no folder of its own"

# Reads the JSON string at the start of rest, just past its opening quote, into value, and leaves rest just past its
# closing quote. An escape a path never needs, such as a line break, is refused, and so is a string that doesn't end.
read_string() {
    local k=0 c hex
    value=""
    while :; do
        c="${rest:k:1}"
        [ -n "$c" ] || unread
        if [ "$c" = '"' ]; then break; fi
        if [ "$c" = '\' ]; then
            k=$((k + 1))
            case "${rest:k:1}" in
                '"') value+='"' ;;
                '\') value+='\' ;;
                '/') value+='/' ;;
                u)
                    # A printable ASCII letter is decoded, so an escaped s is still an s; anything else is refused.
                    hex="${rest:k+1:4}"
                    [[ "$hex" =~ ^00[2-7][0-9a-fA-F]$ ]] || unread
                    printf -v c '%b' "\\x${hex:2:2}"
                    value+="$c"
                    k=$((k + 4)) ;;
                *) unread ;;
            esac
        else
            value+="$c"
        fi
        k=$((k + 1))
    done
    rest="${rest:k+1}"
}

# Drops the blanks at the start of rest.
skip_blanks() { rest="${rest#"${rest%%[![:space:]]*}"}"; }

# A path as this check compares it, into spelled: forward slashes, a drive letter as Git Bash's /c, one slash between
# parts, in lower case. A path that starts // or \\, a share's or \\?\'s, is left with it, so it never matches.
spell() {
    local p="${1//\\//}" lead=""
    if [[ "$p" =~ ^[A-Za-z]:/ ]]; then p="/${p:0:1}${p:2}"; fi
    if [ "${p:0:2}" = // ]; then lead=//; fi
    while [[ "$p" == *//* ]]; do p="${p//\/\//\/}"; done
    spelled="$lead${p,,}"
}

# Nagwag's folder, as spelled, with no / at the end.
[ -n "${CLAUDE_PROJECT_DIR:-}" ] || refuse "no path can be placed, since Claude Code named no project folder"
spell "$CLAUDE_PROJECT_DIR"
project="${spelled%/}"

# One of Claude Code's own fields, scratchpad_dir or cwd, named by want, into named, decoded, or left empty unless it
# is a field of the call's own object, given once, as a string whose only escapes are \\ and \". The input is walked a
# token at a time, as agent-model-by-difficulty.sh walks it, so a field inside tool_input, or a file's own text or a
# command's, can't pose as it. Inside a string \\ and \" are set aside first as bytes JSON never carries raw, so every
# quote left opens or closes a string.
read_top_string() {
    local want="$1" bs=$'\x01' q=$'\x02' rest stack="" expect=value key="" c s body lit count=0 kind="" value=""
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
                if [ "$stack" = '{' ] && [ "$key" = "$want" ]; then count=$((count + 1)); kind=other; fi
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
                        # A field of the call's own spelt in an escape could hide a second copy of the field wanted.
                        if [ "$stack" = '{' ] && [[ "$body" == *'\'* || "$body" == *"$bs"* || "$body" == *"$q"* ]]; then
                            return 0
                        fi
                        key="$body"
                        expect=colon ;;
                    value | value_or_end)
                        if [ "$stack" = '{' ] && [ "$key" = "$want" ]; then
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
                if [ "$stack" = '{' ] && [ "$key" = "$want" ]; then count=$((count + 1)); kind=other; fi
                expect=comma_or_end
                rest="${rest:${#lit}}" ;;
        esac
    done
    [ -z "$stack" ] && [ "$expect" = comma_or_end ] && [ "$count" -eq 1 ] && [ "$kind" = string ] || return 0
    [[ "$value" != *'\'* && "$value" != *"$q"* ]] || return 0
    named="${value//$bs/\\}"
}

# The agent's own folder of the scratchpad named, into own, spelled as this check compares a path, and into own_shown,
# as Claude Code wrote it with forward slashes; both stay empty unless the scratchpad is written with a drive letter,
# ends in scratchpad and holds no ~, $, wildcard, brace or part of dots or spaces, such as . or .., that a word check
# can't follow.
place_own_folder() {
    local p="${named//\\//}" last
    own=""
    own_shown=""
    [[ "$p" =~ ^[A-Za-z]:/ ]] || return 0
    case "$p" in *'~'* | *'$'* | *'*'* | *'?'* | *'['* | *'{'* | *'}'*) return 0 ;; esac
    [[ ! "/$p/" =~ /[.\ ]*\.[.\ ]*/ ]] || return 0
    while [ "${p: -1}" = / ]; do p="${p%/}"; done
    last="${p##*/}"
    [ "${last,,}" = scratchpad ] || return 0
    spell "$p"
    own="$spelled/agents/$agent"
    own_shown="$p/agents/$agent/"
}

# Whether a path outside the repository, already spelled and its parts checked, is strictly below the agent's own
# folder of the scratchpad, so the folder itself, the scratchpad and its agents folder are not.
in_own_folder() { [ -n "$own" ] && [[ "$1" == "$own"/?* ]]; }

# Who writes rel, a path inside the repository: the agents of the longest entry that holds it, into owners, empty
# when nobody does or no entry holds it.
owners_of() {
    local -a rp ep
    local line entry who e n j best=0 ok
    IFS=/ read -ra rp <<< "$rel"
    owners=""
    while IFS= read -r line; do
        [ -n "$line" ] || continue
        entry="${line%% *}"
        who=""
        if [ "$entry" != "$line" ]; then who="${line#* }"; fi
        e="${entry,,}"
        IFS=/ read -ra ep <<< "${e%/}"
        n=${#ep[@]}
        if [ "${e: -1}" = / ]; then
            [ ${#rp[@]} -gt "$n" ] || continue
        else
            [ ${#rp[@]} -eq "$n" ] || continue
        fi
        ok=true
        for ((j = 0; j < n; j++)); do
            if [ "${ep[j]}" = '*' ]; then
                case "${rp[j]}" in scripts | print | pictures) ok=false; break ;; esac
            elif [ "${ep[j]}" != "${rp[j]}" ]; then
                ok=false; break
            fi
        done
        $ok || continue
        if [ "$n" -gt "$best" ]; then best=$n; owners="$who"; fi
    done <<< "$paths"
    return 0
}

# Judges one path the tool names; a relative one, which only Rider's tools may give, is read from Nagwag's root.
judge() {
    local given="$1" p part g="${1//\\//}"
    local -a parts
    # A whole path is placed only with its drive letter, the form Windows reads; only Rider's tools give a relative one.
    if ! [[ "$g" =~ ^[A-Za-z]:/ ]]; then
        [ "$tool" != "${tool#mcp__rider__}" ] && [ "${g:0:1}" != / ] || unplaced "'$given'"
    fi
    spell "$given"
    p="$spelled"
    if [ "$tool" != "${tool#mcp__rider__}" ] && [ "${p:0:1}" != / ]; then p="$project/$p"; fi
    [ "${p:0:1}" = / ] && [ "${p:0:2}" != // ] && [ "${p: -1}" != / ] || unplaced "'$given'"
    IFS=/ read -ra parts <<< "${p#/}"
    for part in "${parts[@]}"; do
        case "$part" in
            . | .. | *'~'* | *:* | *. | *' ' | *[\*\?\<\>\|\"]*) unplaced "'$given'" ;;
        esac
    done
    if [ "${p#"$project/"}" = "$p" ]; then
        [ -n "$own" ] ||
            refuse "Claude Code named no scratchpad (scratchpad_dir), so nothing outside the repository can be written"
        in_own_folder "$p" ||
            refuse "'$given' is outside the repository and your folder in the session's scratchpad, $own_shown"
        return 0
    fi
    rel="${p#"$project/"}"
    owners_of
    [ -n "$owners" ] || refuse "$rel is in no folder any agent may write"
    [[ " $owners " != *" $agent "* ]] || return 0
    refuse "$rel is written by the ${owners// / or the }"
}

# The command of a Bash or PowerShell call, its JSON string decoded into command: a line break, a tab and any ASCII
# letter given as \u are decoded, and a letter past ASCII is kept as a ?, which no path this check places holds.
read_command() {
    local k=0 c hex
    [[ "$raw" =~ \"command\"[[:space:]]*:[[:space:]]*\" ]] || unread
    rest="${raw#*\"command\"}"
    rest="${rest#*\"}"
    command=""
    while :; do
        c="${rest:k:1}"
        [ -n "$c" ] || unread
        if [ "$c" = '"' ]; then break; fi
        if [ "$c" = '\' ]; then
            k=$((k + 1))
            case "${rest:k:1}" in
                '"') command+='"' ;;
                '\') command+='\' ;;
                '/') command+='/' ;;
                n) command+=$'\n' ;;
                t) command+=$'\t' ;;
                r) command+=$'\r' ;;
                b | f) command+=' ' ;;
                u)
                    hex="${rest:k+1:4}"
                    [[ "$hex" =~ ^[0-9a-fA-F]{4}$ ]] || unread
                    if [[ "$hex" =~ ^00[0-7][0-9a-fA-F]$ ]] && [ "${hex:2:2}" != 00 ]; then
                        printf -v c '%b' "\\x${hex:2:2}"
                        command+="$c"
                    else
                        command+='?'
                    fi
                    k=$((k + 4)) ;;
                *) unread ;;
            esac
        else
            command+="$c"
        fi
        k=$((k + 1))
    done
    return 0
}

# The call's folder, Claude Code's cwd, into cwd, with forward slashes and no / at the end; left empty unless it is
# written with a drive letter and holds no ~, $, wildcard, brace or part of dots or spaces, so a relative path in a
# command can be placed only against a folder this check can follow.
place_cwd() {
    local p="${named//\\//}"
    cwd=""
    [[ "$p" =~ ^[A-Za-z]:/ ]] || return 0
    case "$p" in *'~'* | *'$'* | *'*'* | *'?'* | *'['* | *'{'* | *'}'* | *'`'*) return 0 ;; esac
    [[ ! "/$p/" =~ /[.\ ]*\.[.\ ]*/ ]] || return 0
    [[ "${p:2}" != *:* ]] || return 0
    while [ ${#p} -gt 3 ] && [ "${p: -1}" = / ]; do p="${p%/}"; done
    cwd="$p"
}

# Each file a command writes, as its word gives it, with that word's flags, in t_text and t_flag, to be placed and
# judged once the whole command is read. A flag u marks a word the shell works out as it runs, m a file that is
# missing, whose text says where, n a file copied into a placed folder under a name that isn't, p a Bash pipe of <( )
# or >( ), and d a program's output that may be -, its standard output.
target() { t_text+=("$1"); t_flag+=("$2"); }

# A program's name as it runs: its last path part, in lower case, without .exe. For PowerShell, a module's name before
# a \ goes too.
name_of() { name="${1//\\//}"; name="${name##*/}"; name="${name,,}"; name="${name%.exe}"; }

# A Bash assignment in front of a command, X=1 or X+=1, and a PowerShell one's operator.
assign_re='^[A-Za-z_][A-Za-z0-9_]*(\[[^]]*\])?\+?='
pwsh_assign_re='^([-+*/%]|[?][?])?=$'

# The index of the ) that closes a ( already open in a Bash command, its body starting at the given index, into
# close_at. A quote, a backslash and a backquote are passed over as bash passes them, a nested ( opens a level, and a
# $( inside double quotes opens one of its own. One that never closes can't be read.
bash_close() {
    local s="$1" k="$2" n=${#1} c stack="(" rest
    while [ $k -lt $n ]; do
        c="${s:k:1}"
        if [ "${stack: -1}" = '"' ]; then
            case "$c" in
                '\') k=$((k + 1)) ;;
                '"') stack="${stack%?}" ;;
                '`') backquote_close "$s" $((k + 1)); k=$close_at ;;
                '$') if [ "${s:k+1:1}" = '(' ]; then stack+="("; k=$((k + 1)); fi ;;
            esac
        else
            case "$c" in
                '\') k=$((k + 1)) ;;
                "'")
                    rest="${s:k+1}"
                    [[ "$rest" == *"'"* ]] || cant_read
                    rest="${rest%%\'*}"
                    k=$((k + ${#rest} + 1)) ;;
                '"') stack+='"' ;;
                '`') backquote_close "$s" $((k + 1)); k=$close_at ;;
                '(') stack+="(" ;;
                ')')
                    stack="${stack%?}"
                    if [ -z "$stack" ]; then
                        close_at=$k
                        return 0
                    fi ;;
            esac
        fi
        k=$((k + 1))
    done
    cant_read
}

# The index of the backquote that closes one already open, its body starting at the given index, into close_at.
backquote_close() {
    local s="$1" k="$2" n=${#1}
    while [ $k -lt $n ]; do
        case "${s:k:1}" in
            '\') k=$((k + 1)) ;;
            '`')
                close_at=$k
                return 0 ;;
        esac
        k=$((k + 1))
    done
    cant_read
}

# Every $( ) and backquote in text whose quotes bash doesn't read there, a heredoc's body expanded or the inside of a
# [[ ]], a (( )) or a ${ }, put in subs to be read as commands of their own; a $(( )) is searched in turn.
scan_expansions() {
    local s="$1" k=0 n=${#1} inner
    while [ $k -lt $n ]; do
        case "${s:k:1}" in
            '\') k=$((k + 1)) ;;
            '`')
                backquote_close "$s" $((k + 1))
                subs+=("${s:k+1:close_at-k-1}")
                k=$close_at ;;
            '$')
                if [ "${s:k+1:1}" = '(' ]; then
                    bash_close "$s" $((k + 2))
                    inner="${s:k+2:close_at-k-2}"
                    k=$close_at
                    if [ "${inner:0:1}" = '(' ] && [ "${inner: -1}" = ')' ]; then
                        scan_expansions "${inner:1:${#inner}-2}"
                    else
                        subs+=("$inner")
                    fi
                fi ;;
        esac
        k=$((k + 1))
    done
    return 0
}

# Splits a Bash command into tw, tk and tf: each word or operator, w or o, and a word's flags, u, p, q when part of it
# is quoted and Q when it starts quoted. A $( ), backquote, <( ) or >( ) is put in subs and its place in the word kept;
# a (( )) or a [[ ]] is passed over whole, its expansions put in subs; a comment is dropped; a heredoc's body is passed
# over, its expansions put in subs when its delimiter isn't quoted. Whether a word stands where a command starts is
# kept in cmdpos, so [[ is read only there.
lex_bash() {
    local s="$1" n=${#1} k=0 c rest cmdpos=true redir=false await="" word="" flags="" have=false
    local -a delims=() dquoted=() dstrip=()
    tw=(); tk=(); tf=()
    while [ $k -lt $n ]; do
        c="${s:k:1}"
        case "$c" in
            ' ' | $'\t') bash_flush ;;
            $'\n')
                bash_flush
                bash_op $'\n'
                if [ ${#delims[@]} -gt 0 ]; then bash_bodies; fi ;;
            "'")
                rest="${s:k+1}"
                [[ "$rest" == *"'"* ]] || cant_read
                rest="${rest%%\'*}"
                $have || flags+=Q
                word+="$rest"; flags+=q; have=true
                k=$((k + ${#rest} + 1)) ;;
            '"') bash_double ;;
            '\')
                if [ "${s:k+1:1}" != $'\n' ]; then
                    $have || flags+=Q
                    word+="${s:k+1:1}"; flags+=q; have=true
                fi
                k=$((k + 1)) ;;
            '$') bash_dollar false ;;
            '`') bash_backquote ;;
            '(')
                bash_flush
                took=false
                if [ "${s:k+1:1}" = '(' ]; then bash_arith; fi
                if ! $took; then bash_op '('; fi ;;
            ')') bash_flush; bash_op ')' ;;
            ';' | '&' | '|' | '<' | '>') bash_operator ;;
            '#')
                if $have; then
                    word+="$c"
                else
                    rest="${s:k}"
                    rest="${rest%%$'\n'*}"
                    k=$((k + ${#rest} - 1))
                fi ;;
            '[')
                if ! $have && $cmdpos && [ "${s:k+1:1}" = '[' ] && [[ "${s:k+2:1}" == [[:blank:]] ]]; then
                    bash_test
                else
                    word+="$c"; flags+=u; have=true
                fi ;;
            '~')
                $have || flags+=u
                word+="$c"; have=true ;;
            '*' | '?' | '{' | '}' | $'\r') word+="$c"; flags+=u; have=true ;;
            *) word+="$c"; have=true ;;
        esac
        k=$((k + 1))
    done
    bash_flush
    return 0
}

# Ends the word being read, if any: a heredoc's delimiter is kept for its body, and cmdpos follows the word, kept by a
# reserved word such as if or do and by an assignment, lost by anything else, and left as it was by a redirection's.
bash_flush() {
    if ! $have; then return 0; fi
    if [[ "$flags" == *p* && "$word" != '<(...)' && "$word" != '>(...)' ]]; then flags+=u; fi
    tw+=("$word"); tk+=(w); tf+=("$flags")
    if [ -n "$await" ]; then
        delims+=("$word")
        if [[ "$flags" == *q* ]]; then dquoted+=(true); else dquoted+=(false); fi
        if [ "$await" = '<<-' ]; then dstrip+=(true); else dstrip+=(false); fi
        await=""
    fi
    if $redir; then
        redir=false
    elif [[ "$flags" != *[qQ]* && " if then else elif while until do ! { time " == *" $word "* ]]; then
        cmdpos=true
    elif [[ "$flags" != *Q* && "$word" =~ $assign_re ]]; then
        :
    else
        cmdpos=false
    fi
    word=""; flags=""; have=false
}

# An operator, with what it means for the word after it.
bash_op() {
    tw+=("$1"); tk+=(o); tf+=("")
    case "$1" in
        '<<' | '<<-') redir=true; await="$1" ;;
        '>' | '>>' | '>|' | '&>' | '&>>' | '<>' | '>&' | '<' | '<&' | '<<<') redir=true ;;
        *) cmdpos=true; redir=false ;;
    esac
}

# An operator that starts with ;, &, |, < or >, the longest one there, or a <( ) or >( ). A word of one to nine digits
# right before a < or > names the stream it redirects, and goes with it.
bash_operator() {
    local op
    if [[ "$c" == [\<\>] && "${s:k+1:1}" == '(' ]]; then
        bash_close "$s" $((k + 2))
        subs+=("${s:k+2:close_at-k-2}")
        word+="$c(...)"; flags+=p; have=true
        k=$close_at
        return 0
    fi
    if [[ "$c" == [\<\>] ]] && $have && [[ "$flags" != *[qu]* && "$word" =~ ^[0-9]{1,9}$ ]]; then
        word=""; flags=""; have=false
    fi
    bash_flush
    case "${s:k:3}" in
        '&>>' | '<<<' | '<<-' | ';;&') op="${s:k:3}" ;;
        *)
            case "${s:k:2}" in
                '&&' | '||' | '|&' | ';;' | ';&' | '&>' | '>>' | '>|' | '>&' | '<<' | '<>' | '<&') op="${s:k:2}" ;;
                *) op="$c" ;;
            esac ;;
    esac
    bash_op "$op"
    k=$((k + ${#op} - 1))
    return 0
}

# A double-quoted part of a word, up to its closing quote, where a backslash keeps only $, `, " and \ and a $ or a
# backquote still expands.
bash_double() {
    local d
    $have || flags+=Q
    flags+=q; have=true
    k=$((k + 1))
    while :; do
        [ $k -lt $n ] || cant_read
        d="${s:k:1}"
        case "$d" in
            '"') return 0 ;;
            '\')
                case "${s:k+1:1}" in
                    '$' | '`' | '"' | '\') word+="${s:k+1:1}"; k=$((k + 1)) ;;
                    $'\n') k=$((k + 1)) ;;
                    *) word+='\' ;;
                esac ;;
            '$') bash_dollar true ;;
            '`') bash_backquote ;;
            *) word+="$d" ;;
        esac
        k=$((k + 1))
    done
}

# A $ and what it expands, which makes its word one the shell works out: a $( ) put in subs, a $(( )) or ${ } searched
# for one, an unquoted $' ' read to its end.
bash_dollar() {
    local quoted="$1" j depth=0
    flags+=u; have=true
    case "${s:k+1:1}" in
        '(')
            bash_close "$s" $((k + 2))
            j=$close_at
            scan_expansions "${s:k:j-k+1}"
            word+='$(...)'
            k=$j ;;
        '{')
            j=$((k + 1))
            while :; do
                [ $j -lt $n ] || cant_read
                case "${s:j:1}" in
                    '\') j=$((j + 1)) ;;
                    '{') depth=$((depth + 1)) ;;
                    '}')
                        depth=$((depth - 1))
                        if [ $depth -eq 0 ]; then break; fi ;;
                esac
                j=$((j + 1))
            done
            scan_expansions "${s:k+2:j-k-2}"
            word+='${...}'
            k=$j ;;
        "'")
            if $quoted; then
                word+='$'
                return 0
            fi
            k=$((k + 2))
            while :; do
                [ $k -lt $n ] || cant_read
                case "${s:k:1}" in
                    '\') k=$((k + 1)) ;;
                    "'") break ;;
                esac
                k=$((k + 1))
            done
            word+="\$'...'" ;;
        *) word+='$' ;;
    esac
    return 0
}

# A backquote's command, put in subs.
bash_backquote() {
    backquote_close "$s" $((k + 1))
    subs+=("${s:k+1:close_at-k-1}")
    word+='`...`'; flags+=u; have=true
    k=$close_at
    return 0
}

# A (( )) where a command starts, passed over whole when its second ( closes right before its last ), its expansions
# put in subs; took says whether it was one.
bash_arith() {
    local inner
    bash_close "$s" $((k + 1))
    inner="${s:k+1:close_at-k-1}"
    if [ "${inner:0:1}" = '(' ] && [ "${inner: -1}" = ')' ]; then
        scan_expansions "${inner:1:${#inner}-2}"
        k=$close_at
        took=true
    fi
    return 0
}

# A [[ ]] where a command starts, passed over to the ]] that ends a word, its expansions put in subs, so its < and >
# are never read as redirections.
bash_test() {
    local j=$((k + 2)) rest
    while :; do
        rest="${s:j}"
        [[ "$rest" == *']]'* ]] || cant_read
        rest="${rest%%]]*}"
        j=$((j + ${#rest} + 2))
        if [ $j -ge $n ]; then break; fi
        case "${s:j:1}" in ' ' | $'\t' | ';' | '&' | '|' | ')' | $'\n') break ;; esac
    done
    scan_expansions "${s:k+2:j-k-4}"
    k=$((j - 1))
    cmdpos=false
    return 0
}

# The bodies of the heredocs opened on the line that just ended, passed over line by line up to each one's delimiter,
# with <<-'s leading tabs dropped; a body whose delimiter isn't quoted has its expansions put in subs.
bash_bodies() {
    local d pos=$((k + 1)) line cmp body
    for ((d = 0; d < ${#delims[@]}; d++)); do
        body=""
        while [ $pos -lt $n ]; do
            line="${s:pos}"
            line="${line%%$'\n'*}"
            pos=$((pos + ${#line} + 1))
            cmp="$line"
            if [ "${dstrip[d]}" = true ]; then
                while [ "${cmp:0:1}" = $'\t' ]; do cmp="${cmp:1}"; done
            fi
            if [ "$cmp" = "${delims[d]}" ]; then break; fi
            body+="$line"$'\n'
        done
        if [ "${dquoted[d]}" = false ]; then scan_expansions "$body"; fi
    done
    delims=(); dquoted=(); dstrip=()
    k=$((pos - 1))
    return 0
}

# Reads each simple command of a lexed Bash command, between its separators, for the files it writes.
parse_bash() {
    local k=0 n=${#tw[@]} start
    while [ $k -le $n ]; do
        start=$k
        while [ $k -lt $n ]; do
            if [ "${tk[k]}" = o ]; then
                case "${tw[k]}" in ';' | '&' | '&&' | '||' | '|' | '|&' | ';;' | ';&' | ';;&' | '(' | ')' | $'\n') break ;; esac
            fi
            k=$((k + 1))
        done
        bash_segment "$start" "$k"
        k=$((k + 1))
    done
    return 0
}

# One simple command, its redirections read wherever they stand and its other words kept, in ws and wf, for
# bash_command. A redirection's own word is passed over: a heredoc's delimiter, a here-string, a file read.
bash_segment() {
    local j="$1" end="$2" op w f got
    local -a ws=() wf=()
    while [ $j -lt $end ]; do
        if [ "${tk[j]}" = w ]; then
            ws+=("${tw[j]}"); wf+=("${tf[j]}")
            j=$((j + 1))
            continue
        fi
        op="${tw[j]}"
        got=false
        if [ $((j + 1)) -lt $end ] && [ "${tk[j + 1]}" = w ]; then
            w="${tw[j + 1]}"; f="${tf[j + 1]}"; got=true
            j=$((j + 1))
        fi
        j=$((j + 1))
        case "$op" in
            '>' | '>>' | '>|' | '&>' | '&>>' | '<>')
                if $got; then target "$w" "$f"; else target "the file after $op is one" m; fi ;;
            '>&')
                if ! $got; then
                    target "the file after $op is one" m
                elif [[ "$f" == *u* ]] || ! [[ "$w" =~ ^[0-9]+$ || "$w" = - ]]; then
                    target "$w" "$f"
                fi ;;
        esac
    done
    bash_command
    return 0
}

# The program of one simple command, past its reserved words, its assignments and the wrappers that run another, and
# the files it writes by its name.
bash_command() {
    local i=0 m=${#ws[@]} w
    while [ $i -lt $m ]; do
        w="${ws[i]}"
        if [[ "${wf[i]}" != *[qQ]* ]]; then
            case "$w" in
                if | then | else | elif | fi | do | done | while | until | '!' | '{' | '}' | esac | coproc)
                    i=$((i + 1))
                    continue ;;
                for | select | case) return 0 ;;
                function)
                    i=$((i + 2))
                    continue ;;
            esac
        fi
        if [[ "${wf[i]}" != *Q* && "$w" =~ $assign_re ]]; then
            i=$((i + 1))
            continue
        fi
        [[ "${wf[i]}" != *u* ]] || return 0
        name_of "$w"
        case "$name" in
            env)
                i=$((i + 1))
                while [ $i -lt $m ]; do
                    case "${ws[i]}" in
                        -C | --chdir) moved=true; i=$((i + 2)) ;;
                        -C* | --chdir=*) moved=true; i=$((i + 1)) ;;
                        -u | --unset) i=$((i + 2)) ;;
                        -S* | --split-string*) return 0 ;;
                        -* | *=*) i=$((i + 1)) ;;
                        *) break ;;
                    esac
                done ;;
            timeout)
                i=$((i + 1))
                while [ $i -lt $m ]; do
                    case "${ws[i]}" in
                        -s | -k | --signal | --kill-after) i=$((i + 2)) ;;
                        -*) i=$((i + 1)) ;;
                        *) break ;;
                    esac
                done
                i=$((i + 1)) ;;
            command)
                i=$((i + 1))
                while [ $i -lt $m ]; do
                    case "${ws[i]}" in
                        -v | -V) return 0 ;;
                        -*) i=$((i + 1)) ;;
                        *) break ;;
                    esac
                done ;;
            exec | nice)
                i=$((i + 1))
                while [ $i -lt $m ]; do
                    case "${ws[i]}" in
                        -a | -n | --adjustment) i=$((i + 2)) ;;
                        -*) i=$((i + 1)) ;;
                        *) break ;;
                    esac
                done ;;
            time)
                i=$((i + 1))
                while [ $i -lt $m ] && [ "${ws[i]:0:1}" = - ]; do i=$((i + 1)); done ;;
            builtin | nohup) i=$((i + 1)) ;;
            *) break ;;
        esac
    done
    [ $i -lt $m ] || return 0
    [[ "${wf[i]}" != *u* ]] || return 0
    name_of "${ws[i]}"
    case "$name" in
        cd | pushd | popd) moved=true ;;
        tee) words_written $((i + 1)) "" "" d ;;
        rm | rmdir | unlink) words_written $((i + 1)) "" "" "" ;;
        touch) words_written $((i + 1)) drt "date reference" "" ;;
        mkdir) words_written $((i + 1)) m "mode" "" ;;
        truncate) words_written $((i + 1)) sr "size reference" "" ;;
        sed) sed_written $((i + 1)) ;;
        dd) dd_written ;;
        cp | mv | ln) copy_words $((i + 1)) "$name" ;;
        openscad) openscad_written $((i + 1)) ;;
        kicad-cli) kicad_written $((i + 1)) ;;
    esac
    return 0
}

# Whether a long option, without its --, is a start of one of the names given that takes a value, into takes.
long_takes() {
    local each
    takes=false
    for each in $2; do
        if [ -n "$1" ] && [ "${each#"$1"}" != "$each" ]; then takes=true; fi
    done
    return 0
}

# Every operand of a program from the given word on, each a file it writes, past its options: the short ones that take
# a value, and the long ones, by any start of their names; a flag to add to each operand comes last.
words_written() {
    local j="$1" shorts="$2" longs="$3" extra="$4" w x lname end=false
    while [ $j -lt $m ]; do
        w="${ws[j]}"
        if $end || [ "${w:0:1}" != - ] || [ "$w" = - ] || [[ "${wf[j]}" == *u* ]]; then
            target "$w" "${wf[j]}$extra"
            j=$((j + 1))
            continue
        fi
        if [ "$w" = -- ]; then
            end=true
            j=$((j + 1))
            continue
        fi
        if [ "${w:0:2}" = -- ]; then
            lname="${w:2}"
            long_takes "$lname" "$longs"
            if [[ "$lname" != *=* ]] && $takes; then j=$((j + 1)); fi
            j=$((j + 1))
            continue
        fi
        for ((x = 1; x < ${#w}; x++)); do
            if [[ "$shorts" == *"${w:x:1}"* ]]; then
                if [ $((x + 1)) -eq ${#w} ]; then j=$((j + 1)); fi
                break
            fi
        done
        j=$((j + 1))
    done
    return 0
}

# sed's files, written only with -i, in a short cluster or a start of --in-place; the first operand is its script
# unless -e, -f, --expression or --file gave one.
sed_written() {
    local j="$1" w x lname inplace=false script=false end=false start=1
    local -a files=() fflags=()
    while [ $j -lt $m ]; do
        w="${ws[j]}"
        if $end || [ "${w:0:1}" != - ] || [ "$w" = - ] || [[ "${wf[j]}" == *u* ]]; then
            files+=("$w"); fflags+=("${wf[j]}")
            j=$((j + 1))
            continue
        fi
        if [ "$w" = -- ]; then
            end=true
            j=$((j + 1))
            continue
        fi
        if [ "${w:0:2}" = -- ]; then
            lname="${w:2}"
            lname="${lname%%=*}"
            if [ -z "$lname" ]; then
                :
            elif [[ "in-place" == "$lname"* ]]; then
                inplace=true
            elif [[ "expression" == "$lname"* || "file" == "$lname"* ]]; then
                script=true
                if [[ "$w" != *=* ]]; then j=$((j + 1)); fi
            elif [[ "line-length" == "$lname"* ]] && [[ "$w" != *=* ]]; then
                j=$((j + 1))
            fi
            j=$((j + 1))
            continue
        fi
        for ((x = 1; x < ${#w}; x++)); do
            case "${w:x:1}" in
                i)
                    inplace=true
                    break ;;
                e | f | l)
                    if [ "${w:x:1}" != l ]; then script=true; fi
                    if [ $((x + 1)) -eq ${#w} ]; then j=$((j + 1)); fi
                    break ;;
            esac
        done
        j=$((j + 1))
    done
    $inplace || return 0
    if $script; then start=0; fi
    for ((x = start; x < ${#files[@]}; x++)); do target "${files[x]}" "${fflags[x]}"; done
    return 0
}

# dd's output file, its of=.
dd_written() {
    local j
    for ((j = i + 1; j < m; j++)); do
        if [ "${ws[j]:0:3}" = of= ]; then target "${ws[j]:3}" "${wf[j]}"; fi
    done
    return 0
}

# cp, mv or ln, given as kind: its options read for -t or --target-directory, a folder every source goes into, -T or
# --no-target-directory, a target that is a file, and -S or --suffix, which takes a value; then copy_rules.
copy_words() {
    local j="$1" kind="$2" w x lname tdir="" tflags="" tset=false notarget=false end=false last
    local -a srcs=() srcf=()
    while [ $j -lt $m ]; do
        w="${ws[j]}"
        if $end || [ "${w:0:1}" != - ] || [ "$w" = - ] || [[ "${wf[j]}" == *u* ]]; then
            srcs+=("$w"); srcf+=("${wf[j]}")
            j=$((j + 1))
            continue
        fi
        if [ "$w" = -- ]; then
            end=true
            j=$((j + 1))
            continue
        fi
        if [ "${w:0:2}" = -- ]; then
            lname="${w:2}"
            lname="${lname%%=*}"
            if [ -n "$lname" ] && [[ "target-directory" == "$lname"* ]]; then
                tset=true
                if [[ "$w" == *=* ]]; then
                    tdir="${w#*=}"; tflags="${wf[j]}"
                else
                    j=$((j + 1))
                    copy_folder_after "$w"
                fi
            elif [ ${#lname} -ge 2 ] && [[ "suffix" == "$lname"* ]] && [[ "$w" != *=* ]]; then
                j=$((j + 1))
            elif [ ${#lname} -ge 4 ] && [[ "no-target-directory" == "$lname"* ]]; then
                notarget=true
            fi
            j=$((j + 1))
            continue
        fi
        for ((x = 1; x < ${#w}; x++)); do
            case "${w:x:1}" in
                T) notarget=true ;;
                t)
                    tset=true
                    if [ $((x + 1)) -lt ${#w} ]; then
                        tdir="${w:x+1}"; tflags="${wf[j]}"
                    else
                        j=$((j + 1))
                        copy_folder_after -t
                    fi
                    break ;;
                S)
                    if [ $((x + 1)) -eq ${#w} ]; then j=$((j + 1)); fi
                    break ;;
            esac
        done
        j=$((j + 1))
    done
    if $tset; then
        copy_rules "$kind" "$tdir" "$tflags" folder
        return 0
    fi
    if [ ${#srcs[@]} -eq 1 ] && [ "$kind" = ln ]; then
        copy_rules ln . "" folder
        return 0
    fi
    [ ${#srcs[@]} -ge 2 ] || return 0
    last=$((${#srcs[@]} - 1))
    w="${srcs[last]}"
    x="${srcf[last]}"
    srcs=("${srcs[@]:0:last}")
    srcf=("${srcf[@]:0:last}")
    if $notarget; then
        copy_rules "$kind" "$w" "$x" file
    else
        copy_rules "$kind" "$w" "$x" either
    fi
    return 0
}

# The folder a -t gives, the word at j, or a missing one.
copy_folder_after() {
    if [ $j -lt $m ]; then
        tdir="${ws[j]}"; tflags="${wf[j]}"
    else
        tdir="the folder after $1 is one"; tflags=m
    fi
    return 0
}

# What a copy, a move or a link writes, its sources in srcs and srcf: into a folder, each source's name in it; as a
# file, the target alone; either, decided by a / at the target's end or more than one source, and with one source and
# no /, both the target and the source's name in it, since the target may be a folder. A move also removes each
# source.
copy_rules() {
    local kind="$1" dest="$2" destf="$3" mode="$4" k
    if [ "$mode" = either ] && { [ ${#srcs[@]} -gt 1 ] || [[ "$dest" == *[/\\] ]]; }; then mode=folder; fi
    case "$mode" in
        folder)
            for ((k = 0; k < ${#srcs[@]}; k++)); do joined "$dest" "$destf" "${srcs[k]}" "${srcf[k]}"; done ;;
        file) target "$dest" "$destf" ;;
        either)
            target "$dest" "$destf"
            joined "$dest" "$destf" "${srcs[0]}" "${srcf[0]}" ;;
    esac
    if [ "$kind" = mv ]; then
        for ((k = 0; k < ${#srcs[@]}; k++)); do target "${srcs[k]}" "${srcf[k]}"; done
    fi
    return 0
}

# A source's name in a folder: the folder, its flags, the source and its flags. A folder this check can't place is
# refused as itself, and a source's name it can't place passes only in the agent's own folder of the scratchpad.
joined() {
    local base="$3"
    while [ ${#base} -gt 1 ] && [[ "${base: -1}" == [/\\] ]]; do base="${base%?}"; done
    base="${base##*[/\\]}"
    if [[ "$2" == *[um]* ]]; then
        target "$1" "$2"
    elif [[ "$4" == *m* ]]; then
        target "$3" "$4"
    elif [[ "$4" == *u* ]]; then
        target "${1%[/\\]}/$base" n
    else
        target "${1%[/\\]}/$base" ""
    fi
    return 0
}

# openscad's output, -o, and its dependency file, -d, given apart or joined to the option.
openscad_written() {
    local j="$1" w
    while [ $j -lt $m ]; do
        w="${ws[j]}"
        case "$w" in
            --*) ;;
            -o | -d)
                j=$((j + 1))
                if [ $j -lt $m ]; then target "${ws[j]}" "${wf[j]}d"; else target "the file after $w is one" m; fi ;;
            -o* | -d*) target "${w:2}" "${wf[j]}d" ;;
            -D | -p | -P | -m) j=$((j + 1)) ;;
        esac
        j=$((j + 1))
    done
    return 0
}

# kicad-cli's output, -o or --output, given apart or joined to the option.
kicad_written() {
    local j="$1" w
    while [ $j -lt $m ]; do
        w="${ws[j]}"
        case "$w" in
            -o | --output)
                j=$((j + 1))
                if [ $j -lt $m ]; then target "${ws[j]}" "${wf[j]}d"; else target "the file after $w is one" m; fi ;;
            --output=*) target "${w#--output=}" "${wf[j]}d" ;;
            --*) ;;
            -o*) target "${w:2}" "${wf[j]}d" ;;
        esac
        j=$((j + 1))
    done
    return 0
}

# A Bash command, read for the files it writes, then each command it runs inside, in turn.
analyze_bash() {
    local -a tw=() tk=() tf=() subs=()
    local each
    lex_bash "$1"
    parse_bash
    for each in "${subs[@]}"; do analyze_bash "$each"; done
    return 0
}

# The index of the ) or } that closes the ( or { at the given index of a PowerShell command, into close_at. A quote, a
# backtick escape and a comment are passed over, a nested ( or { opens a level, and a $( inside double quotes opens
# one of its own. One that never closes, or closes with the other bracket, can't be read.
pwsh_close() {
    local s="$1" k=$(($2 + 1)) n=${#1} c stack rest
    if [ "${s:$2:1}" = '(' ]; then stack=')'; else stack='}'; fi
    while [ $k -lt $n ]; do
        c="${s:k:1}"
        if [ "${stack: -1}" = '"' ]; then
            case "$c" in
                '`') k=$((k + 1)) ;;
                '"')
                    if [ "${s:k+1:1}" = '"' ]; then k=$((k + 1)); else stack="${stack%?}"; fi ;;
                '$') if [ "${s:k+1:1}" = '(' ]; then stack+=')'; k=$((k + 1)); fi ;;
            esac
        else
            case "$c" in
                '`') k=$((k + 1)) ;;
                "'")
                    rest="${s:k+1}"
                    [[ "$rest" == *"'"* ]] || cant_read
                    rest="${rest%%\'*}"
                    k=$((k + ${#rest} + 1)) ;;
                '"') stack+='"' ;;
                '(') stack+=')' ;;
                '{') stack+='}' ;;
                ')' | '}')
                    [ "$c" = "${stack: -1}" ] || cant_read
                    stack="${stack%?}"
                    if [ -z "$stack" ]; then
                        close_at=$k
                        return 0
                    fi ;;
                '#')
                    if [ $k -eq 0 ] || [[ "${s:k-1:1}" == [[:space:]] ]]; then
                        rest="${s:k}"
                        rest="${rest%%$'\n'*}"
                        k=$((k + ${#rest} - 1))
                    fi ;;
            esac
        fi
        k=$((k + 1))
    done
    cant_read
}

# Every $( ) in a PowerShell here-string that expands, put in subs.
pwsh_scan() {
    local s="$1" k=0 n=${#1}
    while [ $k -lt $n ]; do
        case "${s:k:1}" in
            '`') k=$((k + 1)) ;;
            '$')
                if [ "${s:k+1:1}" = '(' ]; then
                    pwsh_close "$s" $((k + 1))
                    subs+=("${s:k+2:close_at-k-2}")
                    k=$close_at
                fi ;;
        esac
        k=$((k + 1))
    done
    return 0
}

# Splits a PowerShell command into tw, tk and tf, as lex_bash does Bash's. A ( ), $( ), @( ), { } or @{ } is put in
# subs and its place in the word kept, a here-string is one word, a comment is dropped, and a , is an operator of its
# own. A redirection's stream, a digit or *, goes with it.
lex_pwsh() {
    local s="$1" n=${#1} k=0 c rest word="" flags="" have=false
    tw=(); tk=(); tf=()
    while [ $k -lt $n ]; do
        c="${s:k:1}"
        case "$c" in
            ' ' | $'\t' | $'\r') pwsh_flush ;;
            $'\n') pwsh_flush; pwsh_op $'\n' ;;
            "'") pwsh_single ;;
            '"') pwsh_double ;;
            '`')
                if [ "${s:k+1:1}" != $'\n' ]; then
                    $have || flags+=Q
                    word+="${s:k+1:1}"; flags+=q; have=true
                fi
                k=$((k + 1)) ;;
            '@')
                took=false
                if ! $have; then
                    case "${s:k+1:1}" in
                        "'" | '"') here_string ;;
                        '(' | '{')
                            k=$((k + 1))
                            pwsh_inner
                            took=true ;;
                    esac
                fi
                if ! $took; then word+="$c"; flags+=u; have=true; fi ;;
            '$')
                flags+=u; have=true
                case "${s:k+1:1}" in
                    '(')
                        k=$((k + 1))
                        pwsh_inner ;;
                    '{')
                        rest="${s:k+1}"
                        [[ "$rest" == *'}'* ]] || cant_read
                        rest="${rest%%\}*}"
                        word+="\$$rest}"
                        k=$((k + ${#rest} + 1)) ;;
                    *) word+='$' ;;
                esac ;;
            '(' | '{') pwsh_inner ;;
            ')' | '}') cant_read ;;
            ';') pwsh_flush; pwsh_op ';' ;;
            '|' | '&')
                pwsh_flush
                if [ "${s:k+1:1}" = "$c" ]; then
                    pwsh_op "$c$c"
                    k=$((k + 1))
                else
                    pwsh_op "$c"
                fi ;;
            ',') pwsh_flush; pwsh_op , ;;
            '>') pwsh_redirect ;;
            '<')
                pwsh_flush
                if [ "${s:k+1:1}" = '#' ]; then
                    rest="${s:k+2}"
                    [[ "$rest" == *'#>'* ]] || cant_read
                    rest="${rest%%#>*}"
                    k=$((k + 2 + ${#rest} + 1))
                else
                    pwsh_op '<'
                fi ;;
            '#')
                if $have; then
                    word+="$c"
                else
                    rest="${s:k}"
                    rest="${rest%%$'\n'*}"
                    k=$((k + ${#rest} - 1))
                fi ;;
            '*' | '?' | '[') word+="$c"; flags+=u; have=true ;;
            *) word+="$c"; have=true ;;
        esac
        k=$((k + 1))
    done
    pwsh_flush
    return 0
}

# Ends the PowerShell word being read, if any, and adds an operator.
pwsh_flush() {
    if $have; then tw+=("$word"); tk+=(w); tf+=("$flags"); fi
    word=""; flags=""; have=false
    return 0
}
pwsh_op() { tw+=("$1"); tk+=(o); tf+=(""); }

# A single-quoted part of a word, where '' is one quote.
pwsh_single() {
    local rest
    $have || flags+=Q
    flags+=q; have=true
    k=$((k + 1))
    while :; do
        rest="${s:k}"
        [[ "$rest" == *"'"* ]] || cant_read
        rest="${rest%%\'*}"
        word+="$rest"
        k=$((k + ${#rest}))
        if [ "${s:k+1:1}" != "'" ]; then return 0; fi
        word+="'"
        k=$((k + 2))
    done
}

# A double-quoted part of a word, where a backtick escapes, "" is one quote, and a $ expands.
pwsh_double() {
    local d
    $have || flags+=Q
    flags+=q; have=true
    k=$((k + 1))
    while :; do
        [ $k -lt $n ] || cant_read
        d="${s:k:1}"
        case "$d" in
            '`')
                k=$((k + 1))
                word+="${s:k:1}" ;;
            '"')
                if [ "${s:k+1:1}" != '"' ]; then return 0; fi
                word+='"'
                k=$((k + 1)) ;;
            '$')
                flags+=u
                if [ "${s:k+1:1}" = '(' ]; then
                    k=$((k + 1))
                    pwsh_inner
                else
                    word+='$'
                fi ;;
            *) word+="$d" ;;
        esac
        k=$((k + 1))
    done
}

# The ( or { at k and its inside, put in subs, its place in the word kept as one the shell works out.
pwsh_inner() {
    pwsh_close "$s" $k
    subs+=("${s:k+1:close_at-k-1}")
    word+="${s:k:1}...${s:close_at:1}"; flags+=u; have=true
    k=$close_at
    return 0
}

# A here-string, @' or @" at the end of its line, up to the line that starts with '@ or "@, as one word; took says
# whether it was one. One of @" that holds a $ is a word the shell works out, its $( ) put in subs.
here_string() {
    local q="${s:k+1:1}" line rest body bstart
    rest="${s:k+2}"
    [[ "$rest" == *$'\n'* ]] || return 0
    line="${rest%%$'\n'*}"
    [[ "$line" =~ ^[[:blank:]]*$ ]] || return 0
    rest="${rest#*$'\n'}"
    bstart=$((k + 2 + ${#line} + 1))
    if [ "${rest:0:2}" = "$q@" ]; then
        body=""
        k=$((bstart + 1))
    else
        [[ "$rest" == *$'\n'"$q@"* ]] || cant_read
        body="${rest%%$'\n'"$q@"*}"
        k=$((bstart + ${#body} + 2))
    fi
    word+="$body"; flags+=Qq; have=true
    if [ "$q" = '"' ] && [[ "$body" == *'$'* ]]; then
        flags+=u
        pwsh_scan "$body"
    fi
    took=true
    return 0
}

# A redirection, > or >>, or a stream joined to another, as 2>&1; a digit or * right before it names its stream.
pwsh_redirect() {
    if $have && [[ "$flags" != *q* && "$word" == [1-6*] ]]; then word=""; flags=""; have=false; fi
    pwsh_flush
    if [ "${s:k+1:1}" = '>' ]; then
        pwsh_op '>>'
        k=$((k + 1))
    elif [ "${s:k+1:1}" = '&' ] && [[ "${s:k+2:1}" == [1-6] ]]; then
        pwsh_op '>&'
        k=$((k + 2))
    else
        pwsh_op '>'
    fi
    return 0
}

# Reads each pipeline element of a lexed PowerShell command, between its separators, for the files it writes.
parse_pwsh() {
    local k=0 n=${#tw[@]} start
    while [ $k -le $n ]; do
        start=$k
        while [ $k -lt $n ]; do
            if [ "${tk[k]}" = o ]; then
                case "${tw[k]}" in ';' | '|' | '||' | '&&' | '&' | $'\n') break ;; esac
            fi
            k=$((k + 1))
        done
        pwsh_segment "$start" "$k"
        k=$((k + 1))
    done
    return 0
}

# One PowerShell command, its redirections read wherever they stand and its other words kept, a , among them as a word
# with the flag c, in ws and wf, for pwsh_command.
pwsh_segment() {
    local j="$1" end="$2" op
    local -a ws=() wf=()
    while [ $j -lt $end ]; do
        if [ "${tk[j]}" = w ]; then
            ws+=("${tw[j]}"); wf+=("${tf[j]}")
            j=$((j + 1))
            continue
        fi
        op="${tw[j]}"
        j=$((j + 1))
        case "$op" in
            ,) ws+=(,); wf+=(c) ;;
            '>' | '>>')
                if [ $j -lt $end ] && [ "${tk[j]}" = w ]; then
                    target "${tw[j]}" "${tf[j]}"
                    j=$((j + 1))
                else
                    target "the file after $op is one" m
                fi ;;
            '<') if [ $j -lt $end ] && [ "${tk[j]}" = w ]; then j=$((j + 1)); fi ;;
        esac
    done
    pwsh_command
    return 0
}

# The parameters of PowerShell's file cmdlets, each spelling with the name it stands for; a path's every spelling
# stands for path, so naming any of them names the path.
item_values="path=path literalpath=path pspath=path lp=path filter=filter include=include exclude=exclude credential=credential"
file_values="filepath=path path=path literalpath=path pspath=path lp=path encoding=encoding inputobject=inputobject"
common_values="erroraction=x ea=x warningaction=x wa=x informationaction=x infa=x errorvariable=x ev=x warningvariable=x"
common_values+=" wv=x informationvariable=x iv=x outvariable=x ov=x outbuffer=x ob=x pipelinevariable=x pv=x"
common_values+=" progressaction=x proga=x"
common_switches="verbose vb debug db whatif wi confirm cf"

# The cmdlet of one PowerShell command, past an assignment, known by its name or alias, and the files it writes.
pwsh_command() {
    local i=0 m=${#ws[@]} k has=false nv="" nf="" dir
    local -a bn=() bv=() bf=() srcs=() srcf=()
    if [ $m -ge 2 ] && [ "${ws[0]:0:1}" = '$' ] && [[ "${wf[0]}" != *Q* && "${ws[1]}" =~ $pwsh_assign_re ]]; then i=2; fi
    [ $i -lt $m ] || return 0
    [[ "${wf[i]}" != *u* ]] || return 0
    name_of "${ws[i]}"
    case "$name" in
        ac) name=add-content ;;
        clc) name=clear-content ;;
        tee) name=tee-object ;;
        rm | del | erase | ri | rd | rmdir) name=remove-item ;;
        ni | mkdir | md) name=new-item ;;
        cp | copy | cpi) name=copy-item ;;
        mv | move | mi) name=move-item ;;
        ren | rni) name=rename-item ;;
    esac
    case "$name" in
        cd | sl | chdir | pushd | popd | set-location | push-location | pop-location) moved=true; return 0 ;;
        openscad) openscad_written $((i + 1)); return 0 ;;
        kicad-cli) kicad_written $((i + 1)); return 0 ;;
        set-content | add-content)
            pwsh_bind "path value" "$item_values value=value encoding=encoding stream=stream" "force passthru nonewline asbytestream" ;;
        clear-content | remove-item) pwsh_bind "path" "$item_values stream=stream" "force recurse" ;;
        out-file) pwsh_bind "path encoding" "$file_values width=width" "append force noclobber nonewline" ;;
        tee-object) pwsh_bind "path" "$file_values variable=variable" "append" ;;
        new-item) pwsh_bind "path" "path=path pspath=path lp=path name=name itemtype=itemtype type=itemtype value=value credential=credential" "force" ;;
        copy-item | move-item)
            pwsh_bind "path destination" "$item_values destination=destination fromsession=x tosession=x" "container force recurse passthru" ;;
        rename-item) pwsh_bind "path newname" "path=path literalpath=path pspath=path lp=path newname=newname credential=credential" "force passthru" ;;
        *) return 0 ;;
    esac
    for ((k = 0; k < ${#bn[@]}; k++)); do
        case "${bn[k]}" in
            path) has=true; srcs+=("${bv[k]}"); srcf+=("${bf[k]}") ;;
            name | newname | destination | variable)
                if [ -z "$nf" ]; then nv="${bv[k]}"; nf="${bf[k]}-"; fi ;;
        esac
    done
    nf="${nf%-}"
    case "$name" in
        copy-item | move-item)
            dir=cp
            if [ "$name" = move-item ]; then dir=mv; fi
            if ! $has; then
                target "a ${ws[i]} given no path writes the files its pipeline names, which" m
            elif [ -z "$nv$nf" ]; then
                copy_rules "$dir" . "" folder
            else
                copy_rules "$dir" "$nv" "$nf" either
            fi
            return 0 ;;
    esac
    if ! $has; then
        if [ "$name" = tee-object ] && [ -n "$nv$nf" ]; then return 0; fi
        if [ "$name" = new-item ] && [ -n "$nv$nf" ]; then
            srcs=(.); srcf=("")
        else
            target "a ${ws[i]} given no path writes the files its pipeline names, which" m
            return 0
        fi
    fi
    for ((k = 0; k < ${#srcs[@]}; k++)); do
        case "$name" in
            new-item)
                if [ -z "$nv$nf" ]; then
                    target "${srcs[k]}" "${srcf[k]}"
                elif [[ "$nf" == *m* ]]; then
                    target "$nv" "$nf"
                else
                    target "${srcs[k]%[/\\]}/$nv" "${srcf[k]}$nf"
                fi ;;
            rename-item)
                target "${srcs[k]}" "${srcf[k]}"
                if [ -n "$nv$nf" ]; then
                    dir=.
                    if [[ "${srcs[k]}" == *[/\\]* ]]; then dir="${srcs[k]%[/\\]*}"; fi
                    if [[ "$nf" == *m* ]]; then target "$nv" "$nf"; else target "$dir/$nv" "${srcf[k]}$nf"; fi
                fi ;;
            *) target "${srcs[k]}" "${srcf[k]}" ;;
        esac
    done
    return 0
}

# Binds a cmdlet's words to its parameters, into bn, bv and bf: a parameter given -Name or -Name:value, by its whole
# spelling or else by any start of one, a path's first; a word with no name, to the next of its places not yet named;
# a list after a , to the same parameter. A parameter not among the values is a switch, and takes no word.
pwsh_bind() {
    local positional="$1" values="$2 $common_values" switches="$3 $common_switches" j=$((i + 1)) w f pname attached
    local colon named=" " p
    while [ $j -lt $m ]; do
        w="${ws[j]}"; f="${wf[j]}"
        j=$((j + 1))
        if [ "$f" = c ]; then continue; fi
        if [[ "$f" != *Q* && "$w" =~ ^-[A-Za-z_?] ]]; then
            pname="${w:1}"; attached=""; colon=false
            if [[ "$pname" == *:* ]]; then
                attached="${pname#*:}"; pname="${pname%%:*}"; colon=true
            fi
            pwsh_param "${pname,,}" "$values" "$switches"
            [ -n "$canon" ] || continue
            named+="$canon "
            if $colon && [ -n "$attached" ]; then
                bind_value "$canon" "$attached" "$f"
            elif [ $j -lt $m ] && [ "${wf[j]}" != c ] && { [[ "${wf[j]}" == *Q* ]] || ! [[ "${ws[j]}" =~ ^-[A-Za-z_?] ]]; }; then
                bind_value "$canon" "${ws[j]}" "${wf[j]}"
                j=$((j + 1))
            else
                bind_value "$canon" "the file after -$pname is one" m
            fi
            list_more "$canon"
            continue
        fi
        canon=""
        for p in $positional; do
            if [[ "$named" != *" $p "* ]]; then
                canon="$p"
                break
            fi
        done
        if [ -n "$canon" ]; then
            named+="$canon "
            bind_value "$canon" "$w" "$f"
            list_more "$canon"
        fi
    done
    return 0
}

# The parameter a spelling names, lower case, into canon: its whole spelling first, then a switch's, then any start of
# a value's spelling, a path's before the rest. A switch, or a name this check doesn't know, leaves canon empty.
pwsh_param() {
    local want="$1" each sp first=""
    canon=""
    for each in $2; do
        if [ "${each%%=*}" = "$want" ]; then
            canon="${each#*=}"
            return 0
        fi
    done
    for each in $3; do
        if [ "$each" = "$want" ]; then return 0; fi
    done
    for each in $2; do
        sp="${each%%=*}"
        if [ "${sp#"$want"}" != "$sp" ]; then
            if [ "${each#*=}" = path ]; then
                canon=path
                return 0
            fi
            if [ -z "$first" ]; then first="${each#*=}"; fi
        fi
    done
    canon="$first"
    return 0
}

# One value bound to a parameter, and the rest of its list, each after a ,.
bind_value() { bn+=("$1"); bv+=("$2"); bf+=("$3"); }
list_more() {
    while [ $((j + 1)) -lt $m ] && [ "${wf[j]}" = c ]; do
        bind_value "$1" "${ws[j + 1]}" "${wf[j + 1]}"
        j=$((j + 2))
    done
    return 0
}

# A PowerShell command, read for the files it writes, then each command it runs inside, in turn.
analyze_pwsh() {
    local -a tw=() tk=() tf=() subs=()
    local each
    lex_pwsh "$1"
    parse_pwsh
    for each in "${subs[@]}"; do analyze_pwsh "$each"; done
    return 0
}

# A relative or Git Bash path a command gives, as a whole one with its drive letter, into placed, with no / at its end.
# A leading ./ goes; in Bash, /c/... is C:/...; a path rooted any other way can't be placed; and a relative one is read
# against cwd, unless the command changes its folder or cwd couldn't be placed.
place_path() {
    local p="$1"
    if [ "${p:0:2}" = ./ ] || [ "${p:0:2}" = '.\' ]; then p="${p:2}"; fi
    if [[ "$p" =~ ^[A-Za-z]:[/\\] ]]; then
        :
    elif [ "$tool" = Bash ] && [[ "$p" =~ ^/([A-Za-z])(/.*)?$ ]]; then
        p="${BASH_REMATCH[1]}:${BASH_REMATCH[2]:-/}"
    elif [ -z "$p" ] || [[ "$p" == [/\\~]* || "$p" =~ ^[A-Za-z]: ]]; then
        unplaced "'$1'"
    else
        if $moved; then refuse "'$1' is a relative path after a change of folder, which this check can't follow"; fi
        [ -n "$cwd" ] ||
            refuse "'$1' is a relative path, and Claude Code named no folder for the call (cwd) this check can place"
        p="$cwd/$p"
    fi
    while [ ${#p} -gt 3 ] && [[ "${p: -1}" == [/\\] ]]; do p="${p%?}"; done
    placed="$p"
}

# Places one file a command writes and judges it as a Write of it would be: a stream, a pipe or a PowerShell drive that
# holds no file passes, and a file the shell works out as it runs is refused.
place_target() {
    local w="$1" f="$2" low="${1,,}"
    if [[ "$f" == *m* ]]; then unsure "$w"; fi
    if [ "$tool" = PowerShell ]; then
        if [ "$low" = '$null' ]; then return 0; fi
        case "$low" in env:* | variable:* | function:* | alias:*) return 0 ;; esac
    fi
    [[ "$f" != *u* ]] || unsure "'$w' is a file"
    if [ "$tool" = Bash ]; then
        case "$w" in /dev/null | /dev/stdout | /dev/stderr) return 0 ;; esac
        if [[ "$f" == *p* ]]; then return 0; fi
    fi
    if [ "$w" = - ] && [[ "$f" == *d* ]]; then return 0; fi
    if [[ "$f" == *n* ]]; then
        place_path "${w%/*}"
        spell "$placed"
        in_own_folder "$spelled/x" || unsure "'$w' is a file"
        judge "$placed/x"
        return 0
    fi
    place_path "$w"
    judge "$placed"
    return 0
}

# The agent's own folder of the session's scratchpad, read once.
read_top_string scratchpad_dir
place_own_folder

# A rootFolder, when a Rider tool gives one, must be Nagwag's.
if [[ "$raw" =~ \"rootFolder\"[[:space:]]*: ]] && [ "$tool" != "${tool#mcp__rider__}" ]; then
    [[ "$raw" =~ \"rootFolder\"[[:space:]]*:[[:space:]]*\" ]] || unread
    rest="${raw#*\"rootFolder\"}"
    rest="${rest#*\"}"
    read_string
    [[ "${value//\\//}" =~ ^[A-Za-z]:/ ]] || refuse "the root folder '$value' isn't Nagwag's, as it isn't written with its drive letter"
    spell "$value"
    root="$spelled"
    while [ ${#root} -gt 1 ] && [ "${root: -1}" = / ]; do root="${root%/}"; done
    [ "$root" = "$project" ] || refuse "the root folder '$value' isn't Nagwag's"
fi

# A Bash or PowerShell command, every file it writes judged, once the whole command is read, so a change of folder
# anywhere in it counts.
if [ "$key" = command ]; then
    read_command
    read_top_string cwd
    place_cwd
    moved=false
    t_text=()
    t_flag=()
    if [ "$tool" = Bash ]; then analyze_bash "$command"; else analyze_pwsh "$command"; fi
    for ((t = 0; t < ${#t_text[@]}; t++)); do place_target "${t_text[t]}" "${t_flag[t]}"; done
    exit 0
fi

# The one path of Write, Edit, NotebookEdit and Rider's three refactorings.
if [ "$key" != files ]; then
    [[ "$raw" =~ \"$key\"[[:space:]]*:[[:space:]]*\" ]] || unread
    rest="${raw#*\"$key\"}"
    rest="${rest#*\"}"
    read_string
    judge "$value"
    exit 0
fi

# reformat_file's list, each of its files judged.
[[ "$raw" =~ \"files\"[[:space:]]*:[[:space:]]*\[ ]] || unread
rest="${raw#*\"files\"}"
rest="${rest#*\[}"
skip_blanks
if [ "${rest:0:1}" = ']' ]; then exit 0; fi
while :; do
    [ "${rest:0:1}" = '"' ] || unread
    rest="${rest:1}"
    read_string
    judge "$value"
    skip_blanks
    case "${rest:0:1}" in
        ']') exit 0 ;;
        ',') rest="${rest:1}"; skip_blanks ;;
        *) unread ;;
    esac
done
