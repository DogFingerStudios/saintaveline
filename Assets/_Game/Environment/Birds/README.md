# Saint Aveline birds

Phase 3 gives each bird an independent destination, speed and glide schedule. Each spawner controls one population. A shared [species asset](Species) defines how that species looks, flies and sounds. Birds change course before reaching each destination, slow down in sharp turns and bank into the turn. Neighbor steering, obstacle avoidance and landing are later phases.

## Change the birds at Pier 2

1. Outside Play Mode, open `Game.unity` and open the **Birds** SubScene for editing.
2. Select **Pier 2 Sparrows** or **Pier 2 Crows**. Edit **Bird Spawner Authoring** to change that flock.
3. To change speed, select the asset in **Species** and edit **Speed** in its Inspector. This changes every flock using that asset. Duplicate the asset and assign the copy if only one flock should change.
4. Save the [SubScene](Scenes/Birds.unity) and project assets. Enter Play Mode.

| Spawner | Profile | Count | Radius | Height above center | Horizontal speed |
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
| Seed | Positive integer for repeatable flight paths and calls. Use a different seed for each new flock to avoid synchronized movement. |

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

For gentler turns, increase Radius before lowering Turn Rate. To keep the configured turn limit throughout the speed range, use a radius of at least four times the maximum speed divided by the turn rate in radians per second. With the current crow settings that is about 28 m.

## Add a flock or species

Duplicate a spawner inside the Birds SubScene, rename it, move it and change its seed. Assign Sparrow, Crow, BlueJay, Cardinal, Chickadee, Goldfinch or Robin. Multiple spawners can use the same profile.

To make another species, use **Assets → Create → Saint Aveline → Birds → Species** or duplicate an existing profile. Assign a compatible visual prefab, set the flight ranges and add calls. New behaviors beyond the existing flight and call controls require additional systems.

## Check in Play Mode

- Filter the Console for `[Birds]`. Expect 100 birds per enabled Pier 2 spawner with matching active renderer counts. This checks renderer setup, not camera visibility.
- Watch one bird change direction and height. It should bank into turns and level out. Crows should hold their wings open longer than sparrows.
- Expand **Sparrow flock** or **Crow flock** in the Hierarchy. Select a bird and press **F** in Scene view to frame it.
- To test isolation, set the crow count to zero. Confirm that the sparrows continue flying. Restore the original count and enabled state.
