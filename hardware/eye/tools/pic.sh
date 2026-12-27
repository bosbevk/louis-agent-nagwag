#!/bin/bash
# the plain pictures, from the STLs in cut/ and the ball in b7/, written to pictures/pipe-<name>.png (renders only: none proves a fit)
OS="/c/Program Files/OpenSCAD/openscad.com"; cd "$(dirname "$0")/.."
r(){ "$OS" --imgsize=$2 $3 --colorscheme=Tomorrow -D "pic=\"$1\"" -o pictures/pipe-$4.png pictures.scad > pictures/pipe-$4.log 2>&1; echo "$4 $?"; }
r cut 2300,1800 "--camera=560,-880,380,0,0,110 --preview" cutaway
r explode 1600,2000 "--camera=1050,-1580,470,0,-80,60 --preview" exploded
r gears 1400,1400 "--camera=0,0,600,0,0,110 --projection=o --viewall --preview" gears
r plate 2000,2200 "--camera=330,-420,1900,330,-420,0 --projection=o --viewall --preview" parts-plate
r bench 2400,1500 "--camera=980,-1330,820,390,-150,30 --preview" bench-holders
r pir 1800,1100 "--camera=43,-18,93,62,0,214,275 --preview" pir-holder
r back 1300,1900 "--camera=-150,900,330,0,0,125 --projection=o --viewall --preview" back
r covers 1900,800 "--camera=95,-230,190,95,0,0 --preview" covers
