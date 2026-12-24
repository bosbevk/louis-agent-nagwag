#!/usr/bin/env bash
# The cases of agent-model-by-difficulty.sh: each start of an agent through the Agent tool, and whether the hook must
# let it run (0) or refuse it (2). A refusal must also give the hook's own words, the agent it names, the pairs that
# agent may start on, the word on Fable and the reason it names, so a start refused for another reason, such as the
# hook failing, doesn't pass as one. Run it from Git Bash, from anywhere:
# bash .claude/hooks/test-agent-model-by-difficulty.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/agent-model-by-difficulty.sh"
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

pairs_words='Give it no model and no effort, for its own Opus 5.6 at high, or model "sonnet" with effort "medium".'
owner_pairs_words='Give it model "opus" with effort "high", or model "sonnet" with effort "medium", since its own file pins neither.'
reviewer_pairs_words='Give it model "opus" with effort "high", since the session'"'"'s effort can beat its own file'"'"'s pin.'
designer_pairs_words='Give it no model and no effort, for its own Fable at high, or model "fable" with effort "high".'
fable_words="Fable runs only on Louis's word, and Louis starts it himself."
designer_fable_words="Fable at high is all it runs on, by Louis's word."

# The domain owners of route-specialist-work's table, the four builders among them, whose own files pin no model and
# no effort.
owners="product-manager systems-architect software-architect software-engineer ai-engineer test-engineer
technical-writer electronics-engineer mechanical-engineer embedded-engineer field-engineer"

# The five reviewers, whose own files pin Opus 5.6 at high, a pin the session's effort can beat.
reviewers="code-reviewer boundary-reviewer plan-reviewer mechanical-reviewer electronics-reviewer"

# The graphic designer, whose own file pins Fable at high, the one agent a session may start on Fable.
designers="graphic-designer"

# A start as Claude Code hands it over: the session's own effort at the top, then the Agent tool's input. A field
# given as - is left out.
start() {
    local sub="$1" model="$2" effort="$3" fields=""
    [ "$sub" = - ] || fields+="\"subagent_type\":\"$sub\","
    [ "$model" = - ] || fields+="\"model\":\"$model\","
    [ "$effort" = - ] || fields+="\"effort\":\"$effort\","
    printf '{"session_id":"t","cwd":"C:/x","permission_mode":"default","hook_event_name":"PreToolUse","effort":{"level":"high"},"tool_name":"Agent","tool_input":{%s"description":"a case","prompt":"Investigate the finding."},"tool_use_id":"toolu_1"}' "$fields"
}

# Judges one input: its exit code, and for a refusal the words that name the agent, how many pairs it has and which,
# Fable and the reason.
judge() {
    local want="$1" reason="$2" input="$3" shown="$4" who="$5" pairs="$6" count="${7:-one of two pairs}" got err
    local on_fable="${8:-$fable_words}"
    total=$((total + 1))
    err=$(printf '%s' "$input" | bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != "$want" ] || {
        [ "$want" = 2 ] && { [[ "$err" != *"Refused: the $who starts on $count only"* ]] ||
            [[ "$err" != *"(.claude/hooks/agent-model-by-difficulty.sh)"* ]] ||
            [[ "$err" != *"$pairs"* ]] || [[ "$err" != *"$on_fable"* ]] || [[ "$err" != *"$reason"* ]]; }
    }; then
        echo "WRONG: wanted $want, got $got: $shown ($err)"
        wrong=$((wrong + 1))
    fi
}

expect() { judge "$1" "${5:-}" "$(start "$2" "$3" "$4")" "subagent $2, model $3, effort $4" investigator "$pairs_words"; }
raw() { judge "$1" "${3:-}" "$2" "$2" investigator "$pairs_words"; }

# The same for a domain owner, which the refusal names in small letters, whatever case the start wrote it in.
owner() {
    judge "$1" "${5:-}" "$(start "$2" "$3" "$4")" "subagent $2, model $3, effort $4" "${2,,}" "$owner_pairs_words"
}
owner_raw() { judge "$1" "${4:-}" "$3" "$3" "$2" "$owner_pairs_words"; }

