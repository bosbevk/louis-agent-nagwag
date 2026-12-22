// The PIR against draft 0.10's parts and draft 0.11's, as overlaps: export one with -D "t=\"<name>\"" to an STL and read its volume.
// "Current top level object is empty", with no ERROR above it, means no overlap. A check of a model: it proves nothing about a printed part.
// It reads the source in use for the module, the holder and the ring, and the two drafts' own exports for the shell and draft 0.10.
use <../../pipe.scad>
t=""; O="../draft-0.10/cut/"; N="cut/"; $fn=48;
module o(n) import(str(O,n,".stl"),convexity=10); module n(n) import(str(N,n,".stl"),convexity=10);
module at(xs,y) for(x=xs) translate([x,y,100]) rotate([90,0,0]) children();                         // along a screw, its head's seat at y, its tip toward the window
module m2(y) at([-14,14],y) cylinder(d=2,h=6); module m25(y) at([-20.2,20.2],y) cylinder(d=2.5,h=6);
module bench(up=1) multmatrix([[-up,0,0,0],[0,0,up,-100*up],[0,1,0,53.4],[0,0,0,1]]) children();     // from the shell's place to the bench stand's: up=1 the pins up, up=-1 the pots up
module unbench() multmatrix([[-1,0,0,0],[0,0,1,-53.4],[0,1,0,100],[0,0,0,1]]) children();
module near() translate([-26,-60,85.1]) cube([52,21,29.8]);                                          // the shell round the PIR
// draft 0.10
if(t=="old_holder_module") intersection(){ o("pir_holder"); pir_m(); }                               // the board's back parts in the frame
if(t=="old_ring_module") intersection(){ o("shell_front"); pir_m(); }                                // the lens's base in the silicone ring
if(t=="old_holder_m2") intersection(){ o("pir_holder"); m2(-41.4); }                                 // M2 x 6 from behind the board
if(t=="old_holder_m2_behind") intersection(){ o("pir_holder"); m2(-38.4); }                          // or from behind the holder: solid plastic, no pilot
// draft 0.11
if(t=="new_holder_module") intersection(){ pir_holder(); pir_m(); }                                  // a face touching, 0 thick: the two pads
if(t=="new_shell_module") intersection(){ n("shell_front"); pir_m(); }
if(t=="new_holder_ring") intersection(){ pir_holder(); pir_boss(); }
if(t=="new_ring_module_1.55") intersection(){ pir_boss(); translate([0,-1.55,0]) pir_m(); }          // the module 1.55 nearer still clears the ring
if(t=="new_ring_module_1.65") intersection(){ pir_boss(); translate([0,-1.65,0]) pir_m(); }          // and 1.65 nearer doesn't
if(t=="new_holder_m2") intersection(){ pir_holder(); m2(-41.4); }                                    // the thread each M2 cuts
if(t=="new_shell_m2") intersection(){ n("shell_front"); m2(-41.4); }
if(t=="new_shell_m25") intersection(){ n("shell_front"); m25(-43); }                                 // the thread each M2.5 cuts
if(t=="new_module_heads") intersection(){ pir_m(); union(){ at([-14,14],58.6) cylinder(d=3.8,h=99.99); at([-20.2,20.2],57) cylinder(d=4.5,h=100); } }   // each head and its driver, straight back
if(t=="new_pots_from_below") intersection(){ union(){ n("shell_front"); pir_holder(); } translate([-8.5,-41.4,40]) cube([14.6,8.1,47.5]); }
if(t=="new_pins_down_plate") intersection(){ pan_plate(); translate([0,0,100]) rotate([0,180,0]) translate([0,0,-100]) pir_m(); }   // why the pins go up
if(t=="shell_taken_off") difference(){ o("shell_front"); n("shell_front"); }
if(t=="shell_put_on") difference(){ n("shell_front"); o("shell_front"); }
// the bench stand
if(t=="bench_holder") intersection(){ bench_pir(); bench() pir_holder(); }                           // a face touching: the two posts
if(t=="bench_module_pins_up") intersection(){ bench_pir(); bench() pir_m(); }
if(t=="bench_module_pots_up") intersection(){ bench_pir(); bench(-1) pir_m(); }
if(t=="bench_m25") intersection(){ bench_pir(); bench() m25(-43); }
if(t=="bench_drivers") intersection(){ bench_pir(); for(s=[-1,1]){ translate([s*20.2,0,10.4]) cylinder(d=4.5,h=100); translate([s*14,0,12]) cylinder(d=3.8,h=100); } }
if(t=="shell_not_bench") difference(){ intersection(){ n("shell_front"); near(); } unbench() n("bench_pir"); }
if(t=="bench_not_shell") difference(){ intersection(){ unbench() n("bench_pir"); near(); } n("shell_front"); }
