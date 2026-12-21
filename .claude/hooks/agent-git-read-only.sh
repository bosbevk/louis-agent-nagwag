#!/usr/bin/env bash
# Runs before every command of Claude Code's Bash and PowerShell tools (.claude/settings.json, PreToolUse), and judges
# every subagent's: a call that carries an agent_type, whatever agent it names, on a list or not, and a call that
# carries an agent_id with no agent_type, as a fork's might. The main session's call carries neither, and passes at
# once. Claude can't start a fork at all, since settings.json's permissions deny Agent(fork).
#
# Only the session that started an agent stages and commits. The agents' own words already say so; this hook holds it
# whether they read them or not. It judges only git, and gh, which reaches GitHub with Louis's token. A command that
# spells git passes only as one plain git call of its own: the whole command is git, by its name or its full path, with
# nothing in front but MSYS_NO_PATHCONV, LC_ALL or LANG set to a plain value, the read-only guard's three, and git's
# subcommand one that reads, from the list check_git holds below, a copy of the read-only guard's
# (read-only-agents.sh). Nothing else may be in the command: no other setting, since a GIT_CONFIG_ setting can make
# even git status run a program, and HOME or XDG_CONFIG_HOME can point git at a config file the agent wrote; no wrapper
# such as env, timeout, xargs or bash -c; no ;, &&, ||, |, & or second line; no redirection; no $( ), backquote, ( ) or
# heredoc. This is an allow-list, like the read-only guard's list of programs, so a new wrapper or a new way to set a
# variable needs no rule of its own. Each such refusal says to run git as a command of its own.
#
# One heredoc is read otherwise. A Bash heredoc whose delimiter is one plain word quoted whole, as <<'EOF', <<"EOF" or
# <<\EOF, fed to cat or tee alone with one > or >> into the agent's own folder of the session's scratchpad,
# <scratchpad>/agents/<agent>/, with nothing after its closing line, is data bash never expands or runs, so only its
# command line, without the file it writes, is read for git and gh: a body that quotes git, GitHub or gh passes, and so
# does a file whose name holds one, while git or gh as the command never does, since only cat or tee may take it. The
# scratchpad is the one Claude Code names in scratchpad_dir, read as the read-only guard reads it, and a call that names
# none, or carries no agent_type, has no own folder. Any other heredoc is read whole, as every command is: one into any
# other file, the hooks and settings git and Claude Code run among them; one whose command line holds a $' quote, which
# bash reads otherwise than a plain one; and one whose command line this check can't read to its end. read_heredoc,
# check_heredoc_feed, read_scratchpad_dir, place_own_folder, in_own_folder and git_bash_path decide it, the same lines
# as the read-only guard's.
#
# A plain git call's words are judged only as bash will hand them to git. A $ outside single quotes, an unquoted brace,
# wildcard or parenthesis, an unquoted # or ~ that starts a word, a carriage return, or a backslash before a line break
# or at the end makes bash pass git another word than the one read, git grep's -O hidden in a brace among them, so the
# call is refused, after the checks above, so a command that is no plain git call is told that first; quoted in single
# quotes each is passed as written. Inside double quotes a backslash is dropped only before ", \ or $, as bash drops
# it. check_shell_char judges each character, the same lines as the read-only guard's.
#
# A command spells git when, with the exact names in not_git masked, its text in lower case still holds g, i and t
# with only quotes, backslashes or backticks between them and no letter or digit right before the g, or holds $'. A
# letter right before the g is joined by bash into the same word, so digital, digit, legit and Logitech spell no git;
# a quote, a backslash or a backtick before it, or a $ and one digit, which bash can turn into a word of its own or
# into nothing, still count. So does a backslash or a backtick followed by letters or digits, an escape such as \n,
# \012 or `n that printf, echo -e or PowerShell decodes into a line break or a space, whose letters never join git's
# word, so C:\tools\legit counts as well. A letter after it counts too, since gitk and git-upload-pack run git's own
# programs. So headless-git.exe commit, which runs git, spells it, and so does a command that names GitHub or
# GITHUB_PACKAGES_, the feed's two settings, which is never a plain git call. Every refusal of a command that spells
# git ends by naming where, in the word around its first git, or a PowerShell command's first `u{, or its first $', at
# most twelve characters either side. A command that spells no git and names no gh, such as dotnet test, passes before
# it is read at all, even one whose program is named by a variable, such as $a$b status: that is a name built while the
# command runs, one of the limits below.
#
# Two exceptions join git's reading forms, each only as the whole command with nothing in front. The reviewers in
# fetchers may run exactly git fetch origin main, which moves only origin/main. The plan reviewer may run exactly
# git checkout --detach and a commit of 7 to 40 hex characters. The plan reviewer's two pass only when the hook's cwd
# is inside $CLAUDE_PROJECT_DIR/.claude/worktrees/<name>, where Claude Code makes its worktree, the two compared as Git
# Bash spells a path, since it must never move the main checkout or any other; its git -C is refused. A PowerShell
# command that spells git, read the same way, so that digital passes there too, is refused, since git is read from
# Bash, where this hook can parse it; so is one that names GitHub, git-credential-manager or headless-git.exe, and one
# that holds `u{, PowerShell's escape for any letter, as a $' quote is bash's.
#
# gh is refused for every agent this hook judges, from Bash or PowerShell, in every form, a reading one too: it signs
# in with Louis's whole GitHub token, which no agent holds, so the session runs anything that needs GitHub, a restore
# from the framework's feed among it. A command names gh when its text in lower case holds gh as a word of its own, by
# its name, as gh.exe or at the end of a path, with only quotes, backslashes or backticks between the two letters, or a
# word that starts gh_, such as GH_TOKEN, which gh reads before its stored token.
#
# It stops an honest slip, not a command built to hide git, and these get past it: a script file the agent wrote; a
# program that runs git itself, such as scalar, which Git for Windows ships, or a front end with a letter before git in
# its name, such as lazygit, legit or jgit; a program's name built while the command runs, as x=ygit; ${x#y}, ${x:1},
# set -- on a chosen IFS and PowerShell's ("ygit").Substring(1) build it, or found by a wildcard (g?.exe, gi?.exe); a
# token a program reads from the machine's credential store; text decoded and piped into a shell, such as
# printf '\x67it' | sh, whose escape spells the g itself; and a setting made in an earlier call. A main session started
# with --agent carries an agent_type too, so its git is judged.
#
# Claude Code hands the call over as JSON on standard input, and blocks it only when the hook ends with code 2; any
# other failure would let the call run. So every path out of this script that isn't a clear pass ends with code 2.
# Its cases are in test-agent-git-read-only.sh beside it.

