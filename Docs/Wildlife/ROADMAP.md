<!-- AI: Track the wildlife test range and per-group sensory controls, footstep noise, shared detectability, species perception, suspicion and alertness, sight and concealment, wildlife mortality, directional reactions, individual hits, wildlife threats, alarms, routine continuity, species routines, flock dispersal, individual needs, schedules and pending gameplay checks. -->
# Wildlife simulation roadmap

## Phase overview

| Done | Phase # | Description |
| :---: | --- | --- |
| ☑ | 1 | ECS spawning, animated flight and visual pooling |
| ☑ | 2 | Species profiles and independent populations |
| ☑ | 3 | Independent destinations, banking, acceleration and gliding |
| ☑ | 4 | Flocking, spatial hashing and obstacle avoidance |
| ☑ | 4.1 | Species movement modes and a separate obstacle avoidance toggle |
| ☑ | 4.2 | Population-dependent spatial audio and species-specific calls |
| ☑ | 4.3 | Select flight behaviors with ECS components and queries |
| ☑ | 5 | Takeoff, landing, perching, hopping, feeding, preening, resting and sleeping |
| ☑ | 5.1 | Extract animal identity, population management and shared species settings |
| ☑ | 5.2 | Share spatial queries, group steering, visual pools and spatial calls |
| ☑ | 5.3 | Separate activity selection, movement and presentation |
| ☑ | 5.4 | Introduce reusable activity requests and lifecycle management |
| ☑ | 5.5 | Migrate birds to Wildlife and preserve scene, profile and prefab references |
| ☑ | 6 | Shared habitat authoring, reservations, destination selection and flight between sites |
| ☑ | 6.1 | Shared ground locomotion and navigation between habitats |
| ☑ | 6.1.1 | Shared group authoring, membership, habitat search and social steering |
| ☑ | 6.1.2 | Migrate Pier 2 flocks and the four downtown goats to shared group management |
| ☑ | 6.1.3 | Shared activity commands and runtime status for flocks and herds |
| ☑ | 6.1.4 | Shared ground profiles, terrain classification and Editor bake tools |
| ☑ | 6.1.5 | Shared 1 km bake zones and continuous navigation per profile (superseded by 6.1.6) |
| ☑ | 6.1.6 | Independent zone assets and bounded ground crossings |
| ☑ | 6.2 | Map quadruped skeletons and use procedural IK for foot placement on uneven terrain |
| ☑ | 6.2.1 | Blend between standing, kneeling and lying down across quadruped species |
| ☑ | 6.2.2 | Fold the legs for rest and sleep, lower the head for sleep and stand up on waking |
| ☑ | 6.3 | Walking, trotting and running gaits with smooth transitions |
| ☑ | 6.3.1 | Share ground activity states for idle, feeding, resting and sleeping |
| ☑ | 6.3.2 | Separate stationary and traveling states from activity decisions |
| ☑ | 6.3.3 | Separate gait and posture blending from Unity clip playback |
| ☑ | 6.4 | Procedural grazing steps and loose herding within reserved feeding patches |
| ☑ | 6.5 | Eight fishing village goats, independent habitat selection, shade, sleeping ground and freshwater access |
| ☑ | 7 | Daily routines for wildlife |
| ☑ | 7.1 | Shared species schedules and integration with the island clock |
| ☑ | 7.2 | Population decisions, needs and individual activity timing |
| ☑ | 7.3 | Daytime dispersal and evening regrouping |
| ☑ | 7.4 | Sparrow and crow routines at Saint Aveline habitats |
| ☑ | 7.5 | Schedule continuity, wildlife checkpoints, Inspector diagnostics and full-day tests |
| ☑ | 8 | Interrupt activities for nearby threats, escape and resume the current plan |
| ☑ | 8.0.1 | Configure detection, escape and recovery per species |
| ☑ | 8.0.2 | Relay local group alarms, play spatial calls and alert nearby enemy patrols |
| ☑ | 8.0.3 | Shared detectability, traversal signatures and species vision and hearing |
| ☑ | 8.0.4 | Species viewing angles, batched sight checks and concealment |
| ☑ | 8.0.5 | Individual awareness, alert pauses and gradual recovery |
| ☑ | 8.0.6 | Surface-dependent footstep pulses, landing and ladder contacts, and eight test lanes |
| ☑ | 8.1 | Detect player pistol hits on individual birds in flight, on a perch or on the ground |
| ☑ | 8.1.0.1 | Standalone daylight test range with the game player, camera controls, crosshair and equipped pistol |
| ☑ | 8.1.0.2 | Dedicated ECS SubScene with nearby sparrows, crows, four labeled habitats and visible boundaries |
| ☑ | 8.1.0.3 | Home range controls, flock size and activity, fear toggle, live damage, hitbox and detection overlays, flock reset |
| ☑ | 8.1.0.4 | Test goats, four labeled habitats, herd controls and a local Medium Quadruped NavMesh |
| ☑ | 8.1.0.5 | Independent Hearing, Sight and Group Alarms controls in the WildlifeTesting Home panel |
| ☑ | 8.1.1 | Track individual goat hits with animated body regions, herd totals and per-member damage |
| ☑ | 8.2 | Bird health, lethal hits, gravity, landing, pooled cleanup and surviving flock counts |
| ☑ | 8.2.1 | Shared mortality, goat collapse, herd survivor counts and cleanup |
| ☑ | 8.2.2 | Directional impacts, wing folding, goat collapse and terrain contact |
| ☐ | 9 | **Next** — Weather, food availability and population ecology |
| ☐ | 10 | Simulation LODs, scheduled updates for distant birds and rendering optimization |
| ☐ | 11 | Large-scale performance testing and tuning |

