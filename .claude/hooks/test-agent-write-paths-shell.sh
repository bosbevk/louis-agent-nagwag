#!/usr/bin/env bash
# The shell cases of agent-write-paths.sh: each Bash or PowerShell command an agent might give, and whether the hook
# must let it (0) or refuse it (2). A command that writes a file is judged like a Write of that file, by the same table;
# a refusal must also give the hook's own words, naming the agent and the reason, so a call refused for another reason,
# such as the hook failing, doesn't pass as one. The cases of Write, Edit and Rider's tools are in
# test-agent-write-paths.sh beside it, a suite of its own so that each runs in under three minutes. Run it from Git
# Bash, from anywhere:
# bash .claude/hooks/test-agent-write-paths-shell.sh
# It prints every case that answers wrongly and ends with code 1 if there is one. WRITE_PATHS_HOOK, when set, names
# another copy of the hook to judge, so a change can be proved on a copy before it replaces the live one.

hook="${WRITE_PATHS_HOOK:-$(cd "$(dirname "$0")" && pwd)/agent-write-paths.sh}"
wrong=0
total=0

# The suite's own errors go to a file and are shown on the stderr they were taken from, kept as stream 3, once, when
# the suite ends; a "command not found" among them fails the suite, since the case it was given never ran.
errors="$(mktemp)"
show_errors() {
    cat "$errors" >&3 2>/dev/null
    rm -f "$errors"
}
trap 'show_errors' EXIT
exec 3>&2 2>"$errors"

# The project folder as the hook's environment names it, the same folder as a path in a command spells it and as
# Claude Code names the call's folder, cwd, and the session's scratchpad, as a path spells it and as Claude Code names
# it at the top of every call, scratchpad_dir.
export CLAUDE_PROJECT_DIR='C:\Users\louis\RiderProjects\louis-agent-nagwag'
repo='C:/Users/louis/RiderProjects/louis-agent-nagwag'
scratch='C:/Users/louis/AppData/Local/Temp/claude/s/1/scratchpad'
scratch_json='C:\\Users\\louis\\AppData\\Local\\Temp\\claude\\s\\1\\scratchpad'

# The agents: the four builders, the two reviewers, and the five planners with the graphic designer, that have a folder
# of the scratchpad as writers, and agents with no row in the hook's list of writers.
builders="software-engineer technical-writer mechanical-engineer electronics-engineer"
reviewers="code-reviewer boundary-reviewer"
planners="product-manager systems-architect software-architect ai-engineer test-engineer graphic-designer"
others="investigator embedded-engineer field-engineer mechanical-reviewer electronics-reviewer plan-reviewer general-purpose"

escape() {
    local s="$1"
    s="${s//\\/\\\\}"
    s="${s//\"/\\\"}"
    s="${s//$'\n'/\\n}"
    printf '%s' "$s"
}

# The hook's input: the tool, the command, the call's folder and the agent's fields, agent_type only when it has one,
# then the session's scratchpad.
json() {
    local tool="$1" command="$2" who="$3" agent=',"agent_id":"a1"'
    [ "$who" = untyped ] || agent+=",\"agent_type\":\"$who\""
    printf '{"session_id":"t","cwd":"%s","hook_event_name":"PreToolUse","tool_name":"%s","tool_input":{"command":"%s"}%s,"scratchpad_dir":"%s"}' \
        "$repo" "$tool" "$(escape "$command")" "$agent" "$scratch_json"
}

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

# One Bash or PowerShell command from one agent: allowed (0) or refused (2) with its reason.
shell() { judge "$2" "$3" "$(json Bash "$4" "$1")" "$1, Bash: $4" "$1"; }
pwsh() { judge "$2" "$3" "$(json PowerShell "$4" "$1")" "$1, PowerShell: $4" "$1"; }

# A refusal's reason. A path in the repository is named as the hook places it, in lower case.
written_by() { printf 'is written by the %s' "$1"; }
nobody="is in no folder any agent may write"
outside="is outside the repository and your folder in the session's scratchpad"
unplaced="a path this check can't place"
unsure="only as the command runs"
moved="after a change of folder"
projects="$repo/docs/projects/x.json"
by_se="docs/projects/x.json $(written_by software-engineer)"
nl=$'\n'

