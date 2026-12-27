#!/bin/bash
# Proves that the checker finds bad files: tools/checker/planted/try.sh [the checker's dll, the one in ../bin if left out]
# It makes a throwaway device folder in which every piece is a plain box standing 100 from the next, so nothing is wrong there and a run takes a second. The first
# case reads that folder as it is and must come out clean. Each case after it puts one bad thing in, and the checker must end other than 0 and say what is wrong.
# The solids beside this file are the bad ones. No real print file is read, and nothing is written outside the throwaway folder.
HERE=$(cd "$(dirname "$0")" && pwd); EYE=$(cd "$HERE/../../.." && pwd); DLL=$(cygpath -m "${1:-$HERE/../bin/check.dll}"); [ -f "$DLL" ] || { echo "no checker at $DLL: run build.sh"; exit 1; }
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT; BAD=0; N=0; H(){ cat "$@" | sha256sum | cut -d' ' -f1; }
# box <file> <x>: a 10 by 10 by 10 box from x on, as a text STL, across and up from -5 to 5, so it is the same box when the ball's frame is turned into the pipe's
box(){ awk -v x="$2" 'function t(a,b,c){ print "facet normal 0 0 0\nouter loop"; v(a); v(b); v(c); print "endloop\nendfacet" } function v(i){ print "vertex", x+(i%2)*10, (int(i/2)%2)*10-5, int(i/4)*10-5 }
  BEGIN{ print "solid box"; t(0,2,1);t(1,2,3);t(4,5,6);t(5,7,6);t(0,1,4);t(1,5,4);t(2,6,3);t(3,6,7);t(0,4,2);t(2,4,6);t(1,3,5);t(3,7,5); print "endsolid box" }' > "$1"; }
# piece <its name in a folder> <x>: the stand-in's file and its drawing alone
piece(){ box "$E/$1.stl" "$2"; cp "$E/$1.stl" "$E/alone/${1//\//__}.stl"; }
world(){ rm -rf "${W:?}/eye"; E=$W/eye; mkdir -p "$E"/{cut,b7,no-insert,ball,tools,alone,planted}; echo "// a stand-in" > "$E/pipe.scad"; echo "// a stand-in for the small prints" > "$E/planted/plant.scad"
  for s in eye eye3 eye4 eye5 eye6; do echo "// $s, a stand-in" > "$E/ball/$s-draft.scad"; done; P=$(H "$E/pipe.scad"); B=$(H "$E"/ball/{eye,eye3,eye4,eye5,eye6}-draft.scad); S=$(H "$E/planted/plant.scad"); x=1000
  for f in "$EYE"/cut/*.stl "$EYE"/b7/*.stl "$EYE"/no-insert/*.stl; do n=${f#"$EYE"/}; n=${n%.stl}; x=$((x+100)); s=pipe.scad; h=$P; case $n in b7/*|no-insert/ball_*) s=ball/eye6-draft.scad; h=$B;; esac
    piece "$n" $x; echo "$h" > "$E/$n.src"; echo "$h  it();" > "$E/alone/${n//\//__}.src"; echo "$n.stl | $s | | it();" >> "$E/tools/print-files.txt"; eval "X_${n//[^a-z0-9]/_}=$x"; done
  for f in cut/fasteners no-insert/fasteners-no-insert; do : > "$E/$f.echo"; echo "$P" > "$E/$f.src"; done; }
# plant <a solid beside this file> <the solid that is its drawing>: one more print file in the throwaway folder
plant(){ cp "$HERE/$1.stl" "$E/planted/$1.stl"; if [ -f "$HERE/$1.src" ]; then cp "$HERE/$1.src" "$E/planted/$1.src"; else echo "$S" > "$E/planted/$1.src"; fi
  cp "$HERE/$2.stl" "$E/alone/planted__$1.stl"; echo "$S  it();" > "$E/alone/planted__$1.src"; echo "planted/$1.stl | planted/plant.scad | | it();" >> "$E/tools/print-files.txt"; }
# want <clean|bad> <what the run must say> <what the case is> <jobs...>
want(){ local w=$1 say=$2 what=$3 out r; shift 3; N=$((N+1)); D=$(cygpath -m "$E"); out=$(dotnet "$DLL" "$D/cut" "$D/b7" "${@/#files:*/files:$D/alone}" 2>&1); r=$?
  if { [ $w = clean ] && [ $r != 0 ]; } || { [ $w = bad ] && [ $r = 0 ]; } || ! grep -qE -- "$say" <<< "$out"; then BAD=$((BAD+1)); echo "MISSED  $what: ended $r, $(tr -d '\r' <<< "$out" | grep -E '^==|^STOPPED|^Unhandled' | tail -1 | cut -c1-150)"
  else echo "ok      $what: ended $r, $(tr -d '\r' <<< "$out" | grep -E -- "$say" | head -1 | sed 's/^ *//' | cut -c1-190)"; fi; }

