<!-- AI: Track waterfront realism work and the checks for each phase. -->
# Saint Aveline waterfront realism

Keep the waterfront consistent with a working fishing port exposed to decades of salt, rain and repairs. Reuse existing materials, keep colors muted and preserve the contrast between public spaces and working yards.

The baseline includes Coastal Wear materials, the two Xa piers' timber finish and the existing shoreline LODs. The phases below build on that work.

## Phase 1 — Construction details and geometry

- [x] Give all 26 SlipwayRow buildings individual boards or battens, varied depths, repairs, eave supports and bent sheet edges. Bevel exposed board edges and add hardware where appropriate.
- [x] Reinforce the six HarborYards market stalls and the repair bay with braces, framing and counter or roof details.
- [x] Detail the dockside pub's entrance, veranda posts, railings and outdoor tables.
- [x] Keep additions in the nearest trim meshes. Give the pub joinery its own close-range LOD. Reuse material slots and retain existing collision surfaces, UVs and distant shells.
- [ ] Walk the waterfront in both directions in Play Mode. Inspect the joints in low-angle light, test doorway and counter clearance and watch for visible popping or flicker.
- [ ] Profile the pier-to-circle route on the same hardware and graphics settings as the baseline. Compare CPU and GPU frame times, batches, triangles and shadow casters at street level and across the harbor.

## Phase 2 — Ground blending

- [x] Blend all 26 SlipwayRow foundations, six market stalls, the repair bay and the pub into the ground. Add worn approaches, moss, sand drifts and runoff under eaves. Continue the wear through both yards and the 30 finger pier and slipway approaches.
- [x] Reuse the yard's shingle, grass, variation texture and dune grass. Keep weeds and stones out of path and hardstand footprints. Add no colliders or shadow casters.
- [x] Split the work into 11 LOD groups under `HarborYards/Waterfront margins`. The nearest level adds 19,450 triangles across the whole waterfront. The ground alone uses 13,370 triangles, fades from 54 to 94 metres and culls at distance.
- [ ] Check thresholds and paths in wet and dry conditions. Keep footpaths and vehicle routes usable.
- [ ] Approach from both piers and the road. Check for flicker, floating stones and sudden LOD changes, then compare frame times and batches on the Phase 1 route.

The meshes and coverage map are baked for the current waterfront layout. When moving a building independently of HarborYards, realign its ground marks and verge details. The linear coverage map stores gravel, moss, runoff and sand in the red, green, blue and alpha channels respectively. Runoff marks are static until Phase 7.

## Phase 3 — Environmental storytelling

- [x] Dress the 26 shopfronts, six market stalls, repair bay and pub veranda. Add nets and floats, repair tools, spare timber, stock crates, bottles and posted notices. Leave tackle on the working racks, creels and selected picnic tables.
- [x] Reuse project meshes for hammers, bottles and crates and the existing Coastal Wear materials. Combine small pieces within each cluster, cull them at close range and disable additional shadow casting. Preserve existing colliders and child order.
- [ ] Walk both rows, enter the shops, check interaction prompts and drive through the yards. Check the placement of loose goods at eye level.

## Phase 4 — Waterline details

- [x] Add tide bands, barnacles and weed at the ten finger piers and both Xa piers. Hang tire fenders, tie up the 15 moored dories and dress the capstans and submerged runners on all 20 slipways.
- [x] Blend animated foam on the moving water at 310 post locations. Fade it from 35 to 80 metres. Rebuild the world-space contact map in `PilingFoam.png` if pilings move. The Xa details are grouped in HarborYards and follow the current scene layout.
- [x] Keep growth out of distant LODs. Phases 3 and 4 together use 109 local LOD groups. The new combined meshes total 78,816 triangles before culling, excluding reused prop meshes. No new colliders or per-frame scripts.
- [x] Check the 30 deck sections, 40 ramp sections and 26 existing hull masks against a sampled wave range. With the current water material, a high crest could reach about Y = -3.62. Flat outer decks sit at -3.60, but the lowest approach reaches -3.81.
- [ ] Watch finger piers 5 and 8 through several wave cycles. Check for wash over the approaches, water inside dories, foam on dry surfaces and floating or intersecting ropes. Check both Xa piers from below and profile the waterfront from shore and offshore.

## Phase 5 — Lighting and atmosphere

- [ ] Tune contact shadows, ambient occlusion, reflection probes, haze and the contrast between daylight and warm interiors.
- [ ] Review dawn, midday, dusk and night. Compare GPU cost and shadow atlas usage before increasing light counts.

## Phase 6 — Environmental movement

- [ ] Give nearby signs, nets, flags and vegetation subtle wind response. Coordinate moored boat movement with the water and ropes.
- [ ] Stop distant animation updates and verify that hull masks and attached details follow their parent objects.

## Phase 7 — Dynamic weather

- [ ] Drive surface wetness, puddles, runoff and reflections from the existing weather system. Keep sheltered areas drier and let exposed surfaces dry gradually.
- [ ] Test dry-to-rain transitions, save/load and LOD changes. Repeat the original profiling route before expanding to other districts.
