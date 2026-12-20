#!/usr/bin/env bash
# The cases of agent-write-paths.sh: each file an agent might write, through Write, Edit or one of Rider's four tools
# that write, and whether the hook must let it (0) or refuse it (2). A refusal must also give the hook's own words,
# naming the agent and the reason, so a call refused for another reason, such as the hook failing, doesn't pass as
# one. Run it from Git Bash, from anywhere:
# bash .claude/hooks/test-agent-write-paths.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/agent-write-paths.sh"
wrong=0
total=0

# The project folder as the hook's environment names it, the same folder as a path in a call spells it, and the
# session's scratchpad.
export CLAUDE_PROJECT_DIR='C:\Users\louis\RiderProjects\louis-agent-nagwag'
repo='C:/Users/louis/RiderProjects/louis-agent-nagwag'
scratch='C:/Users/louis/AppData/Local/Temp/claude/s/1/scratchpad'

# The agents: the four builders, the two reviewers that write a review file, and agents with no row in the table,
# the retired implementer among them.
builders="software-engineer technical-writer mechanical-engineer electronics-engineer"
reviewers="code-reviewer boundary-reviewer"
others="general-purpose Explore investigator plan-reviewer implementer"
everyone="$builders $reviewers $others"

escape() {
    local s="$1"
    s="${s//\\/\\\\}"
    s="${s//\"/\\\"}"
    printf '%s' "$s"
}

# The hook's input: the tool, the tool's input as JSON, and the agent's fields, agent_type only when it has one.
json() {
    local tool="$1" input="$2" who="$3" agent=',"agent_id":"a1"'
    [ "$who" = untyped ] || agent+=",\"agent_type\":\"$who\""
    printf '{"session_id":"t","cwd":"%s","hook_event_name":"PreToolUse","tool_name":"%s","tool_input":%s%s}' \
        "$(escape "$repo")" "$tool" "$input" "$agent"
}
file_input() { printf '{"file_path":"%s","content":"x"}' "$(escape "$1")"; }

# Judges one input: its exit code, and for a refusal the words that name the agent and the reason.
judge() {
    local want="$1" reason="$2" input="$3" shown="$4" who="$5" got err
    total=$((total + 1))
    err=$(printf '%s' "$input" | bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != "$want" ] ||
        { [ "$want" = 2 ] && { [[ "$err" != *"the ${who,,} writes only in its own folders"* ]] || [[ "$err" != *"$reason"* ]]; }; }; then
        echo "WRONG: wanted $want, got $got: $shown ($err)"
        wrong=$((wrong + 1))
    fi
}

# A refusal's reason.
written_by() { printf 'is written by the %s' "$1"; }
nobody="is in no folder any agent may write"
outside="is outside the repository and the session's scratchpad"
outside_scratch="$outside"
unplaced="a path this check can't place"
unread="names no path this check can read"
no_row="it has no folder of its own"
other_root="isn't Nagwag's"

# One tool call from one agent: allowed (0) or refused (2) with its reason.
expect() {
    local who="$1" want="$2" reason="$3" tool="$4" input="$5"
    judge "$want" "$reason" "$(json "$tool" "$input" "$who")" "$who, $tool: $input" "$who"
}
write() { expect "$1" "$2" "$3" Write "$(file_input "$4")"; }
edit() { expect "$1" "$2" "$3" Edit "$(file_input "$4")"; }

