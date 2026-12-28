<!-- AI: Run the wildlife test range, verify shared ballistics, test surface noise, track awareness, isolate senses per group and configure traversal detection, sight and cover, shared animal health, impact reactions and cleanup, wildlife hits, threats and alarms, restore species routines, flock dispersal, wildlife needs, schedules, territories, activities, movement and animation. -->
# Saint Aveline wildlife

## Wildlife test range

Open [WildlifeTesting.unity](../../Assets/_Game/Scenes/WildlifeTesting.unity) **by itself** in Unity 6000.3. Expand **== WILDLIFE ==** and open the **WildlifeTestingEntities** SubScene for editing if you want to select individual spawners. Enter Play Mode. Allow the SubScene to load and the birds to land. The parent scene supplies the player, solid 100 × 100 m floor, crosshair and fixed daylight. No island scene, clock or manual NavMesh bake is needed.

The player starts in third person with the pistol equipped. Use **WASD** to move, **Shift** to sprint, **C** or **Left Ctrl** to crouch, **Space** to jump and **Backquote** to change camera. Hold the right mouse button to aim in third person, click the left button to fire and press **T** to reload. The scene enables **Gameplay Only** on Input Manager to skip menu shortcuts. The island player prefab is unchanged.

### Directing the flocks

Select **Test Sparrows** (eight birds, initially feeding) or **Test Crows** (four birds, initially resting). Change **Bird Spawner Authoring → Activity** in Play Mode. Use manual commands because the range has no day/night controller. **Flight Only** keeps the flock airborne. The **Altitude Override** limits normal flight to 2.5–5 m here. Leave both values at zero on other spawners to inherit the species range.

| Floating label | Activity commands | Distance from spawn to center |
| --- | --- | ---: |
| Feed + Hop | Feed, Hop | 20 m ahead |
| Rest + Preen | Rest, Preen | 21 m to the left |
| Sleep + Perch | Sleep, Perch | 21 m to the right |
| Drink + Bathe | Drink, Bathe | 20 m to the left |

The rings mark the actual 6 m habitat radii. Both flocks can use any site. The drinking area and roost use the same flat surface as the other sites. To move a destination, edit its Transform in the [test SubScene](../../Assets/_Game/Testing/Wildlife/WildlifeTestingEntities.unity). **Wildlife Range** reads the baked centers, radii and names for the rings and camera-facing labels. Adjust **Label Height** on **== WILDLIFE ==**.

For combat tests, watch **Flock hits** and **Inspect member**. A near miss can scatter both flocks. Only a hit increments damage. Move back to spawn and let the birds recover before the next approach. The flocks use the game's species assets, so editing those assets also affects the island.

### Test goats

Turn right from the player spawn. Four goats start feeding about 14 m away. Press **Home → Goat** and select **Drink**, **Rest**, **Sleep**, **Feed** or **Automatic**. Select **Walk**, **Trot** or **Run** before changing the destination. The gait controls travel. A resting goat stands up before it moves. Turn **Fear** off for uninterrupted trips.

To inspect the herd, select **== WILDLIFE == → Test Goats → Herd Authoring**. This object starts inactive. **Wildlife Range** activates it after the SubScene supplies the goat habitats and a walkable spawn point is available. The herd uses the same Goat species, grazing prefab, navigation and postures as the island herds.

The four **Goats -** destinations in **WildlifeTestingEntities** have a 4 m radius and eight places each. Move them within the floor to change the route. Keep the herd and its sites in territory 1. The bird sites use territory 0. The drinking area is a flat marker.

The range builds one temporary **Medium Quadruped** NavMesh from the 100 × 100 m floor bounds. It removes the mesh when the scene closes. Island tiles stay untouched. The flat mesh does not include obstacles added to the scene.

### Range controls

Press **Home** in the Game view to release the cursor and open the panel. The simulation continues. Press **Home** again to return to the player. The compact display shows the selected group’s count and total hits and damage. For goats it also shows the herd command and gait. A standard pistol hit kills a bird at the default settings. A goat takes three standard pistol hits at the default settings.

