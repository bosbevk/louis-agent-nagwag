#!/bin/bash
# Draws each print file's piece again, alone, for the checker's "files" job: tools/alone.sh <a folder outside the repository> [a word in the lines to draw].
# It calls the piece's module by itself and never asks for a part's name, so whatever else answers to that name can't come along. One export at a time,
# and only with 1.5 GB of memory free, or MINFREE, in MB. What it writes is thrown away after the check: the list of what to draw is print-files.txt, beside this file.
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")/.." || exit 1
[ -d "$1" ] || { echo "give a folder that exists, outside the repository"; exit 1; }
D=$(cygpath -m "$(cd "$1" && pwd)"); HERE=$(cygpath -m "$PWD"); case "$D/" in "$HERE"/*) echo "not in the device's folder: these drawings are thrown away"; exit 1;; esac
free(){ powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1024)" | tr -d '\r'; }
trim(){ sed -E 's/^ +| +$//g' <<< "$1"; }
BAD=0; k=0
while IFS='|' read -r file source settings call; do
  case "$file" in \#*|"") continue;; +*) k=$((k+1)); O=$BASE+$k;; *) k=0; BASE=$(trim "$file"); BASE=${BASE%.stl}; BASE=${BASE//\//__}; O=$BASE;; esac
  [ -n "$2" ] && [[ "$BASE" != *"$2"* ]] && continue
  source=$(trim "$source"); d=(-D 'part="none"'); for s in $settings; do d+=(-D "$s"); done
  # the folder keeps, beside each drawing, the hash of the sources it was drawn from, so an old folder is never taken for a new one
  case "$source" in ball/*) H=$(cat ball/eye-draft.scad ball/eye3-draft.scad ball/eye4-draft.scad ball/eye5-draft.scad ball/eye6-draft.scad | sha256sum);; *) H=$(sha256sum "$source");; esac; H="${H%% *} $settings $call"
  [ -f "$D/$O.stl" ] && [ "$(cat "$D/$O.src" 2>/dev/null)" = "$H" ] && continue
  rm -f "$D/$O.stl" "$D/$O.src"; printf 'include <%s>\n%s\n' "$HERE/$source" "$call" > "$D/$O.scad"
  while [ "$(free)" -lt "${MINFREE:-1536}" ]; do sleep 20; done; t=$(date +%s)
  "$OS" --export-format binstl -o "$D/$O.stl" "${d[@]}" "$D/$O.scad" > "$D/$O.log" 2>&1 < /dev/null; r=$?
  if [ $r != 0 ] || grep -qE "ERROR|WARNING" "$D/$O.log"; then echo "FAIL  $O: $(grep -E "ERROR|WARNING" "$D/$O.log" | head -1)"; BAD=1; rm -f "$D/$O.stl"; else echo "$H" > "$D/$O.src"; echo "$O $(( $(date +%s)-t ))s"; fi
done < tools/print-files.txt
[ $BAD = 0 ] && echo "every drawing is there" || { echo "something failed"; exit 1; }