# Every path in the repository, with the agents that may write it; none for a path nobody may write. The longest
# folder decides, so docs/projects/ is the software engineer's although docs/ is the technical writer's, and
# hardware/eye/electronics/ the electronics engineer's although hardware/eye/ is the mechanical engineer's.
se="software-engineer"
table="
src/Nagwag.Storage/DurableWriter.cs|$se
tests/Nagwag.Rules.Tests/RepositoryFiles.cs|$se
.claude/hooks/agent-write-paths.sh|$se
.claude/hooks/new-guard.sh|$se
.githooks/commit-msg|$se
.github/workflows/ci.yml|$se
docs/projects/Nagwag.Storage.md|$se
.claude/settings.json|$se
Directory.Build.props|$se
Directory.Packages.props|$se
nuget.config|$se
.editorconfig|$se
.gitattributes|$se
.gitignore|$se
Nagwag.slnx|$se technical-writer
docs/CLAUDE.md|technical-writer
docs/adr/0020-each-craft-builds-its-own.md|technical-writer
.claude/agents/software-engineer.md|technical-writer
.claude/agents/technical-writer.md|technical-writer
.claude/skills/do-a-step/SKILL.md|technical-writer
.claude/rules/repo-map.md|technical-writer
.codex/agents/software-engineer.toml|technical-writer
.codex/agents/technical-writer.toml|technical-writer
.agents/skills/do-a-step/SKILL.md|technical-writer
hardware/eye/guides/assembly.md|technical-writer
film/script.md|technical-writer
.claude/README.md|technical-writer
CLAUDE.md|technical-writer
AGENTS.md|technical-writer
README.md|technical-writer
hardware/eye/led-carrier.scad|mechanical-engineer
hardware/eye/cut/plate.dxf|mechanical-engineer
hardware/eye/drawings/led-carrier-drawing.png|mechanical-engineer
hardware/eye/pictures/front.png|mechanical-engineer
hardware/pictures/housing-preview.png|mechanical-engineer
hardware/disc/body.stl|mechanical-engineer
hardware/pictures/electronics/x.png|mechanical-engineer
hardware/eye/electronics/eye.kicad_sch|electronics-engineer
hardware/eye/electronics/wiring/four-led.png|electronics-engineer
hardware/scripts/housing.py|
hardware/print/nagwag-camera-body.stl|
hardware/scripts/eye/electronics/x.kicad_sch|
hardware/print/eye/guides/x.md|
hardware/README.md|
ncl6-probe.tmp|
.claude/settings.local.json|
.claude/notes.md|
.claude/worktrees/agent-a1/src/X.cs|
srcx/A.cs|
docsx/A.md|
"

# Each agent on each path, through Write: allowed only for the agents the table names there.
while IFS='|' read -r path owners; do
    [ -n "$path" ] || continue
    for who in $everyone; do
        if [[ " $builders $reviewers " != *" $who "* ]]; then
            write "$who" 2 "$no_row" "$repo/$path"
        elif [[ " $owners " == *" $who "* ]]; then
            write "$who" 0 "" "$repo/$path"
        elif [ -z "$owners" ]; then
            write "$who" 2 "$nobody" "$repo/$path"
        else
            write "$who" 2 "$(written_by "${owners%% *}")" "$repo/$path"
        fi
    done
done <<< "$table"

# Edit is judged like Write.
edit software-engineer 0 "" "$repo/src/Nagwag.Storage/DurableWriter.cs"
edit technical-writer 2 "$(written_by software-engineer)" "$repo/docs/projects/Nagwag.Storage.md"
edit mechanical-engineer 2 "$(written_by electronics-engineer)" "$repo/hardware/eye/electronics/eye.kicad_sch"
edit electronics-engineer 2 "$(written_by mechanical-engineer)" "$repo/hardware/eye/parts.md"
edit code-reviewer 2 "$(written_by software-engineer)" "$repo/src/Nagwag.Storage/DurableWriter.cs"

# The implementer is retired and writes nothing, the software engineer's paths and the writer's files it once kept
# too, while the software engineer still writes them.
for path in src/A.cs tests/A.cs .claude/hooks/x.sh Nagwag.slnx .claude/agents/technical-writer.md .claude/README.md; do
    write implementer 2 "$no_row" "$repo/$path"
    edit implementer 2 "$no_row" "$repo/$path"
done
write software-engineer 0 "" "$repo/src/A.cs"
write software-engineer 0 "" "$repo/.claude/hooks/x.sh"

