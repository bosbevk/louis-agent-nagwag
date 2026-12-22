// Three things used on the holder that aren't printed: the paper flag for the first turn, the horn turned by hand with no
// pointer on it, and a thread pulling the pointer sideways. Checks only, run by export.sh. It reads motor-bench-holder.scad
// and changes nothing in it. Each check exports what two things share: nothing means they are clear. All sizes in mm.
include <motor-bench-holder.scad>
part="none";
FLAG_W=3; FLAG_R=40;                        // the flag's strip, and its reach: the outer end of the scale's lines
FLAG_Z=SV_TOP+SHAFT_H-FLAG_W;               // it sits at the shaft's outer end, so its back edge stands 1 off the motor's raised round part
FINGER=5;                                   // how far a fingertip beside the end of the horn's arm reaches behind the arm's front face
THREAD_R=35; THREAD_Z=(ZF+GAP+PTOP)/2;      // where the thread is tied: from the shaft, and half way up the blade
ROD_X=W/2+50+22;                            // the rod: 50 of board outside the holder, and 22 past the board's end
module bench() { holder(); servo(false); ear_screws(); with_clip(); slab(); }
module turned(r0,r1,z0,z1) rotate_extrude($fn=90) translate([r0,z0]) square([r1-r0,z1-z0]);
if(part=="chk_flag") intersection(){ bench(); turned(0,FLAG_R,FLAG_Z,FLAG_Z+FLAG_W); }                 // turned all the way round, a twist in the strip stays inside this
if(part=="chk_horn_by_hand") intersection(){ bench(); union(){ turned(0,3.7,HB,HORN_TOP); turned(0,HORN_R,HORN_TOP-HORN_T,HORN_TOP); turned(11.6,HORN_R+15,HORN_TOP-FINGER,HORN_TOP+20); } }        // the horn alone, with a fingertip at each arm's end, outside the motor's raised part
if(part=="chk_thread") intersection(){ bench(); for(a=[-5:5:20]) hull(){ translate([THREAD_R*sin(a),THREAD_R*cos(a),THREAD_Z]) sphere(d=1,$fn=12); translate([ROD_X,THREAD_R,THREAD_Z]) sphere(d=1,$fn=12); } }
function above(y,z)=C0+y*C+z*S;             // a point's height over the table or the board
function back(y,z)=B0+y*S-z*C;              // and how far it is behind the plate's front lower edge
echo(flag_over_motor=FLAG_Z-SV_TOP, flag_over_plate=FLAG_Z-ZF, flag_tip_over_table=above(-FLAG_R,FLAG_Z), thread_height=above(THREAD_R,THREAD_Z), thread_back=back(THREAD_R,THREAD_Z), thread_over_plate=THREAD_Z-ZF);
