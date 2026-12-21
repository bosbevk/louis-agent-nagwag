# Assemble the Eye

> **How-to.** How to put the Eye's casing together on the bench, in order, for someone who has the printed parts and
> the acrylic. **Elsewhere:** the casing's geometry and fit checks are in
> [the casing doc](../ir-ring-kit-and-assembly.md#the-casing-version-01) and its
> [camera checks](../ir-ring-kit-and-assembly.md#camera-checks); the parts and joint table are in
> [the mechanical parts list](../parts.md); the wiring and the electrical review are in
> [the wiring doc](../electronics/wiring-and-electrical-review.md).

> **Note, 2026-12-21.** The Eye's infrared light is dropped, and so is the separate spotlight. White LEDs built into
> the Eye take their place, and they aren't designed yet. Don't buy or fit any infrared part, and don't expect an
> infrared light in this casing. The camera is now the standard Camera Module 3, 76 degree. The rest of this guide
> stays as it was until the new housing is approved.

![Assemble the Eye at a glance: the face and its optics, the light's carriers, camera and sensors, the harness, the lid and the body](diagrams/assemble-the-eye-overview.svg)

![The face's back: the two clamp bars over the four star pockets, the camera between them, the PIR upright below, the radar at the right and the bay above](../pictures/face-back.png)

The order below is the one the bench follows; the [exploded picture](../pictures/exploded.png) shows the stack front
to back. The optics are bonded first, on the bare face, so the glue fumes air out with no electronics inside (the
eighth review caught the old order, which glued after the boards were in).

![The seven steps in order, from bonding the optics to closing the body](diagrams/assemble-the-eye-steps.svg)

1. Dry-fit the **rim**, disc, lens ring and window before bonding. Mark the lens ring position
   against the camera axis. Check the daylight view as described in the [camera checks](../ir-ring-kit-and-assembly.md#camera-checks).
   Remove the camera, electronics, dummy and all acrylic before gluing the printed joints. Align
   the rim flush around the face with masking tape. Bond the rim and the back of the 3 mm lens
   ring to the flat face with separate continuous beads of CA, keeping glue outside the bores.
   Let both joints cure fully per the adhesive instructions and air until fumes have cleared.
   Keep acetone away from acrylic. Bed the 22 mm clear window on a thin continuous bead of
   clear neutral-cure silicone at the outer edge of its rebate. Keep the central 18 mm clear.
   Let the silicone cure before refitting the loose acrylic disc or electronics. See the joint
   table in [the mechanical parts list](../parts.md).
2. Don't fit the four wired carriers of the 940 nm desk demo, described in [the casing doc](../ir-ring-kit-and-assembly.md#the-940-nm-desk-demo): the infrared light is dropped. Nothing of
   [the infrared illuminator](../electronics/ir-driver/README.md) goes in at this step either. The pockets and clamp
   bars below belong to the held 850 nm ring, and you use them only for an unpowered fit check of its stars. The four **LED stars** drop into their pockets from behind, lens first. Hold the bar
   over its two pockets and turn each star so its two 2 mm holes sit under the bar's two feet: the feet sit on short
   diagonal arms, so the bare strip through the holes runs at 45 degrees ACROSS the bar, never along
   it (the strip is tangential, perpendicular to the line from the face's centre; the first write-up
   said vertical, which was wrong). That keeps the feet on bare board, clear of the solder pads. Then
   the two **clamp bars** screw on (three M3 x 8 each: a shared middle boss and two end tabs), one bar
   covering both pockets of its side, its four feet pressing the boards down.
3. The **camera** screws onto its four bosses (M2 x 6), lens into the bore.
4. The **PIR** pushes its dome through from behind and takes two M2 x 6 screws, its board standing
   upright (long side vertical, v0.4.3), so its corners stay clear of the clamp bars. The **radar**'s
   opening is a through hole with no floor of its own and the disc is its window; the disc has been
   lying in the recess since step 1, so the board goes in from the rear, face
   down on the disc's back, held by a small dab of the neutral-cure silicone on each long side wall
   (or a strip of foam wedged behind it). The **thermal plug** pushes into the bay until flush and is held by a
   small dab of the neutral-cure silicone (the Silirub on [the parts list](../parts.md)) on one long edge, which seals
   the joint and cuts free cleanly with a blade when the thermal module takes this spot next month.
   Friction alone is not its retention: the bay is cut 0.45 loose a side on purpose, so the plug goes
   in and out without a fight.
5. Dry-route the held stars’ 200 mm leads and the 200 mm camera ribbon
   through the drum. Reserve space for the PIR and radar jumpers and the speaker lead.
   Leave those three accessories disconnected; the reason is in [the electrical review](../electronics/wiring-and-electrical-review.md#electrical-review-before-integration).
   The infrared illuminator's harness to the Pi isn't routed: that light is dropped.
6. Dry-fit only. Omit the LDD, which belongs to the held ring. Keep all power wiring disconnected, as [the electrical review](../electronics/wiring-and-electrical-review.md#electrical-review-before-integration) explains.
   The **Pi with the ReSpeaker pHAT on its header** mounts on the **lid**: Pi on its standoffs (M2.5 x 8). For the held
   star build, the buck and the LDD driver went there too, under zip ties through the lid's slots, with the two
   terminal blocks stuck beside the cable entry. No infrared protoboard is placed. The **speaker** rests over the bottom vent slots; its
   printed cradle comes once it is measured.
7. The **face screws to the body** with four M3 x 16 through the disc's loose holes into the front of
   four bosses, so the same four screws hold the disc down; the **lid closes the back** with four
   M3 x 12 into the other four, its lip inside the wall. For the unpowered 850 nm fit check, check the future lead clearance at the bottom rear teardrop.
Screws, all self-tapping for plastic: 4x M2x6 (camera), 2x M2x6 (PIR), 6x M3x8 (clamp bars, three a
bar), 4x M2.5x8 (Pi), 4x M3x16 (face and disc, black button heads), 4x M3x12 (lid). The priced list
with shops and links is in [the mechanical parts list](../parts.md).

---
[Docs index](../../../docs/README.md) · Related: [Eye guides](README.md), [Connect the bench camera](connect-the-bench-camera.md)