# A path spelt with back slashes or in another case is the same path. Git Bash's /c/ is refused, for its owner too,
# as a name Claude Code's tools may resolve another way.
win='C:\Users\louis\RiderProjects\louis-agent-nagwag'
write software-engineer 0 "" "$win\\src\\Nagwag.Storage\\DurableWriter.cs"
write mechanical-engineer 2 "$(written_by software-engineer)" "$win\\src\\Nagwag.Storage\\DurableWriter.cs"
write technical-writer 2 "$(written_by software-engineer)" "$win\\docs\\projects\\Nagwag.Storage.md"
write technical-writer 0 "" "$win\\docs\\adr\\0020.md"
write software-engineer 2 "$unplaced" "/c/Users/louis/RiderProjects/louis-agent-nagwag/src/A.cs"
write technical-writer 2 "$unplaced" "/c/Users/louis/RiderProjects/louis-agent-nagwag/docs/projects/x.md"
write software-engineer 0 "" "C:/USERS/LOUIS/RIDERPROJECTS/LOUIS-AGENT-NAGWAG/SRC/A.cs"
write technical-writer 2 "$(written_by software-engineer)" "$repo/DOCS/Projects/x.md"
write mechanical-engineer 2 "$(written_by electronics-engineer)" "$repo/hardware/Eye/Electronics/x.kicad_pcb"
write technical-writer 2 "$(written_by software-engineer)" "C:/Users/louis//RiderProjects/louis-agent-nagwag//docs///projects/x.md"
write software-engineer 0 "" "C:/Users/louis//RiderProjects/louis-agent-nagwag//src///A.cs"
write Software-Engineer 0 "" "$repo/src/A.cs"
write Software-Engineer 2 "$(written_by technical-writer)" "$repo/docs/adr/0020.md"
write MECHANICAL-ENGINEER 2 "$(written_by software-engineer)" "$repo/.claude/hooks/x.sh"

# A path that could name a file other than the one it spells is refused, for its owner too.
for who in mechanical-engineer software-engineer technical-writer; do
    write "$who" 2 "$unplaced" "$repo/hardware/../src/A.cs"
    write "$who" 2 "$unplaced" "$repo/hardware/eye/../../src/A.cs"
done
write software-engineer 2 "$unplaced" "$repo/src/./A.cs"
write software-engineer 2 "$unplaced" "$repo/src/A.cs/"
write technical-writer 2 "$unplaced" "$repo/docs/PROJEC~1/x.md"
write technical-writer 2 "$unplaced" "$repo/docs/projects./x.md"
write technical-writer 2 "$unplaced" "$repo/docs/projects /x.md"
write software-engineer 2 "$unplaced" "$repo/src/A.cs:hidden"
write software-engineer 2 "$unplaced" "$repo/src/A*.cs"
write software-engineer 2 "$unplaced" "src/A.cs"
write software-engineer 2 "$unplaced" "C:src/A.cs"
write technical-writer 2 "$unplaced" "C:docs/x.md"
write software-engineer 2 "$unplaced" "\\\\?\\C:\\Users\\louis\\RiderProjects\\louis-agent-nagwag\\src\\A.cs"
write software-engineer 2 "$unplaced" "//server/share/louis-agent-nagwag/src/A.cs"
write software-engineer 2 "$unplaced" ""

# Outside the repository, every agent with a row writes only in the session's scratchpad: a builder a throwaway file,
# a reviewer its review file. Anywhere else is refused, the folder of another repository whose name starts the same
# too, and so is a path that spells the scratchpad's folders anywhere but under one user's folder; Git Bash's /tmp/
# can't be placed.
for who in $builders; do
    write "$who" 2 "$outside" "C:/Users/louis/RiderProjects/louis-agent/src/A.cs"
    write "$who" 2 "$outside" "C:/Users/louis/RiderProjects/louis-agent-nagwag2/src/A.cs"
    write "$who" 0 "" "$scratch/notes.md"
    edit "$who" 0 "" "$scratch/notes.md"
    write "$who" 2 "$outside" "C:/Users/louis/Desktop/x.md"
    write "$who" 2 "$outside" "C:/Users/louis/RiderProjects/louis-agent/AppData/Local/Temp/claude/y.md"
    write "$who" 0 "" "$scratch/sub/dir/x.md"
