#!/usr/bin/env bash
# Runs before every start of an agent through Claude Code's Agent tool (.claude/settings.json, PreToolUse), and acts
# only on a start of an agent named in the list judged, below: the investigator, the eleven domain owners of
# route-specialist-work's table, the four builders among them, the five reviewers and the graphic designer. The Agent
# tool's input names the agent in subagent_type, and every other start passes at once, untouched, before the start is
# read as JSON. Claude Code resolves the agent's name without regard to case, so the hook does too.
#
# The investigator's own file sets Opus 5.6 at high, and a session may start it on Sonnet at medium for an easier
# finding (docs/CLAUDE.md, rule 10). So for it exactly two pairs pass: no model and no effort, or model "sonnet" with
# effort "medium".
#
# A domain owner's file pins no model and no effort, so a start that gives neither runs on whatever the session runs
# on, and a model named only in the brief's words doesn't change that. Rule 10 has the session pass both on every
# start, Opus at high for hard work and Sonnet at medium for easier work. So for an owner exactly two pairs pass:
# model "opus" with effort "high", or model "sonnet" with effort "medium"; a start with neither is refused.
#
# A reviewer's own file pins Opus 5.6 at high, but the session's effort setting can beat that pin, and a reviewer
# started with neither has loaded at medium. So for a reviewer one pair passes: model "opus" with effort "high",
# passed on the start; a start with neither is refused.
#
# The graphic designer's own file pins Fable at high, and Louis's word has it run on that alone. So for it exactly two
# pairs pass: no model and no effort, or model "fable" with effort "high". A start with neither rests on the pin, and
# this hook can't see the effort such a start really runs at.
#
# For every kind, any other model, alias or full name, Haiku too, any other effort, a model without its effort or an
# effort without a model is refused. Fable runs only on Louis's word, and for every agent but the graphic designer he
# starts it himself, so no session's start of another on it passes here. The hook only refuses; it never rewrites the
# start into one of the pairs.
#
# Only the Agent tool's own fields count. Claude Code also hands over the session's effort, at the top of its input as
# an object, and a prompt can quote any pair, so the input is walked as JSON and a field is read only one level inside
# tool_input. A judged agent's name is first matched as JSON writes it, so a prompt's own text, whose quotes arrive
# escaped, can't pose as it. A name spelt in an escape this doesn't read passes as another agent's, like the other
# hooks', since Claude Code doesn't write one.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the start run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-agent-model-by-difficulty.sh beside it.

trap 'refuse "this check failed to run"' ERR
# -E carries the trap into every function, so a command that fails inside one refuses the call too.
set -Eo pipefail
LC_ALL=C

# The agent being judged, in small letters, once its name is found.
agent=""

# Refuses the start, naming the agent and the pairs it may start on, or every kind's pairs while its name isn't yet
# known. A judged agent whose name ends in -reviewer is a reviewer.
refuse() {
    local count="one of two pairs" pairs on_fable="Fable runs only on Louis's word, and Louis starts it himself."
    case "$agent" in
        graphic-designer)
            pairs="Give it no model and no effort, for its own Fable at high, or model \"fable\" with effort \"high\"."
            on_fable="Fable at high is all it runs on, by Louis's word." ;;
        investigator) pairs="Give it no model and no effort, for its own Opus 5.6 at high, or model \"sonnet\" with effort \"medium\"." ;;
        *-reviewer)
            count="one pair"
            pairs="Give it model \"opus\" with effort \"high\", since the session's effort can beat its own file's pin." ;;
        '')
            count="its own pairs"
            pairs="Give the investigator no model and no effort, or model \"sonnet\" with effort \"medium\", a domain owner model \"opus\" with effort \"high\", or model \"sonnet\" with effort \"medium\", a reviewer model \"opus\" with effort \"high\", and the graphic designer no model and no effort, or model \"fable\" with effort \"high\"."
            on_fable="Fable runs for any other agent only on Louis's word, and Louis starts it himself." ;;
        *) pairs="Give it model \"opus\" with effort \"high\", or model \"sonnet\" with effort \"medium\", since its own file pins neither." ;;
    esac
    echo "Refused: the ${agent:-agent this check judges} starts on $count only (.claude/hooks/agent-model-by-difficulty.sh), and $1. $pairs $on_fable" >&2
    exit 2
}