# Each form that writes a file, given by a builder whose craft doesn't own it: a redirection, tee, cp, mv (its target
# and the source it removes), sed -i, rm, a heredoc fed into a file, and their kin, touch, mkdir, rmdir, ln, truncate,
# dd's of=, openscad's -o and kicad-cli's -o; and PowerShell's Set-Content, Add-Content, Clear-Content, Out-File,
# Tee-Object, New-Item, Copy-Item, Move-Item, Rename-Item and Remove-Item, by their names and aliases, with shortened
# and colon parameters, and its redirections. Each refusal names the path.
for who in technical-writer mechanical-engineer electronics-engineer; do
    shell "$who" 2 "$by_se" "echo '{}' > $projects"
    shell "$who" 2 "$by_se" "echo '{}' >> $projects"
    shell "$who" 2 "$by_se" "echo '{}' > \"$projects\""
    shell "$who" 2 "$by_se" "echo '{}' >| $projects"
    shell "$who" 2 "$by_se" "dotnet run --project x &> $projects"
    shell "$who" 2 "$by_se" "dotnet run --project x 2>&1 >$projects"
    shell "$who" 2 "$by_se" "dotnet run --project x 2>$projects"
    shell "$who" 2 "$by_se" ">$projects echo '{}'"
    shell "$who" 2 "$by_se" "echo '{}' | tee $projects"
    shell "$who" 2 "$by_se" "echo '{}' | tee -a $projects >/dev/null"
    shell "$who" 2 "$by_se" "cp $repo/docs/a.json $projects"
    shell "$who" 2 "$by_se" "cp -r $repo/docs/x.json $repo/docs/projects/"
    shell "$who" 2 "$by_se" "cp -t $repo/docs/projects $repo/docs/x.json"
    shell "$who" 2 "$by_se" "cp --target-directory=$repo/docs/projects $repo/docs/x.json"
    shell "$who" 2 "$by_se" "mv $repo/docs/a.json $projects"
    shell "$who" 2 "$by_se" "mv $projects $scratch/agents/$who/x.json"
    shell "$who" 2 "$by_se" "sed -i 's/a/b/' $projects"
    shell "$who" 2 "$by_se" "sed -n -i.bak -e 's/a/b/' $projects"
    shell "$who" 2 "$by_se" "sed --in-place 's/a/b/' $projects"
    shell "$who" 2 "$by_se" "rm -f $projects"
    shell "$who" 2 "$by_se" "rm -rf -- $projects"
    shell "$who" 2 "$by_se" "cat > $projects <<'EOF'${nl}{\"a\": 1}${nl}EOF"
    shell "$who" 2 "$by_se" "cat <<EOF > $projects${nl}{\"a\": \$x}${nl}EOF"
    shell "$who" 2 "$by_se" "ls $repo/docs && echo '{}' > $projects"
    shell "$who" 2 "$by_se" "touch $projects"
    shell "$who" 2 "docs/projects/new $(written_by software-engineer)" "mkdir -p $repo/docs/projects/new"
    shell "$who" 2 "docs/projects/old $(written_by software-engineer)" "rmdir $repo/docs/projects/old"
    shell "$who" 2 "$by_se" "ln -s $repo/docs/a.json $projects"
    shell "$who" 2 "$by_se" "truncate -s 0 $projects"
    shell "$who" 2 "$by_se" "dd if=/dev/zero of=$projects count=1"
    shell "$who" 2 "$by_se" "openscad -o $projects $repo/hardware/eye/pipe.scad"
    shell "$who" 2 "$by_se" "openscad $repo/hardware/eye/pipe.scad -o$projects"
    shell "$who" 2 "$by_se" "kicad-cli sch export pdf -o $projects $repo/hardware/eye/electronics/eye.kicad_sch"
    shell "$who" 2 "$by_se" "kicad-cli sch export pdf --output=$projects x.kicad_sch"
    shell "$who" 2 "$by_se" "env X=1 rm $projects"
    shell "$who" 2 "$by_se" "X=1 timeout 10 rm $projects"
    shell "$who" 2 "$by_se" "/usr/bin/rm.exe $projects"
    shell "$who" 2 "$by_se" "(rm $projects)"
    shell "$who" 2 "$by_se" "{ rm $projects; }"
    shell "$who" 2 "$by_se" "if true; then rm $projects; fi"
    shell "$who" 2 "$by_se" "for f in a b; do rm $projects; done"
    shell "$who" 2 "$by_se" "echo \$(rm $projects)"
    shell "$who" 2 "$by_se" "echo x | tee >(cat > $projects)"
    shell "$who" 2 "$by_se" "rm /c/Users/louis/RiderProjects/louis-agent-nagwag/docs/projects/x.json"
    shell "$who" 2 "$by_se" "rm docs/projects/x.json"
    shell "$who" 2 "$by_se" "rm ./docs/projects/x.json"
    pwsh "$who" 2 "$by_se" "Set-Content -Path '$projects' -Value '{}'"
    pwsh "$who" 2 "$by_se" "Set-Content $projects '{}'"
    pwsh "$who" 2 "$by_se" "Set-Content -Pa:'$projects' -Va '{}'"
    pwsh "$who" 2 "$by_se" "Set-Content -Value '{}' -LiteralPath $projects"
    pwsh "$who" 2 "$by_se" "'{}' | Out-File -FilePath \"$projects\""
    pwsh "$who" 2 "$by_se" "'{}' | Out-File $projects"
    pwsh "$who" 2 "$by_se" "'{}' | Out-File -FilePath:$projects -Encoding utf8"
    pwsh "$who" 2 "$by_se" "New-Item -ItemType File -Path '$projects' -Force"
    pwsh "$who" 2 "$by_se" "New-Item -Path '$repo/docs/projects' -Name 'x.json' -ItemType File"
    pwsh "$who" 2 "$by_se" "Copy-Item '$repo/docs/a.json' -Destination '$projects'"
    pwsh "$who" 2 "$by_se" "Copy-Item '$repo/docs/a.json' -Dest '$projects'"
    pwsh "$who" 2 "$by_se" "Copy-Item '$repo/docs/x.json' '$repo/docs/projects/'"
    pwsh "$who" 2 "$by_se" "Move-Item -Path '$repo/docs/a.json' -Destination '$projects'"
    pwsh "$who" 2 "$by_se" "Move-Item '$projects' '$scratch/agents/$who/x.json'"
    pwsh "$who" 2 "$by_se" "Remove-Item '$projects'"
    pwsh "$who" 2 "$by_se" "Remove-Item -Path ${projects//\//\\}"
    pwsh "$who" 2 "$by_se" "Remove-Item -LP '$projects' -Recurse -Force -ErrorAction SilentlyContinue"
    pwsh "$who" 2 "$by_se" "Remove-Item '$projects', '$repo/docs/a.md'"
    pwsh "$who" 2 "$by_se" "Microsoft.PowerShell.Management\\Remove-Item '$projects'"
    pwsh "$who" 2 "$by_se" "Add-Content -Path '$projects' -Value x"
    pwsh "$who" 2 "$by_se" "Clear-Content '$projects'"
    pwsh "$who" 2 "$by_se" "Rename-Item '$projects' 'y.json'"
    pwsh "$who" 2 "docs/projects/a.json $(written_by software-engineer)" \
        "Rename-Item -Path '$repo/docs/projects/a.json' -NewName 'x.json'"
    pwsh "$who" 2 "$by_se" "'x' | Tee-Object -FilePath '$projects'"
    pwsh "$who" 2 "$by_se" "'{}' > '$projects'"
    pwsh "$who" 2 "$by_se" "'{}' >> '$projects'"
    pwsh "$who" 2 "$by_se" "dotnet build 2> '$projects'"
    pwsh "$who" 2 "$by_se" "@'${nl}{\"a\": 1}${nl}'@ | Set-Content -Path '$projects'"
    pwsh "$who" 2 "$by_se" "Get-Date; Remove-Item '$projects'"
    pwsh "$who" 2 "$by_se" "Remove-Item docs/projects/x.json"
    pwsh "$who" 2 "$by_se" "Remove-Item .\\docs\\projects\\x.json"
    for alias in cp copy cpi mv move mi; do pwsh "$who" 2 "$by_se" "$alias '$repo/docs/a.json' '$projects'"; done
    for alias in rm del erase ri rd rmdir ni mkdir md ac clc tee; do pwsh "$who" 2 "$by_se" "$alias '$projects'"; done
    for alias in ren rni; do pwsh "$who" 2 "$by_se" "$alias '$projects' 'y.json'"; done