# The same for a reviewer, whose refusal names its one pair.
reviewer() {
    judge "$1" "${5:-}" "$(start "$2" "$3" "$4")" "subagent $2, model $3, effort $4" "${2,,}" "$reviewer_pairs_words" \
        "one pair"
}

# The same for the graphic designer, whose refusal says that Fable at high is all it runs on.
designer_judged() {
    judge "$1" "$2" "$3" "$4" graphic-designer "$designer_pairs_words" "one of two pairs" "$designer_fable_words"
}
designer() { designer_judged "$1" "${5:-}" "$(start "$2" "$3" "$4")" "subagent $2, model $3, effort $4"; }
designer_raw() { designer_judged "$1" "${3:-}" "$2" "$2"; }

# The two pairs the investigator starts on: its own Opus 5.6 at high, and Sonnet at medium.
expect 0 investigator - -
expect 0 investigator sonnet medium

# What it must refuse: every other model or effort, an effort without a model, and a model without its effort.
expect 2 investigator opus - 'this start gives model "opus" and no effort'
expect 2 investigator opus high 'this start gives model "opus" and effort "high"'
expect 2 investigator opus medium 'this start gives model "opus" and effort "medium"'
expect 2 investigator haiku - 'this start gives model "haiku" and no effort'
expect 2 investigator haiku low 'this start gives model "haiku" and effort "low"'
expect 2 investigator fable - 'this start gives model "fable" and no effort'
expect 2 investigator fable high 'this start gives model "fable" and effort "high"'
expect 2 investigator sonnet - 'this start gives model "sonnet" and no effort'
expect 2 investigator sonnet low 'this start gives model "sonnet" and effort "low"'
expect 2 investigator sonnet high 'this start gives model "sonnet" and effort "high"'
expect 2 investigator sonnet xhigh 'this start gives model "sonnet" and effort "xhigh"'
expect 2 investigator sonnet max 'this start gives model "sonnet" and effort "max"'
expect 2 investigator - medium 'this start gives no model and effort "medium"'
expect 2 investigator - high 'this start gives no model and effort "high"'
expect 2 investigator Sonnet medium 'this start gives model "Sonnet" and effort "medium"'
expect 2 investigator sonnet Medium 'this start gives model "sonnet" and effort "Medium"'
expect 2 investigator claude-sonnet-4-6 medium 'this start gives model "claude-sonnet-4-6" and effort "medium"'
expect 2 investigator claude-opus-5-6 high 'this start gives model "claude-opus-5-6" and effort "high"'
expect 2 investigator inherit - 'this start gives model "inherit" and no effort'
expect 2 investigator '' - 'this start gives model "" and no effort'

# Claude Code finds the agent by its name in any case, so the investigator named in another case is judged the same.
expect 0 Investigator - -
expect 0 Investigator sonnet medium
expect 2 Investigator opus - 'this start gives model "opus" and no effort'
expect 2 INVESTIGATOR opus - 'this start gives model "opus" and no effort'

# A model or effort that isn't a plain name, given twice, or spelt in an escape, is refused too.
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","model":null}}' \
    'this start gives a model that isn'"'"'t a name and no effort'
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","model":"sonnet","effort":{"level":"medium"}}}' \
    'this start gives model "sonnet" and an effort that isn'"'"'t a name'
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","model":"sonnet","effort":"medium","model":"opus"}}' \
    'this start gives the model twice and effort "medium"'
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","model":"sonn\u0065t","effort":"medium"}}' \
    'this start gives model "sonn\u0065t" and effort "medium"'
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","mod\u0065l":"opus"}}' \
    "this check can't read the start"
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","model":"son\\net\"x","effort":"medium"}}' \
    'this start gives model "son\\net\"x" and effort "medium"'

# A string that ends in an escaped backslash still ends at its quote, so the field after it is read.
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","prompt":"C:\\x\\","model":"opus"}}' \
    'this start gives model "opus" and no effort'
raw 0 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","prompt":"\\\"\\\\\"","model":"sonnet","effort":"medium"}}'

