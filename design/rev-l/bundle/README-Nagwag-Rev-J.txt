NAGWAG REV J — DESIGN BUNDLE
============================

Open nagwag-camera-design.html in a modern browser. Keep the SVG files in the same folder so the download links work.

WHAT CHANGED IN REV J
---------------------
- Single 20 W spotlight concept retained; the old triple-emitter spotlight array is not part of this revision.
- The inter-farm section now includes mutual peer health polling, a live heartbeat animation, camera-node-loss simulation, whole-farm-gateway-loss simulation, immediate tamper-event simulation, restore and reset controls.
- A separate inter-farm heartbeat topology SVG is included.
- Farm-to-farm events are signed, authenticated, expiring metadata by design. Camera footage and raw microphone audio are not broadcast by default.

PROPOSED HEALTH RULES (NOT IMPLEMENTED FIRMWARE)
------------------------------------------------
- Each farm gateway monitors its own registered Nagwag nodes locally.
- A camera node that stops responding is reported by its own farm gateway after the configured local watchdog threshold. A protected tamper input can raise an immediate event if backup power and communications remain available.
- Trusted farm gateways exchange signed peer health challenges/replies every 15 seconds in the current proposal.
- Three consecutive missed peer heartbeats (about 45 seconds) mark a site gateway as unreachable and distribute an alert to trusted peers and nominated contacts.
- Unreachable does not prove an attack. It can also mean mains failure, WAN failure, gateway failure or other equipment failure.
- Each site keeps local monitoring and local alarm/spotlight policy. A peer watch request cannot remotely force another farm's siren, light, camera or microphone.
- A battery-backed gateway and an independent secondary communications path are needed if the whole site may lose mains power or its primary WAN.

CONTENTS
--------
nagwag-camera-design.html                  Main interactive Rev J design page
nagwag-system-single-20w-3d.svg             Complete installation SVG concept
nagwag-main-disc-single-20w-3d.svg          Main disc SVG concept
nagwag-single-20w-spotlight-3d.svg          Independent 20 W spotlight SVG concept
nagwag-network-topology.svg                Within-property camera network SVG
nagwag-inter-farm-heartbeat-topology.svg    Farm-to-farm mutual health topology SVG
nagwag-rev-j-single-20w-concept.scad        OpenSCAD concept geometry in millimetres

The models and simulations are concept material, not manufacturing-ready CAD, tested firmware, or a live connected network. Validate dimensions, thermal behaviour, environmental protection, power systems, communications and local safety requirements before building or deployment.