## Validation status

Checkboxes mark implementation. Unity validation is tracked separately. Wildlife, Birds, GameCore, the clock Inspector and Edit Mode tests compiled. Standalone checks passed for population changes, 14,400 flight updates, 525 visits, nine landing-site cases, audio behavior, habitat selection and 40 outbound and return flight legs. Unity Play Mode validation remains open.

## Phase 5.5 — Unity Play Mode test plan

- [ ] **Baking and references.** Open Game and the Birds SubScene. Confirm all three Pier 2 spawners retain their profiles and prefabs. Enter Play Mode without missing references, ECS or Burst errors.
- [ ] **Population isolation.** Change sparrows from 500 to 10 to zero, then restore them. Disable and re-enable the spawner. Confirm all 20 crows continue uninterrupted and no duplicate visuals appear.
- [ ] **Movement.** Test Flocking and Independent with obstacle avoidance on and off near a solid cube. Verify coordinated turns only in Flocking and obstacle responses only with avoidance enabled.
- [ ] **Activities.** Check landing contact, hopping, feeding, preening, rest and silent sleep. Confirm takeoff and rejoining without snapping. Queue a second activity during a visit and verify it waits.
- [ ] **Audio and performance.** Run 500 sparrows and 20 crows at Pier 2. Check spatial calls and source reuse. Compare frame time, GC allocations and active voices against Phase 5 using the same camera, seeds and machine.

## Phase 6 — Unity Play Mode test plan

- [ ] **Home roosts.** Verify the three profiles, four habitat markers and smooth crow travel to East Roost.
- [ ] **Activity filters.** Set crows to Feed. Verify landing at Feeding Ground and no feeding outside its radius.
- [ ] **Capacity and species.** Reduce East Roost to 299 places. Verify the 300 sparrows switch to South Roost. Exclude Sparrow there and verify continued flight.
- [ ] **Site changes.** Select Automatic and shorten the timers. Verify active visits finish before departure and birds resume local flight after arrival.
- [ ] **Local flight.** Turn off Use Habitats on one spawner. Check the original radius, visits and calls while other flocks still travel.

## Phase 6.1 — Unity Play Mode test plan

