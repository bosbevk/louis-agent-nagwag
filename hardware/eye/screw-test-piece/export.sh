#!/bin/bash
# Exports the screw test piece and its strip to cut/, each with its .src stamp (the SHA-256 of the source it came from),
# then runs the source's own checks and draws the pictures. Development tooling only.
# A check exports what two things share. OpenSCAD refuses an empty export, so "clear" is that refusal by its own words.
# OpenSCAD can also print ERROR, drop a shape and still end well, so any ERROR or WARNING line is a failure, never a pass.
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")" || exit 1
F=screw-test-piece.scad; SRC=$(sha256sum $F | cut -d' ' -f1); BAD=0; N=0; T=$(mktemp -d); mkdir -p cut pictures
echo "source $SRC"
share(){ "$OS" -o "$T/x.stl" -D WORDS=false "$@" $F > "$T/x.log" 2>&1; r=$?
  if grep -qE "ERROR|WARNING" "$T/x.log"; then echo error; elif grep -q "Current top level object is empty" "$T/x.log"; then echo clear; elif [ $r = 0 ]; then echo shares; else echo "error $r"; fi; }
want(){ w=$1; p=$2; shift 2; got=$(share -D "part=\"$p\"" "$@"); N=$((N+1)); [ "$got" = "$w" ] && ok=ok || { ok=FAIL; BAD=1; }; echo "$ok  $p $*: $got"; }
bad(){ if [ $1 != 0 ] || grep -qE "ERROR|WARNING" "$T/o.log"; then echo "FAIL  $2"; BAD=1; return 0; fi; return 1; }
for q in piece strip; do O=cut/screw_test_$q
  "$OS" --export-format binstl -o $O.stl -D "part=\"$q\"" $F > "$T/o.log" 2>&1; bad $? "export $q" || echo "$SRC" > $O.src
  grep -E "ECHO|WARNING|ERROR|Simple|Volumes" "$T/o.log"; done
for r in A B C D E; do for i in 0 1 2; do want clear chk_tip -D "R=\"$r\"" -D I=$i
  one=no; for t in 0 180; do [ $one = no ] && [ "$(share -D 'part="chk_strip"' -D "R=\"$r\"" -D I=$i -D TURN=$t)" = clear ] && [ "$(share -D 'part="chk_head"' -D "R=\"$r\"" -D I=$i -D TURN=$t)" = clear ] && one=yes; done
  N=$((N+1)); [ $one = yes ] && echo "ok  strip, head and driver at $r $i" || { echo "FAIL  strip, head and driver at $r $i"; BAD=1; }; done; done
want clear chk_screws; want shares bad_tip; want shares bad_screws
r(){ "$OS" --imgsize=1500,1100 $2 --viewall --autocenter --preview --colorscheme=Tomorrow -D "part=\"$1\"" -o pictures/$3.png $F > "$T/o.log" 2>&1; bad $? "picture $3"; }
r view "--camera=0,0,0,42,0,20,150" piece-as-printed
r under "--camera=0,0,0,35,0,0,150" piece-from-below
r use "--camera=0,0,0,55,0,25,150" piece-with-screws
rm -r "$T"; echo "$N checks"; [ $BAD = 0 ] && echo "all ok" || { echo "something failed"; exit 1; }