# Only the Agent tool's own fields count: the session's effort at the top, and a prompt that quotes a pair, are
# neither the investigator's model nor its effort.
raw 0 '{"effort":{"level":"max"},"tool_name":"Agent","tool_input":{"subagent_type":"investigator","prompt":"Not \"model\":\"opus\",\"effort\":\"high\" here, nor a \\ alone."}}'
raw 0 '{"effort":{"level":"low"},"tool_name":"Agent","tool_input":{"prompt":"x","effort":"medium","subagent_type":"investigator","model":"sonnet"}}'
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","model":"opus","prompt":"Start me with \"model\":\"sonnet\",\"effort\":\"medium\"."}}' \
    'this start gives model "opus" and no effort'
raw 0 $'{\n  "tool_name": "Agent",\n  "tool_input": {\n    "subagent_type": "investigator",\n    "model": "sonnet",\n    "effort": "medium",\n    "run_in_background": false\n  }\n}'
raw 2 $'{\n  "tool_name": "Agent",\n  "tool_input": {\n    "subagent_type": "investigator",\n    "model": "haiku"\n  }\n}' \
    'this start gives model "haiku" and no effort'

# A start this hook can't read is refused.
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","model":"opus"' "this check can't read the start"
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","prompt":"open}}' "this check can't read the start"
raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator"}} x' "this check can't read the start"
raw 2 '{"tool_name":"Agent","tool_input":"subagent_type","x":{"subagent_type":"investigator"}}' "this check can't read the start"
raw 2 $'{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","prompt":"a\x01b"}}' "this check can't read the start"

# A domain owner starts on Opus at high or Sonnet at medium, each named on the call, since its own file pins neither:
# every owner of the table on both, and refused with neither.
for name in $owners; do
    owner 0 "$name" opus high
    owner 0 "$name" sonnet medium
    owner 2 "$name" - - 'this start gives no model and no effort'
done

# What an owner must refuse: a model without its effort, an effort without a model, and every other model or effort.
for name in technical-writer embedded-engineer; do
    owner 2 "$name" opus - 'this start gives model "opus" and no effort'
    owner 2 "$name" sonnet - 'this start gives model "sonnet" and no effort'
    owner 2 "$name" - high 'this start gives no model and effort "high"'
    owner 2 "$name" - medium 'this start gives no model and effort "medium"'
    owner 2 "$name" opus medium 'this start gives model "opus" and effort "medium"'
    owner 2 "$name" sonnet high 'this start gives model "sonnet" and effort "high"'
    owner 2 "$name" opus xhigh 'this start gives model "opus" and effort "xhigh"'
    owner 2 "$name" haiku low 'this start gives model "haiku" and effort "low"'
    owner 2 "$name" fable high 'this start gives model "fable" and effort "high"'
    owner 2 "$name" Opus high 'this start gives model "Opus" and effort "high"'
    owner 2 "$name" opus High 'this start gives model "opus" and effort "High"'
    owner 2 "$name" claude-opus-5-6 high 'this start gives model "claude-opus-5-6" and effort "high"'
    owner 2 "$name" claude-sonnet-4-6 medium 'this start gives model "claude-sonnet-4-6" and effort "medium"'
    owner 2 "$name" inherit high 'this start gives model "inherit" and effort "high"'
done

# An owner named in another case is judged the same.
owner 0 Technical-Writer opus high
owner 0 EMBEDDED-ENGINEER sonnet medium
owner 2 Technical-Writer - - 'this start gives no model and no effort'
owner 2 EMBEDDED-ENGINEER opus - 'this start gives model "opus" and no effort'
owner 2 Technical-Writer haiku low 'this start gives model "haiku" and effort "low"'

# Only the Agent tool's own fields count for an owner too: a prompt quoting a pair gives no model, and a field given
# twice, not as a name, or a start that can't be read, is refused.
owner_raw 2 technical-writer '{"effort":{"level":"high"},"tool_name":"Agent","tool_input":{"subagent_type":"technical-writer","prompt":"Use \"model\":\"opus\",\"effort\":\"high\"."}}' \
    'this start gives no model and no effort'
owner_raw 2 technical-writer '{"tool_name":"Agent","tool_input":{"subagent_type":"technical-writer","model":"opus","effort":"high","model":"haiku"}}' \
    'this start gives the model twice and effort "high"'
owner_raw 2 embedded-engineer '{"tool_name":"Agent","tool_input":{"subagent_type":"embedded-engineer","model":"opus","effort":{"level":"high"}}}' \
    'this start gives model "opus" and an effort that isn'"'"'t a name'