unreadable() { refuse "this check can't read the start"; }

raw="$(cat)"

# The agents this hook judges, on one line.
judged="investigator product-manager systems-architect software-architect software-engineer ai-engineer test-engineer technical-writer electronics-engineer mechanical-engineer embedded-engineer field-engineer code-reviewer boundary-reviewer plan-reviewer mechanical-reviewer electronics-reviewer graphic-designer"

# The judged agents' names, each in any case of its letters, for one regular expression.
judged_pattern=""
for name in $judged; do
    pattern=""
    for ((i = 0; i < ${#name}; i++)); do
        c="${name:i:1}"
        if [[ "$c" == [a-z] ]]; then pattern+="[${c^^}$c]"; else pattern+="$c"; fi
    done
    judged_pattern+="${judged_pattern:+|}$pattern"
done

# Only a start of a judged agent is judged.
[[ "$raw" =~ \"subagent_type\"[[:space:]]*:[[:space:]]*\"($judged_pattern)\" ]] || exit 0
agent="${BASH_REMATCH[1],,}"

# What the walk finds: how many times the Agent tool's input gives each field, and the last value it gave, as JSON
# writes it. A value that isn't a string is of kind other.
stack=""
expect=value
key=""
top_key=""
inputs=0
sub_count=0 sub_kind="" sub=""
model_count=0 model_kind="" model=""
effort_count=0 effort_kind="" effort=""

# Records a value where the walk stands. Only a field one level inside tool_input counts, and tool_input must be an
# object.
take() {
    local kind="$1" value="$2"
    if [ "$stack" = '{' ] && [ "$key" = tool_input ]; then unreadable; fi
    [ "$stack" = '{{' ] && [ "$top_key" = tool_input ] || return 0
    case "$key" in
        subagent_type) sub_count=$((sub_count + 1)); sub_kind="$kind"; sub="$value" ;;
        model) model_count=$((model_count + 1)); model_kind="$kind"; model="$value" ;;
        effort) effort_count=$((effort_count + 1)); effort_kind="$kind"; effort="$value" ;;
    esac
}

# Inside a JSON string a quote or a backslash is always escaped, \" or \\, read in pairs from the left. Each pair is
# set aside as a byte JSON never carries raw, so every quote left in the input opens or closes a string. An input that
# already holds such a byte isn't JSON, and is refused.
bs=$'\x01'
q=$'\x02'
[[ "$raw" != *"$bs"* && "$raw" != *"$q"* ]] || unreadable
rest="${raw//\\\\/$bs}"
rest="${rest//\\\"/$q}"

# Walks the JSON a token at a time. A string is read whole, to its closing quote, so nothing inside it is read as a
# key; anything that isn't JSON's own shape is refused.
while [ -n "$rest" ]; do
    c="${rest:0:1}"
    case "$c" in
        ' ' | $'\t' | $'\n' | $'\r') rest="${rest:1}" ;;
        '{' | '[')
            case "$expect" in value | value_or_end) ;; *) unreadable ;; esac
            [ -n "$stack" ] || [ "$c" = '{' ] || unreadable
            if [ "$stack" = '{' ]; then top_key="$key"; fi
            if [ "$stack" = '{' ] && [ "$key" = tool_input ] && [ "$c" = '{' ]; then inputs=$((inputs + 1)); fi
            if [ "$stack" != '{' ] || [ "$key" != tool_input ]; then take other "$c"; fi
            stack+="$c"
            if [ "$c" = '{' ]; then expect=key_or_end; else expect=value_or_end; fi
            rest="${rest:1}" ;;
        '}' | ']')
            case "$c${stack: -1}$expect" in
                '}{key_or_end' | '}{comma_or_end' | '][value_or_end' | '][comma_or_end') ;;
                *) unreadable ;;
            esac
            stack="${stack%?}"
            expect=comma_or_end
            rest="${rest:1}" ;;
        ',')
            [ "$expect" = comma_or_end ] && [ -n "$stack" ] || unreadable
            if [ "${stack: -1}" = '{' ]; then expect=key; else expect=value; fi
            rest="${rest:1}" ;;
        ':')
            [ "$expect" = colon ] || unreadable
            expect=value
            rest="${rest:1}" ;;
        '"')
            s="${rest:1}"
            [[ "$s" == *'"'* ]] || unreadable
            body="${s%%\"*}"
            rest="${s:${#body}+1}"
            case "$expect" in
                key | key_or_end)
                    # A field of the Agent tool's spelt in an escape could hide a model, so it is refused.
                    if [ "$stack" = '{{' ] && [ "$top_key" = tool_input ] &&
                        [[ "$body" == *'\'* || "$body" == *"$bs"* || "$body" == *"$q"* ]]; then
                        unreadable
                    fi
                    key="$body"
                    expect=colon ;;
                value | value_or_end)
                    take name "$body"
                    expect=comma_or_end ;;
                *) unreadable ;;
            esac ;;
        *)
            # true, false, null or a number.
            lit="${rest%%[!A-Za-z0-9.+-]*}"
            [[ "$lit" =~ ^(true|false|null|-?[0-9]+(\.[0-9]+)?([eE][+-]?[0-9]+)?)$ ]] || unreadable
            case "$expect" in value | value_or_end) ;; *) unreadable ;; esac
            take other "$lit"
            expect=comma_or_end
            rest="${rest:${#lit}}" ;;
    esac
