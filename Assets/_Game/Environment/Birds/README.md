# Saint Aveline birds

Phase 4 combines a shared flight path with local steering and obstacle avoidance. Each spawner controls one population. A shared [species asset](Species) defines how that species looks, flies and sounds. Birds change course before reaching each destination, slow down in sharp turns and bank into the turn. Landing and perching are planned for Phase 5.

## Change the birds at Pier 2

1. Outside Play Mode, open `Game.unity` and open the **Birds** SubScene for editing.
2. Select **Pier 2 Sparrows** or **Pier 2 Crows**. Edit **Bird Spawner Authoring** to change that flock.
3. To change speed, select the asset in **Species** and edit **Speed** in its Inspector. This changes every flock using that asset. Duplicate the asset and assign the copy if only one flock should change.
4. Save the [SubScene](Scenes/Birds.unity) and project assets. Enter Play Mode.

| Spawner | Profile | Suggested test count | Radius | Height above center | Horizontal speed |
| --- | --- | ---: | ---: | ---: | ---: |
| Pier 2 Sparrows | [Sparrow](Species/Sparrow.asset) | 100 | 22 m | 5–12 m | 3–6 m/s |
| Pier 2 Crows | [Crow](Species/Crow.asset) | 100 | 32 m | 10–22 m | 5–9 m/s |

## Spawner settings

| Setting | Effect |
| --- | --- |
| Transform → Position | World center of the flight area. Check for buildings and high terrain before placing a flock. |
| Entity Prefab | Keep [BirdEntity](Prefabs/BirdEntity.prefab) for all current species. It supplies the ECS components. |
| Species | Shared appearance, movement and audio settings. Each spawner entity identifies its own flock, including when two flocks share a species. |
| Count | Number of birds. Zero removes the flock's birds and silences calls. Inactive visuals remain pooled for reuse. |
| Radius | Horizontal limit in metres, minimum 1. Birds choose destinations inside this circle and steer inward near the boundary. Increase Radius for longer flights and wider turns. |
| Seed | Positive integer for repeatable random choices. Neighbors and physics can change the resulting path. Use a different seed for each new flock to avoid synchronized movement. |
| Obstacles | Layer mask for spawn checks and flight probes. Defaults to normal raycast layers except Water, UI, MinimapLayer and ZoneBoxLayer. Triggers are ignored. |

## Species settings

For ranges, **X** is the minimum and **Y** is the maximum.

| Setting | Effect |
| --- | --- |
| Visual Prefab | Animated model with BirdVisual and a child Animator. The shared controller uses the Boolean parameter `flying` and the state `Base Layer.fly`. |
| Altitude | Metres above the spawner, independent of ground height. Equal values give level flight. Each destination sets a new target height. |
| Speed | Horizontal m/s. Each flight leg has a new target speed. Birds slow toward the minimum during sharp turns. Minimum 0.1. Try (2, 4) for slower sparrows. |
| Animation Speed | Animator playback multiplier. 1 uses the controller's normal speed. Adjust this to change wingbeats independently of travel speed. |
| Calls | Audio clips selected at random. Each flock shares one 3D audio source positioned at a bird when a call starts. Empty the list to silence calls. |
| Volume | 0–1. Zero mutes the species. |
| Call Interval | Seconds between call starts for the entire flock. Calls do not overlap within a flock. |
| Audible Range | Distance in metres at which linear attenuation reaches zero. |

### Flight controls

Expand **Flight** on a species asset. These controls apply to all its flocks. The values below are gameplay settings.

| Control | Sparrow | Crow | Effect |
| --- | ---: | ---: | --- |
| Acceleration | 3.5 | 2 | Maximum speed gained per second (m/s²). |
| Deceleration | 4.5 | 3 | Maximum speed lost per second (m/s²). |
| Turn Rate | 125 | 75 | Normal turn limit in degrees per second. Tight areas can force faster turns. |
| Bank Angle | 42 | 35 | Maximum roll in degrees. Zero disables body roll. |
| Climb Speed | 2 | 2.5 | Maximum upward speed in m/s. |
| Descent Speed | 2.5 | 3 | Maximum downward speed in m/s. |
| Glides Per Minute | 5 | 10 | Average attempts per minute of powered flight. Set to zero for continuous flapping. |
| Glide Duration | 0.6–1.1 | 1.6–3.6 | Random duration in seconds. A glide can end early at the lower altitude limit. |

A bird waits until it has stopped climbing and has room to descend before gliding. Equal altitude limits allow level gliding. The Animator uses the existing left and right flight clips for turns and holds a spread-wing pose from the straight flight clip during glides. **Animation Speed** controls flapping independently of horizontal speed.

For gentler turns, increase Radius before lowering Turn Rate. To avoid extra turning caused by the flight boundary, use a radius of at least four times the maximum speed divided by the turn rate in radians per second. With the current crow settings that is about 28 m.

### Flocking and obstacle avoidance

Expand **Flocking** on the species asset. Birds use nearby positions and velocities from the start of the simulation step. A 3D spatial grid limits searches to nearby cells. Each spawner forms a separate flock, even if two spawners use the same species.