done

# Every other place a builder may not write: another craft's file, a file nobody writes, and outside the repository
# anywhere but its own folder of the scratchpad, another agent's folder and the scratchpad's own files among it.
shell software-engineer 2 ".claude/agents/software-engineer.md $(written_by technical-writer)" \
    "echo x > $repo/.claude/agents/software-engineer.md"
shell software-engineer 2 "hardware/scripts/housing.py $nobody" "rm $repo/hardware/scripts/housing.py"
shell software-engineer 2 "$outside" "echo x > C:/Users/louis/Desktop/x.md"
shell software-engineer 2 "$outside" "cp $repo/src/A.cs $scratch/agents/technical-writer/A.cs"
shell software-engineer 2 "$outside" "echo x > C:/Users/louis/AppData/Local/Temp/x.txt"
shell software-engineer 2 "$outside" "rm -rf $scratch/agents/software-engineer"
shell technical-writer 2 "$outside" "tee $scratch/NCL6-pr-body.md < $repo/docs/a.md"
shell technical-writer 2 "$by_se" "cp $repo/docs/x.json $repo/docs/projects"
pwsh technical-writer 2 "$by_se" "Copy-Item '$repo/docs/x.json' -Destination '$repo/docs/projects'"
pwsh software-engineer 2 ".claude/agents/software-engineer.md $(written_by technical-writer)" \
    "Set-Content -Path '$repo/.claude/agents/software-engineer.md' -Value x"