Use the [two-site setup](README.md#set-up-a-two-site-test). Keep the test instance separate from the planned beach population.

- [ ] **Travel and arrival.** Verify the animal walks between Feed and Rest, turns smoothly and stays for the configured time after arrival.
- [ ] **Detour.** Put a carving obstacle across the direct route. Check the cyan path and the model’s clearance.
- [ ] **Unreachable site.** Disconnect the closest site. Check that a reachable alternative wins. Remove all routes and restore one to verify recovery.
- [ ] **Shared capacity.** Use two animals and one slot. Disable the occupant and check that the waiting animal can enter. Check species and activity restrictions.
- [ ] **Cleanup and coexistence.** Disable and re-enable an animal in transit. Verify one entity, no stale reservation and uninterrupted bird visits.

## Phases 6.1.1 and 6.1.2 — Unity Play Mode test plan

- [ ] **Herd commands.** Change Downtown Goats from Feed to Rest and back. Confirm the goats leave old reservations and select reachable sites.
- [ ] **Individual control.** Override one goat to Feed. Set its herd to Rest, then clear the override. Check that the goat rejoins the group activity.
- [ ] **Population lifecycle.** Change Count from 4 to 6, 2, 0 and 4. Toggle the herd. Check active animals, entities, free places and duplicate models.
- [ ] **Shared steering.** Compare two nearby groups. Change local cohesion and separation. Verify group isolation, safe ground paths and unchanged species defaults.
- [ ] **Bird regression.** Test Flocking and Independent flight. Check visits, takeoff, obstacle avoidance and group travel with the goats active.

## Phase 6.1.3 — Activity controls

Use the same controls on **Bird Spawner Authoring** and **Herd Authoring**. Keep habitat activities separate. They describe what animals can do at that location.

| Inspector field | Purpose | Downtown goat example |
| --- | --- | --- |
| Allowed Activities | Select all actions this group may perform. Limit the choices to actions the species supports. | Feed, Rest |
| Activity | Select Automatic or issue one permitted command. | Rest |
| Current Activity | Show read-only Play Mode progress, destination and member counts. | 3 resting, 1 traveling to Rest Area |

### Implementation

- [x] Keep saved bird commands and ground permissions. Start Downtown Goats on Feed with Feed, Rest and Sleep allowed.
- [x] Apply the shared `ActivityDecision` rules to individual overrides, group commands and Automatic choices. Scheduled commands use the same permissions.
- [x] Change commands on live entities. Release obsolete reservations and let birds finish safe landing or hop transitions before takeoff.
- [x] Display progress, destinations, waiting reasons, counts and individual overrides. See [Inspector instructions](README.md#activity-commands-and-live-status).

Both assemblies compiled with and without Editor defines. Standalone checks passed for 512 bird permission and command combinations, takeoff decisions and ground overrides. Live Unity checks remain open.

### Play Mode checks

1. Set the downtown herd to Rest while Feed and Rest are allowed. Confirm all four leave their feeding patches and the counts update as they arrive.
2. Override one goat to Feed. Confirm the other three follow Rest. Clear the override and verify the goat rejoins the herd activity.
3. Select Automatic with only Feed allowed. Confirm no member selects Rest. Disable all allowed activities and verify visits stop.
4. Make all compatible sites full or unreachable. Confirm the Inspector shows waiting and the animals retry when a site becomes available.
5. Change a feeding flock to Flight Only, then back to Feed. Verify safe takeoff, stable population and correct reservation counts.

## Phase 6.1.4 — Shared navigation

- [x] Configure Humanoid, Small Quadruped, Medium Quadruped and Large Quadruped. Reuse the goat agent ID for Medium Quadruped.
- [x] Replace the downtown-only surface configuration with shared island volumes. Remove runtime surface generation.
- [x] Share ground profiles and apply species costs and exclusions to walking agents. Filter herd spawn points by allowed areas.
- [x] Classify terrain, trees, roads and shallow water. Support authored volume overrides.
- [x] Add all-profile and selected-profile Editor bakes with cross-zone checks and preserve navigation diagnostics.
- [x] Save four regional bakes and verify four downtown routes per profile. Disable the previous Humanoid zones in Game.
- [x] Replace the full-island bake workflow with Phase 6.1.5 zone updates.
- [ ] Verify manual Building Interior and Dirt Road volumes. Neither area appeared in the first four regional bakes.
- [ ] Confirm goat travel, NPC follow and ladder traversal in Play Mode. Check startup, memory and bake time.

See [shared navigation instructions](README.md#phase-614--shared-navigation) and the [NPC traversal and transportation roadmap](../TRAVERSAL_ROADMAP.md).

## Phase 6.1.5 — Incremental navigation

- [x] Group surfaces and shared zone markers under the empty **AI Navigation** object.
- [x] Retain the original four downtown footprints. Extend the selection grid to 36 zones for all four agent types.
- [x] Update whole tiles on the same profile surface, with overlapping border coverage. Retain tiles outside the update.
- [x] Support forced or changed-only selection, progress, elapsed time, estimated time remaining and cancellation.
- [x] Repair the profile asset references and bake the four downtown zones for Small Quadruped.
- [x] Verify eight downtown crossings per profile in Unity before and after updating only the southwest Small Quadruped zone. All 32 checks passed on both runs.
- [x] Verify that an unchanged zone skips rebuilding. Compare the saved binary tiles after a forced single-zone update. All 872 tiles outside the updated region remained identical.

## Phase 6.1.6 — Independent navigation assets

- [x] Keep the 36 zones under **AI Navigation** and assign one saved asset per agent type per zone.
- [x] Reuse existing tiles and reconnect neighboring surfaces when they load or change.
- [x] Limit each shared edge to 64 bidirectional crossings per profile.
- [x] Save each successful bake separately and validate downtown paths before replacing data.
- [x] Verify all 32 downtown paths before and after a southwest Small Quadruped bake. Only the selected file changed. The repeat skipped unchanged inputs.
- [x] Select bake cells by gameplay Zone and agent profile. Add **Update NavMesh Zone Names**. Unity found nine names across 11 triggers.
- [x] Add **Select Visible Tiles** to Island Navigation. Select cells in the last active Scene view and preserve checked agent profiles.
- [ ] Verify **Select Visible Tiles** in Unity with perspective and orthographic views, including partially visible cells.
- [x] Fix false stalls for all ground animals when Unity reports an unknown distance. Use 5 cm of horizontal movement to reset the five-second timer. Simulated moving and stationary cases passed.
- [ ] In Play Mode, send **Downtown Goats** from Feed to Sleep at **Pier 2 - Rest Area2** and back. Verify continuous travel across the boundary without repeated **Path blocked** warnings. Check an NPC crossing separately.
- [ ] Verify coverage beyond downtown as new routes are added. Bake missing cells for their profiles.
- [ ] Evaluate loading only nearby zones if memory use requires it.

See [zone selection and bake instructions](../AI_NAVMESH.md).

## Beach goats

### Phase 6.2 — Hoof placement on uneven ground

The [shared goat prefab](../../Assets/_Game/Environment/Wildlife/Goats/GrazingGoat.prefab) uses the existing animation clips for step timing and the NavMesh agent for travel. Quadruped Foot Placement applies inverse kinematics (IK) after animation using the same two-bone solver as the player. See [hoof settings](README.md#phase-62--procedural-hoof-placement).

- [x] Map all four six-joint legs, hoof targets and bend directions. Keep the bone mapping reusable for [other quadrupeds](ANIMAL_RIGS.md).
- [x] Sample the ground under each hoof. Align planted hooves to the slope and let each hoof lift during its swing.
- [x] Adjust body height within leg reach. Blend back to the animated pose when a hoof has no ground contact.
- [x] Sample idle, walk and feed in a Unity preview scene on flat ground, ±12° slopes, an 8 cm step and a turn on a slope. Verify root stability and recovery after removing the ground. Mean walking contact error stayed below 3 mm per case. The largest sample was 34 mm.
- [ ] In Play Mode, test the downtown herd standing, walking and turning on level ground, slopes and small steps. Check for sliding, clipping, sudden leg bends and changes to the agent's route.

### Phase 6.2.1 — Quadruped posture transitions

- [x] Reuse the leg mapping and ground checks from Phase 6.2. Define standing, kneeling and lying poses for the goat first.
- [x] Blend body height and leg rotations as the animal lowers itself or stands. Blend from standing hoof anchors to folded leg targets and back.
- [x] Check the goat mesh in a Unity preview scene on level ground and ±12° slopes through kneeling, resting, sleeping, waking and a reversed kneel. The navigation root stayed fixed. The deepest sampled ground penetration was about 4 mm.
- [ ] In Play Mode, check the downtown herd on uneven ground. Look for sliding, clipping and abrupt bends during an interrupted kneel.

### Phase 6.2.2 — Rest, sleep and wake

- [x] After arrival, use a lying pose with the head up for Rest and the head lowered for Sleep.
- [x] On waking, raise the head and stand before the agent starts walking. Verify interruption and route timing in the simulated traveler test.
- [ ] In Play Mode, verify Sleep → Rest → Sleep at Pier 2 and wake the herd with Feed. See [posture controls](README.md#phases-621-and-622--rest-sleep-and-wake).

### Phase 6.3 — Walk, trot and run

- [x] Set travel gait for a herd or standalone animal. Keep the current route and habitat reservation during changes.
- [x] Blend the existing walk and run clips by measured speed. Advance the stride cycle by distance traveled.
- [x] Use the terrain solver for alternating diagonal hoof pairs during a trot. See [gait settings](README.md#phase-63--walk-trot-and-run).
- [ ] In Play Mode, change pace on the Pier 2 route. Check corners, slopes, tile crossings, arrival and wake-up.

### Phases 6.3.1–6.3.3 — Ground animal states

- [x] Share activity implementations. Keep visit and retry timers per animal. Derive sleeping from resting.
- [x] Separate route handling from visits. Preserve site ownership through interrupted wake-ups.
- [x] Extract animation weights and stride timing. Reuse the existing visual component, clips and hoof solver.
- [x] Check simulated trips, blocked routes, posture reversals and 20,000 frames of animation weights.
- [ ] Verify the [ground animal states](README.md#phases-631633--ground-animal-states) in Play Mode with the downtown herd and a single activity override.

### Phase 6.4 — Grazing and loose herding

- [x] Alternate eating with short, independently timed steps. Reuse the existing clips, hoof solver and movement states.
- [x] Use group steering to select local targets. Keep the feeding reservation and visit timer during each step.
- [x] Reject blocked targets and resume feeding. Verify interruption, reservation handling and separation in simulated tests.
- [ ] Check the [downtown grazing settings](README.md#phase-64--grazing-and-loose-herding) in Play Mode. Verify spacing, step length, hoof contact and departure for Pier 2.

### Phase 6.5 — Fishing village goats

- [x] Place eight [village goats](README.md#phase-65--fishing-village-goats) on the beach. Reuse the goat prefab, species, gait controls and grazing behavior.
- [x] Separate destinations by territory. Add feeding patches near the dunes and boulders, shaded rest spots, sleeping ground and well access.
- [x] Reuse the head-down pose for Drink. Check capacity and territory isolation with simulated travelers.
- [x] Check spawn points, habitat centers and sleeping offsets against the baked Medium Quadruped mesh in cell 0,0.
- [ ] In Play Mode, check travel past rocks, canopy posts and the well after obstacle carving. Verify both herds can follow different commands simultaneously.

## Future animal support

- [x] Inspect the existing animal rigs and skinned prefabs. See [Animal rigs](ANIMAL_RIGS.md).
- [ ] Check the Phase 6.2 hoof placement system on a deer rig after the goat prototype passes.
- [ ] Validate terrain contact, gait, turning, group movement and cost before adding a population.
- [ ] Add swimming and species folders when needed. Ground movement lives in Movement/Ground. Four goats graze downtown and eight at the fishing village.

## Phase 4 implementation notes

**4.1 — Movement modes.** Species default to Flocking with obstacle avoidance enabled. Independent flight skips shared routes and neighbor steering. Either mode can use obstacle avoidance. Swarming remains reserved for future insect work.

**4.2 — Flock audio.** Each population reuses up to 16 spatial voices. Call intervals and concurrency scale with population. Species control recordings, volume, range, timing and reply probability.

**4.3 — Behavior composition.** Keep Movement Mode and Obstacle Avoidance in the species Inspector. Select behavior components during baking and spawning.

- [x] `GroupSteeringSystem` now builds the shared neighbor grid. `BirdGuideSystem` adds the aerial route for grouped birds.
- [x] `BirdAvoidanceSystem` probes for obstacles and applies hits only for birds with `BirdProbe`.
- [x] `BirdMovementSystem` applies combined steering once per bird and clears it for the next frame.
- [x] Verify the four combinations in Unity Play Mode. Check mixed populations, respawning and performance.

See the [management guide](README.md) for tuning and tests.

## Phase 5 implementation notes

- [x] Reserve local landing sites with clearance, spacing and surface checks.
- [x] Use separate ECS queries for approach, perching, hopping and departure. Resume flight with the existing flock membership.
- [x] Support perching, hopping, feeding, preening, resting and silent sleep through reusable animations.
- [x] Add per-spawner visit settings and individual activity requests.
The Phase 5.5 Play Mode plan covers ground behavior and performance.

## Phase 6 implementation notes

The shared registry tracks enabled habitats and reserves space for each population, including animals in transit. Birds select sites by species, activity, available space, shelter and distance. A sleep request prefers the assigned home. The flight guide and individual birds follow the same destination. The existing landing checks still select the exact spot. See [habitat setup](README.md#habitats-and-travel).

## Phase 6.1 implementation notes

- [x] Share species profiles, habitat selection, capacity and activity timing with ground animals.
- [x] Follow complete NavMesh paths, reject inaccessible sites and release blocked routes.
- [x] Compile both assemblies and check ground travel decisions with a simulated route. See Phase 6.1.6 for Unity path checks and pending Play Mode verification.

## Phases 6.1.1 and 6.1.2 implementation notes

- [x] Share group settings, species, membership, duration, habitat preferences and spatial steering. Keep flight paths and NavMesh movement in their respective adapters.
- [x] Retain the bird spawner script and serialized fields. Suspend group steering during visits and restore it after takeoff.
- [x] Add Herd Authoring to Downtown Goats. Preserve existing goat models, individual timings and six one-place feeding patches. See [group controls](README.md#managing-flocks-and-herds).
- [x] Check steering, isolation, activity changes and individual overrides in the standalone harness. Unity Play Mode checks above remain open.

## Planned features

Phase 5 silences sleeping birds. Phase 7.4 schedules sleep, reduces calls during rest and increases crow calls during evening gatherings. Phase 8.0.2 adds local alarm calls during disturbances.

### Phase 7 — Daily routines

**7.1 — Schedule assets and clock.** See [daily schedules](README.md#phase-71--daily-schedules).

- [x] Reuse the island clock for fixed, sunrise, sunset and daylight entries. Resolve the current window after clock changes.
- [x] Add species defaults, herd and flock overrides, seeded timing shifts, shelter preferences and minimum visit durations.
- [x] Provide an opt-in goat routine, skip disallowed entries and preserve manual and Automatic modes.
- [x] Show the group schedule and next entry in Play Mode. Check every minute of the example day, midnight, clock edits and seeded offsets in simulation.
- [ ] Validate the live herd and flock Inspectors, habitat changes and time jumps in Unity Play Mode.

**7.2 — Decisions and needs.** See [individual needs](README.md#phase-72--individual-needs).

- [x] Track hunger, thirst, fatigue and recovery per animal. Expose species settings and show individual decisions in Play Mode.
- [x] Preserve manual commands and permissions. Resume the current routine after recovery.
- [x] Estimate flock departure times, stagger visits and reuse existing poses for optional drinking and dust bathing.
- [x] Simulate early reservations, unavailable destinations, alternative sites, manual priority and recovery.
- [ ] Verify live Inspector readings, goat travel, flock arrival times and landing behavior in Unity Play Mode.

**7.3 — Split and regroup.** See [dispersal controls](README.md#phase-73--split-and-regroup).

- [x] Separate permanent population and visual slots from temporary group membership.
- [x] Split by daylight and group size. Give each group its own flight guide, steering peers, need votes and habitat reservation.
- [x] Finish visits before regrouping. Release temporary claims, gather at a shared site and preserve home roost selection.
- [x] Configure Pier 2 populations and show group counts, transitions and destinations in the Inspector.
- [x] Check the clock, uneven groups, repeated reunions and reservation totals in isolated simulations with up to 1,003 birds.
- [ ] Verify visual continuity, staging flights and landing density in Unity Play Mode.

**7.4 — Species routines.** See [the saved schedules and habitat settings](README.md#phase-74--sparrow-and-crow-routines). The times below assume sunrise at 06:00 and sunset at 18:00.

- [x] Assign daylight-relative routines to the sparrow and crow species and select Scheduled on their Pier 2 spawners.
- [x] Prefer compatible waterfront, garden, residential, downtown, staging and home habitats. Preserve commands and individual needs.
- [x] Tune calling frequency, maintain scheduled sleep and end gathering at each species’ return time.
- [x] Check both assets against habitat permissions and capacity for each minute of a simulated day. Repeat activity checks with sunrise and sunset shifted one hour.
- [ ] Confirm approaches, landing surfaces, evening calls and overnight occupancy in Play Mode.

| Activity | Sparrows | Crows |
| --- | --- | --- |
| Wake | 05:40–06:00, East Roost | 05:30–06:00, calls near the Memorial Gardens pines |
| Morning feeding | 06:00–08:30, waterfront feeding sites | 06:00–09:00, waterfront feeding sites |
| Late morning | 08:30–11:00, drink, bathe and forage | 09:00–10:30, forage near South Market Street |
| Midday rest | 11:00–13:30, preen in shaded cover | 10:30–14:00, perch and rest near South Market Street |
| Afternoon | 13:30–16:00, dust bathe and forage | 14:00–15:30, forage near East Houses |
| Evening feeding | 16:00–17:15, gardens and piers | 15:30–16:30, shoreline and streets |
| Regroup | 17:15–17:40, short local flights | 16:30–17:45, fly together over downtown |
| Return and settle | 17:40–18:10, return to East Roost | 17:45–18:30, travel to the Memorial Gardens pine roost and settle |
| Sleep | 18:10 until the next wake window | 18:30 until the next wake window |

**7.5 — Continuity and validation.** See [routine checkpoints and diagnostics](README.md#phase-75--routine-continuity-and-checkpoints).

- [x] Show group activity, decision counts, destination, next transition and remaining game and simulation time. Identify early trips, gathering and critical diversions.
- [x] Resolve the current window after clock changes, permission changes and reloads. Keep silent seeks separate from gameplay events.
- [x] Save and restore clock and wildlife routine data. Check the population roster before applying member data. Reuse the existing navigation and reservation systems.
- [x] Add Edit Mode tests for both species, same-minute changes, overnight transitions and checkpoint compatibility.
- [x] Run standalone checks for five simulated days of habitat decisions, evening staging and overnight reservations. Check clock pause, fractional midnight, changed daylight, member restoration and rejection of incompatible rosters.
- [ ] Run **WildlifeRoutineTests** in Unity. The isolated Editor could not start the Package Manager IPC service. Standalone checks used an ECS test double and .NET JSON serialization.
- [ ] In Play Mode, load a checkpoint after restarting the scene. Verify visual continuity, individual needs and physical roost occupancy across multiple days.

### Phase 8 — Wildlife perception, threats and damage

**8 — Threat response.** Gunshots, explosion stimuli and player proximity interrupt visits and travel. Birds use checked departure routes and flight steering. Ground animals stand and run on the NavMesh. Renewed threats interrupt recovery. Animals resume the current schedule or manual command.

**8.0.1 — Species settings.** [Threat settings and tuning](README.md#tune-a-species) control hearing, proximity, startle, escape direction, distance, duration and recovery. Sparrows scatter widely, crows take longer to settle and goats startle before running.

**8.0.2 — Social alarms.** A direct witness warns nearby members of its current group. A cooldown limits calls. Approaching wildlife can draw nearby enemies to the caller. Reuse species calls when dedicated clips are absent.

- [x] Compile editor and player assemblies and Edit Mode tests. Run standalone checks for flight, hearing, blocked ground targets, retry, renewed threats and recovery.
- [ ] Run the Edit Mode suite and check sleeping animals, shoreline escape, alarm range, NPC investigation and schedule changes in Play Mode.
- [ ] Review the synthesized goat alarm in the scene and replace it when a suitable recording is available.

#### Species perception

**8.0.3 — Shared detectability and species senses.** [Traversal settings and detection distances](README.md#phase-803--traversal-and-species-perception) describe how the player supplies visibility and noise and how each observer determines whether it can see or hear the player.

- [x] Add `IDetectable` and the immutable `DetectionSignature` to `SaintAveline.Shared`. Detection remains independent of damage and optional on game entities.
- [x] Publish walking, sprinting, crouching, climbing and airborne signatures from measured speed. Profiles support stationary noise. Observers have no dependency on movement flags or traversal types.
- [x] Sample the player once per threat update. Evaluate sight and movement hearing separately. Preserve immediate gunshots, explosions, group alarms, escape and recovery.
- [x] Compile player, editor and test assemblies. Add Edit Mode coverage for a new crawling state, species differences and independent senses. Run standalone threshold checks for three species, five profiles and 101 speeds.
- [ ] Run WildlifeRoutineTests in Unity. Verify approach distances, ladder noise, low-ceiling crouch, blocked movement and alarm propagation in Play Mode.

**8.0.4 — [Vision and concealment](README.md#phase-804--vision-and-concealment).**

- [x] Configure horizontal viewing angle and eye height for sparrows, crows and goats. Show the sight sector and hearing ring in WildlifeTesting.
- [x] Reject distant and out-of-view targets. Stagger checks across three updates and batch torso and head rays. Keep hearing and group alarms independent.
- [x] Reduce visibility under partial cover and inside optional Wildlife Concealment boxes.
- [x] Add Edit Mode cases for facing, walls, partial cover, foliage volumes and independent sound. Run standalone bearing and traversal threshold checks.
- [ ] Run WildlifeRoutineTests in Unity and check the overlay, wall occlusion, crouching, soft cover and hearing in Play Mode.

**8.0.5 — [Suspicion and alertness](README.md#phase-805--suspicion-and-alertness).**

- [x] Accumulate and decay awareness per animal. Reuse staggered sight samples, hearing ranges and population filters. Tune confirmation and forgetting times per species.
- [x] Pause grazing and drinking while alert, face the cue and keep the reservation. Route confirmed danger, urgent sounds and group warnings through the existing escape response.
- [x] Show awareness in the range and expose states in the Inspector. Compile player, editor and tests. Check timing at 15, 30, 60 and 120 updates per second and simulate a goat pausing and resuming its visit.
- [ ] Run WildlifeRoutineTests in Unity. Verify the Home overlay, head lift and turn, reservation retention, alarm timing and recovery in Play Mode.

**8.0.6 — [Footsteps and surface noise](README.md#phase-806--footsteps-and-surface-noise).**

- [x] Reuse animated foot plants, landing and ladder boot contacts. Scale traversal noise by surface and keep detection independent of audio playback.
- [x] Evaluate the latest pulse at its contact position through existing hearing and awareness settings. Show the surface and hearing radius in WildlifeTesting and add eight comparison lanes.
- [x] Compile player, editor and tests. Check surface multipliers, terrain classification, expiry, muted hearing and 10,000 cue comparisons in a standalone harness.
- [ ] Run WildlifeRoutineTests in Unity and verify foot plant timing, crouching, landings, ladder rungs, muted audio and lane ranges in Play Mode.

#### Individual damage and survival

**8.1 — Individual hits.** [Pistol targeting and hit counters](README.md#phase-81--individual-bird-hits) use one body trigger per in-range bird. AnimalHitbox implements the shared `IDamageable` interface and records hits on the current ECS entity. Existing cover, muzzle and nearest-hit rules apply.

- [x] Bind and release pooled hitboxes. Exclude the Wildlife layer from flight probes and landing checks.
- [x] Compile player, editor and test assemblies. Check range, reuse, entity versions and 8,000 simulated first-hit combinations in a standalone harness.
- [ ] Run WildlifeHitTests in Unity Edit Mode. In Play Mode, verify animated hitbox alignment, cover, hit counts, pooled reuse and existing NPC damage.

**8.1.0.1 and 8.1.0.2 — [Wildlife test range](README.md#wildlife-test-range).** Open WildlifeTesting on its own. The parent scene uses the player prefab and a flat prototype floor. WildlifeTestingEntities contains two manually controlled flocks and four shared habitats. Local altitude limits and gameplay-only input are opt-in settings.

- [x] Compile the player, editor and test assemblies. Check scene references, SubScene identity, player overrides and all eight habitat permissions.
- [x] Check 12 landing reservations and clear exits on a simulated flat surface, with and without hopping.
- [ ] In Unity Play Mode, verify player startup, camera switching, shooting, label placement, habitat changes and recovery after fleeing.

**8.1.0.3 — [Range controls](README.md#range-controls).** Use Home in WildlifeTesting to direct each flock, isolate a target and repeat an approach or shot without restarting Play Mode.

- [x] Reuse live flock commands, population spawning, threat settings and pooled damage triggers.
- [x] Compile player, editor and test assemblies. Check same-size respawn, owner isolation, detection thresholds and pistol hit selection in standalone tests.
- [ ] Run the disabled-fear regression in Unity Edit Mode. In Play Mode, verify cursor capture, live counters, overlays, threat recovery and repeated resets.

**8.1.0.4 — [Test goats](README.md#test-goats).** The range starts four grazing goats on a temporary floor NavMesh. Press Home and select Goat to test ground movement and fear independently of the bird destinations.

- [x] Reuse the grazing prefab, herd authoring, species, travel gaits and habitat reservations. Add the herd to detection and reset controls.
- [x] Compile player, editor and test assemblies. Check scene references, territory isolation and eight spawn offsets on a simulated flat floor.
- [ ] Verify the runtime NavMesh in Unity Play Mode. Check all four trips, fear recovery, repeated resets and scene reload.

**8.1.0.5 — [Isolate wildlife senses in the test range](README.md#range-controls).**

- [x] Add independent Hearing, Sight and Group Alarms controls for the selected flock or herd. Keep Fear as the master control.
- [x] Apply filters to the population in WildlifeTesting. Update detection overlays, retain selections across resizing and resets, and remove filters on shutdown. Leave species assets unchanged.
- [x] Compile the player, editor and tests. Check all eight filter combinations, hearing thresholds and population isolation in a standalone harness.
- [ ] Run WildlifeRoutineTests in Unity. In Play Mode, verify sight-only and hearing-only trials, alarm suppression, overlays, group isolation and reset behavior.

**8.1.1 — [Individual goat hits](README.md#phase-811--individual-goat-hits).** Birds and ground animals share weapon range checks, hitbox binding, pistol targeting and ECS damage reporting. Each goat has five regions and one damage record.

- [x] Reuse the existing goat prefab for the test herd and island herds. Show hit totals in the range and individual damage in the Inspector.
- [x] Compile player, editor and test assemblies. Check the five bone references and imported pose, multi-region binding, reuse, range and 8,000 simulated cover and first-hit combinations.
- [ ] Run WildlifeHitTests in Unity Edit Mode. In Play Mode, check moving and sleeping poses, one hit per shot, cover, herd reactions and reset.

**8.2 — [Bird death and cleanup](README.md#phase-82--bird-death-and-cleanup).** A lethal hit retires only the victim. See Phase 8.2.1 for shared settings and ground animals.

- [x] Release hitboxes, activity, calls and habitat capacity. Preserve survivors through flock splits and regrouping.
- [x] Carry flight and visit velocity into a gravity-driven fall, settle the body and reuse its visual after cleanup.
- [x] Show survivors separately from spawn count. Preserve hit totals until the population resets.
- [x] Compile runtime and test assemblies. Check lethal and repeat hits, 72 simulated falls and cleanup timers, and existing weapon and flight regressions.
- [ ] Run WildlifeHitTests in Unity Edit Mode. In Play Mode verify 20 to 19 survivors, feeding and flight hits, cover, near misses, split and rejoin counts, cleanup and reuse.

**8.2.1 — [Shared mortality and goat death](README.md#phase-821--shared-mortality-and-goat-death).** Birds and ground animals share lethal hit handling, population losses and cleanup. Each movement system handles its own physical response.

- [x] Move health and cleanup settings to AnimalSpecies. Preserve existing bird behavior and set goat health to 60.
- [x] Stop navigation and release damage triggers and habitat claims. Reuse ground posture and terrain sampling for collapse.
- [x] Preserve herd totals and surviving members. Add cleanup and goat mortality regression tests.
- [ ] Run WildlifeHitTests in Unity Edit Mode. In Play Mode verify standing, running and sleeping goats, habitat reuse, reset during collapse and bird regression.

**8.2.2 — [Directional impacts and terrain contact](README.md#phase-822--directional-impacts-and-terrain-contact).** The pistol passes the final trace direction through the shared damage interface. Birds and ground animals use the same impact calculation and support probes.

- [x] Use the lethal shot to select roll direction. Blend birds into a folded pose and keep goat body height independent of roll.
- [x] Check opposite shot directions, five slopes, partial support on a step and 72 simulated falls in standalone checks.
- [ ] Run WildlifeHitTests in Unity Edit Mode. In Play Mode check wing folding, opposite-side shots, slopes, stair edges, shorelines and reset during collapse.

### Later schedule integration

- **Phase 9.** Let rain, strong winds and depleted food sources change habitat selection, feeding times and roosting decisions.
- **Phase 10.** Schedule distant flocks by their next decision or arrival time. Preserve their routine when switching simulation detail.
- **Phase 11.** Profile simultaneous morning departures and evening reunions as well as quiet overnight periods.
