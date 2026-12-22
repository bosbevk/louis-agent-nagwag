#!/bin/bash
# Exports the motor bench holder, its pointer and its small sample to cut/, each with its .src stamp (the SHA-256 of the
# source it came from), then runs the source's own checks and draws the pictures and the sheets. Development tooling only.
# A check exports what two things share. OpenSCAD refuses an empty export, so "clear" is that refusal by its own words.
# OpenSCAD can also print ERROR, drop a shape and still end well, so any ERROR or WARNING line fails the export or check.
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")" || exit 1
F=motor-bench-holder.scad; SRC=$(sha256sum $F | cut -d' ' -f1); BAD=0; T=$(mktemp -d); mkdir -p cut pictures drawings
echo "source $SRC"; echo "clip read from $(sha256sum ../motor-probe-clip/motor-probe-clip.scad | cut -d' ' -f1)"
share(){ p=$1; shift; d=(); for x in "$@"; do d+=(-D "$x"); done; "$OS" -o "$T/x.stl" -D "part=\"$p\"" "${d[@]}" $F > "$T/x.log" 2>&1; r=$?
  if grep -qE "ERROR|WARNING" "$T/x.log"; then echo error; elif grep -q "Current top level object is empty" "$T/x.log"; then echo clear; elif [ $r = 0 ]; then echo shares; else echo "error $r"; fi; }
N=0; want(){ w=$1; shift; N=$((N+1)); got=$(share "$@"); [ "$got" = "$w" ] && ok=ok || { ok=FAIL; BAD=1; }; echo "$ok  $*: $got"; }
bad(){ if [ $1 != 0 ] || grep -qE "ERROR|WARNING" "$T/o.log"; then echo "FAIL  $2"; BAD=1; return 0; fi; return 1; }
# A print file is replaced only when its shape changed: OpenSCAD writes the same shape's facets in another order each time.
# facets FILE LIST writes one line for each facet, its three corners bit for bit and the lowest first, sorted. It fails on
# a file that is missing, empty, holds no facet or isn't as long as its own count says, so such a file is never "the same".
facets(){ n=$(od -An -tu4 -j80 -N4 "$1" 2>/dev/null | tr -d ' '); case $n in ""|0|*[!0-9]*) return 1;; esac
  [ "$(stat -c %s "$1")" = $((84+50*n)) ] || return 1
  tail -c +85 "$1" | od -An -v -tx1 -w50 | awk '{ for(k=0;k<3;k++){ c[k]=""; for(i=0;i<3;i++){ v=$(13+12*k+4*i) $(14+12*k+4*i) $(15+12*k+4*i) $(16+12*k+4*i); c[k]=c[k] (v=="00000080"?"00000000":v) } }
    s=0; for(k=1;k<3;k++) if((c[k] "")<(c[s] "")) s=k; print c[s], c[(s+1)%3], c[(s+2)%3] }' | LC_ALL=C sort > "$2"
  [ "$(wc -l < "$2")" -eq "$n" ]; }
same(){ facets "$1" "$T/a.txt" && facets "$2" "$T/b.txt" && cmp -s "$T/a.txt" "$T/b.txt"; }
for p in holder pointer sample; do O=cut/motor_bench_$p; "$OS" --export-format binstl -o "$T/$p.stl" -D "part=\"$p\"" $F > "$T/o.log" 2>&1
  if bad $? "export $p"; then continue; elif ! facets "$T/$p.stl" "$T/a.txt"; then echo "FAIL  $p: the new file can't be read, so the old one stays"; BAD=1; continue
  elif same "$T/$p.stl" $O.stl; then k="the same shape, so the file stays as it was"; else cp "$T/$p.stl" $O.stl; k="a new shape, so the file is replaced"; fi; echo "$SRC" > $O.src
  echo "$p: $k. $(grep -E "Simple|Volumes" "$T/o.log" | tr -s ' ' | tr '\n' ' ')"; done