done
[ -z "$stack" ] && [ "$expect" = comma_or_end ] && [ "$inputs" -eq 1 ] || unreadable
[ "$sub_count" -eq 1 ] && [ "$sub_kind" = name ] && [[ "$sub" =~ ^($judged_pattern)$ ]] || unreadable
agent="${sub,,}"

# Says whether the start gives exactly this model and this effort, each once and as a name.
gives() {
    [ "$model_count" -eq 1 ] && [ "$model_kind" = name ] && [ "$model" = "$1" ] &&
        [ "$effort_count" -eq 1 ] && [ "$effort_kind" = name ] && [ "$effort" = "$2" ]
}

# Says whether the start gives no model and no effort, so the agent's own file decides both.
gives_neither() { [ "$model_count" -eq 0 ] && [ "$effort_count" -eq 0 ]; }

# The pairs, by kind: a reviewer only Opus at high, the investigator with neither or Sonnet at medium, the graphic
# designer with neither or Fable at high, and an owner Opus at high or Sonnet at medium.
case "$agent" in
    graphic-designer) if gives_neither || gives fable high; then exit 0; fi ;;
    *-reviewer) if gives opus high; then exit 0; fi ;;
    investigator) if gives_neither || gives sonnet medium; then exit 0; fi ;;
    *) if gives opus high || gives sonnet medium; then exit 0; fi ;;
esac

# Says what the start gave for one field: none, twice, something that isn't a name, or the name.
given() {
    local field="$1" count="$2" kind="$3" value="$4" article="$5"
    if [ "$count" -eq 0 ]; then echo "no $field"; return 0; fi
    if [ "$count" -gt 1 ]; then echo "the $field twice"; return 0; fi
    if [ "$kind" != name ]; then echo "$article $field that isn't a name"; return 0; fi
    value="${value//$bs/\\\\}"
    echo "$field \"${value//$q/\\\"}\""
}

refuse "this start gives $(given model "$model_count" "$model_kind" "$model" a) and $(given effort "$effort_count" "$effort_kind" "$effort" an)"
