#!/usr/bin/env bash
# The cases of investigator-model-by-difficulty.sh: each start of an agent through the Agent tool, and whether the hook
# must let it run (0) or refuse it (2). A refusal must also give the hook's own words, the two pairs it allows, the
# word on Fable and the reason it names, so a start refused for another reason, such as the hook failing, doesn't pass
# as one. Run it from Git Bash, from anywhere: bash .claude/hooks/test-investigator-model-by-difficulty.sh
# It prints every case that answers wrongly and ends with code 1 if there is one.

hook="$(cd "$(dirname "$0")" && pwd)/investigator-model-by-difficulty.sh"
wrong=0
total=0

pairs_words='Give it no model and no effort, for its own Opus 5.5 at high, or model "sonnet" with effort "medium".'
fable_words="Fable runs only on Louis's word, and Louis starts it himself."

# A start as Claude Code hands it over: the session's own effort at the top, then the Agent tool's input. A field
# given as - is left out.
start() {
    local sub="$1" model="$2" effort="$3" fields=""
    [ "$sub" = - ] || fields+="\"subagent_type\":\"$sub\","
    [ "$model" = - ] || fields+="\"model\":\"$model\","
    [ "$effort" = - ] || fields+="\"effort\":\"$effort\","
    printf '{"session_id":"t","cwd":"C:/x","permission_mode":"default","hook_event_name":"PreToolUse","effort":{"level":"high"},"tool_name":"Agent","tool_input":{%s"description":"a case","prompt":"Investigate the finding."},"tool_use_id":"toolu_1"}' "$fields"
}

# Judges one input: its exit code, and for a refusal the words that name the pairs, Fable and the reason.
judge() {
    local want="$1" reason="$2" input="$3" shown="$4" got err
    total=$((total + 1))
    err=$(printf '%s' "$input" | bash "$hook" 2>&1 >/dev/null)
    got=$?
    if [ "$got" != "$want" ] || {
        [ "$want" = 2 ] && { [[ "$err" != *"$pairs_words"* ]] || [[ "$err" != *"$fable_words"* ]] || [[ "$err" != *"$reason"* ]]; }
    }; then
        echo "WRONG: wanted $want, got $got: $shown ($err)"
        wrong=$((wrong + 1))
    fi
}

expect() { judge "$1" "${5:-}" "$(start "$2" "$3" "$4")" "subagent $2, model $3, effort $4"; }
raw() { judge "$1" "${3:-}" "$2" "$2"; }

# The two pairs the investigator starts on: its own Opus 5.5 at high, and Sonnet at medium.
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
expect 2 investigator claude-opus-5-5 high 'this start gives model "claude-opus-5-5" and effort "high"'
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

# Every other agent starts untouched: another agent on any model, the default agent, an agent whose prompt only names
# the investigator, and a call made from inside the investigator.
expect 0 Explore opus high
expect 0 implementer sonnet medium
expect 0 code-reviewer fable -
expect 0 general-purpose haiku low
expect 0 - opus -
raw 0 '{"tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"opus","prompt":"Ask \"subagent_type\":\"investigator\" later."}}'
raw 0 '{"agent_type":"investigator","tool_name":"Agent","tool_input":{"subagent_type":"Explore","model":"opus"}}'

echo "$total cases, $wrong wrong"
[ "$wrong" -eq 0 ]