grep ECHO "$T/o.log"
# the comparison itself: the same facets in another order are the same shape, and a moved corner or a file that can't be read never is
shape(){ w=$1; N=$((N+1)); same "$3" "$4" && got=same || got=other; [ $got = $w ] && ok=ok || { ok=FAIL; BAD=1; }; echo "$ok  comparing $2: $got"; }
P="$T/pointer.stl"; h=$(( ($(stat -c %s "$P")-84)/100 )); { head -c 84 "$P"; tail -c +$((85+50*h)) "$P"; tail -c +85 "$P" | head -c $((50*h)); } > "$T/order.stl"
cp "$P" "$T/moved.stl"; printf '\0\0\310\102' | dd of="$T/moved.stl" bs=1 seek=96 conv=notrunc 2>/dev/null
head -c -50 "$P" > "$T/short.stl"; : > "$T/empty.stl"; head -c 84 /dev/zero > "$T/none.stl"
shape same "facets in another order" "$P" "$T/order.stl"; shape other "a moved corner" "$P" "$T/moved.stl"; shape other "a file cut short, with itself" "$T/short.stl" "$T/short.stl"
shape other "an empty file, with itself" "$T/empty.stl" "$T/empty.stl"; shape other "a file with no facet, with itself" "$T/none.stl" "$T/none.stl"; shape other "a missing file, with itself" "$T/gone.stl" "$T/gone.stl"
for c in chk_motor chk_clip chk_driver chk_sweep chk_inside chk_horn chk_table chk_clamp chk_hang chk_hang_pointer; do want clear $c; done
for s in 3 10 25; do want clear chk_clip_path SHIFT=$s; want clear chk_motor_path SHIFT=$s; done
want clear chk_sweep DROP=2 HORN_T=2 HORN_TOP=34; want clear chk_pair
# the paper flag, the horn turned by hand and the thread, in a file of their own
X=flag-and-thread.scad; for c in chk_flag chk_horn_by_hand chk_thread; do F=$X want clear $c; done
# the horn's sizes at the ends the page allows, taken together: the pointer is drawn again for each, as the page asks. Its thickness
# is named here, so that a thicker real arm set in the source does not meet the low horn of these cases
for h in "HORN_T=2 HORN_TOP=32 HORN_W=3 HORN_R=11" "HORN_T=2 HORN_TOP=32 HORN_W=6.5 HORN_R=15" "HORN_T=2 HORN_TOP=36 HORN_W=3 HORN_R=15" "HORN_T=2 HORN_TOP=36 HORN_W=6.5 HORN_R=11"; do
  for c in chk_sweep chk_inside chk_horn chk_hang_pointer; do want clear $c $h; done; done
# known-bad cases, which must be caught
want shares chk_seat; want shares chk_horn_seat; want shares chk_sweep DROP=4; want shares chk_hang HANG=1; want shares chk_hang_pointer HANG=1; want shares chk_clip_path SHIFT=-4; want shares chk_clamp CLAMP_B=50
want shares chk_sweep DROP=2 EAR_SCREW=10; want shares chk_head_behind HORN_T=2 HORN_TOP=34; want shares chk_driver DRV=[5,45,10]; want shares chk_sweep HORN_TOP=32 HORN_T=2.8; want shares chk_horn ARM=17.5; want shares chk_pair TIE_Z=[5.25,19.5]
F=$X want shares chk_flag FLAG_Z=28.4; F=$X want shares chk_thread THREAD_Z=26; F=$X want shares chk_horn_by_hand FINGER=9 HORN_TOP=34
r(){ "$OS" --imgsize=$2 $3 --preview --colorscheme=Tomorrow -D "part=\"$1\"" -o pictures/$4.png $F > "$T/o.log" 2>&1; bad $? "picture $4"; }
r view 1500,1200 "--camera=0,28,46,68,0,-20,330" holder-from-the-front
r back 1500,1200 "--camera=0,35,40,55,0,150,350" holder-from-behind
r holder 1500,1200 "--camera=0,0,25,58,0,30,380" holder-as-printed
r pointer 1200,800 "--camera=0,-12,4,48,0,60,130" pointer-as-printed
# the sheets: the SVG's millimetres are real, and its marks are filled black so a printed scale reads from a distance
for s in views faces; do "$OS" -o drawings/$s-real-size.svg -D "sheet=\"$s\"" drawing.scad > "$T/o.log" 2>&1; bad $? "sheet $s"; sed -i 's/fill="lightgray" stroke="black" stroke-width="[0-9.]*"/fill="black" stroke="none"/' drawings/$s-real-size.svg; done
"$OS" --imgsize=2600,1350 "--camera=140,63,0,0,0,0,385" --projection=o --preview --colorscheme=Tomorrow -D 'sheet="views"' -o pictures/holder-real-size.png drawing.scad > "$T/o.log" 2>&1; bad $? "sheet picture"
"$OS" --imgsize=2400,950 "--camera=118,45,0,0,0,0,295" --projection=o --preview --colorscheme=Tomorrow -D 'sheet="faces"' -o pictures/paper-scales.png drawing.scad > "$T/o.log" 2>&1; bad $? "scales picture"
rm -r "$T"; echo "$N checks"; [ $BAD = 0 ] && echo "all ok" || { echo "something failed"; exit 1; }