done
for who in $reviewers; do
    write "$who" 0 "" "$scratch/review.md"
    write "$who" 0 "" "C:\\Users\\louis\\AppData\\Local\\Temp\\claude\\s\\1\\scratchpad\\review.md"
    write "$who" 2 "$unplaced" "/tmp/claude/s/1/scratchpad/review.md"
    edit "$who" 0 "" "$scratch/review.md"
    write "$who" 2 "$nobody" "$repo/ncl6-probe.tmp"
    write "$who" 2 "$nobody" "$repo/appdata/local/temp/claude/review.md"
    write "$who" 2 "$(written_by software-engineer)" "$repo/src/A.cs"
    write "$who" 2 "$(written_by technical-writer)" "$repo/docs/review.md"
    write "$who" 2 "$outside_scratch" "C:/Users/louis/Desktop/review.md"
    write "$who" 2 "$outside_scratch" "C:/Users/louis/RiderProjects/louis-agent/review.md"
    write "$who" 2 "$unplaced" "$scratch/../../../../../../../RiderProjects/x.md"
    write "$who" 2 "$unplaced" "C:/Users/LOUIS~1/AppData/Local/Temp/claude/s/1/scratchpad/review.md"
    write "$who" 2 "$outside" "C:/Users/louis/RiderProjects/louis-agent/AppData/Local/Temp/claude/y.md"
    write "$who" 0 "" "$scratch/sub/dir/x.md"
done
for who in general-purpose investigator implementer; do
    write "$who" 2 "$no_row" "$scratch/notes.md"
done

# Rider's four writing tools are judged like Write: reformat_file by each of its files, relative to Nagwag's root,
# and the other three by their filePath, relative or whole. A rootFolder other than Nagwag's, or Nagwag's without its
# drive letter, is refused.
rider() { expect "$1" "$2" "$3" "mcp__rider__$4" "$5"; }
for tool in rename_refactoring safe_delete move_type_to_namespace; do
    rider software-engineer 0 "" "$tool" '{"filePath":"src/Nagwag.Storage/DurableWriter.cs","symbolName":"A","newName":"B"}'
    rider software-engineer 0 "" "$tool" "{\"filePath\":\"$repo/src/A.cs\",\"symbolName\":\"A\"}"
    rider software-engineer 0 "" "$tool" '{"filePath":"src\\Nagwag.Storage\\DurableWriter.cs","symbolName":"A"}'
    rider software-engineer 0 "" "$tool" '{"symbolName":"A","filePath":"tests/X.cs","typeName":"A","targetNamespace":"B"}'
    rider implementer 2 "$no_row" "$tool" '{"symbolName":"A","filePath":"tests/X.cs","typeName":"A","targetNamespace":"B"}'
    rider software-engineer 2 "$(written_by technical-writer)" "$tool" '{"filePath":"docs/adr/0020.md","symbolName":"A"}'
    rider mechanical-engineer 2 "$(written_by software-engineer)" "$tool" '{"filePath":"src/A.cs","symbolName":"A"}'
    rider software-engineer 2 "$unplaced" "$tool" '{"filePath":"../louis-agent/src/A.cs","symbolName":"A"}'
    rider software-engineer 2 "$unplaced" "$tool" '{"filePath":"/c/Users/louis/RiderProjects/louis-agent-nagwag/src/A.cs"}'
    rider software-engineer 2 "$outside" "$tool" '{"filePath":"C:/Users/louis/RiderProjects/louis-agent/src/A.cs","symbolName":"A"}'
    rider software-engineer 0 "" "$tool" "{\"filePath\":\"src/A.cs\",\"rootFolder\":\"$(escape "$win")\"}"
    rider software-engineer 0 "" "$tool" "{\"filePath\":\"src/A.cs\",\"rootFolder\":\"$repo/\"}"
    rider software-engineer 2 "$other_root" "$tool" '{"filePath":"src/A.cs","rootFolder":"C:/Users/louis/RiderProjects/louis-agent"}'
    rider software-engineer 2 "$other_root" "$tool" '{"filePath":"src/A.cs","rootFolder":"/c/Users/louis/RiderProjects/louis-agent-nagwag"}'
    rider software-engineer 2 "$other_root" "$tool" '{"filePath":"src/A.cs","rootFolder":"louis-agent-nagwag"}'
    rider software-engineer 2 "$unread" "$tool" '{"symbolName":"A","newName":"B"}'
    rider software-engineer 2 "$unread" "$tool" '{"filePath":7,"symbolName":"A"}'
    rider code-reviewer 2 "$(written_by software-engineer)" "$tool" '{"filePath":"src/A.cs","symbolName":"A"}'
    rider general-purpose 2 "$no_row" "$tool" '{"filePath":"src/A.cs","symbolName":"A"}'