| Control | Sparrow | Crow | Effect |
| --- | ---: | ---: | --- |
| Neighbor Radius | 9 m | 12 m | Search distance for social behavior. Larger values increase the number of neighbors considered. |
| Personal Space | 1 m | 1.8 m | Preferred distance from other birds, including birds in other flocks. |
| Separation | 3 | 3.4 | Strength of steering away from predicted close passes. Zero disables this response. |
| Alignment | 1.5 | 1.25 | How strongly birds follow the shared heading and nearby flockmates. |
| Cohesion | 1.25 | 1 | How strongly birds return to the moving flock and stay near their neighbors. |
| Preferred Flock Size | 24 | 9 | Local group size above which cohesion weakens. It does not split one spawner into several flocks. |
| Solitary Chance | 0.05 | 0.18 | Probability at spawn of ignoring alignment, cohesion and attraction. Solitary birds still avoid close passes. |
| Other Species Affinity | −0.55 | −0.15 | Negative steers away, positive attracts and zero disables this preference. Separation still applies. |
| Clearance | 0.35 m | 0.65 m | Radius of the sphere used for spawn checks and obstacle probes. |
| Look Ahead | 1.4 s | 1.7 s | Seconds of travel checked ahead. Increase for faster birds or earlier turns. |

### How a flock turns

Each spawner with at least two birds has one invisible guide. It uses the same flight rules as a bird with a smaller travel area and a moderate speed. Birds near the front respond first. Those behind turn later and adjust their speed to catch up. Each bird has a loose position within the group and still steers around neighbors and obstacles. Solitary birds choose their own route.

For separate groups that cross paths, use two spawners with different seeds. For a loose flock, lower Cohesion or increase Solitary Chance. Setting both Alignment and Cohesion to zero removes the shared route influence while keeping collision avoidance available.

Each bird probes forward and downward using batched physics queries. An urgent obstacle can interrupt a glide and increase the turn rate. The downward probe reaches three clearance radii below the bird's center, plus the probe radius. Leave enough room above terrain and around structures inside the flight area.

Avoidance is steering, not a collision guarantee. Meshes without enabled colliders, excluded layers, narrow gaps, overlapping objects and dense flocks can still produce clipping. If the Console reports obstructed spawns, move the spawner or adjust its height limits. The system retries 12 times before retaining a blocked spawn to preserve Count.

## Add a flock or species

Duplicate a spawner inside the Birds SubScene, rename it, move it and change its seed. Assign Sparrow, Crow, BlueJay, Cardinal, Chickadee, Goldfinch or Robin. Multiple spawners can use the same profile.

To make another species, use **Assets → Create → Saint Aveline → Birds → Species** or duplicate an existing profile. Assign a compatible visual prefab, set the flight ranges and add calls. New behaviors beyond the existing flight and call controls require additional systems.

## Phase 4 Play Mode tests

Record the original counts and settings. Use temporary copies of species profiles for tuning. Filter the Console for `[Birds]` and verify the entity and renderer counts. To follow a bird, select it under **Sparrow flock** or **Crow flock** and press **F** in Scene view.

1. **Flocking comparison.** Use 100 sparrows and zero crows. Allow a few seconds for the birds to gather. Watch the entire flock from the side for 30 seconds. Look for coordinated banking, with trailing birds turning later. Repeat with the same seed and set only Alignment and Cohesion to zero. The birds should now travel independently while maintaining separation.
2. **Spacing.** Restore the sparrow settings. Increase Personal Space from 1 to 2 m. Watch close passes and check for wider gaps without repeated jitter.
3. **Obstacles.** Place a temporary cube with a solid BoxCollider on the Default layer in the flight path. Watch for turns or climbs, then check that birds resume flight. Check low passes over terrain. Remove the cube.
4. **Species interaction.** Use 100 sparrows and 20 crows. Overlap the flight areas and altitude ranges. Compare sparrow Other Species Affinity at −1 and +1. Sparrows should give crows more space at −1 and approach them more often at +1.
5. **Performance.** With crows disabled, compare 100, 500 and 1,000 sparrows at the same radius and camera position. After spawning settles, record CPU frame time and GC Alloc in the Profiler. Check for stalls, job errors and physics warnings.

Restore the original profiles, counts, positions and enabled states after testing.

## Roadmap

| Phase | Scope | Status |
| --- | --- | --- |
| 1 | ECS spawning, animated flight and visual pooling | Complete |
| 2 | Species profiles and independent populations | Complete |
| 3 | Independent destinations, banking, acceleration and gliding | Complete |
| 4 | Flocking, spatial hashing and obstacle avoidance | Implemented, Play Mode validation pending |
| 4.1 | Species movement modes and a separate obstacle avoidance toggle | Planned |
| 5 | Landing, perching, hopping, feeding and resting | Planned |
| 6 | Threat detection and gameplay reactions | Planned |
| 7 | Habitats, weather and day/night activity | Planned |
| 8 | Simulation detail, scheduling and rendering optimization | Planned |
| 9 | Large-scale performance testing and tuning | Planned |

Phase 4.1 will offer **Independent** (Phase 3) and **Flocking** (Phase 4). Either mode can use obstacle avoidance. Existing profiles should default to Flocking with avoidance enabled. Reserve Swarming for future insect work.