raw="$(cat)"

# A call with neither agent_type nor agent_id, the main session's, passes here, before any function is defined, so a
# mistake further down never refuses the session's own commands. Each key is matched as JSON writes it, so a command's
# own text, whose quotes arrive escaped, can't pose as it.
[[ "$raw" =~ \"agent_(type|id)\"[[:space:]]*: ]] || exit 0

# The reviewers that may fetch main, on one line.
fetchers="code-reviewer boundary-reviewer plan-reviewer"

# The exact names that hold g, i and t but aren't git, masked before a command is read for git.
not_git=".gitignore .gitattributes .githooks .github github.com githubusercontent.com agent-git-read-only.sh"

# The agent, in lower case, since Claude Code resolves an agent's name without regard to case, and whether the call
# named one, since only a named agent has a folder of its own.
agent="agent with no agent_type"
typed=false
if [[ "$raw" =~ \"agent_type\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]]; then agent="${BASH_REMATCH[1],,}"; typed=true; fi

trap 'echo "Refused: the git check of the $agent failed to run (.claude/hooks/agent-git-read-only.sh), so the command is refused." >&2; exit 2' ERR
# -E carries the trap into every function, so a command that fails inside one refuses the call too.
set -Eo pipefail

# Where the command spells git, once it is found below, for a refusal to end with; empty until then.
spelled=""

refuse() {
    echo "Refused: the $agent never changes git's state (.claude/hooks/agent-git-read-only.sh), and $1 would or could. The session that started you stages and commits. Read git with a read-only command such as git status, git diff or git log.$spelled" >&2
    exit 2
}

refuse_alone() {
    echo "Refused: the $agent runs git only as one plain git call (.claude/hooks/agent-git-read-only.sh), and $1 isn't one: run git as a command of its own, with nothing after it and nothing in front but MSYS_NO_PATHCONV, LC_ALL or LANG, and anything else in a call of its own.$spelled" >&2
    exit 2
}

# The tool's name, then the command's JSON string, decoded. An escape this can't read is refused.
[[ "$raw" =~ \"tool_name\"[[:space:]]*:[[:space:]]*\"([^\"]*)\" ]] || refuse "a call with no tool name"
tool="${BASH_REMATCH[1]}"
case "$tool" in Bash | PowerShell) ;; *) refuse "the tool $tool" ;; esac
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
            b | f) command+=' ' ;;
            u)
                # A letter below 128 is decoded, so g is still a g; anything above can't spell git.
                hex="${rest:i+1:4}"
                [[ "$hex" =~ ^[0-9a-fA-F]{4}$ ]] || refuse "a command with an escape this check doesn't read"
                if [[ "$hex" =~ ^00[1-7] ]]; then
                    printf -v ch '%b' "\\x${hex:2:2}"; command+="$ch"
                else
                    command+='?'
                fi
                i=$((i + 4)) ;;
            *) refuse "a command with an escape this check doesn't read" ;;
        esac
    else
        command+="$c"
    fi
    i=$((i + 1))
done

# One character of a command, judged as bash reads it before the program sees the word: given the quote it stands in
# (none, ' or "), whether its word has begun, and the character after it, it names in unsafe what would make bash hand
# over another word than the one this check reads, and leaves unsafe empty otherwise. A carriage return, which bash
# keeps inside a word, is named anywhere. Outside single quotes, so are a backslash before a line break or at the end,
# which bash joins with what follows, and a $, which bash expands. Outside any quote, so are a brace, a wildcard and a
# parenthesis, which bash expands, and a # or a ~ that starts a word, which bash reads as a comment or a home folder.
# A character a backslash keeps literal is never handed to it. read-only-agents.sh holds the same lines.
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

# Split a command into words and operators, the way the shell does: quotes keep their contents together, and a
# $( ), a backquote or a ( ) starts a command of its own, so it ends the one before as a ; does. A command it can't read
# to its end, through an open quote, ( or backquote, it marks in unread, for its caller to judge.
cut() { flush; tokens+=(";"); kinds+=(o); }
flush() { if $have; then tokens+=("$word"); kinds+=(w); fi; word=""; have=false; }
tokenize() {
    local s="$1" n=${#1} k=0 quote="" stack="" c op
    tokens=(); kinds=(); word=""; have=false; expansion=""; unread=false
    while [ $k -lt $n ]; do
        c="${s:k:1}"
        check_shell_char "$c" "$quote" "$have" "${s:k+1:1}"
        [ -n "$expansion" ] || expansion="$unsafe"
        if [ "$quote" = "'" ]; then
            if [ "$c" = "'" ]; then quote=""; else word+="$c"; fi
        elif [ "$quote" = '"' ]; then
            if [ "$c" = '"' ]; then
                quote=""
            elif [ "$c" = '\' ] && [[ "${s:k+1:1}" == [\"\\\$] ]]; then
                k=$((k + 1)); word+="${s:k:1}"
            elif [ "$c" = '`' ]; then
                cut; stack+="B"; quote=""
            elif [ "$c" = '$' ] && [ "${s:k+1:1}" = '(' ]; then
                k=$((k + 1)); cut; stack+="P"; quote=""
            else
                word+="$c"
            fi
        else
            case "$c" in
                "'" | '"') quote="$c"; have=true ;;
                '\') k=$((k + 1)); word+="${s:k:1}"; have=true ;;
                ' ' | $'\t' | $'\r') flush ;;
                $'\n') cut ;;
                '(') cut; stack+="u" ;;
                ')')
                    cut
                    if [ "${stack: -1}" = P ]; then quote='"'; fi
                    stack="${stack%?}" ;;
                '`')
                    cut
                    case "${stack: -1}" in
                        B) stack="${stack%?}"; quote='"' ;;
                        b) stack="${stack%?}" ;;
                        *) stack+="b" ;;
                    esac ;;
                ';' | '|' | '&' | '<' | '>')
                    flush
                    op="$c"
                    while [ $((k + 1)) -lt $n ] && [[ "${s:k+1:1}" == [\;\|\&\<\>] ]]; do
                        k=$((k + 1)); op+="${s:k:1}"
                    done
                    tokens+=("$op"); kinds+=(o) ;;
                *) word+="$c"; have=true ;;
            esac
        fi
        k=$((k + 1))
    done
    [ -z "$quote" ] && [ -z "$stack" ] || unread=true
    flush
}