owner_raw 2 embedded-engineer '{"tool_name":"Agent","tool_input":{"subagent_type":"embedded-engineer","model":"opus"' \
    "this check can't read the start"
raw 0 $'{\n  "tool_name": "Agent",\n  "tool_input": {\n    "subagent_type": "technical-writer",\n    "model": "opus",\n    "effort": "high"\n  }\n}'

# An owner named only inside a prompt, or as the agent a call is made from, leaves the start to the agent it names.
raw 0 '{"tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"haiku","prompt":"Ask \"subagent_type\":\"technical-writer\" later."}}'
raw 0 '{"tool_name":"Agent","tool_input":{"subagent_type":"investigator","prompt":"Not \"subagent_type\":\"embedded-engineer\" here."}}'
raw 0 '{"agent_type":"technical-writer","tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"opus"}}'

# A reviewer starts only on Opus at high, both named on the call, since the session's effort can beat its own file's
# pin: every reviewer, refused with neither, and on any other model or effort, Opus at medium and Fable too.
for name in $reviewers; do
    reviewer 0 "$name" opus high
    reviewer 2 "$name" - - 'this start gives no model and no effort'
    reviewer 2 "$name" opus medium 'this start gives model "opus" and effort "medium"'
    reviewer 2 "$name" sonnet medium 'this start gives model "sonnet" and effort "medium"'
    reviewer 2 "$name" claude-opus-5-6 high 'this start gives model "claude-opus-5-6" and effort "high"'
    reviewer 2 "$name" opus - 'this start gives model "opus" and no effort'
    reviewer 2 "$name" - high 'this start gives no model and effort "high"'
    reviewer 2 "$name" fable - 'this start gives model "fable" and no effort'
    reviewer 2 "$name" fable high 'this start gives model "fable" and effort "high"'
done

# A reviewer named in another case is judged the same, and so is a field of its start given twice or not as a name,
# and a prompt that quotes its pair gives it neither.
reviewer 0 Code-Reviewer opus high
reviewer 2 Code-Reviewer - - 'this start gives no model and no effort'
reviewer 2 PLAN-REVIEWER Opus high 'this start gives model "Opus" and effort "high"'
reviewer 2 Electronics-Reviewer sonnet medium 'this start gives model "sonnet" and effort "medium"'
judge 2 'this start gives no model and no effort' \
    '{"effort":{"level":"high"},"tool_name":"Agent","tool_input":{"subagent_type":"code-reviewer","prompt":"Use \"model\":\"opus\",\"effort\":\"high\"."}}' \
    'code-reviewer, a prompt quoting its pair' code-reviewer "$reviewer_pairs_words" "one pair"
judge 2 'this start gives the model twice and no effort' \
    '{"tool_name":"Agent","tool_input":{"subagent_type":"boundary-reviewer","model":"opus","model":"opus"}}' \
    'boundary-reviewer, the model twice' boundary-reviewer "$reviewer_pairs_words" "one pair"
judge 2 'this start gives no model and an effort that isn'"'"'t a name' \
    '{"tool_name":"Agent","tool_input":{"subagent_type":"mechanical-reviewer","effort":null}}' \
    'mechanical-reviewer, an effort of null' mechanical-reviewer "$reviewer_pairs_words" "one pair"

# The graphic designer starts on Fable at high alone, by its own file's pin or passed on the call, and in any case of
# its name.
for name in $designers Graphic-Designer; do
    designer 0 "$name" - -
    designer 0 "$name" fable high
    designer 2 "$name" opus high 'this start gives model "opus" and effort "high"'
    designer 2 "$name" sonnet medium 'this start gives model "sonnet" and effort "medium"'
    designer 2 "$name" haiku low 'this start gives model "haiku" and effort "low"'
    designer 2 "$name" haiku - 'this start gives model "haiku" and no effort'
    designer 2 "$name" fable - 'this start gives model "fable" and no effort'
    designer 2 "$name" fable medium 'this start gives model "fable" and effort "medium"'
    designer 2 "$name" fable xhigh 'this start gives model "fable" and effort "xhigh"'
    designer 2 "$name" fable max 'this start gives model "fable" and effort "max"'
    designer 2 "$name" - high 'this start gives no model and effort "high"'
    designer 2 "$name" Fable high 'this start gives model "Fable" and effort "high"'
    designer 2 "$name" fable High 'this start gives model "fable" and effort "High"'
    designer 2 "$name" claude-fable-5-1 high 'this start gives model "claude-fable-5-1" and effort "high"'
    designer 2 "$name" inherit high 'this start gives model "inherit" and effort "high"'