pwsh software-engineer 2 "$outside" "Out-File -FilePath 'C:/Users/louis/Desktop/x.md' -InputObject x"
pwsh software-engineer 2 "$outside" "'x' > \"C:\\Users\\louis\\AppData\\Local\\Temp\\x.txt\""

# A file the shell works out only as the command runs can't be placed, so a write to it is refused, for its owner too:
# a variable, a substitution, a wildcard, a brace, a ~, a loop's variable, a path given only through PowerShell's
# pipeline, and a redirection with no file after it. So is a relative path after a change of folder, a path rooted
# without its drive, such as /tmp, which Git Bash maps elsewhere, and a path through ..
se=software-engineer
shell $se 2 "$unsure" "echo x > \"\$P/src/A.cs\""
shell $se 2 "$unsure" "echo x > \$(pwd)/src/A.cs"
shell $se 2 "$unsure" "echo x > \"\$(pwd)/src/A.cs\""
shell $se 2 "$unsure" "echo x > \`pwd\`/src/A.cs"
shell $se 2 "$unsure" "rm $repo/src/*.cs"
shell $se 2 "$unsure" "rm $repo/src/{a,b}.cs"
shell $se 2 "$unsure" "rm ~/x.txt"
shell $se 2 "$unsure" "for f in a b; do rm \"\$f\"; done"
shell $se 2 "$unsure" "x=\$(mktemp); echo hi > \"\$x\""
shell $se 2 "$unsure" "cp $repo/src/*.cs $repo/tests/"
shell $se 2 "$moved" "cd $repo/src && echo x > A.cs"
shell $se 2 "$moved" "pushd $repo/src; rm A.cs"
shell $se 2 "$unplaced" "echo x > /tmp/x.txt"
shell $se 2 "$unplaced" "rm $repo/src/../docs/x.md"
shell $se 2 "$unplaced" "echo x > \\\\server\\share\\x.md"
pwsh $se 2 "$unsure" "Set-Content -Path \"\$env:TEMP/x\" -Value x"
pwsh $se 2 "$unsure" "Set-Content -Path \$p -Value x"
pwsh $se 2 "$unsure" "Remove-Item $repo/src/*.cs"
pwsh $se 2 "$unsure" "Get-ChildItem $repo/docs | Remove-Item"
pwsh $se 2 "$unsure" "Remove-Item -Path @('a','b')"
pwsh $se 2 "$unsure" "Set-Content -Path ('C:/x') -Value 1"
pwsh $se 2 "$unsure" "Get-ChildItem | ForEach-Object { Remove-Item \$_ }"
pwsh $se 2 "$unsure" "Remove-Item -Path"
pwsh $se 2 "$moved" "Set-Location $repo/src; Set-Content A.cs x"
pwsh $se 2 "$moved" "cd $repo/src; rm A.cs"
pwsh $se 2 "$unplaced" "Remove-Item /c/Users/louis/RiderProjects/louis-agent-nagwag/src/A.cs"
pwsh $se 2 "$unplaced" "Remove-Item ~/x.txt"

# A relative path is read against the call's folder, Claude Code's cwd; with none it can place, it is refused.
judge 2 "relative path" "{\"agent_type\":\"$se\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"echo x > src/A.cs\",\"cwd\":\"$repo\"},\"scratchpad_dir\":\"$scratch_json\"}" \
    "cwd only inside tool_input" $se
judge 2 "relative path" "{\"agent_type\":\"$se\",\"cwd\":\"C:/Users/louis/../louis/RiderProjects/louis-agent-nagwag\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"echo x > src/A.cs\"}}" \
    "a cwd through .." $se