| Control | Effect |
| --- | --- |
| Sparrow or Crow | Select the flock for population, activity, counters and detection rings. Activity uses the same live command as the Inspector. |
| Goat | Select the herd for activity, travel gait, hit counters and detection rings. See [goat death and cleanup](#phase-821--shared-mortality-and-goat-death). |
| Population − / + | Choose 0–8 goats. The two flocks share 24 spawn places. Resizing one flock replaces it and clears its hits and deaths. Set the other flock to zero to use all 24 places. |
| Fear | On by default. Turn it off to clear threat reactions for all three groups and suppress new reactions to movement, gunfire and alarms. Birds and goats continue their activities and take hits. |
| Hearing | Uncheck to ignore movement noise, gunshots and explosions for the selected group. The pink ring disappears. |
| Sight | Uncheck to disable direct sight for the selected group. The cyan sector disappears. |
| Group Alarms | Uncheck to stop witnesses in the selected group from warning other members or emitting alarm calls. Direct witnesses can still flee. |
| Hitboxes | Yellow outlines follow active body triggers on birds and goats. Equip the pistol and move into range. An outline does not guarantee a clear shot. |
| Detection | The cyan sector shows the lowest surviving member’s viewing angle and maximum sight range after soft cover. The pink ring shows current hearing range. The label shows the last contact surface even after the pulse expires. The status line shows this member’s awareness or escape state. Both overlays work with Fear off. Walls do not clip the overlay. Zero ranges are hidden. |
| Reset all wildlife | Restore eight feeding sparrows, four resting crows and four feeding goats with their original gait. Clear damage and release old reservations. Keep the player, ammo, Fear, per-group toggles and overlays unchanged. |

**Phase 8.1.0.5 — Test one sense at a time.** Press **Home**, select **Sparrow**, **Crow** or **Goat** and enable **Fear** and **Detection**. Fear controls all groups. The three controls below it apply only to the selected group.

| Trial | Hearing | Sight | Group Alarms |
| --- | :---: | :---: | :---: |
| Vision only | Off | On | Off |
| Hearing only | On | Off | Off |
| Direct responses without group warnings | On | On | Off |
| Normal species behavior | On | On | On |

A checked box uses the species setting. A zero multiplier still disables that sense. The pink ring also disappears when movement is silent. Changing a toggle affects new threats. Let an existing escape finish or use **Reset all wildlife** before the next trial. Closing the panel, resizing a group and resetting wildlife preserve the selections. Leaving Play Mode discards them. Species assets stay unchanged.

For a repeatable shot, turn **Fear** off, enable **Hitboxes**, select **Sparrow** and choose **Feed**. Close the panel, wait for landing and aim at the center of a yellow outline. Compare the counter after a miss and a direct hit.

## Where to find things

Open [Birds](../../Assets/_Game/Environment/Wildlife/Birds) for the existing spawners, species, scenes and prefabs. [ROADMAP.md](ROADMAP.md) tracks implementation and validation.

| Folder | Responsibility |
| --- | --- |
| [Core](../../Assets/_Game/Environment/Wildlife/Core) | Animal identity, population ownership, entity creation and removal, shared species settings |
| [Groups](../../Assets/_Game/Environment/Wildlife/Groups) | Shared group authoring, membership, habitat preferences and social steering |
| [Activities](../../Assets/_Game/Environment/Wildlife/Activities) | Pending requests, activity timing and transitions between enabled ECS components |
| [Habitats](../../Assets/_Game/Environment/Wildlife/Habitats) | Shared site authoring, species and activity filters, selection and reservations |
| [Presentation](../../Assets/_Game/Environment/Wildlife/Presentation) | Visual slots, pooled spatial audio and the base visual class |
| [Movement/Ground](../../Assets/_Game/Environment/Wildlife/Movement/Ground) | Herd controls, individual ground animals, NavMesh routes and timed habitat visits |
| [Movement/Flight](../../Assets/_Game/Environment/Wildlife/Movement/Flight) | Bird flight physics, group guides and obstacle probes |
| [Birds](../../Assets/_Game/Environment/Wildlife/Birds) | Bird decisions, landing sites, ground actions, animation and Unity assets |

## Managing flocks and herds

| Control | Birds | Ground animals |
| --- | --- | --- |
| Select the group | Birds SubScene → Pier 2 spawner | Game → Downtown Goats |
| Component | Bird Spawner Authoring | Herd Authoring |
| Set permissions | Allowed Activities | Allowed Activities |
| Issue one command | Activity | Activity |
| Check progress in Play Mode | Current Activity | Current Activity |
| Change the population | Count | Count |
| Change social steering | Species → Flocking | Species → Group Settings |
| Apply local settings | Override Group Settings → Group Settings | Override Group Settings → Group Settings |

Select **Override Group Settings** to use the values stored on that controller. Leave it off to follow the species profile. For birds, Independent mode still skips social steering. Change spawn settings outside Play Mode. The two activity controls also work during Play Mode without rebuilding the population.

Both groups use the same spatial grid and steering rules. **Cohesion** draws nearby members together. **Alignment** matches their direction. **Separation** protects personal space, including between different groups. **Neighbor Radius** limits the search. **Preferred Group Size** weakens cohesion in dense groups. **Solitary Chance** lets some members ignore alignment and cohesion while retaining separation and activity choices. **Clearance** and **Look Ahead** apply to flight probes only.

Each active flock uses its own flight guide and reserves space for its members. Ground animals use the shared steering result to bias site selection, adjust pace and make small lateral corrections on the NavMesh. They reserve one place each. A herd can spread across small feeding patches. Members can take different paths and arrive at different times.

### Activity commands and live status

1. Select **Downtown Goats → Herd Authoring** or an active **Bird Spawner Authoring** in the open Birds SubScene.
2. Check **Allowed Activities**. This sets permissions. **Activities** on a habitat still defines what the site supports.
3. Select one **Activity**. An explicit command remains in effect until changed. Automatic selects one permitted action at a compatible site. Scheduled follows the island clock. Critical needs can interrupt Automatic and Scheduled.
4. In Play Mode, check **Current Activity** and **Destinations**. Counts update about twice a second while the Inspector is open. Use **Inspect member** to see the member’s progress, destination and override. A visit counts only after arrival.
5. Check a waiting reason before moving a site. Check territory, permissions, species, capacity and reachability. A bird may need clear landing space or a valid surface layer. Animals retry unavailable sites.

An individual request has priority within the group’s permissions. Clearing all permissions stops visits. A disallowed command displays a warning and starts no visit. Live commands reset when Play Mode ends. To save defaults, change them outside Play Mode. Give overlapping bird spawners different seeds so the live Inspector can distinguish them.

## Phase 7.1 — Daily schedules

**Try it in Play Mode.** Select **Fishing Village Goats → Herd Authoring → Activity → Scheduled**. Both herds still start on Feed. Their Goat species has [GoatDailyRoutine.asset](../../Assets/_Game/Environment/Wildlife/Schedules/GoatDailyRoutine.asset) assigned. The village herd can drink. Downtown skips both Drink entries because Drink is disabled there.

| Start with sunrise at 06:00 and sunset at 18:00 | Reference | Activity |
| --- | --- | --- |
| 05:30 | Sunrise −30 min | Feed |
| 08:30 | Fixed | Drink |
| 09:00 | Fixed | Feed |
| 12:00 | 50% of daylight | Rest |
| 15:00 | Fixed | Feed |
| 17:00 | Sunset −60 min | Drink |
| 17:30 | Sunset −30 min | Feed |
| 18:30 | Sunset +30 min | Sleep |

**Inspect the routine.** In Play Mode, the group Inspector shows the schedule, game time, scheduled activity, next entry and minutes remaining. Current Activity shows what each animal is actually doing, including travel. Change the game time to 13:00 for Rest or 20:00 for Sleep. A clock jump selects the current entry directly. Pausing the clock freezes schedule time. Movement and visit timers continue while gameplay runs.

**Create or customize a routine**

1. Choose **Create → Wildlife → Animal Schedule** in the Project window. Duplicate the goat asset to start with its entries.
2. Expand **Entries** and choose an activity and time reference for each row. Fixed uses the island clock's hour and minute. Sunrise and Sunset use the clock's daylight settings. Daylight interpolates from sunrise (0%) to sunset (100%). Offset Minutes applies after the reference time.
3. Set **Group Variation** to shift the entire routine by a repeatable number of minutes based on the group seed. **Individual Variation** adds a stable offset per ground animal. The goat defaults are ±15 and ±5 minutes respectively. Set both to zero for exact tests. Birds currently share one flock clock.
4. Set **Shelter Preference** from −1 to +1 to favor exposed or sheltered sites. Zero preserves normal site ranking. **Minimum Stay Seconds** raises the visit duration floor in simulation seconds. A command or schedule change can interrupt a visit. Habitat selection still enforces territory, species, capacity and activity permissions.
5. Assign **Default Schedule** on a species or enable **Override Schedule** and assign **Schedule** on a herd or bird spawner. Configure assets before Play Mode. For birds, open the Birds SubScene and edit the spawner. See [sparrow and crow routines](#phase-74--sparrow-and-crow-routines).
6. Choose **Scheduled** on the group. Choose an explicit activity to take manual control, then select Scheduled to resume. **Automatic** lets animals choose without a timetable. Individual ground activity overrides take priority within herd permissions. Clear the override to rejoin the herd routine.

Entries repeat daily. The most recent permitted entry stays active until the next permitted entry, including across midnight. For identical times the last matching row wins. A missing clock, missing asset or empty permitted schedule leaves the group waiting. If the activity is permitted but no suitable site exists, check the destination status and habitat settings.

## Phase 7.2 — Individual needs

**Try it with Fishing Village Goats.** Before Play Mode, open the Goat species asset and expand **Needs**. For a quick test, set **Thirst Per Minute** to 1. Enter Play Mode, choose **Scheduled** and select **Inspect member**. During a feeding window, watch for **Decision — Thirst**. The goat should travel to the well, drink and resume the current routine. Restore the original rate after testing. Both goat herds share this asset.

| Species setting | Default | Effect |
| --- | ---: | --- |
| Hunger / Thirst / Fatigue Per Minute | 0.09 / 0.12 / 0.07 | Fraction added per minute of simulation at rest. A value of 0.12 adds 12 percentage points. |
| Exertion | 1 | At full effort, double the gain. Gliding costs less than flapping. |
| Critical | 0.80 | Start addressing the highest permitted need when it reaches 80%. |
| Satisfied | 0.25 | Continue until the selected need drops to 25%. Keep this below Critical. |
| Recovery Seconds | 15 | Time to remove a full deficit while feeding, drinking or resting. Sleep removes fatigue twice as fast. |

Each animal starts with repeatable values between 10% and 45% and a rate variation of up to 15%. Needs use elapsed gameplay time. Jumping or pausing the island clock changes schedule timing without advancing or freezing metabolism. Travel provides no recovery.

**Decision order** runs from an individual command to a group command, then a critical need, then the current schedule or Automatic. Permissions always apply. A disabled action cannot redirect an animal. Fatigue favors Rest unless the routine calls for Sleep or only Sleep is permitted. A missing schedule or clock leaves Scheduled waiting. The Inspector shows the decision separately from the actual activity.

**Ground animals** reserve their own destinations. **Birds in the same active group** share one destination when **Use Habitats** is enabled. The largest number of urgent requests with a suitable site sets the next priority. The flock keeps serving that need while requests remain. Each bird chooses its own permitted activity at the site. Birds with no compatible spot wait and retry. Manual requests take precedence.

**Scheduled flight** uses the distance between habitat centers, minimum flight speed, visit duration and island clock rate to estimate departure. Birds finish visits before changing sites. At a site reserved only for the next activity they wait in flight until the window opens. A policy change staggers landing attempts by up to three seconds. Obstacles and landing space can delay arrival.

**Optional bird activities** require Drink or Bathe in **Allowed Activities** and, for managed flocks, on a suitable habitat with room for the flock. Use a solid bank or dry patch. Water remains excluded from landing checks. Pier 2 Sparrows use both actions at Memorial Gardens.

## Phase 7.3 — Split and regroup

**Try it with blue jays.** Open **Game → == WILDLIFE == → Birds** and open the SubScene for editing. Select **Pier 2 Bluejays → Bird Spawner Authoring**. Enter Play Mode, set **Activity** to **Automatic** and use the Game Time Controller to select noon. **Flock groups** should show five groups. **Destinations** lists counts by group and site. **Inspect member** shows the selected bird's group, destination and needs.

| Spawner | Birds | Group Size | Daytime groups | Enabled in the scene |
| --- | ---: | ---: | ---: | --- |
| Pier 2 Bluejays | 200 | 40 | 5 | Yes |
| Pier 2 Sparrows | 300 | 50 | 6 | No |
| Pier 2 Crows | 1,000 | 100 | 10 | No |

Blue jays start on **Feed**. Sparrows and crows use **Scheduled**. A fixed group command keeps the population together. **Automatic** and **Scheduled** allow dispersal. Scheduled requires a valid routine. Scheduled Sleep brings the groups together immediately after active visits finish. An individual request affects only its current group.

### Configure Dispersal

Edit **Dispersal** on the spawner before Play Mode. Use **Flocking** on the species and enable **Use Habitats**. Independent birds, local flight and ground herds retain their existing behavior.

| Setting | Pier 2 value | Effect |
| --- | ---: | --- |
| Group Size | See above | Maximum birds per group. Zero or a value at least as large as Count disables splitting. Groups differ by at most one bird. |
| Minutes After Sunrise | 0 for sparrows and crows, 60 for blue jays | Begin splitting at sunrise or one hour later. |
| Minutes Before Sunset | 45 for sparrows, 90 for crows and blue jays | Begin gathering at 17:15 or 16:30 with sunset at 18:00. |

The island clock controls transitions. If the offsets leave no daytime window, birds stay together. A time jump selects the current phase. During a change of membership, new landings pause until existing visits and takeoffs finish. The Inspector shows **finishing visits** during this delay.

**Daytime.** Each group has its own guide, habitat reservation and need votes. Groups prefer vacant compatible sites. Multiple groups can share a destination when there are fewer suitable sites than groups. The schedule, home roost and visual pool belong to the population. Each bird keeps its entity, slot, position and needs.

**Evening.** Birds return to one guide and fly toward a shared Perch or Rest site, preferring a site other than home. They circle above the site until the scheduled return to the roost or, in Automatic, until sunset. Individual commands and critical needs can interrupt gathering. If no staging site can fit the population, the normal habitat search continues. To send birds to the home roost, schedule **Sleep** or issue it manually. Automatic does not schedule bedtime.

## Phase 7.4 — Sparrow and crow routines

**Start here.** Open the Birds SubScene under **== WILDLIFE ==**. Enable **Pier 2 Sparrows** or **Pier 2 Crows** before entering Play Mode. Both are disabled in the saved scene. Keep **Activity → Scheduled**. Select the spawner to compare **Scheduled activity** and **Preferred habitat** with **Destinations** and **Inspect member**. Advance the island clock and allow time for takeoff and travel.

The two species use [SparrowDailyRoutine.asset](../../Assets/_Game/Environment/Wildlife/Schedules/SparrowDailyRoutine.asset) and [CrowDailyRoutine.asset](../../Assets/_Game/Environment/Wildlife/Schedules/CrowDailyRoutine.asset). These examples assume sunrise at 06:00 and sunset at 18:00.

| Period | Sparrows | Crows |
| --- | --- | --- |
| Wake | 05:40 perch at East Roost | 05:30 perch at Memorial Gardens Pine Roost |
| Morning | 06:00 feed on the waterfront | 06:00 feed on the waterfront, 09:00 forage along South Market Street |
| Late morning | 08:30 drink, 09:00 dust bathe, 09:30 feed in Memorial Gardens | 10:30 perch around South Market Street |
| Midday | 11:00 preen, 12:00 rest in the gardens | 12:00 rest downtown |
| Afternoon | 13:30 dust bathe, 14:00 feed in the gardens | 14:00 forage near East Houses |
| Evening meal | 16:00 waterfront | 15:30 waterfront |
| Gather | 17:15 fly above Pier 2 Rest Area | 16:30 fly together above Downtown Evening Gathering |
| Settle | 17:40 return to East Roost | 17:45 return to the pine grove |
| Sleep | 18:10 until wake | 18:30 until wake |

**Customize the routine.** Edit **Entries** on the schedule asset. Sunrise and sunset offsets move with the island clock. Daylight percentages scale with day length. **Preferred Habitat** ranks sites with the matching **Wildlife Habitat Authoring → Kind** first. Choose **Any** for normal selection. **Staging** keeps the flock airborne during the gathering window. **Roost** ends gathering and prioritizes **Home Roost**. Permissions, capacity and species restrictions still apply. If a preferred site is unavailable, the flock can use another compatible site.

**Call Rate** multiplies the rate of the existing pooled calls. Zero and 1 use normal timing. Rest periods reduce calls. Crow gathering uses 2× timing with the same volume and voice limit. Sleeping birds are silent. Scheduled sleep keeps a landed bird asleep past **Stay Seconds** until wake-up or an interruption. Commands, urgent needs and a lost reservation can interrupt the routine.

**Habitat markers** define search areas. Birds still need a clear approach and solid collider to land. The garden drinking spot represents water access and reuses the peck animation. No water mesh, tree sockets or rooftop animations are required. A habitat name does not guarantee a specific landing surface.

## Phase 7.5 — Routine continuity and checkpoints

### Inspect a running routine

Select an active **Bird Spawner Authoring** or **Herd Authoring** in Play Mode. **Scheduled activity** shows the group's current clock entry. **Next transition** includes the target habitat and marks entries on the next day. **Time remaining** shows game minutes and estimated simulation seconds, accounting for different day and night speeds.

**Current Activity** counts what the animals are doing. **Decision reasons** counts members following a schedule, manual command, automatic choice or critical need. **Destinations** identifies each active route. A flock can leave early, gather, wait for visits to finish or divert for a critical need. Select **Inspect member** to compare one animal's current behavior with its needs and the group plan.

### Change the clock

In **Game Time Controller → Live clock**, use the slider or a time button to pause and seek directly. Click **Resume time** to continue. A seek resolves the current window without replaying earlier activities. Animals still travel normally and complete safe takeoffs. Clock pause leaves movement, needs and visit timers running. Pause Play Mode to freeze the simulation.

Gameplay code can use `SetTime` for a silent seek or `AdvanceMinutes` and `AdvanceHours` to dispatch crossed clock events. Schedules resolve the final window. Changes to sunrise, sunset, schedule, seed or permissions invalidate the corresponding cached decision.

### Save and reload

1. Wait until the Birds SubScene and herd members have loaded. In Play Mode, select **Game Time Controller → Wildlife checkpoint → Save routines** and choose a JSON file.
2. Change the clock and a group command, or restart Play Mode with the same active populations.
3. Select **Load routines** and choose the file. Check the day, time, running state, group command and member needs. Allow gameplay to advance for route and Inspector updates.

The checkpoint records elapsed days, fractional time, clock running state, group commands and permissions, and each member's hunger, thirst, fatigue and active need. Populations match by species and schedule name, territory, seed and starting position. Members match by permanent slot. A different day length or mismatched roster prevents the restore. Restore with the same active spawners and member slots. Unique seeds distinguish colocated groups.

This is a wildlife checkpoint. It does not save the player, transforms, animations, paths, pending individual commands or the entire world. The simulation uses current daylight settings and resolves routes and reservations from the restored plan. Existing individual overrides still apply. Runtime code can embed the JSON returned by `GameTimeController.CaptureRoutineCheckpoint()` and pass it to `RestoreRoutineCheckpoint(json)` after populations load.

### Repeatable checks

In **Window → General → Test Runner → EditMode**, run **WildlifeRoutineTests**. The tests cover three days starting at noon, fractional clock restoration, permissions, daylight edits, checkpoint loading with new entity IDs and rejection of changed slots. In Play Mode, also confirm flight and landing behavior across the morning split, midday rest, evening reunion and overnight sleep.

## Phases 8, 8.0.1 and 8.0.2 — Threats and alarms

**Try it at Pier 2.** Enable a flock in the Birds SubScene before entering Play Mode. Set the flock or Downtown Goats to **Feed**. Approach slowly, or fire the pistol away from the group. Select **Inspect member** to see **Suspicious**, **Alert**, **Startled**, **Fleeing** or **Regrouping**. Leave the area to let the animals settle. A gunshot can interrupt sleep even when it misses. Hits affect individual animals. See [bird death and cleanup](#phase-82--bird-death-and-cleanup).

### Tune a species

Select the species asset in **Wildlife → Birds → Species** or **Wildlife → Goats**. Expand **Threats**. Re-enter Play Mode after edits because each animal copies its settings at spawn. Distances are in metres. Timers use simulation seconds, independent of the island clock.

| Setting | Sparrow | Crow | Goat | Effect |
| --- | ---: | ---: | ---: | --- |
| Player Radius | 8 | 11 | 6 | Base range for vision and movement noise. Zero disables both. |
| Sight Multiplier | 1 | 1.1 | 0.9 | Scales visual range. Zero disables sight. |
| Field Of View | 300° | 280° | 320° | Total horizontal viewing angle about the animal’s forward axis. Use 360° for all directions. |
| Eye Height | 0.10 m | 0.22 m | 0.85 m | Vertical offset from the simulated position to the start of each sight ray. |
| Hearing Multiplier | 1 | 1.25 | 1 | Scales movement noise, gunshot and explosion ranges. Zero disables direct hearing. |
| Confirm Seconds | 1.2 | 1.6 | 2 | Time from calm to confirmed danger at the edge of detection range. |
| Forget Seconds | 2 | 3 | 4 | Time to lose 100 percentage points of unconfirmed awareness. |
| Startle Seconds | 0 | 0 | 0.35 | Initial pause before a ground animal runs. Birds begin takeoff immediately. |
| Escape Distance | 19 | 30 | 17 | Preferred distance to an escape target. |
| Spread Degrees | 75 | 18 | 12 | Maximum deviation to either side of the direction away from danger. |
| Escape Seconds | 4 | 6 | 5 | Time to flee. Bird takeoff has its own time allowance. |
| Recovery Seconds | 3 | 10 | 7 | Delay before normal activities can restart. |
| Alarm Radius | 20 | 42 | 32 | Range for warning members of the current group. Zero disables alarms. |

Animals keep their schedule and manual commands. Birds finish a hop, reverse an approach or leave their perch before flying away. They retain obstacle avoidance and separation, then follow the current group route. Ground animals release their habitat, stand and use the species **Run** speed. If the direct route fails, they try shorter and angled routes. If all fail, they wait, warn in the Console and retry. The configured travel gait remains unchanged.

A new shot renews escape without another startle pause. A player still within range can trigger another escape during recovery. Once safe, animals use the current command, needs and schedule window. They do not replay missed schedule entries.

### Alarm calls and stealth

One witness per group can call every three seconds. Only nearby members of that group respond. They cannot pass the alarm along. Up to eight alarm voices can play at once. Assign **Alarm Calls** on the species asset to use dedicated clips. An empty list uses existing **Calls** at a slightly higher pitch. The goat uses a synthesized placeholder, **GoatAlarm.wav**. Replace it through **Alarm Calls**. **Volume** controls playback. Muting clips leaves the group response enabled.

When the player approaches, a nearby idle or patrolling enemy can investigate the caller's position. Hearing range is capped by both **Alarm Radius** and **Audible Range**. Gunfire and explosions use their original sound events for NPCs. Sound travels through walls in this phase.

## Phase 8.0.3 — Traversal and species perception

**Tune the player.** Select the player and expand **FPS Movement → Traversal detectability**. Each state has visibility and noise settings at rest and in motion. Values are multipliers. A value of zero makes that channel undetectable. The state blends the settings using measured speed as a fraction of its full speed. Holding a movement key against a wall does not produce full movement noise.

| State | Visibility at rest → moving | Noise at rest → moving |
| --- | ---: | ---: |
| Walking | 0.4 → 1 | 0 → 0.5 |
| Crouching | 0.15 → 0.5 | 0 → 0.2 |
| Sprinting | 0.4 → 1.2 | 0 → 1.5 |
| Climbing | 0.7 → 1 | 0 → 0.7 |
| Airborne | 1 → 1.2 | 0 → 0 |

Ground and airborne states use horizontal speed. Climbing uses actual travel along the ladder relative to normal climbing speed. The player emits no continuous noise while airborne by default. Ground and ladder movement noise uses [timed contacts](#phase-806--footsteps-and-surface-noise).

**Tune the observer.** On the species asset, open **Threats**. Sight range equals Player Radius × Sight Multiplier × Visibility. Footstep hearing range equals Player Radius × Hearing Multiplier × Movement Noise × Surface Multiplier. Either sense can build awareness and trigger escape. Sight uses the player position and footsteps use the contact point. The table gives maximum open-ground ranges on dirt during a footfall, with the animal facing the player.

| Player motion | Sparrow | Crow | Goat |
| --- | ---: | ---: | ---: |
| Crouched and still | 1.2 m | 1.82 m | 0.81 m |
| Crouch walking | 4 m | 6.05 m | 2.7 m |
| Walking | 8 m | 12.1 m | 5.4 m |
| Sprinting | 12 m | 20.63 m | 9 m |

Moving rows assume full speed. To measure direct detection, use one animal or turn off **Group Alarms** in WildlifeTesting. Otherwise, nearby group members may flee after another animal warns them. Start outside detection range for each attempt and let the animal recover. Gunshots and explosions still use their own ranges multiplied by Hearing Multiplier, regardless of player stance.

**Extend detection.** The shared `IDetectable` interface exposes a read-only `DetectionSignature`. FPSMovement selects a `TraversalState` and supplies measured speed. The threat system samples the signature once per update and evaluates it for each animal. Add a traversal profile or override `Sample` for custom behavior. No observer changes are required. Only the player is registered for continuous detection in this phase.

## Phase 8.0.4 — Vision and concealment

Under **Threats**, tune **Field Of View** and **Eye Height** on each species asset before Play Mode. The angle follows the simulated body heading. Eye height stays fixed when the animal lowers its head. Hearing works in every direction, including behind walls.

Each animal gets a sight check every third simulation update. The system skips animals outside sight range or facing away, then batches rays to the center and upper part of the player's Character Controller. Both points lower when the player crouches.

| Clear points | Sight range |
| --- | --- |
| Both | Full range |
| One | Half range |
| Neither | No direct sight |

Use solid colliders for walls, terrain and trunks. Sight ignores triggers and the Player, Wildlife, Water and Ignore Raycast layers.

**Add soft cover** by placing an empty GameObject in a shrub or tall grass. Add **Wildlife Concealment**. Position, rotate and scale the green wire box around the hiding area. No collider is required. When the player's capsule center is inside, **Visibility Multiplier** scales sight range. The default is 0.5. Zero hides the player from sight. Overlapping boxes use the lowest multiplier. A box between the player and animal has no effect unless it contains the player. Existing decorative vegetation has no automatic concealment.

**Test vision** in WildlifeTesting using the [range controls](#range-controls). Select one group, leave **Sight** on and turn **Hearing** and **Group Alarms** off. Compare front and rear approaches, then repeat with a solid cube between you and the animal. Switch to hearing only and sprint behind the wall.

## Phase 8.0.5 — Suspicion and alertness

Press **Home** in WildlifeTesting. Select **Goat**, set **Feed**, turn on **Fear** and **Detection**, and turn off **Group Alarms**. For a controlled trial, use one goat. Walk near the edge of its detection range and watch the percentage. Back away before it reaches 100%. Repeat and stay in range to trigger escape.

| Awareness | Response |
| --- | --- |
| 0% | Calm. Continue the current activity. |
| Above 0% and below 40% | Suspicious. Continue the activity while tracking the last cue. |
| 40% to below 100% | Alert. Feeding or drinking goats stop, raise their heads and turn toward the last cue. They retain their habitat slot. Birds continue their current activity. |
| 100% | Confirm danger, clear the meter and start the existing escape and group alarm sequence. |

Each animal uses the strongest cue relative to its range. A nearby footstep can outweigh a distant visual cue. The latest sight sample applies between staggered checks. Both senses together count as one cue. Confirmation time decreases linearly from **Confirm Seconds** at the outer edge to zero at one quarter of the effective range. At closer distances, detection confirms immediately.

When cues stop, awareness fades at a constant rate. A goat at 50% takes two seconds to calm with **Forget Seconds** set to four. It resumes feeding below 40%. A new cue can build on the remaining awareness. Turn **Fear** off to clear awareness immediately.

Audible gunshots, explosions and relayed group warnings bypass suspicion. **Startle Seconds** still applies after confirmation. **Recovery Seconds** controls regrouping after escape. Tune these values under [Threats](#tune-a-species).

## Phase 8.0.6 — Footsteps and surface noise

In **WildlifeTesting**, eight colored lanes appear ahead of spawn at Play Mode startup. Press **Home**, select **Goat** and turn on **Detection** and **Hearing**. Disable **Sight** and **Group Alarms**. Leave **Fear** off to compare ranges without moving the herd. Close the panel and walk straight along each strip. The pink ring pulses on contact. Turn Fear on to check awareness.

| Lane from left to right | Noise multiplier | Goat hearing at full walking speed |
| --- | ---: | ---: |
| Grass | 0.6× | 1.8 m |
| Sand | 0.7× | 2.1 m |
| Dirt | 1.0× | 3.0 m |
| Concrete | 1.1× | 3.3 m |
| Gravel | 1.3× | 3.9 m |
| Wood | 1.5× | 4.5 m |
| Metal | 1.8× | 5.4 m |
| Shallow water | 2.0× | 6.0 m |

**Tune the player.** Select **Player → Footstep Audio → Noise** to change these multipliers. **Contact Seconds** defaults to 0.28 simulation seconds. The latest contact replaces the previous one and stays at its original position until expiry. A landing uses at least **Landing Noise** (default 1) before surface scaling. Ladder boot contacts use metal. Hand grips only play audio. **FPS Movement** still controls movement noise by traversal state and measured speed. Rest noise remains continuous. Muting the Audio Source or removing a clip does not mute detection.

**Assign a surface.** Set **Surface Identifier → Surface Type** on the solid collider or a parent. Explicit tags take priority. Otherwise a solid Water layer hit uses shallow water. Terrain uses the dominant painted layer. Grass and heather map to grass, pebbles and rocks to gravel, sand to sand, tidal pools to shallow water and pavement to concrete. Other terrain uses dirt. Untagged solid objects use concrete. Trigger volumes alone do not produce a splash.

The lanes use existing floor material and audio clips. Shallow water simulates sound range only. The lane labels and strips are created by **Footstep Test Lanes** on **Range Floor (100 m)**. The overlay shows the selected animal’s range, so an animal does not have to be inside that range for a comparison.

## Phase 8.1 — Individual bird hits

**Check a hit.** Enable a flock in the Birds SubScene. Enter Play Mode, equip the pistol and select the flock's **Bird Spawner Authoring** component. Aim at a bird's torso. **Flock hits** shows total hits and the number of distinct birds hit. Use **Inspect member** to see a surviving bird’s **Hits**, **Damage** and **Health**. A miss can still startle birds. Only a direct hit increases the counters.

The current pistol asset uses **Fire Range** of 500 m and **Damage Score** of 20. With **Health** set to 40 before spawning, the first hit leaves 20 health and the second kills the bird. Replacing the population or leaving Play Mode resets the totals.

### How targeting works

- Each pooled visual within range of any equipped player or NPC firearm gets one **Wildlife body** trigger. It follows the spine during flight, landing, feeding, perching and sleep. Wings and tail have no separate hitboxes.
- Player aim uses the camera crosshair. NPC aim uses the target position and existing composure-based spread. Both implement `IAimProvider`. Shared `Ballistics` checks barrel clearance and traces the shot from the muzzle. It skips the shooter’s hierarchy and ordinary triggers. Solid cover wins ties.
- The first body intercepts a shot even when the shooter intended to hit someone else. This includes other characters and wildlife. NPCs do not acquire wildlife targets automatically. To test, place a goat between an armed NPC and its target with the player unarmed. Compare the goat’s hit counter with and without solid cover.
- **Wildlife** uses layer 11. Keep that layer reserved for wildlife hitboxes. The spawner excludes it from obstacle and landing masks during baking. No NavMesh rebake is required.
- The hitbox disables and drops its entity binding when the visual leaves all active weapon ranges, returns to the pool or dies. Holstering one weapon leaves other weapons registered. The next placement binds the current world and versioned entity. Shared ballistics calls `IDamageable.TakeDamage` from `SaintAveline.Shared`. Game entities use their existing implementations. AnimalHitbox records hits on the animal's ECS entity and returns the remaining health. Animals without a health threshold return `float.NaN`.

**For new rigs**, BirdVisual uses the distance between the Bip01 Spine and Bip01 Neck bones to size the body. Rigs without both bones use a fallback sphere of radius 0.08 m above the visual origin. Inspect the trigger in Scene view during Play Mode before using a new rig.

## Phase 8.1.1 — Individual goat hits

In **WildlifeTesting**, press **Home**, select **Goat**, turn **Fear** off and enable **Hitboxes**. Press **Home** again and aim at a yellow region. A direct shot with the current pistol adds one hit and 20 damage. A miss can startle the herd when fear is enabled. A miss never adds damage.

Select **== WILDLIFE == → Test Goats → Herd Authoring**. **Herd hits** shows total hits and how many goats were struck. Use **Inspect member** to check each goat. You can also select the individual **Ground Animal**. The same controls work on Downtown Goats and Fishing Village Goats in Game.

- Three torso regions, one neck region and one head region follow the skeleton. Legs, horns and tail have no separate regions. The pistol applies one damage value to the nearest hit, even where regions overlap.
- Changing activity, gait or weapon preserves damage. Removing a living member discards its record. A lethal hit transfers the record to the herd totals. Adding a member back creates a fresh entity. **Reset all wildlife** clears the range counters.
- To adjust the rig, edit **Ground Animal → Hit Regions** on [GrazingGoat.prefab](../../Assets/_Game/Environment/Wildlife/Goats/GrazingGoat.prefab). **Bone** is the exact transform name, **Center** is relative to that bone and **Radius** is in metres. Restart Play Mode after edits. A missing bone logs a warning. If no regions resolve, the animal gets one sphere based on its NavMeshAgent dimensions.

## Phase 8.2 — Bird death and cleanup

**Try it in WildlifeTesting.** Press **Home**, select **Sparrow**, leave four crows and increase **Spawn count** to 20. Disable **Fear**, enable **Hitboxes** and select **Feed**. Close the panel and shoot a feeding bird. The live count drops to 19. **Spawn count** stays at 20. Select **Flight Only** to test an airborne hit.

| Bird Species setting | Default | Effect |
| --- | ---: | --- |
| Health | 20 | Damage needed to kill one bird. Each bird copies this value at spawn. |
| Cleanup Seconds | 8 | Time the body remains after contact. Zero removes it on the next simulation update after landing. |

Edit the species asset before Play Mode. The range and island share these assets. **Bird Spawner Authoring → Survivors** shows living birds, configured count and deaths. **Flock hits** and the range totals include removed birds. **Inspect member** lists survivors only. **Reset all wildlife** restores the starting populations and clears bodies and counters.

- A lethal hit disables the hitbox. The bird stops calling, steering and visiting habitats. It releases its landing spot and one reserved place. Surviving birds keep their entities, needs and damage.
- A perched bird settles where it was hit. An airborne bird retains its velocity, falls under gravity and settles on contact with a supporting surface. On contact the wings fold and the body rolls onto its side. A fall without support times out after 20 seconds.
- Cleanup returns the visual to the pool. Splitting and rejoining count surviving members. An empty flock stays empty until reset, a population rebuild or scene reload. Deaths are local to the running population.

## Phase 8.2.1 — Shared mortality and goat death

**Try it in WildlifeTesting.** Press **Home**, select **Goat**, disable **Fear** and enable **Hitboxes**. Close the panel. Shoot the same goat three times with the standard pistol. Select **Test Goats → Herd Authoring → Inspect member** to check health after each nonlethal hit. Health falls from 60 to 40 to 20. The third hit removes that goat from the live count. With the starting herd, three goats remain.

| Species setting | Birds | Goats |
| --- | ---: | ---: |
| Health | 20 | 60 |
| Cleanup Seconds | 8 | 8 |

Edit **Health** and **Cleanup Seconds** on the species asset before spawning. The range and island use the same [Goat.asset](../../Assets/_Game/Environment/Wildlife/Goats/Goat.asset). **Fear** controls reactions independently of damage.

- A lethal hit disables the goat’s hitboxes and NavMeshAgent, ends its activity and releases its habitat place. The existing posture solver folds the legs, lowers the body and rolls it onto its side. Breathing stops.
- Cleanup starts when the body settles. The scene object remains available for reuse after it becomes inactive. The shared system removes bodies that cannot settle after 20 seconds.
- **Survivors** shows the live count and configured size. **Herd hits** and the Home panel retain damage from dead members. **Inspect member** lists living animals. Changing gait or activity does not restore dead goats. **Reset all wildlife** clears losses and restores the original groups.

**Implementation.** AnimalSpecies supplies health and cleanup time. AnimalDeathSystem detects lethal damage, records losses, removes living components and handles cleanup. BirdDeathSystem handles flight and shared route capacity. GroundDeathSystem stops navigation and directs the ground posture solver. Both use the existing weapon trace and damage interface.

## Phase 8.2.2 — Directional impacts and terrain contact

In **WildlifeTesting**, press **Home**, disable **Fear** and select **Goat → Feed**. Fire the lethal shot from the animal’s left. Reset the range and repeat from its right. The animal should roll away from the incoming shot. The direction of the last hit determines the response. Damage scores and health settings are unchanged.

- **Goats** fold their legs and roll to the side. Shots from the front or rear add a short pitching motion. The spine height follows the ground independently of the roll. The navigation root stays in place.
- **Birds** retain their velocity and receive a small push in the shot direction while airborne. On contact, the existing idle animation folds the wings while the bird rolls over 0.22 seconds. A perched bird checks for support before settling. Cleanup timing starts after settling.
- **Terrain** uses five downward probes at the center, front, rear and sides of the body. The shared DeathSurface helper fits a support plane and raises it over steps. Missing edge samples use the center surface as a reference. The probes ignore triggers, wildlife hitboxes and the Water layer. This does not simulate floating.
- **Nearly head-on or directionless hits** use the animal’s slot to select a consistent roll side. Existing damage calls without direction remain supported.

The range floor is flat. Use the island for slope, stair and shoreline checks. For goats, verify the surface collider is included in **Quadruped Foot Placement → Ground Layers**. The current pose uses the existing skeleton and procedural leg solver. Extreme drops or narrow ledges can still leave parts of the body unsupported.

## Ground travel

### Phase 6.5 — Fishing village goats

In **Game**, select **Fishing Village Goats** and press **F**. The eight goats start on the west side of **Beach village** near (−72, −2.91, −1297). They share the downtown Goat species and GrazingGoat prefab. Select **Herd Authoring → Activity** in Play Mode to direct them.

| Activity | Village destination | Places |
| --- | --- | ---: |
| Feed (default) | Eight beach patches and two patches near the rocks on the dune slope | 10 |
| Rest | Four places under each wooden canopy | 8 |
| Sleep | Shared sleeping ground south of the feeding patches | 8 |
| Drink | Eight access points around the village well | 8 |

**Drink** uses the existing head-down feeding clip without grazing steps. The well represents fresh water. Drinking reduces thirst. The well has no depletion model. **Automatic** selects from permitted activities. It does not follow a timetable.

**Territory** must match on **Herd Authoring** and **Wildlife Habitat Authoring**. Downtown and existing sites use 0. Fishing Village uses 1. A full village site makes the goat wait or find another matching site. Territory limits destination selection, not movement along a path.

Edit markers under **Birds SubScene → Fishing Village Goat Habitats**. Keep the Goat species assigned. Add capacity for all four activities before increasing the herd size. For another independent herd, assign a new territory number to the herd and its sites.

The well, canopies, boulders and navigation obstacles are under **Fishing Village Goat Grounds** in Game. Move the matching markers and obstacle objects with each prop. The herd uses **Medium Quadruped** in cell **0,0**. See [navigation instructions](../AI_NAVMESH.md) for rebaking.

### Downtown goats

In **Game**, select **Downtown Goats** and press **F**. The four [GrazingGoat](../../Assets/_Game/Environment/Wildlife/Goats/GrazingGoat.prefab) instances start near (554, −2.9, −971). Edit **Herd Authoring** once to control them together.

| Setting | Downtown value | Effect |
| --- | --- | --- |
| Species | [Goat](../../Assets/_Game/Environment/Wildlife/Goats/Goat.asset) | Shared speed and social settings. The member prefab supplies the model. |
| Count | 4 | Reuses direct child animals in hierarchy order. Reducing Count disables excess children. Increasing Count reuses them before creating more at runtime. |
| Member Prefab | GrazingGoat | Supplies additional animals when Count exceeds the number of children. |
| Radius | 8 m | Search radius for additional spawn points near the parent. Travel can extend beyond it. |
| Seed | 3127 | Controls placement attempts and solitary choices. |
| Allowed Activities | Feed, Rest, Sleep | Permissions for the herd and its members. Sleep requires a compatible sleeping site. |
| Activity | Feed | Choose Automatic, Scheduled, Feed, Rest or Sleep. |
| Travel Gait | Walk | Select Walk, Trot or Run for the whole herd. |
| Stay Seconds | 0 | Zero keeps the four individual feeding times of 14, 19, 23 and 17 seconds. A positive value sets the duration for new visits. |

**Try a group change.** In Play Mode, change **Activity** from Feed to Rest. Leave Feed and Rest checked under **Allowed Activities**. Each goat releases its patch and seeks a reachable resting site. Switch back to Feed to return to the grazing patches.

**Keep one goat feeding.** Select the child, enable **Ground Animal → Override Activity**, allow Feed and select Feed. With the herd set to Rest, that goat continues feeding. Clear the override to follow the herd again. The downtown grazing sites only support Feed.

The six **Downtown Grazing** markers in the Birds SubScene each accept one goat. More than six feeding goats need additional reachable places. Check NavMesh coverage if an animal waits. The imported clips cover idle, walking, running and feeding.

Set **Activity** to **Sleep** for the walk to **Pier 2 - Rest Area2**, about 200 m away. Allow about three minutes at normal speed. Select **Feed** to return.

### Phase 6.4 — Grazing and loose herding

In Play Mode, select **Downtown Goats → Herd Authoring → Activity → Feed**. Watch **Current Activity**. Each goat eats, raises its head for a short **Grazing step**, then resumes feeding. The goat holds one feeding slot throughout the visit. **Stay Seconds** includes these steps. **Travel Gait** applies to trips between sites.

Edit [Goat.asset](../../Assets/_Game/Environment/Wildlife/Goats/Goat.asset) under **Grazing** before starting Play Mode. The animal copies these values when it joins the herd.

| Setting | Goat default | Effect |
| --- | ---: | --- |
| Step Speed | 0.65 m/s | Local walking speed. Set to zero for stationary feeding. |
| Step Distance | 0.95 m | Requested step length. The patch edge, stopping distance and terrain limit actual movement. |
| Bite Seconds | 3.5 s | Pause between steps. Each goat varies this by ±30%. Short visits may end before a step. |

The six downtown patches each have a 1.25 m radius. [GrazingCycle](../../Assets/_Game/Environment/Wildlife/Movement/Ground/GrazingCycle.cs) uses the existing group steering to bias steps toward nearby herd members and away from crowding. Adjust **Neighbor Radius**, **Cohesion**, **Personal Space** and **Separation** in the group settings. Solitary members still avoid crowding.

A goat tries up to three nearby points per pause. It must have a direct walkable path inside the patch. If no point works, the goat continues eating. If you only see stationary feeding, check the patch radius, nearby obstacles, visit duration and Step Speed. No new markers or NavMesh bake are required.

### Phase 6.2 — Procedural hoof placement

Select **Downtown Goats → Grazing Goat 1 → Quadruped Foot Placement** in Play Mode. Compare **Weight** at 0 and 1 on the same slope. Edit [GrazingGoat.prefab](../../Assets/_Game/Environment/Wildlife/Goats/GrazingGoat.prefab) to tune the defaults for existing and spawned goats. No NavMesh rebake is required.

The NavMesh agent moves the animal. Ground Feeding Visual blends the imported clips. After animation, [QuadrupedFootPlacement](../../Assets/_Game/Scripts/Environment/QuadrupedFootPlacement.cs) samples the ground under each hoof, adjusts skeleton height within leg reach and uses the existing two-bone solver. A planted hoof holds its position within the plant radius. The walk and run clips supply hoof lift. During a trot, the solver lifts diagonal pairs. A missing ground hit fades that leg back to animation. Disabling the component restores the original pose.

| Inspector setting | Default | Effect |
| --- | --- | --- |
| Ground Layers | Default, NavFloor | Include solid ground colliders. Exclude the animal's own colliders. Triggers are ignored. |
| Probe Range | 0.35 m | Search this far above and below the navigation root. Reduce it if hooves pick up nearby ledges. |
| Lift Height | 0.065 m | Animated sole height at which the hoof fully releases its horizontal hold. Lower it if a step drags. |
| Plant Radius | 0.12 m | Maximum horizontal correction. Reduce it if the leg reaches too far during turns. |
| Body Travel | 0.18 m | Maximum vertical adjustment of the skeleton. |
| Blend Seconds | 0.08 s | Smoothing time for contact, slope alignment and body height. |
| Weight | 1 | Set to 0 for the original pose or 1 for full correction. |

**Other rigs** — Attach the component at ground level above the skeleton. It finds the body by the suffix `_ROOTSHJnt` and the four toe bones by suffixes such as `_l_FrontLeg_ToeSHJnt`. Each leg must follow Hip → Knee1 → Knee2 → Ankle → Ball → Toe. The solver preserves the animated second knee bend. A missing chain disables hoof placement and logs a warning. Check [rig compatibility](ANIMAL_RIGS.md) before reuse.

### Phases 6.2.1 and 6.2.2 — Rest, sleep and wake

In Play Mode, set **Downtown Goats → Herd Authoring → Activity** to **Sleep**. Allow Sleep, Rest and Feed. After the goats arrive at **Pier 2 - Rest Area2**, try **Rest**, **Sleep**, then **Feed**.

| Command | Expected behavior |
| --- | --- |
| Rest | The goat stops at a compatible site, bends its forelegs first and settles with its head up. |
| Sleep | The goat folds its legs, then lowers its head. Breathing continues while lying down. |
| Rest ↔ Sleep | If the occupied site allows both activities, the goat keeps its place and changes head position. |
| Feed | The goat raises its head, unfolds its legs and stands before walking. A new rest request during wake-up can reverse the movement. |

**Stay Seconds** starts counting once the pose settles. A fixed rest or sleep visit renews in place if there is no other compatible site. Automatic activity selection can choose a different visit.

Tune **Quadruped Foot Placement** on the shared goat prefab. **Weight** controls standing hoof correction. Disabling the component also disables reclining.

| Setting | Goat default | Purpose |
| --- | --- | --- |
| Fold Seconds | 1.6 s | Time to kneel and lie down, or to stand up. |
| Head Seconds | 0.8 s | Time to lower or raise the head. |
| Rest Height | 0.433 m | Height of the skeleton root above the support plane when lying down. |
| Sleep Angle | 64° | Additional downward neck rotation during sleep. |

[GroundPosture](../../Assets/_Game/Environment/Wildlife/Movement/Ground/GroundPosture.cs) controls transition timing. Its quadruped implementation reuses the idle clip, leg solver and ground layers. The folded pose follows the ground normal under the body. Use an even resting patch away from ledges. Other rigs need compatible leg chains and a neck bone ending in `_Neck_01SHJnt` for the head movement. No new animation clips or NavMesh bake are required.

### Phase 6.3 — Walk, trot and run

In Play Mode, select **Downtown Goats → Herd Authoring**. Set **Activity** to **Sleep** to start the trip to Pier 2. Change **Travel Gait** while the herd moves. The goats keep their destinations. A gait change alone leaves resting or feeding animals in place. For a standalone animal, set **Ground Animal → Travel Gait**. Herd members follow the herd pace even with an activity override.

| Travel Gait | Goat species speed | Stride on GrazingGoat | Motion |
| --- | ---: | ---: | --- |
| Walk | 1.2 m/s | 1.12 m | Imported walk cycle |
| Trot | 2.6 m/s | 1.35 m | Walk cycle with alternating diagonal hoof pairs |
| Run | 5.2 m/s | 2.25 m | Imported run cycle |

Set **Walk Speed**, **Trot Speed** and **Run Speed** in increasing order on the **Goat** species asset. These are target speeds. Herd spacing, acceleration, turns and braking affect actual speed. The animation follows measured speed through each transition.

On **GrazingGoat → Ground Feeding Visual**, stride is the distance traveled per full cycle. Increase it for fewer steps per meter. Set **Quadruped Foot Placement → Trot Lift** to adjust swing height (default 0.12 m). The diagonal trot needs active hoof placement and ground contact. A missing Run clip falls back to Walk. Keep root motion off. No NavMesh rebake is required.

### Phases 6.3.1–6.3.3 — Ground animal states

Keep using **Herd Authoring → Activity** to select a destination and **Travel Gait** to set the pace. The Inspector shows **Traveling** while following a route. A goat that holds its sleeping site while it wakes shows **Standing up**. The activity timer starts counting once the goat settles.

| Layer | Responsibility |
| --- | --- |
| [AnimalActivityState](../../Assets/_Game/Environment/Wildlife/Activities/AnimalActivityState.cs) | Idle, feeding, drinking, resting and sleeping share the visit timer contract. Sleeping inherits the resting rules and adds head lowering. |
| [GroundMovementState](../../Assets/_Game/Environment/Wildlife/Movement/Ground/GroundMovementState.cs) | Stationary waits for the animal to stand and for a site to become available. Traveling steers, detects blocked routes and stops on arrival. |
| [GroundAnimationBlend](../../Assets/_Game/Environment/Wildlife/Presentation/GroundAnimationBlend.cs) | Combines measured speed, feeding weight and posture into a stride phase and clip weights. Ground Feeding Visual applies them to the existing clips. |

For example, selecting **Sleep** while feeding ends the feeding visit. The goat travels upright, stops at the sleeping site, folds its legs and lowers its head. Selecting **Rest** at a compatible site raises the head in place. Selecting **Feed** starts the return trip after the goat stands.

**Extending the system.** Keep shared states free of animal-specific data. Each traveler owns its visit timer and route. ECS tracks the reservation. Each visual owns its blend values. To add a ground activity, update the command and permission mappings, register the state in `AnimalActivityState.For` and define its visit and pose rules. Add a movement state only for a new way to travel. Birds retain their ECS flight and activity systems.

### Phase 6.1.4 — Shared navigation

Choose a **Profile** on the Ground Species asset. Match the prefab's Nav Mesh Agent type to that profile so it can bind when spawned. The profile references the Unity agent settings. Edit dimensions under **Window → AI → Navigation → Agents**. Leave Profile empty to use the prefab's navigation settings.

| Profile | Radius | Height | Slope | Step |
| --- | ---: | ---: | ---: | ---: |
| Humanoid | 0.25 m | 2 m | 60° | 0.50 m |
| Small Quadruped | 0.20 m | 0.50 m | 45° | 0.25 m |
| Medium Quadruped | 0.46 m | 1.35 m | 40° | 0.35 m |
| Large Quadruped | 0.75 m | 2.20 m | 30° | 0.40 m |

### Phase 6.1.6 — Navigation by zone

In **Game → AI Navigation**, expand a NavMeshZone to see its four agent surfaces. Each surface has a separate asset. Use **Tools → Saint Aveline → Rebake Game Navigation** to rebuild the affected zones and check crossings. For goats, select **Medium Quadruped**. See [AI navigation](../AI_NAVMESH.md) for coverage, boundary rules and troubleshooting.

**Customize travel**

Edit **Goat → Preferences** before entering Play Mode. Lower costs favor an area. Set **Prohibited** to exclude it. Costs apply per agent. No bake is needed for cost changes. Goats use Medium Quadruped and prefer grassland and rock (1) over beach and dirt roads (1.5), forest (2), paved roads (3) and shallow water (4). Building Interior is prohibited wherever marked.

Terrain defaults to Grassland. The tool samples 12 m cells using dominant layer and texture names for sand, beach, rock and cliff. Four or more terrain tree instances indicate Forest. Slopes of at least 25° indicate Rocky Terrain. Water near the −5 m sea level takes priority. The bake floor excludes deeper seabed. Road collider or mesh names containing road or asphalt indicate Paved Road, with dirt or gravel indicating Dirt Road. Classification is approximate, especially at shorelines and where roads overlap terrain volumes.

Place **NavMesh Modifier Volume** components over interiors or misclassified regions. Choose **Area Type**, set the affected agents, fit the volume to the walking surface and rebake. These volumes are applied after automatic classification. Avoid overlapping manual overrides.

For a second herd, duplicate the parent, move it, change Seed and place compatible habitats nearby. A Ground Animal outside a herd retains individual settings. Keep the herd and its direct child models in the main scene.

### Set up a two-site test

1. In the Project window, choose **Create → Wildlife → Ground Species**. Name the species **Ground Test** and assign the **Medium Quadruped** profile.
2. In the main **Game** scene, place an instance of [goat_prefab](../../Assets/Animal%20pack%20deluxe/Prefabs/goat_prefab.prefab) on a walkable section of the Medium Quadruped NavMesh. Keep **Apply Root Motion** off. Leave the source prefab unchanged.
3. Add **Ground Animal** to the instance root and assign **Ground Test**. Unity adds **Nav Mesh Agent**. Select Medium Quadruped and allow Walkable and the terrain areas used by both sites. Set the agent radius and height to fit the model. Use a stopping distance of 0.2 m.
4. Open the **Birds** SubScene for editing. Create two empty GameObjects with **Wildlife Habitat Authoring** about 15 m apart on the same connected NavMesh. Place each center at ground level. Give both a radius of 3 m, capacity of 1 and the **Ground Test** species. Set one to **Feed** and the other to **Rest**. Empty species lists also admit ground animals.
5. Set **Stay Seconds** to 3 on the animal, save and enter Play Mode. Select the animal with Scene gizmos on. A cyan line shows the active path. Expect the model to move, turn and pause. The raw model needs Quadruped Foot Placement for terrain correction.

Keep the model in the main scene so its MonoBehaviour runs. Habitat markers belong in a loaded SubScene for baking. The downtown goats use Medium Quadruped. This standalone test uses Humanoid.

| Setting | Default | Purpose |
| --- | ---: | --- |
| Ground Species → Walk Speed | 1.4 m/s | Target walking speed |
| Trot Speed | 2.6 m/s | Target trotting speed |
| Run Speed | 5.2 m/s | Target running speed |
| Acceleration | 3 m/s² | Speed change |
| Turn Speed | 180°/s | Angular speed |
| Ground Animal → Allowed Activities | Feed, Rest | Applies to standalone animals and individual overrides |
| Stay Seconds | 10 s | Time at a site after arrival |
| Sample Distance | 2 m | Maximum search distance from the marker center to the NavMesh |

The registry prefers another site with a different activity. A full, incompatible or unreachable site consumes no slot. The animal reserves space during travel and releases it on departure or cancellation. After five seconds without progress it gives up the path. Failed searches retry after two seconds. Disabling the animal removes its entity and frees the slot on the next registry update.

If the animal stands still, check NavMesh coverage under the animal and both marker centers. Check the agent type, allowed areas and habitat capacity. The destination must lie inside the radius. Use baked obstacles or carving NavMesh obstacles to test detours. Routes require continuous walkable ground. Mark water and unsafe slopes as unwalkable when baking.

### Extend ground movement

Derive profiles from `GroundSpecies` and override `Configure` for different movement settings. `GroundTraveler` uses `IGroundRoute` for movement and the shared `ActivityState` for timing. `NavMeshRoute` implements the walking contract. The registry accepts an optional `IHabitatRoute` so birds can continue selecting sites without a ground path.

## Managing birds

Each spawner controls one population. A shared [species asset](../../Assets/_Game/Environment/Wildlife/Birds/Species) defines how that species looks, flies and sounds. Birds change course before reaching each destination, slow down in sharp turns and bank into the turn.

## Change the birds at Pier 2

1. Outside Play Mode, open `Game.unity` and open the **Birds** SubScene for editing.
2. Select **Pier 2 Sparrows** or **Pier 2 Crows**. Edit **Bird Spawner Authoring** to change that flock.
3. To change speed, select the asset in **Species** and edit **Speed** in its Inspector. This changes every flock using that asset. Duplicate the asset and assign the copy if only one flock should change.
4. Save the [SubScene](../../Assets/_Game/Environment/Wildlife/Birds/Scenes/Birds.unity) and project assets. Enter Play Mode.

| Spawner | Profile | Scene count | Radius | Height above center | Horizontal speed |
| --- | --- | ---: | ---: | ---: | ---: |
| Pier 2 Sparrows | [Sparrow](../../Assets/_Game/Environment/Wildlife/Birds/Species/Sparrow.asset) | 300 | 50 m | 3–55 m | 3–6 m/s |
| Pier 2 Crows | [Crow](../../Assets/_Game/Environment/Wildlife/Birds/Species/Crow.asset) | 1,000 | 32 m | 10–22 m | 5–9 m/s |

The saved scene has **Pier 2 Bluejays** active with 200 birds. Sparrows and crows are disabled. For a smaller test, reduce Count and set Dispersal → Group Size below Count.

## Spawner settings

| Setting | Effect |
| --- | --- |
| Transform → Position | World center of the flight area. Check for buildings and high terrain before placing a flock. |
| Entity Prefab | Keep [BirdEntity](../../Assets/_Game/Environment/Wildlife/Birds/Prefabs/BirdEntity.prefab) for all current species. It supplies the ECS components. |
| Species | Shared appearance, movement and audio settings. Each spawner entity identifies its own flock, including when two flocks share a species. |
| Count | Number of birds. Zero removes the flock's birds and silences calls. Inactive visuals remain pooled for reuse. |
| Radius | Initial horizontal limit in metres, minimum 1. A reserved habitat supplies its own radius. Birds choose destinations inside this circle and steer inward near the boundary. Increase Radius for longer flights and wider turns. |
| Seed | Positive integer for repeatable random choices. Neighbors and physics can change the resulting path. Use a different seed for each new flock to avoid synchronized movement. |
| Use Habitats | On for the three Pier 2 populations. Off by default for new spawners. Turn it off for local flight and visits around the spawner. |
| Home Roost | Optional habitat to try first for Sleep. The usual species, activity and capacity limits apply. |
| Habitat Seconds | Site selection interval, default 90 simulation seconds. The system adds estimated travel time and uses at least the maximum Flight Seconds for the visit window. |
| Obstacles | Layer mask for spawn checks and flight probes. Defaults to normal raycast layers except Water, UI, MinimapLayer and ZoneBoxLayer. Triggers are ignored. |

## Habitats and travel

1. In the **Birds** SubScene, create an empty GameObject. Add **Wildlife Habitat Authoring**. Place it near ground level above suitable terrain. The marker needs no collider. Landing surfaces need colliders.
2. Enable Scene gizmos to see the horizontal radius. Green indicates an enabled marker with positive capacity. Gray indicates a disabled component or zero capacity.
3. Set **Activities** and **Capacity**. Leave **Species** empty to admit all species, or drag in the allowed profile assets. **Groom** permits Preen. **Shelter** ranges from 0 to 1. Higher values favor a site, especially for rest and sleep.
4. Enable **Use Habitats** on the spawner. Assign **Home Roost** from the same SubScene and select **Activity**. Save before entering Play Mode.

| Bird habitat | Radius | Capacity | Activities | Species |
| --- | ---: | ---: | --- | --- |
| East Roost | 45 m | 1,300 | Perch, Groom, Rest, Sleep | Sparrow, Crow |
| South Roost | 36 m | 540 | Perch, Groom, Rest, Sleep | Sparrow, Crow, BlueJay |
| Feeding Ground | 32 m | 1,500 | Feed, Hop | Sparrow, Crow, BlueJay |
| Rest Area | 32 m | 1,500 | Perch, Groom, Rest | Sparrow, BlueJay |
| Waterfront - East Foraging | 32 m | 400 | Feed | Sparrow, Crow |
| Memorial Gardens - Foraging and Water | 38 m | 300 | Hop, Feed, Groom, Rest, Drink, Bathe | Sparrow |
| Memorial Gardens - Pine Roost | 70 m | 1,000 | Perch, Groom, Rest, Sleep | Crow |
| South Market Street - Rooftops | 55 m | 1,000 | Perch, Feed, Rest | Crow |
| East Houses - Foraging | 48 m | 1,000 | Feed | Crow |
| Downtown - Evening Gathering | 55 m | 1,000 | Perch | Crow |

**Saved scene.** Sparrows prefer East Roost, crows prefer the pine grove and blue jays prefer South Roost. Scheduled visits also respect the configured minimum stay.

**To see travel**, enable the crow spawner, set Count to 20, Activity to Automatic, **Habitat Seconds** to 10 and **Flight Seconds** to (2, 4). They can feed or hop at Feeding Ground, then move to a site with other activities. Active visits finish before departure. Fixed activities keep a successful site. If no bird can land during the visit window, the flock tries another compatible site.

Capacity includes birds in flight. Six groups of 50 reserve 50 places each. After reunion, 300 birds require 300 free places at one site. Landing space and reservation capacity are separate limits. If no site qualifies, the flock flies near its spawner and retries twice per second. Check species, capacity, activities and the component checkbox first. If birds reach a site but stay airborne, check **Surfaces**, **Minimum Height** and clearance for approach and departure.

## Landing and ground activities

Select **Pier 2 Sparrows** or **Pier 2 Crows** in the Birds SubScene. Use **Activity** at the top of the Inspector. Expand **Visits** for timings and landing settings. Edit those settings outside Play Mode to avoid a live rebake.

| Setting | Pier 2 sparrows | Pier 2 crows | Effect |
| --- | --- | --- | --- |
| Activity | Scheduled | Scheduled | Select a different activity to repeat it on every visit. Flight Only disables automatic visits. |
| Flight Seconds | 30–75 | 40–90 | Time between takeoff and the next landing attempt. First attempts start at different times from 0.5 seconds up to the maximum. |
| Stay Seconds | 8–20 | 12–30 | Time from touchdown to takeoff. A bird finishes its current hop before leaving. |
| Surfaces | Default, NavFloor | Default, NavFloor | Layers that can support a landing. Nothing disables landing. |
| Minimum Height | −4.9 m | −4.9 m | Lowest permitted world Y. Set this above the local water line. New spawners default to 0 m. |

**To see a landing quickly**, test 10 birds over a broad, flat collider. Set **Activity** to Feed, **Flight Seconds** to (2, 4) and **Stay Seconds** to (8, 10). When using a temporary profile, add it to the site’s Species list or disable Use Habitats. Use a temporary species copy with **Altitude** (4, 7) above a spawner at ground level. The descent takes additional time. Follow a bird with **F** in Scene view.

| Activity | What to look for |
| --- | --- |
| Automatic | Each bird selects an allowed daytime activity from Perch, Hop, Feed, Preen, Rest and any enabled Drink or Bathe options. |
| Perch | Watch the surroundings from a fixed spot. |
| Hop | Turn and hop between two checked footholds. A narrow perch may be unsuitable. |
| Feed | Peck, pause and look up. This animation does not consume food resources. |
| Drink | Use the peck pose at a solid drinking spot. |
| Bathe | Use the preen pose for a dust bath. |
| Preen | Alternate grooming and idle movements. |
| Rest | Remain still with slower idle movements. |
| Sleep | Hold a preening pose and stop calling. Manual visits end after Stay Seconds. Scheduled sleep lasts through the night unless interrupted. |

The system checks up to eight landing candidates per frame across all flocks. It tests the approach and departure paths and reserves space using **Personal Space**. Birds skip triggers, Water-layer surfaces, rigidbodies, steep slopes and occupied spots. A failed attempt leaves the bird in flight for another 2–5 seconds before retrying. Use stationary colliders. The system checks paths when reserving the spot and does not track a moving support.

During a visit, ECS disables flight steering for that bird. It keeps its entity, population, visual and flock membership. After takeoff it resumes the original movement mode within the flight volume. The altitude limits apply to normal flight. Birds can descend below them when landing.

For one bird, call `BirdActivities.Request(entityManager, birdEntity, BirdActivity.Feed)` on the main thread with a live bird entity. Use Perch, Hop, Feed, Drink, Bathe, Preen, Rest or Sleep. Request only a permitted action. A disallowed request throws an argument exception. The latest pending request takes priority over the spawner default, including Flight Only. It waits for an active visit to finish and requires a suitable surface. With habitats enabled, a request can redirect the bird’s current group. Only the requesting bird receives the action. An unavailable request stays pending while the other birds continue their routine.

## Species settings

For ranges, **X** is the minimum and **Y** is the maximum.

| Setting | Effect |
| --- | --- |
| Visual Prefab | Animated model with BirdVisual and a child Animator. Use the shared bird controller for flight, landing and ground animations. Takeoff uses the flight clip. |
| Altitude | Metres above the active habitat or spawner center, independent of ground height. Equal values give level flight. Each destination sets a new target height. |
| Speed | Horizontal m/s. Each flight leg has a new target speed. Birds slow toward the minimum during sharp turns. Minimum 0.1. Try (2, 4) for slower sparrows. |
| Movement Mode | **Flocking** (default) uses a shared route and neighbor steering. **Independent** gives every bird its own destinations and disables all bird-to-bird steering. |
| Obstacle Avoidance | Enabled by default in either mode. Disable it to skip spawn clearance checks and flight probes. Birds can pass through terrain and buildings. |
| Animation Speed | Animator playback multiplier. 1 uses the controller's normal speed. Adjust this to change wingbeats independently of travel speed. |
| Calls | Audio clips selected at random. Each active source follows a calling bird. Empty the list to silence calls. |
| Volume | 0–1. Zero mutes the species. |
| Call Interval | Base seconds between calls for one bird. Lower both values for more frequent calls at every population size. |
| Reply Chance | Probability of a quick answer within a burst. Crow uses 0.8 and other profiles default to 0.35. |
| Audible Range | Distance in metres at which linear attenuation reaches zero. |

### Tune flock calls

Select **Species → Crow**. Start with **Call Interval** (12, 26), **Volume** 0.36 and **Audible Range** 95 m. To hear more exchanges, raise **Reply Chance** toward 1. To hear calls farther away, increase **Audible Range**. Check the mix from the player's position.

Each spawner reuses a pool of 3D sources. Both movement modes use the same audio rules. The table shows active call intervals for a base of (10, 25) seconds. The system scales each endpoint by the species setting and interpolates between population sizes.

| Birds | Maximum simultaneous callers | Active interval (seconds) |
| ---: | ---: | ---: |
| 1 | 1 | 10–25 |
| 10 | 3 | 3–8 |
| 50 | 5 | 1–4 |
| 100 | 8 | 0.5–2 |
| 500 or more | 16 | 0.1–0.8 |

Groups make 3–7 calls and add a pause of 1.5–4 seconds before the next burst. Replies favor the short end of the interval. Pitch and volume vary slightly. A busy caller finishes its clip before calling again. Idle sources stay available, so count playing sources when checking the limit.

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

Expand **Flocking** on the species asset. **Clearance** and **Look Ahead** control obstacle avoidance in both modes. The remaining settings apply only in Flocking mode. Independent birds are excluded from the neighbor grid and can cross other birds. Birds use nearby positions and velocities from the start of the simulation step. A 3D spatial grid limits searches to nearby cells. Each population and each temporary group has its own alignment and cohesion. Separation still applies between groups.

| Control | Sparrow | Crow | Effect |
| --- | ---: | ---: | --- |
| Neighbor Radius | 9 m | 12 m | Search distance for social behavior. Larger values increase the number of neighbors considered. |
| Personal Space | 1 m | 1.8 m | Preferred distance from other birds, including birds in other flocks. |
| Separation | 3 | 3.4 | Strength of steering away from predicted close passes. Zero disables this response. |
| Alignment | 1.5 | 1.25 | How strongly birds follow the shared heading and nearby flockmates. |
| Cohesion | 1.25 | 1 | How strongly birds return to the moving flock and stay near their neighbors. |
| Preferred Group Size | 24 | 9 | Local group size above which cohesion weakens. It does not split one spawner into several flocks. |
| Solitary Chance | 0.05 | 0.18 | Probability at spawn of ignoring alignment, cohesion and attraction. Solitary birds still avoid close passes. |
| Other Species Affinity | −0.55 | −0.15 | Negative steers away, positive attracts and zero disables this preference. Separation still applies. |
| Clearance | 0.35 m | 0.65 m | Radius of the sphere used for spawn checks and obstacle probes. |
| Look Ahead | 1.4 s | 1.7 s | Seconds of travel checked ahead. Increase for faster birds or earlier turns. |

### How a flock turns

In Flocking mode, each active group with at least two birds uses one invisible guide unless all birds are set to fly solo. It uses the same flight rules as a bird with a smaller travel area and a moderate speed. Birds near the front respond first. Those behind turn later and adjust their speed to catch up. Each bird has a loose position within the group and still steers around neighbors and obstacles. Solitary birds choose their own route.

For separate groups that cross paths, use two spawners with different seeds. For a loose flock, lower Cohesion or increase Solitary Chance. Setting both Alignment and Cohesion to zero removes the shared route influence while keeping collision avoidance available.

With Obstacle Avoidance enabled, each bird probes forward and downward using batched physics queries. An urgent obstacle can interrupt a glide and increase the turn rate. The downward probe reaches three clearance radii below the bird's center, plus the probe radius. Leave enough room above terrain and around structures inside the flight area.

Avoidance is steering, not a collision guarantee. Meshes without enabled colliders, excluded layers, narrow gaps, overlapping objects and dense flocks can still produce clipping. If the Console reports obstructed spawns, move the spawner or adjust its height limits. The system retries 12 times before retaining a blocked spawn to preserve Count.

## Add a flock or species

Duplicate a spawner inside the Birds SubScene, rename it, move it and change its seed. Assign Sparrow, Crow, BlueJay, Cardinal, Chickadee, Goldfinch or Robin. Multiple spawners can use the same profile.

To make another species, use **Assets → Create → Saint Aveline → Birds → Species** or duplicate an existing profile. Assign a compatible visual prefab, set the flight ranges and add calls. New behaviors beyond the existing flight and call controls require additional systems.

## Visit tests

1. **Landing and takeoff.** Use the quick test above. Verify foot contact, a smooth climb and a return to normal flight without snapping.
2. **Ground actions.** Repeat the test with each activity. Check that hops end on a surface, including near edges.
3. **Sleep and wake.** Select Sleep and watch a calling bird land. Its calls should stop, then become possible after takeoff.
4. **Blocked surfaces.** Set Surfaces to Nothing, then test a steep or obstructed platform. Birds should stay airborne. Restore a clear platform and check spacing.
5. **Mixed flocks.** Use Automatic with flocking sparrows and independent crows. Check that visitors leave the flight simulation, rejoin their original population and retain their visual slots. Monitor the Profiler and Console.

## Flight and audio tests

Use temporary profile copies. Keep the seed fixed when comparing settings. Filter the Console for `[Wildlife]` to check counts.

1. **Movement modes.** Watch 100 sparrows for 30 seconds in Flocking, then Independent. Look for coordinated banking in Flocking and separate destinations in Independent. Both stay inside the flight area.
2. **Obstacle avoidance.** Place a solid Default-layer cube across the flight path. Test both modes with avoidance on and off. Check for turns or climbs only when enabled. Run one flock of each type together with opposite avoidance settings.
3. **Crow calls.** Compare 1, 10, 100 and 500 crows at the same listening distance. Listen for overlapping answers, moving calls and quiet gaps. Check the active source limits above in the Audio Profiler.
4. **Species and muting.** Run crows and sparrows together. Move outside audible range, then return. Mute one profile, restore it, and change its spawner Count to zero. The other flock should continue calling.
5. **Pooling and cleanup.** Cycle Count from 500 to 10 and back. Check source reuse, stable frame times and GC allocations after warmup. Disable the spawner and check that its flock root and audio disappear. Check the Console for Burst and job errors.

Remove the test cube and restore the original profiles, counts, positions and enabled states after testing.

## Extending wildlife

The `SaintAveline.Wildlife` assembly has no bird dependency. `SaintAveline.Birds` references it. The assembly reference in Movement/Flight keeps flight code in the bird assembly. Keep the Unity metadata files when moving assets.

1. Derive a species profile from `AnimalSpecies` and a visual from `AnimalVisual`. Implement animation speed and override `Silent` if a pose suppresses calls. Reuse `AnimalVisualPool<T>` for each population.
2. Bake an `Animal` on the entity prefab. Its population entity and slot identify it within the current population. Implement `IPopulationSettings<T>` and include each spawn-affecting setting in `Matches`.
3. Derive from `PopulationSystem<T>`. Collect spawners with a typed ECS query and call `Track` once per owner. Initialize the locomotion components in `Initialize`. A solitary animal can omit group components entirely.
4. For social animals, create a `GroupMember` with `AnimalGroup.Member`. Consume its steering in the movement adapter. Use the existing grid.
5. Embed `ActivityState<T>` in an ECS component with an unmanaged activity description. Queue a request, call `Begin` after obtaining a destination, call `Arrive` to start the action timer, then `Advance` and `Complete`. Pending requests survive failed reservations. A new request waits for the active visit to finish. Keep movement queries separate from selection.

For new groups, derive the controller from `AnimalGroupAuthoring<TSpecies>`. It builds the shared `AnimalGroup` settings. `GroupSteeringSystem` evaluates `GroupNeighborhood` once per enabled `GroupMember`. The flight and NavMesh adapters consume that result. The scene herd keeps its authored GameObjects and the bird spawner keeps its baked ECS prefab.

For birds, `BirdDecisionSystem` selects a routine and checks space. `BirdVisitSystem` progresses movement and the active routine. `BirdActivity` preserves the public request and serialized Inspector choices. Both adapters use `ActivityDecision` to limit requests and select a single action.