done
designer_raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"graphic-designer","model":"opus","prompt":"Use \"model\":\"fable\",\"effort\":\"high\"."}}' \
    'this start gives model "opus" and no effort'
designer_raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"graphic-designer","model":"fable","effort":"high","model":"fable"}}' \
    'this start gives the model twice and effort "high"'
designer_raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"graphic-designer","model":"fable","effort":null}}' \
    'this start gives model "fable" and an effort that isn'"'"'t a name'
designer_raw 2 '{"tool_name":"Agent","tool_input":{"subagent_type":"graphic-designer","model":"fable"' \
    "this check can't read the start"

# Fable stays refused for every other agent this hook judges, also when a prompt names the graphic designer. The
# reviewers' and the investigator's cases are above.
for name in $owners; do
    owner 2 "$name" fable high 'this start gives model "fable" and effort "high"'
    owner 2 "$name" fable - 'this start gives model "fable" and no effort'
done
owner_raw 2 technical-writer '{"tool_name":"Agent","tool_input":{"subagent_type":"technical-writer","model":"fable","effort":"high","prompt":"As \"subagent_type\":\"graphic-designer\"."}}' \
    'this start gives model "fable" and effort "high"'

# Haiku is refused for every agent this hook judges, with its effort or without.
expect 2 investigator haiku medium 'this start gives model "haiku" and effort "medium"'
for name in $owners; do
    owner 2 "$name" haiku low 'this start gives model "haiku" and effort "low"'
    owner 2 "$name" haiku - 'this start gives model "haiku" and no effort'
done
for name in $reviewers; do
    reviewer 2 "$name" haiku low 'this start gives model "haiku" and effort "low"'
    reviewer 2 "$name" haiku - 'this start gives model "haiku" and no effort'
done

# Every other agent starts untouched: another agent on any model, the default agent, a name that only starts like a
# judged one, an agent whose prompt only names the investigator, and a call made from inside the investigator.
expect 0 Explore opus high
expect 0 general-purpose haiku low
expect 0 - opus -
expect 0 software-engineering - -
expect 0 ai-engineer-x haiku low
expect 0 code-reviewer-x fable -
expect 0 reviewer opus high
expect 0 graphic-designer-x opus high
raw 0 '{"tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"opus","prompt":"Ask \"subagent_type\":\"investigator\" later."}}'
raw 0 '{"agent_type":"investigator","tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"opus"}}'
raw 0 '{"agent_type":"code-reviewer","tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"haiku"}}'

# An agent it doesn't judge passes before its start is read as JSON, so a start that isn't JSON, or holds a byte JSON
# never carries, still runs.
raw 0 '{"tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"opus"'
raw 0 $'{"tool_name":"Agent","tool_input":{"subagent_type":"general-purpose","prompt":"a\x01b"}}'
raw 0 'not a start at all'

# A command that fails inside one of the hook's functions stops it with the hook's own refusal, since its trap reaches
# into every function. Here bash starts with return switched off, through a BASH_ENV file, so a function's return
# fails: without the trap reaching in, the function ran on past it and passed the start, or refused it in words of its
# own. A start of an agent it doesn't judge still passes, before any function runs.
broken="$(mktemp)"
trap 'show_errors; rm -f "$broken"' EXIT
printf 'enable -n return\n' > "$broken"
export BASH_ENV="$broken"
reviewer 2 code-reviewer opus high 'and this check failed to run'
reviewer 2 code-reviewer haiku - 'and this check failed to run'
owner 2 product-manager opus high 'and this check failed to run'
expect 2 investigator - - 'and this check failed to run'
designer 2 graphic-designer fable high 'and this check failed to run'
expect 0 Explore haiku low
unset BASH_ENV
reviewer 0 code-reviewer opus high
owner 0 product-manager opus high
expect 0 investigator - -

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