# A program's name as it runs: its last path part, in lower case, without .exe.
name_of() { name="${1//\\//}"; name="${name##*/}"; name="${name,,}"; name="${name%.exe}"; }

# A heredoc read as bash reads it. Its command line is the first line, whose << stands outside any quote and before any
# # that starts a word, where bash's comment begins; its delimiter is one plain word quoted whole, as 'EOF', "EOF" or
# \EOF, so bash expands nothing in its body; and its body is every line after, up to the line that is exactly the
# delimiter, which ends the command but for one line break. It puts the command line, with the heredoc taken out, in
# here_line, left empty when the first line holds no <<, and names in here_fault what this check doesn't read: a $'
# quote, inside which bash reads \' as a quote where this check would read its end, a delimiter not quoted, whose body
# bash expands, <<-, a second heredoc or a here-string beside it, a delimiter beyond a plain word, a command line bash
# carries on to the next line or one with a comment after the heredoc, no closing line, or a line after it. The body is
# never judged, since bash hands it over as written. read-only-agents.sh holds the same lines.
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
# Anything else it names in here_fault. read-only-agents.sh holds the same lines.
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

# The agent's own folder of the session's scratchpad, spelled as Git Bash spells a path, and as Claude Code wrote it;
# both empty until it is read below, and when Claude Code named none this check can place.
own=""
own_shown=""

