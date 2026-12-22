// Works out where two of the ball's exported pieces run into each other, for the version without brass inserts. One pair at a time, run in this folder:
//   openscad -o out.stl -D "a=\"no-insert/ball_back-no-insert.stl\"" -D "b=\"../../b7/12.stl\"" ball-overlaps.scad
// An empty result, or one of no volume where two faces touch, means no overlap. OpenSCAD can't read b7/4.stl as a closed solid (the camera, its carrier and
// its cover together), so for that piece read the checker's run, runs/checks-0.12-no-insert.txt.
a=""; b="";
intersection(){ import(a,convexity=10); import(b,convexity=10); }
