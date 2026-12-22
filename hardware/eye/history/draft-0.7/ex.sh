#!/bin/bash
# exports each named piece to stl/<name>.stl, at most 6 at a time
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")"
run(){ s=$(date +%s); timeout 900 "$OS" --export-format binstl -o stl/$1.stl -D "part=\"$1\"" -D fine=${FINE:-64} pipe.scad > stl/$1.log 2>&1; echo "$1 $? $(( $(date +%s)-s ))s $(grep -ciE 'error|warning' stl/$1.log)"; }
export -f run; export OS FINE
printf "%s\n" "$@" | xargs -P 6 -I{} bash -c 'run {}'