# A path as Git Bash spells it, in lower case: forward slashes, a drive letter as /c, and no slash at the end. Two
# slashes in a row stay, so a UNC path, \\host\share, never matches a folder on a drive. read-only-agents.sh holds the
# same lines.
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
# once, as a string whose only escapes are \\ and \". The input is walked a token at a time, so a field inside
# tool_input, or a command's own text, can't pose as it. Inside a string \\ and \" are set aside first as bytes JSON
# never carries raw, so every quote left opens or closes a string. read-only-agents.sh holds the same lines.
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
# scratchpad and holds no ~, $, wildcard, brace or part of dots. read-only-agents.sh holds the same lines.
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
# words this check never read, .. among them, or a part of dots. read-only-agents.sh holds the same lines.
in_own_folder() {
    [ -n "$own" ] || return 1
    local p="${1//\\//}"
    case "$p" in *'~'* | *'$'* | *'*'* | *'?'* | *'['* | *'{'* | *'}'*) return 1 ;; esac
    [[ ! "/$p/" =~ $dot_part ]] || return 1
    git_bash_path "$p"
    [[ "$path" == "$own"/?* ]]
}

# git's options and subcommands that only read: a copy of read-only-agents.sh's check_git, check_git_option,
# check_listing and check_ls_remote, their message aside, kept the same lines, which test-agent-git-read-only.sh holds,
# so both hooks let the same git commands through. The read-only guard alone also holds git -C to the project's folders.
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