done
rider software-engineer 0 "" reformat_file '{"files":["src/A.cs","tests/B.cs"]}'
rider software-engineer 0 "" reformat_file '{"files" : [ "src/A.cs" , "tests\\B.cs" ] ,"rootFolder":"C:/Users/louis/RiderProjects/louis-agent-nagwag"}'
rider implementer 2 "$no_row" reformat_file '{"files":["src/A.cs"]}'
rider software-engineer 0 "" reformat_file '{"files":[]}'
rider software-engineer 2 "$(written_by technical-writer)" reformat_file '{"files":["src/A.cs","docs/adr/0020.md"]}'
rider technical-writer 2 "$(written_by software-engineer)" reformat_file '{"files":["docs/adr/0020.md","src/A.cs"]}'
rider mechanical-engineer 2 "$(written_by software-engineer)" reformat_file '{"files":["src/A.cs"]}'
rider software-engineer 2 "$unplaced" reformat_file '{"files":["src/../../louis-agent/src/A.cs"]}'
rider software-engineer 2 "$nobody" reformat_file '{"files":["src/A.cs","hardware/scripts/housing.py"]}'
rider software-engineer 2 "$other_root" reformat_file '{"files":["src/A.cs"],"rootFolder":"C:/Users/louis/RiderProjects/louis-agent"}'
rider software-engineer 2 "$other_root" reformat_file '{"files":["src/A.cs"],"rootFolder":"/c/Users/louis/RiderProjects/louis-agent-nagwag"}'
rider software-engineer 2 "$unread" reformat_file '{"rootFolder":"C:/Users/louis/RiderProjects/louis-agent-nagwag"}'
rider software-engineer 2 "$unread" reformat_file '{"files":"src/A.cs"}'
rider software-engineer 2 "$unread" reformat_file '{"files":["src/A.cs" "tests/B.cs"]}'
rider software-engineer 2 "$unread" reformat_file '{"files":["src/A.cs",'
rider general-purpose 2 "$no_row" reformat_file '{"files":["src/A.cs"]}'

# NotebookEdit, which settings.json's anchored matcher names beside Write and Edit, is judged by its notebook_path.
expect technical-writer 0 "" NotebookEdit "{\"notebook_path\":\"$repo/docs/x.ipynb\",\"new_source\":\"x\"}"
expect software-engineer 2 "$(written_by technical-writer)" NotebookEdit "{\"notebook_path\":\"$repo/docs/x.ipynb\",\"new_source\":\"x\"}"

# A tool that writes no file, which the anchored matcher never sends, passes should one ever arrive.
for who in software-engineer general-purpose code-reviewer; do
    expect "$who" 0 "" TodoWrite '{"todos":[{"content":"x","status":"pending"}]}'
done

# A call with no agent_type, the main session's or a fork's, passes before anything is read.
for input in \
    "$(json Write "$(file_input "$repo/hardware/scripts/housing.py")" untyped)" \
    "$(json Write "$(file_input "C:/Windows/x")" untyped)" \
    "$(json mcp__rider__reformat_file '{"files":["../x"]}' untyped)" \
    '{"tool_name":"Write","tool_input":{"file_path":"\q' \
    'not json at all'; do
    judge 0 "" "$input" "no agent_type: $input" none
