#!/bin/bash
# exports each named piece to cut/<name>.stl, one at a time, or as many as JOBS says ("JOBS=6 tools/ex.sh all"); "all" exports every piece the checker reads.
# "no-insert" exports the pieces that differ in the version without brass inserts to no-insert/, each named -no-insert, the
# ball's four and that version's screw list with them; "ball" exports the ball's pieces, by their numbers, and its three small holders to b7/.
# "names" exports nothing: it checks that every name asked for here has one drawing, and that draft 0.15's doubled names are refused.
# N14(a): each export writes cut/<name>.src, the SHA-256 of the pipe.scad it came from, so the checker can tell by
# content, not by file time, whether an STL is stale. A ball piece's stamp is the SHA-256 of its five sources, joined in the order below.
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")/.."
ALL="shell_front shell_back cap cap_plug seam_plug pan_plate radar_holder pir_holder speaker_holder light_tray power_tray pi_bracket mute_holder gland hood pin_r pin_l cap_r cap_l hub_gear pinion collar_front collar_back joint_carrier lens_sleeve plug_strip radar_m radar_shield pir_m speaker_m light_m power_m pi_stack_m mute_m mute_nut jack_m servo_pan felt pad_felt mic_seals mesh drain_mesh probe_m probe_lead_m joint_board_m ksd_screws bench_board_light bench_board_power bench_pi bench_radar bench_pir bench_yoke bench_turn"
SRC=$(sha256sum pipe.scad | cut -d' ' -f1); BSRC=$(cat ball/eye-draft.scad ball/eye3-draft.scad ball/eye4-draft.scad ball/eye5-draft.scad ball/eye6-draft.scad | sha256sum | cut -d' ' -f1)
# run <the file to write, without .stl> <the source> <its stamp> <openscad's settings...>
run(){ o=$1; f=$2; h=$3; shift 3; s=$(date +%s); timeout 900 "$OS" --export-format binstl -o $o.stl "$@" $f > $o.log 2>&1; r=$?; [ $r = 0 ] && echo "$h" > $o.src; echo "$o $r $(( $(date +%s)-s ))s $(grep -ciE 'error|warning' $o.log)"; }
export -f run; export OS
# One name, one drawing. A source draws every "if" that answers to the name asked for, in each file it includes too, and joins them in one export:
# draft 0.15's camera carrier was the carrier in use and draft 0.2's in one file that way. So a name that doesn't stand exactly once is refused, and nothing is exported.
files(){ echo "$1"; sed -nE 's/^ *include *<([^>]+)>.*/\1/p' "$1" | while read -r i; do files "$(dirname "$1")/$i"; done; }
answers(){ files "$1" | sort -u | tr '\n' '\0' | xargs -0 cat | tr -d '\r' | sed 's|//.*||' > "$NT"          # source, name, and for one of the ball's numbers the number too
  if [ -z "$3" ]; then grep -oE "\b(part|n) *== *\"$2\"" "$NT" | wc -l
  else awk '/^(module|if|\/\*)/{on=0} /^module b6b?\(i\)/{on=1} on' "$NT" | grep -oE "\bi *== *$3\)" | wc -l; fi; }
once(){ n=$(answers "$@"); [ "$n" = 1 ] || echo "REFUSED: $2${3:+, number $3,} has $n drawings in $1 and what it includes, and a print file must have one"; }
NT=$(mktemp); trap 'rm -f "$NT"' EXIT
pipe(){ once pipe.scad "$2"; echo "$1 pipe.scad $SRC -D part=\\\"$2\\\" -D fine=${FINE:-64} $3"; }
# ball <the file> <its name in the source> <its number, or -> <openscad's settings...>
ball(){ o=$1; n=$2; i=${3#-}; shift 3; once ball/eye6-draft.scad $n; [ -z "$i" ] || once ball/eye6-draft.scad $n $i; echo "$o ball/eye6-draft.scad $BSRC -D pad=7.4 -D part=\\\"$n\\\" ${i:+-D item=$i} $*"; }
go(){ L=$(cat); if grep -q "^REFUSED" <<< "$L"; then grep "^REFUSED" <<< "$L" | sort -u; echo "nothing exported"; return 1; fi; tr '\n' '\0' <<< "$L" | xargs -0 -P "${JOBS:-1}" -I{} bash -c 'run {}'; }
no_insert(){ for n in shell_front shell_back light_tray power_tray pi_bracket hood collar_back; do pipe no-insert/$n-no-insert $n "-D INSERTS=false"; done
  ball no-insert/ball_front-no-insert p6 0 "-D inserts=false"; ball no-insert/ball_back-no-insert p6 1 "-D inserts=false"
  ball no-insert/ball_motor_cradle-no-insert p6 6 "-D inserts=false"; ball no-insert/ball_camera_carrier-no-insert cam_carrier - "-D inserts=false"; }
balls(){ for n in cam_carrier cam_cover air_holder; do ball b7/$n $n -; done; for i in 0 1 2 3 4 5 6 7 8 9 12 13 16 17 18; do ball b7/$i p6 $i; done; }
if [ "$1" = "names" ]; then L=$({ for n in $ALL fasteners; do pipe cut/$n $n; done; no_insert; balls; } ); B=$(grep "^REFUSED" <<< "$L" | sort -u); G=$(grep -vc "^REFUSED" <<< "$L"); r=0
  [ -z "$B" ] && echo "ok    each of the $G exports asks for a name with one drawing" || { echo "$B"; r=1; }
  for n in cam_carrier cam_cover p6; do W=$(once history/draft-0.15/ball/eye6-draft.scad $n); [ -n "$W" ] && echo "ok    known bad, refused: $W" || { echo "FAIL  draft 0.15's $n is let through"; r=1; }; done
  W=$(once pipe.scad no_such_piece); [ -n "$W" ] && echo "ok    known bad, refused: $W" || { echo "FAIL  a name with no drawing is let through"; r=1; }; exit $r; fi
if [ "$1" = "no-insert" ]; then mkdir -p no-insert; no_insert | go || exit 1
  "$OS" -o no-insert/fasteners-no-insert.echo -D 'part="fasteners"' -D INSERTS=false pipe.scad > /dev/null 2>&1 && echo "$SRC" > no-insert/fasteners-no-insert.src; exit; fi
if [ "$1" = "ball" ]; then balls | go; exit; fi
[ "$1" = "all" ] && set -- $ALL
for n in "$@"; do pipe cut/$n $n; done | go || exit 1
"$OS" -o cut/fasteners.echo -D 'part="fasteners"' pipe.scad > /dev/null 2>&1 && echo "$SRC" > cut/fasteners.src