# A Bash heredoc whose delimiter is quoted, fed to cat or tee alone with one > or >> into the agent's own folder of the
# scratchpad, is data bash hands over as written and never runs, so only its command line, without the file it writes,
# is read for git and gh from here on: the words of the command line, the operator and its file left out, which can
# only be cat or tee. Any other heredoc is read whole, as every command is: one into any other file, one from a call
# with no agent or no scratchpad named, and one whose command line this check can't read to its end.
set_heredoc_aside() {
    local k
    read_heredoc "$command"
    [ -n "$here_line" ] && [ -z "$here_fault" ] || return 0
    tokenize "$here_line"
    ! $unread || return 0
    check_heredoc_feed
    [ -z "$here_fault" ] && $typed || return 0
    read_scratchpad_dir
    place_own_folder
    in_own_folder "$here_target" || return 0
    scanned=""
    for ((k = 0; k < ${#tokens[@]}; k++)); do
        if [ "${kinds[k]}" = o ]; then k=$((k + 1)); continue; fi
        scanned+="${tokens[k]} "
    done
}
scanned="$command"
[ "$tool" != Bash ] || set_heredoc_aside

# Between two letters of a name, what a shell drops: a quote, a backslash or a backtick. The names that aren't git
# go first, each masked by as many x's as it has characters, so the text keeps the command's length and a place in it
# is the same place in the command.
between="[\"'\`\\\\]*"
text="${scanned,,}"
for n in $not_git; do
    printf -v mask '%*s' "${#n}" ''
    mask="${mask// /x}"
    text="${text//"$n"/$mask}"
done

# git as a word bash could run: g, i and t with only what a shell drops between them, and no letter or digit right
# before the g, since bash joins that letter into the same word, as in digital or legit, and no such word is git. A
# letter after it still counts, since gitk, git-upload-pack and GitHub start that way. A $ and one digit right before
# it count too, since bash turns $1 into a word of its own, or into nothing; and so does a backslash or a backtick
# followed by letters or digits, an escape such as \n, \012 or `n, which printf, echo -e or PowerShell decodes into a
# line break or a space, so its letters never join git's word.
gitish="(^|[^a-z0-9]|\\\$[0-9]|[\`\\\\][a-z0-9]+)g${between}i${between}t"

# Where the command spells git, put in snippet for a refusal to name: the word around it, at most twelve characters
# either side, from the command as written. It is given where the place starts in the text and how long it is.
place_spelling() {
    local at="$1" end=$(($1 + $2)) start stop
    start=$at
    while [ $start -gt 0 ] && [ $((at - start)) -lt 12 ] && [[ "${scanned:start-1:1}" != [[:space:]] ]]; do
        start=$((start - 1))
    done
    stop=$end
    while [ $stop -lt ${#scanned} ] && [ $((stop - end)) -lt 12 ] && [[ "${scanned:stop:1}" != [[:space:]] ]]; do
        stop=$((stop + 1))
    done
    snippet="${scanned:start:stop-start}"
}

# Whether the command spells git, in spells, and where, in spelled, which every refusal from here on ends with: its
# first git; or else, in a PowerShell command, its first `u{, the escape PowerShell turns into any letter as it parses
# the command, as bash does a $' quote, and which the PowerShell branch below refuses; or else its first $', whose
# escapes can spell git.
spells=""
if [[ "$text" =~ $gitish ]]; then
    before="${BASH_REMATCH[1]}"
    found="${BASH_REMATCH[0]}"
    prefix="${text%%"$found"*}"
    place_spelling $((${#prefix} + ${#before})) $((${#found} - ${#before}))
    spells=git
    spelled=" The command counts as git because it spells git at \"$snippet\"."
elif [ "$tool" = PowerShell ] && [[ "$text" == *'`u{'* ]]; then
    prefix="${text%%'`u{'*}"
    place_spelling ${#prefix} 3
    spells=escape
elif [[ "$text" == *"\$'"* ]]; then
    prefix="${text%%"\$'"*}"
    place_spelling ${#prefix} 2
    spells=quote
    spelled=" The command counts as git because it holds a \$' quote at \"$snippet\", whose escapes can spell git."
fi

# gh, by its name, gh.exe or a full path, as a word of its own, or a GH_ setting: refused from either shell.
gh_named="(^|[^a-z0-9_.-])g${between}h(_|(\\.exe)?([^a-z0-9_.-]|\$))"
if [[ "$text" =~ $gh_named ]]; then
    echo "Refused: the $agent never runs gh (.claude/hooks/agent-git-read-only.sh): gh signs in with Louis's whole GitHub token, which no agent holds. The session that started you runs anything that needs GitHub, a restore from the framework's feed too: hand back with the command." >&2
    exit 2
fi

if [ "$tool" = PowerShell ]; then
    if [ "$spells" = git ]; then
        echo "Refused: the $agent reads git only from the Bash tool, where .claude/hooks/agent-git-read-only.sh can check it, and this PowerShell command spells git, or GitHub, at \"$snippet\". Run git from Bash, as a command of its own; the session that started you stages and commits, and runs anything that needs GitHub." >&2
        exit 2
    fi
    if [ "$spells" = escape ]; then
        echo "Refused: the $agent reads git only from the Bash tool, where .claude/hooks/agent-git-read-only.sh can check it, and this PowerShell command holds a \`u{ escape at \"$snippet\", whose code can spell git. Write the character itself, and run git from Bash, as a command of its own." >&2
        exit 2
    fi
    exit 0
fi

# A command that can't spell git, even split by quotes, backslashes or backticks, once the names that aren't git are
# masked, and holds no $', passes.
[ -n "$spells" ] || exit 0

# It spells git, so it must be one plain git call: words only, with nothing in front of git but the three settings.
tokenize "$scanned"
! $unread || refuse "a command this check can't read to its end"
for ((t = 0; t < ${#tokens[@]}; t++)); do
    [ "${kinds[t]}" = w ] || refuse_alone "a command with ${tokens[t]} in it"
done
settings=0
while [ $settings -lt ${#tokens[@]} ] && [[ "${tokens[settings]}" =~ ^(MSYS_NO_PATHCONV|LC_ALL|LANG)=[A-Za-z0-9_.-]*$ ]]; do
    settings=$((settings + 1))
done
[ $settings -lt ${#tokens[@]} ] || refuse_alone "a command of settings alone"
name_of "${tokens[settings]}"
[ "$name" = git ] || refuse_alone "a command that starts with ${tokens[settings]}"
# A plain git call whose words bash would hand git otherwise than this check reads them is refused here, after the
# checks above, so a command that is no plain git call is still told so first.
[ -z "$expansion" ] || refuse "$expansion"
args=("${tokens[@]:settings+1}")

# A path as Git Bash spells it, in lower case, with its slashes collapsed: forward slashes, a drive letter as /c, one
# slash between parts and none at the end. The worktree's check alone uses it; git_bash_path, above, keeps two slashes
# in a row, as the own folder's check needs.
collapsed_path() {
    local p="${1//\\//}"
    while [[ "$p" == *//* ]]; do p="${p//\/\//\/}"; done
    if [[ "$p" =~ ^([A-Za-z]):(/.*)?$ ]]; then p="/${BASH_REMATCH[1]}${BASH_REMATCH[2]}"; fi
    while [ ${#p} -gt 1 ] && [ "${p: -1}" = / ]; do p="${p%/}"; done
    path="${p,,}"
}

# Whether the hook's cwd is inside a worktree of the agent's own, a folder in $CLAUDE_PROJECT_DIR/.claude/worktrees/,
# where Claude Code makes it. A cwd or a project folder missing, a path that isn't whole, or one with a . or .. part
# can't be placed, so it counts as outside.
cwd_key='"cwd"[[:space:]]*:[[:space:]]*"(([^"\\]|\\[\\/])*)"'
in_own_worktree() {
    [[ "$raw" =~ $cwd_key ]] || return 1
    local here="${BASH_REMATCH[1]}" project
    here="${here//\\\\//}"
    here="${here//\\\///}"
    [ -n "$here" ] && [ -n "${CLAUDE_PROJECT_DIR:-}" ] || return 1
    collapsed_path "$here"; here="$path"
    collapsed_path "$CLAUDE_PROJECT_DIR"; project="$path"
    [[ "$here" == /* && "$project" == /* ]] || return 1
    case "$here/" in */./* | */../*) return 1 ;; esac
    case "$here/" in "$project"/.claude/worktrees/?*/*) return 0 ;; esac
    return 1
}

# The two exceptions, each only as the whole command.
form=""
if [ ${#args[@]} -eq 3 ] && [ "${args[0]}" = fetch ] && [ "${args[1]}" = origin ] && [ "${args[2]}" = main ]; then
    form=fetch
fi
if [ ${#args[@]} -eq 3 ] && [ "${args[0]}" = checkout ] && [ "${args[1]}" = --detach ] &&
    [[ "${args[2]}" =~ ^[0-9a-fA-F]{7,40}$ ]]; then
    form=checkout
fi
if [ "$form" = fetch ] && [[ "$agent" =~ ^(${fetchers// /|})$ ]]; then
    [ $settings -eq 0 ] || refuse_alone "git fetch origin main with a setting in front of it"
    [ "$agent" != plan-reviewer ] || in_own_worktree || refuse "git fetch origin main outside its own worktree"
    exit 0
fi
if [ "$form" = checkout ] && [ "$agent" = plan-reviewer ]; then
    [ $settings -eq 0 ] || refuse_alone "git checkout --detach with a setting in front of it"
    in_own_worktree || refuse "git checkout --detach outside its own worktree"
    exit 0
fi

# The plan reviewer reads git only where it stands, in its worktree.
if [ "$agent" = plan-reviewer ]; then
    for x in "${args[@]}"; do
        [[ "$x" == -* ]] || break
        [ "$x" != -C ] || refuse "git -C, which reads or moves another folder"
    done
fi

check_git "${args[@]}"
exit 0