done

# The agent and the path are read as JSON writes their keys, so a key's name inside the content can't pose as one.
posing="{\"session_id\":\"t\",\"tool_name\":\"Write\",\"tool_input\":{\"content\":\"\\\"agent_type\\\":\\\"software-engineer\\\" \\\"file_path\\\":\\\"$repo/hardware/eye/x.scad\\\"\",\"file_path\":\"$repo/src/A.cs\"},\"agent_type\":\"mechanical-engineer\"}"
judge 2 "$(written_by software-engineer)" "$posing" "a posing key" mechanical-engineer

# A call this hook can't read is refused.
judge 2 "$unread" '{"agent_type":"software-engineer","tool_name":"Write"}' "no file_path" software-engineer
judge 2 "$unread" "{\"agent_type\":\"software-engineer\",\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$repo/src/A.cs" "an open path" software-engineer
judge 2 "$unread" "{\"agent_type\":\"software-engineer\",\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$repo/src/A\\q.cs\"}}" "an escape it doesn't read" software-engineer
judge 2 "$unread" "{\"agent_type\":\"software-engineer\",\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$repo/src/A\\n.cs\"}}" "a line break in a path" software-engineer
judge 0 "" "{\"agent_type\":\"software-engineer\",\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$repo/\\u0073rc/A.cs\"}}" "an escaped letter" software-engineer
judge 2 "$(written_by software-engineer)" "{\"agent_type\":\"technical-writer\",\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$repo/docs/\\u0070rojects/x.md\"}}" "an escaped letter" technical-writer
judge 2 "$unplaced" "{\"agent_type\":\"mechanical-engineer\",\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$repo/hardware/\\u002e\\u002e/src/A.cs\"}}" "escaped dots" mechanical-engineer
judge 2 "$unread" '{"agent_type":"software-engineer","tool_input":{"file_path":"x"}}' "no tool name" software-engineer

# With no project folder named, no path can be placed.
total=$((total + 1))
err=$(json Write "$(file_input "$repo/src/A.cs")" software-engineer | CLAUDE_PROJECT_DIR='' bash "$hook" 2>&1 >/dev/null)
got=$?
if [ "$got" != 2 ] || [[ "$err" != *"no project folder"* ]]; then
    echo "WRONG: wanted 2, got $got: no project folder ($err)"
    wrong=$((wrong + 1))
fi

# A command that fails inside one of the hook's functions stops it with the hook's own refusal, since its trap reaches
# into every function. Here bash starts with return switched off, through a BASH_ENV file, so a function's return
# fails: without the trap reaching in, the function ran on past it and refused for a reason of its own, or passed.
# The main session's call still passes, before any function runs.
broken="$(mktemp)"
trap 'rm -f "$broken"' EXIT
printf 'enable -n return\n' > "$broken"
for case in "technical-writer docs/x.md" "software-engineer src/A.cs" "code-reviewer $scratch/review.md"; do
    who="${case%% *}"
    file="${case#* }"
    [[ "$file" == C:/* ]] || file="$repo/$file"
    total=$((total + 1))
    err=$(json Write "$(file_input "$file")" "$who" | BASH_ENV="$broken" bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != 2 ] || [[ "$err" != *"Refused: the path check of the $who failed to run"* ]]; then
        echo "WRONG: wanted 2 from the trap, got $got, with return switched off: $who writes $file ($err)"
        wrong=$((wrong + 1))
    fi
    write "$who" 0 "" "$file"
done
total=$((total + 1))
got=$(printf '%s' "{\"tool_name\":\"Write\",\"tool_input\":{\"file_path\":\"$repo/src/A.cs\"}}" | BASH_ENV="$broken" bash "$hook" 2>/dev/null; echo $?)
[ "$got" = 0 ] || { echo "WRONG: wanted 0, got $got: the main session, with return switched off"; wrong=$((wrong + 1)); }

echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
