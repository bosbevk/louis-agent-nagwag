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
# agent in writers writes only in the session's scratchpad: a reviewer its review file, a builder a throwaway file.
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

# The agents with a row in the table, on one line.
writers="software-engineer technical-writer mechanical-engineer electronics-engineer code-reviewer boundary-reviewer implementer"

# Who writes what: a folder ends with /, a file doesn't, and the agents follow. The implementer keeps the software
# engineer's paths and three of the writer's files until step 17 of NCL6 deletes it.
paths='
src/ software-engineer implementer
tests/ software-engineer implementer
.claude/hooks/ software-engineer implementer
.githooks/ software-engineer implementer
.github/ software-engineer implementer
docs/projects/ software-engineer implementer
.claude/settings.json software-engineer implementer
Directory.Build.props software-engineer implementer
Directory.Packages.props software-engineer implementer
nuget.config software-engineer implementer
.editorconfig software-engineer implementer
.gitattributes software-engineer implementer
.gitignore software-engineer implementer
Nagwag.slnx software-engineer technical-writer implementer
docs/ technical-writer
.claude/agents/ technical-writer
.claude/agents/technical-writer.md technical-writer implementer
.claude/skills/ technical-writer
.claude/rules/ technical-writer
.codex/ technical-writer
.codex/agents/technical-writer.toml technical-writer implementer
.agents/ technical-writer
hardware/*/guides/ technical-writer
film/ technical-writer
.claude/README.md technical-writer implementer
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
set -o pipefail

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

# Whether a path outside the repository is in a session's scratchpad: under one user's AppData/Local/Temp/claude/,
# the user one path part, as the read-only guard reads it, less its /tmp/claude, which a path with a drive letter
# never spells. The path is already spelled, and its parts already checked for ., .. and wildcards.
in_scratchpad() {
    [[ "$1" =~ ^/[a-z]/users/[^/]+/appdata/local/temp/claude/[^/]+ ]]
}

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
        in_scratchpad "$p" || refuse "'$given' is outside the repository and the session's scratchpad"
        return 0
    fi
    rel="${p#"$project/"}"
    owners_of
    [ -n "$owners" ] || refuse "$rel is in no folder any agent may write"
    [[ " $owners " != *" $agent "* ]] || return 0
    refuse "$rel is written by the ${owners// / or the }"
}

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
