#!/bin/bash
# Exports the camera's stand and its stop to cut/, each with its .src stamp (the SHA-256 of the source it came from),
# then runs the source's own checks and draws the pictures. Development tooling only.
# A check exports what two things share. OpenSCAD refuses an empty export, so "clear" is that refusal by its own words.
# OpenSCAD can also print ERROR, drop a shape and still end well, so any ERROR or WARNING line is a failure, never a pass.
# One render at a time, and each waits until 1.5 GB of memory is free: the heaviest check, the whole ball, took 0.9. The pictures wait for 4 GB.
# OpenSCAD can write the same triangles in another order, so a new hash isn't always a new shape.
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")" || exit 1
F=camera-stand.scad; SRC=$(sha256sum $F | cut -d' ' -f1); BAD=0; N=0; T=$(mktemp -d)
echo "source $SRC"; for q in ../no-insert/ball_front-no-insert.stl ../no-insert/ball_back-no-insert.stl ../b7/2.stl ../ball/eye3-draft.scad; do echo "read against $(sha256sum $q | cut -c1-12) ${q#../}"; done
wait4(){ while [ "$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1024)" | tr -d '\r')" -lt "$1" ]; do sleep 20; done; }
share(){ wait4 1536; "$OS" -o "$T/x.stl" "$@" $F > "$T/x.log" 2>&1; r=$?
  if grep -qE "ERROR|WARNING" "$T/x.log"; then echo error; elif grep -q "Current top level object is empty" "$T/x.log"; then echo clear; elif [ $r = 0 ]; then echo shares; else echo "error $r"; fi; }
want(){ w=$1; p=$2; shift 2; got=$(share -D "part=\"$p\"" "$@"); N=$((N+1)); [ "$got" = "$w" ] && ok=ok || { ok=FAIL; BAD=1; }; echo "$ok  $p $*: $got"; }
bad(){ if [ $1 != 0 ] || grep -qE "ERROR|WARNING" "$T/o.log"; then echo "FAIL  $2"; BAD=1; return 0; fi; return 1; }
for q in stand stop; do O=cut/camera_$q; rm -f "$O.src"; wait4 1536
  "$OS" --export-format binstl -o $O.stl -D "part=\"$q\"" $F > "$T/o.log" 2>&1; bad $? "export $q" || echo "$SRC" > $O.src
  grep -E "WARNING|ERROR|Simple|Volumes" "$T/o.log"; done
echo "-- the half in its place, either way up, and what must stay open"
for t in 0 180; do want clear chk_half -D TURN=$t; want clear chk_sees -D TURN=$t; want clear chk_window -D TURN=$t; want clear chk_ribbon -D TURN=$t; done
want clear chk_drain; want clear chk_stop
echo "-- it goes in and out straight up"
for y in 1 4 12 30; do want clear chk_half -D "MOVE=[0,$y,0]"; done
echo "-- the whole ball, with the stop out"
want clear chk_ball
echo "-- it can't move: each of these must meet the stand"
want shares chk_half -D "MOVE=[0,-1,0]"; want shares chk_half -D "MOVE=[1,0,0]"; want shares chk_outer -D "MOVE=[1,0,0]"; want shares chk_outer -D "MOVE=[-1,0,0]"; want shares chk_half -D "MOVE=[0,0,1]"; want shares chk_half -D "MOVE=[0,0,-1]"
for t in 0 180; do for a in 2 -2; do want shares chk_half -D TURN=$t -D NOD=$a; want shares chk_half -D TURN=$t -D ROLL=$a; done; done
echo "-- known bad: without the stop it nods freely, and with it the whole ball doesn't fit"
want clear chk_nostop -D NOD=10; want shares bad_ball
r(){ wait4 4096; "$OS" --imgsize=$2 $3 --preview --colorscheme=Tomorrow -D "part=\"$1\"" -o pictures/$4.png $F > "$T/o.log" 2>&1; bad $? "picture $4"; }
r view 1500,1300 "--camera=0,18,55,66,0,150,430" camera-on-its-stand
r view 1500,1300 "--camera=0,0,55,72,0,-28,430" camera-on-its-stand-front
r print 1500,1300 "--camera=0,-35,5,42,0,20,560" the-two-pieces
rm -r "$T"; echo "$N checks"; [ $BAD = 0 ] && echo "all ok" || { echo "something failed"; exit 1; }
