#!/bin/bash
# Exports the motor probe clip to cut/, with its .src stamp (the SHA-256 of the source it came from), then runs the
# source's own checks and draws the pictures and the sheet at its real size. Development tooling only.
# A check exports what two things share. OpenSCAD refuses an empty export, so "clear" is that refusal by its own words.
# OpenSCAD can also print ERROR, drop a shape and still end well, so any ERROR or WARNING line is a failure, never a pass.
# The checks run for the picked probe, for one 35 long, and for a bare one.
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")" || exit 1
F=motor-probe-clip.scad; SRC=$(sha256sum $F | cut -d' ' -f1); BAD=0; N=0; T=$(mktemp -d); mkdir -p cut pictures drawings
echo "source $SRC"
share(){ "$OS" -o "$T/x.stl" -D "$1" -D "$2" ${3:+-D "$3"} "$G" > "$T/x.log" 2>&1; r=$?
  if grep -qE "ERROR|WARNING" "$T/x.log"; then echo error; elif grep -q "Current top level object is empty" "$T/x.log"; then echo clear; elif [ $r = 0 ]; then echo shares; else echo "error $r"; fi; }
want(){ G=$F; got=$(share "part=\"$2\"" "$3" "$4"); N=$((N+1)); [ "$got" = "$1" ] && ok=ok || { ok=FAIL; BAD=1; }; echo "$ok  $3 $2 ${4:-}: $got"; }
bad(){ if [ $1 != 0 ] || grep -qE "ERROR|WARNING" "$T/o.log"; then echo "FAIL  $2"; BAD=1; return 0; fi; return 1; }
O=cut/motor_probe_clip
"$OS" --export-format binstl -o $O.stl -D 'part="print"' $F > "$T/o.log" 2>&1; bad $? export || echo "$SRC" > $O.src
grep -E "ECHO|WARNING|ERROR|Simple|Volumes" "$T/o.log"
for p in PROBE_L=30 PROBE_L=35 'probe="bare"'; do
  for c in chk_motor chk_flat chk_wires chk_horn chk_ears chk_ties chk_lead_tie chk_probe chk_lead chk_hang; do want clear $c "$p"; done
  want clear chk_ties "$p" TOFF=-0.2; want clear chk_ties "$p" TOFF=0.2          # each tie pushed to the inner and the outer edge of its slot
  for s in 1 3 6 12 20; do want clear chk_path "$p" SHIFT=$s; done
  want shares chk_bad "$p"; want shares chk_touch "$p"; want shares chk_lip_stop "$p"; want shares chk_hang "$p" HANG=1
done
# known-bad: draft 0.1, whose ties ran through the probe, must be caught by the same question
G=history/motor-probe-clip-draft-0.1.scad; got=$(share 'part="none"; intersection(){ ties(); union(){ sensor(); pad(); lead(); } }' 'probe="steel"'); N=$((N+1))
[ "$got" = shares ] && echo "ok  draft 0.1's ties against its probe: $got" || { echo "FAIL  draft 0.1's ties against its probe: $got"; BAD=1; }
want shares chk_ties TS=[1.2,5.0]                                               # and draft 0.1's slots in this source, by this source's own check
r(){ "$OS" --imgsize=$2 $3 --preview --colorscheme=Tomorrow -D "part=\"$1\"" -o pictures/$4.png $F > "$T/o.log" 2>&1; bad $? "picture $4"; }
r view 1500,1100 "--camera=-3,4,12,62,0,155,140" clip-on-the-motor
r view 1500,1100 "--camera=-6,4,9,150,0,215,120" clip-from-the-base
r explode 1700,1100 "--camera=-3,20,12,58,0,125,195" clip-pulled-apart
r print 1500,1000 "--camera=-2,9,5,50,0,25,120" clip-as-printed
# the sheet at its real size: the SVG's millimetres are real, and the picture shows the same sheet
"$OS" -o drawings/clip-real-size.svg drawing.scad > "$T/o.log" 2>&1; bad $? sheet
"$OS" --imgsize=2400,1300 "--camera=69,60,0,0,0,0,290" --projection=o --preview --colorscheme=Tomorrow -o pictures/clip-real-size.png drawing.scad > "$T/o.log" 2>&1; bad $? "the sheet's picture"
rm -r "$T"; echo "$N checks"; [ $BAD = 0 ] && echo "all ok" || { echo "something failed"; exit 1; }
