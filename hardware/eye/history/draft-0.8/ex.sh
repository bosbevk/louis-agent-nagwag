#!/bin/bash
# exports each named piece to stl/<name>.stl, at most 6 at a time; "all" exports every piece the checker reads
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")"
ALL="shell_front shell_back cap cap_plug seam_plug pan_plate radar_holder pir_holder speaker_holder light_tray power_tray pi_bracket mute_holder gland hood pin_r pin_l cap_r cap_l hub_gear pinion collar_front collar_back joint_carrier lens_sleeve plug_strip radar_m radar_shield pir_m speaker_m light_m power_m pi_stack_m mute_m mute_nut jack_m servo_pan felt pad_felt mic_seals mesh joint_board_m ksd_screws bench_board_light bench_board_power bench_pi bench_radar bench_pir bench_yoke bench_turn"
[ "$1" = "all" ] && set -- $ALL
run(){ s=$(date +%s); timeout 900 "$OS" --export-format binstl -o stl/$1.stl -D "part=\"$1\"" -D fine=${FINE:-64} pipe.scad > stl/$1.log 2>&1; echo "$1 $? $(( $(date +%s)-s ))s $(grep -ciE 'error|warning' stl/$1.log)"; }
export -f run; export OS FINE
printf "%s\n" "$@" | xargs -P 6 -I{} bash -c 'run {}'
"$OS" -o stl/fasteners.echo -D 'part="fasteners"' pipe.scad > /dev/null 2>&1