judge 0 "" "{\"agent_type\":\"$se\",\"cwd\":\"C:\\\\Users\\\\louis\\\\RiderProjects\\\\louis-agent-nagwag\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"echo x > src/A.cs\"}}" \
    "a cwd with back slashes" $se

# A write inside the agent's own paths or its own folder of the scratchpad passes, and so do reads, /dev/null and
# $null, a stream joined to another, a heredoc's or a comment's text, a > inside quotes, an arithmetic or [[ ]]
# comparison, variables and substitutions in a command that writes no file, and dotnet and git commands that read.
for who in $builders; do
    own="$scratch/agents/$who"
    shell "$who" 0 "" "echo x > $own/x.txt"
    shell "$who" 0 "" "cat > $own/x.json <<'EOF'${nl}{\"a\": 1}${nl}rm $projects > $projects${nl}EOF"
    shell "$who" 0 "" "cp $repo/src/A.cs $own/A.cs"
    shell "$who" 0 "" "cp $repo/src/*.cs $own/"
    shell "$who" 0 "" "mkdir -p $own/sub && touch $own/sub/a.txt"
    shell "$who" 0 "" "cat $repo/src/A.cs"
    shell "$who" 0 "" "grep -n 'x' $repo/docs/projects/x.json"
    shell "$who" 0 "" "grep -c '>' $repo/src/A.cs"
    shell "$who" 0 "" "echo 'x > $projects'"
    shell "$who" 0 "" "echo x # > $projects"
    shell "$who" 0 "" "ls $repo/docs > /dev/null 2>&1"
    shell "$who" 0 "" "echo x >&2; echo y 1>&2 2>/dev/stderr"
    shell "$who" 0 "" "dotnet test $repo/tests/Nagwag.Rules.Tests 2>&1 | tail -20"
    shell "$who" 0 "" "dotnet build $repo/Nagwag.slnx 2>/dev/null"
    shell "$who" 0 "" "for f in a b; do echo \"\$f\"; done"
    shell "$who" 0 "" "x=\$(date); echo \"\$x \$HOME\" > /dev/null"
    shell "$who" 0 "" "if (( 3 > 2 )); then echo y; fi"
    shell "$who" 0 "" "[[ b > a ]] && echo y"
    shell "$who" 0 "" "cat < $repo/src/A.cs | wc -l"
    shell "$who" 0 "" "wc -l <<< 'x > y'"
    shell "$who" 0 "" "git status"
    shell "$who" 0 "" "git diff -- docs/projects/x.json"
    shell "$who" 0 "" "git log --oneline -5"
    shell "$who" 0 "" "sed -n '1,5p' $projects"
    pwsh "$who" 0 "" "Set-Content -Path '$own/x.txt' -Value x"
    pwsh "$who" 0 "" "@'${nl}{\"a\": 1}${nl}'@ | Set-Content -Path '$own/x.json'"
    pwsh "$who" 0 "" "New-Item -ItemType Directory -Force -Path '$own/sub' | Out-Null"
    pwsh "$who" 0 "" "Get-Content '$repo/docs/projects/x.json'"
    pwsh "$who" 0 "" "Get-ChildItem $repo/docs | Out-Null"
    pwsh "$who" 0 "" "dotnet test $repo/tests/Nagwag.Rules.Tests 2>\$null"
    pwsh "$who" 0 "" "dotnet build 2>&1 | Select-Object -Last 5; 'a' *> \$null"
    pwsh "$who" 0 "" "\$x = Get-Date; Write-Output \"\$x \$env:TEMP\""
    pwsh "$who" 0 "" "Get-ChildItem | ForEach-Object { \$_.Name }"
    pwsh "$who" 0 "" "Remove-Item Env:FOO"
    pwsh "$who" 0 "" "'a > b' | Select-String '>' # Remove-Item '$projects'"