world; want clean "== No fault counted by solids, files" "nothing wrong" solids files:alone
world; plant plate-hole-right plate-hole-left; want bad "NOT ITS PIECE" "a hole moved by 20" files:alone
world; plant block-small-hole block-no-hole; want bad "NOT ITS PIECE" "a hole of 0.3 that isn't drawn" files:alone
world; plant two-boxes-corner two-boxes-corner; want bad "2 BODIES" "two boxes that meet at a corner" files:alone
world; plant two-boxes-hair two-boxes-hair; want bad "2 BODIES" "two boxes 0.0004 apart" files:alone
world; cp "$HERE/two-boxes-corner.stl" "$E/cut/hood.stl"; want bad "cut/hood.stl.*2 separate solids" "a piece in two bits, in the solids job" solids
world; plant cut-off plate-hole-left; want bad "FAULT.*planted/cut-off.stl" "a print file cut off" files:alone
world; cp "$HERE/cut-off.stl" "$E/cut/radar_m.stl"; want bad "STOPPED.*cut/radar_m.stl" "a neighbour's file cut off" gap:radar_m:radar_holder
world; plant old-stamp old-stamp; want bad "STALE.*planted/old-stamp.stl" "an old stamp on a small print" files:alone
world; plant old-stamp old-stamp; want bad "^== .*CLEARS NOTHING FOR PRINTING" "an old stamp let through by stale-ok" files:alone stale-ok
world; echo "0000  it();" > "$E/alone/cut__hood.src"; want bad "FAULT.*OLD DRAWING" "a drawing from an older source" files:alone
world; echo "$P  other();" > "$E/alone/cut__hood.src"; want bad "FAULT.*OLD DRAWING" "a drawing of another call" files:alone
world; want bad "STOPPED.*no-inserts" "a mistyped version" no-inserts files:alone
world; want bad "STOPPED.*files" "files with no folder" files
world; want bad "STOPPED.*b7/none" "a name that fits no print file" files:alone only:b7/none
world; piece b7/0 $((X_cut_pin_r+3)); want bad "FAULT.*b7/0.stl.*cut/pin_r.stl" "the ball into a pin" files:alone
world; piece b7/0 $((X_cut_shell_front+3)); want bad "FAULT.*b7/0.stl.*cut/shell_front.stl" "the ball into the pipe" files:alone
world; piece cut/vent_low_mesh $((X_cut_shell_front+3)); want bad "FAULT.*cut/vent_low_mesh.stl" "a mesh cover into the shell" files:alone
world; piece cut/gland $((X_cut_collar_back+3)); want clean "gland ~ collar_back: soft, squeezed|collar_back ~ gland: soft, squeezed" "a soft part squeezed, which is said and is no fault" files:alone
echo "$N cases, $BAD missed, on the checker $(sha256sum "$DLL" | cut -c1-16)"; [ $BAD = 0 ]
