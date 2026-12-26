#!/bin/bash
# exports each named piece to cut/<name>.stl, one at a time, or as many as JOBS says ("JOBS=6 tools/ex.sh all"); "all" exports every piece the checker reads.
# "no-insert" exports the pieces that differ in the version without brass inserts to no-insert/, each named -no-insert, the
# ball's four and that version's screw list with them; "ball" exports the ball's pieces, by their numbers, and its three small holders to b7/.
# N14(a): each export writes cut/<name>.src, the SHA-256 of the pipe.scad it came from, so the checker can tell by
# content, not by file time, whether an STL is stale. A ball piece's stamp is the SHA-256 of its five sources, joined in the order below.
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")/.."
ALL="shell_front shell_back cap cap_plug seam_plug pan_plate radar_holder pir_holder speaker_holder light_tray power_tray pi_bracket mute_holder gland hood pin_r pin_l cap_r cap_l hub_gear pinion collar_front collar_back joint_carrier lens_sleeve plug_strip radar_m radar_shield pir_m speaker_m light_m power_m pi_stack_m mute_m mute_nut jack_m servo_pan felt pad_felt mic_seals mesh drain_mesh probe_m probe_lead_m joint_board_m ksd_screws bench_board_light bench_board_power bench_pi bench_radar bench_pir bench_yoke bench_turn"
SRC=$(sha256sum pipe.scad | cut -d' ' -f1); BSRC=$(cat ball/eye-draft.scad ball/eye3-draft.scad ball/eye4-draft.scad ball/eye5-draft.scad ball/eye6-draft.scad | sha256sum | cut -d' ' -f1)
# run <the file to write, without .stl> <the source> <its stamp> <openscad's settings...>
run(){ o=$1; f=$2; h=$3; shift 3; s=$(date +%s); timeout 900 "$OS" --export-format binstl -o $o.stl "$@" $f > $o.log 2>&1; r=$?; [ $r = 0 ] && echo "$h" > $o.src; echo "$o $r $(( $(date +%s)-s ))s $(grep -ciE 'error|warning' $o.log)"; }
export -f run; export OS
pipe(){ echo "$1 pipe.scad $SRC -D part=\\\"$2\\\" -D fine=${FINE:-64} $3"; }
ball(){ echo "$1 ball/eye6-draft.scad $BSRC -D pad=7.4 $2"; }
go(){ tr '\n' '\0' | xargs -0 -P "${JOBS:-1}" -I{} bash -c 'run {}'; }
if [ "$1" = "no-insert" ]; then mkdir -p no-insert
  { for n in shell_front shell_back light_tray power_tray pi_bracket hood collar_back; do pipe no-insert/$n-no-insert $n "-D INSERTS=false"; done
    ball no-insert/ball_front-no-insert "-D part=\\\"p6\\\" -D item=0 -D inserts=false"; ball no-insert/ball_back-no-insert "-D part=\\\"p6\\\" -D item=1 -D inserts=false"
    ball no-insert/ball_motor_cradle-no-insert "-D part=\\\"p6\\\" -D item=6 -D inserts=false"; ball no-insert/ball_camera_carrier-no-insert "-D part=\\\"cam_carrier\\\" -D inserts=false"; } | go
  "$OS" -o no-insert/fasteners-no-insert.echo -D 'part="fasteners"' -D INSERTS=false pipe.scad > /dev/null 2>&1 && echo "$SRC" > no-insert/fasteners-no-insert.src; exit; fi
if [ "$1" = "ball" ]; then { for n in cam_carrier cam_cover air_holder; do ball b7/$n "-D part=\\\"$n\\\""; done
    for i in 0 1 2 3 4 5 6 7 8 9 12 13 16 17 18; do ball b7/$i "-D part=\\\"p6\\\" -D item=$i"; done; } | go; exit; fi
[ "$1" = "all" ] && set -- $ALL
for n in "$@"; do pipe cut/$n $n; done | go
"$OS" -o cut/fasteners.echo -D 'part="fasteners"' pipe.scad > /dev/null 2>&1 && echo "$SRC" > cut/fasteners.src