done
shell technical-writer 0 "" "echo x > $repo/docs/guides/x.md"
shell technical-writer 0 "" "rm $repo/docs/guides/x.md"
shell technical-writer 0 "" "sed -i 's/a/b/' $repo/.claude/skills/do-a-step/SKILL.md"
shell software-engineer 0 "" "echo '{}' > $projects"
shell software-engineer 0 "" "echo x > src/A.cs"
shell software-engineer 0 "" "echo x > ./src/A.cs"
shell software-engineer 0 "" "echo x > /c/Users/louis/RiderProjects/louis-agent-nagwag/src/A.cs"
shell software-engineer 0 "" "mv $repo/src/A.cs $repo/tests/A.cs"
shell software-engineer 0 "" "cp $repo/src/A.cs $repo/docs/projects/"
shell mechanical-engineer 0 "" "cp $repo/hardware/eye/pipe.scad $repo/hardware/eye/history/pipe.scad"
shell mechanical-engineer 0 "" "openscad -o $repo/hardware/eye/cut/x.stl $repo/hardware/eye/pipe.scad"
shell electronics-engineer 0 "" "rm $repo/hardware/eye/electronics/x.kicad_sch"
shell electronics-engineer 0 "" "kicad-cli sch export pdf -o $repo/hardware/eye/electronics/x.pdf x.kicad_sch"
pwsh software-engineer 0 "" "Copy-Item '$repo/src/A.cs' -Destination '$repo/tests/A.cs'"
pwsh software-engineer 0 "" "'x' | Out-File .\\src\\A.cs"
pwsh software-engineer 0 "" "Rename-Item '$repo/src/A.cs' 'B.cs'"
pwsh technical-writer 0 "" "'x' | Out-File -FilePath '$repo/docs/guides/x.md'"

# Every agent is judged by the same table: the reviewers and the planners write only in their own folder of the
# scratchpad, and so, through the shell, do the agents with no row in the list of writers, whose read-only guard
# already holds them there; none of them writes in the repository.
for who in $reviewers $planners $others; do
    own="$scratch/agents/$who"
    shell "$who" 2 "src/a.cs $(written_by software-engineer)" "echo x > $repo/src/A.cs"
    shell "$who" 2 "docs/x.md $(written_by technical-writer)" "rm $repo/docs/x.md"
    shell "$who" 2 "$outside" "echo x > $scratch/agents/software-engineer/x.md"
    shell "$who" 2 "$outside" "echo x > $scratch/review.md"
    shell "$who" 2 "$unsure" "echo x > \"\$P/review.md\""
    pwsh "$who" 2 "docs/x.md $(written_by technical-writer)" "Set-Content -Path '$repo/docs/x.md' -Value x"
    shell "$who" 0 "" "echo x > $own/review.md"
    shell "$who" 0 "" "cat > $own/draft.md <<'EOF'${nl}a draft${nl}EOF"
    shell "$who" 0 "" "ls $repo > /dev/null"
done
shell mechanical-reviewer 0 "" "openscad -o $scratch/agents/mechanical-reviewer/x.png $repo/hardware/eye/pipe.scad"
shell mechanical-reviewer 2 "hardware/eye/x.png $(written_by mechanical-engineer)" \
    "openscad -o $repo/hardware/eye/x.png $repo/hardware/eye/pipe.scad"

# A call with no agent_type, the main session's, passes before anything is read.
judge 0 "" "$(json Bash "echo x > $repo/hardware/scripts/x.py" untyped)" "the main session's Bash" none
judge 0 "" "$(json PowerShell "Remove-Item '$repo/hardware/scripts/x.py'" untyped)" "the main session's PowerShell" none

# A call this hook can't read is refused: no command, and a command that doesn't end.
judge 2 "names no path this check can read" "{\"agent_type\":\"$se\",\"tool_name\":\"Bash\",\"tool_input\":{}}" "no command" $se
judge 2 "names no path this check can read" "{\"agent_type\":\"$se\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"echo x" \
    "an open command" $se

# A command that fails inside one of the hook's functions stops it with the hook's own refusal, since its trap reaches
# into the shell's functions too. Here bash starts with return switched off, through a BASH_ENV file.
broken="$(mktemp)"
trap 'show_errors; rm -f "$broken"' EXIT
printf 'enable -n return\n' > "$broken"
for case in "Bash|echo x > $repo/src/A.cs" "PowerShell|Set-Content -Path '$repo/src/A.cs' -Value x"; do
    tool="${case%%|*}"
    total=$((total + 1))
    err=$(json "$tool" "${case#*|}" $se | BASH_ENV="$broken" bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != 2 ] || [[ "$err" != *"Refused: the path check of the $se failed to run"* ]]; then
        echo "WRONG: wanted 2 from the trap, got $got, with return switched off: $tool: ${case#*|} ($err)"
        wrong=$((wrong + 1))
    fi
done

# The suite's own errors, shown again, and a command bash couldn't find among them fails it.
exec 2>&3
cat "$errors" >&2
if grep -q 'command not found' "$errors"; then
    echo "WRONG: the suite called a command it doesn't have, so a case it was given never ran (its errors are above)"
    wrong=$((wrong + 1))
fi
: > "$errors"
echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
