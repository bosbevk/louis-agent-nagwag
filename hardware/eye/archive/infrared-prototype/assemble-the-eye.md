# Assemble the Eye

> **How-to, retired.** How the first, infrared casing was put together on the bench, in order, for someone who had the
> printed parts and the acrylic. **Elsewhere:** the casing's geometry and fit checks are in
> [the casing doc](ir-ring-kit-and-assembly.md#the-casing-version-01) and its
> [camera checks](ir-ring-kit-and-assembly.md#camera-checks); the parts and joint table are in
> [the first casing's parts list](parts.md); the wiring and the electrical review are in
> [the wiring doc](../../electronics/wiring-and-electrical-review.md).

> **Retired.** This guide is for the first casing, the flat disc drawn for a ring of infrared LED stars, and it is kept
> as a record with the rest of [the infrared prototype](README.md). The Eye is now
> [the pipe with a ball](../../housing.md), and no assembly guide for it exists yet; the housing doc holds its fits,
> holders and screws.

> **Note.** The Eye has no infrared light. Fit no infrared part. One ordinary white light is planned in the moving ball, and
> a strong light on top of the body comes last; neither is built or designed yet. The camera is the standard Camera Module 3,
> 76 degree.

![Assemble the Eye at a glance: the face and its optics, camera and sensors, the harness, the lid and the body](diagrams/assemble-the-eye-overview.svg)

![The face's back as printed, with the star pockets and clamp bars of the earlier ring left empty: the camera, the PIR upright below, the radar at the right and the bay above](pictures/face-back.png)

The order below is the one the bench follows; the [exploded picture](pictures/exploded.png) shows the stack front
to back. The optics are bonded first, on the bare face, so the glue fumes air out with no electronics inside (the
eighth review caught the old order, which glued after the boards were in).

![The seven steps in order, from bonding the optics to closing the body](diagrams/assemble-the-eye-steps.svg)

1. Dry-fit the **rim**, disc, lens ring and window before bonding. Mark the lens ring position
   against the camera axis. Check the daylight view as described in the [camera checks](ir-ring-kit-and-assembly.md#camera-checks).
   Remove the camera, electronics, dummy and all acrylic before gluing the printed joints. Align
   the rim flush around the face with masking tape. Bond the rim and the back of the 3 mm lens
   ring to the flat face with separate continuous beads of CA, keeping glue outside the bores.
   Let both joints cure fully per the adhesive instructions and air until fumes have cleared.
   Keep acetone away from acrylic. Bed the 22 mm clear window on a thin continuous bead of
   clear neutral-cure silicone at the outer edge of its rebate. Keep the central 18 mm clear.
   Let the silicone cure before refitting the loose acrylic disc or electronics. See the joint
   table in [the mechanical parts list](parts.md).
2. Leave the four star pockets empty and the clamp bars off. They belong to an infrared ring the Eye no longer
   carries, so nothing goes in them. Nothing of
   [the infrared illuminator](../../electronics/ir-driver/README.md) goes in at this step either.
3. The **camera** screws onto its four bosses (M2 x 6), lens into the bore.
4. The **PIR** pushes its dome through from behind and takes two M2 x 6 screws, its board standing
   upright (long side vertical, v0.4.3). The **radar**'s
   opening is a through hole with no floor of its own and the disc is its window; the disc has been
   lying in the recess since step 1, so the board goes in from the rear, face
   down on the disc's back, held by a small dab of the neutral-cure silicone on each long side wall
   (or a strip of foam wedged behind it). The **thermal plug** pushes into the bay until flush and is held by a
   small dab of the neutral-cure silicone (the Silirub on [the parts list](parts.md)) on one long edge, which seals
   the joint and cuts free cleanly with a blade when the thermal module takes this spot.
   Friction alone is not its retention: the bay is cut 0.45 loose a side on purpose, so the plug goes
   in and out without a fight.
5. Dry-route the 200 mm camera ribbon through the drum. Reserve space for the PIR and radar jumpers and the
   speaker lead. Leave those three accessories disconnected; the reason is in
   [the electrical review](../../electronics/wiring-and-electrical-review.md#electrical-review-before-integration).
6. Dry-fit only, with all power wiring disconnected, as [the electrical review](../../electronics/wiring-and-electrical-review.md#electrical-review-before-integration) explains.
   The **Pi with the ReSpeaker pHAT on its header** mounts on the **lid**: Pi on its standoffs (M2.5 x 8). The
   **speaker** rests over the bottom vent slots; its printed cradle comes once it is measured.
7. The **face screws to the body** with four M3 x 16 through the disc's loose holes into the front of
   four bosses, so the same four screws hold the disc down; the **lid closes the back** with four
   M3 x 12 into the other four, its lip inside the wall.

Screws, all self-tapping for plastic: 4x M2x6 (camera), 2x M2x6 (PIR), 4x M2.5x8 (Pi), 4x M3x16 (face and disc, black
button heads), 4x M3x12 (lid). The priced list with shops and links is in [the mechanical parts list](parts.md).

---
[Docs index](../../../../docs/README.md) · Related: [The infrared prototype, kept as a record](README.md), [the housing](../../housing.md), [the guides](../../guides/README.md)
