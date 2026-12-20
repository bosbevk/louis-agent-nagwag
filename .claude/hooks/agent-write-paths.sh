#!/usr/bin/env bash
# Runs before every call of Claude Code's Write and Edit tools and of Rider's four tools that write, reformat_file,
# rename_refactoring, safe_delete and move_type_to_namespace (.claude/settings.json, PreToolUse), and holds each agent
# to the files of its own craft. A subagent's call carries its agent_type, and a call with none, the main session's,
# passes at once. settings.json's matcher, anchored, also names NotebookEdit, judged by its notebook_path; any other
# tool writes no file, and passes, should the matcher ever send one.
#
# The table, paths below, is the plan's: one line for each folder or file, then the agents that may write there. The
# longest entry that holds a path decides who writes it, counted in path parts, so docs/projects/ is the software
# engineer's although docs/ is the technical writer's, and hardware/eye/electronics/ the electronics engineer's
# although hardware/eye/ is the mechanical engineer's. A * stands for one device's folder in hardware/, any but
# scripts, print and pictures. An entry with no agent, such as hardware/scripts/, is written by nobody, and a path in
# no entry is refused for every agent. An agent not in writers writes nothing at all. Outside the repository, every
# agent in writers writes only strictly below its own folder of the session's scratchpad, <scratchpad>/agents/<agent>/:
# a reviewer its review file, a planner its draft or report, a builder a throwaway file. The reviewers and the planners
# have no row in the table, so in the repository they write nothing. The scratchpad is the one Claude Code names in
# scratchpad_dir, a field of the call's own object read as JSON, so a field inside tool_input or a file's own text can't
# name another. It counts only given once, as a string, written with a drive letter, ending in scratchpad, with no ~, $,
# wildcard, brace or part of dots; with none named that way, nothing outside the repository can be written.
#
# A path is placed by its letters, in lower case, as Windows reads them: forward or back slashes and a drive letter;
# Git Bash's /c/ and /tmp/ are refused, as names Claude Code's tools may resolve another way. A path that could name
# another file than the one it spells is refused: a . or .. part, a ~ as a short name has, a : past the drive, a part
# ending in a dot or a space, a wildcard, a whole path's // start, or a path that isn't whole. Write, Edit and
# NotebookEdit always carry a whole path. Rider's tools take one relative to the solution's root, Nagwag's, or a whole
# one: reformat_file a list of them, files, and the other three one, filePath.
# A rootFolder other than Nagwag's, or Nagwag's without its drive letter, is refused, since it would place every
# relative path elsewhere.
#
# What it can't see: rename_refactoring, safe_delete and move_type_to_namespace change every file that uses the symbol,
# not only the one they name, and this hook judges only the file named. A write through Bash or PowerShell gets past
# it, and so does a link or a junction inside the repository that points elsewhere. The session's diff check and the
# code review see those.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the call run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-agent-write-paths.sh beside it.

raw="$(cat)"

# A call with no agent_type, the main session's, passes here, before any function is defined, so a mistake further
# down never refuses the session's own edits. The key is matched as JSON writes it, so a file's own text, whose quotes
# arrive escaped, can't pose as it.
[[ "$raw" =~ \"agent_type\"[[:space:]]*: ]] || exit 0

# The agents that write, each name between spaces: the four builders, each with its rows in the table, then the two
# reviewers and the five planners, the product manager, both architects and the AI and test engineers, who have no row
# and so write only in their own folder of the scratchpad.
writers="software-engineer technical-writer mechanical-engineer electronics-engineer"
writers+=" code-reviewer boundary-reviewer"
writers+=" product-manager systems-architect software-architect ai-engineer test-engineer"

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

# The tool, and which of its fields name the files it writes. Any other tool writes no file, and passes.
[[ "$raw" =~ \"tool_name\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]] || unread
tool="${BASH_REMATCH[1]}"
case "$tool" in
    Write | Edit) key=file_path ;;
    NotebookEdit) key=notebook_path ;;
    mcp__rider__reformat_file) key=files ;;
    mcp__rider__rename_refactoring | mcp__rider__safe_delete | mcp__rider__move_type_to_namespace) key=filePath ;;
    *) exit 0 ;;
esac
[[ " $writers " == *" $agent "* ]] || refuse "it has no folder of its own"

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

# Claude Code's scratchpad_dir, into named, decoded, or left empty unless it is a field of the call's own object, given
# once, as a string whose only escapes are \\ and \". The input is walked a token at a time, as
# agent-model-by-difficulty.sh walks it, so a field inside tool_input, or a file's own text, can't pose as it. Inside a
# string \\ and \" are set aside first as bytes JSON never carries raw, so every quote left opens or closes a string.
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

# The agent's own folder of the session's scratchpad, read once.
read_scratchpad_dir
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
