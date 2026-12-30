<!-- AI: Track Saint Aveline save and load phases, implementation boundaries and verification steps. -->
# Save and load roadmap

Use **Pause → Save Game → New Save → Save** to name a manual save. Select an existing slot
and choose **Overwrite** to replace it after confirmation. Both menus list the same files.
Select a saved slot in either menu to **Rename** it or **Delete** it and its backup after confirmation.
Use **Load Game → select a slot → Load** from either menu and confirm the scene restart.
Each new manual save includes a preview of the gameplay frame captured before the pause menu opened.
The save browser shows a thumbnail and a larger image for the selected slot. Older saves without
images remain usable and show **No preview available**.
**Saved gameplay state includes playtime, calendar, weather, player position, orientation, health, inventory, equipment, ammunition, traversal, parked and occupied vehicles, fuel, damage, cargo, placed world objects, camera perspective, NPC physical state, NPC inventories, equipment, mental state, relationships and changes to NPC personality and recovery rates.**
Earlier saves without player data use the default spawn and starting health. Saves without inventory data keep the starting items.
Older slots marked **Playtime only** start with the scene clock and weather defaults.
Choose **Main Menu → Continue** to load the newest compatible save directly, without a slot picker or confirmation.
The loading screen shows the selected name. Continue is disabled when no compatible primary save is available.
Loading a game leaves the save files unchanged.

| Done | Phase | Description |
| --- | --- | --- |
| [x] | 1.1 | Select the save browser design. |
| [x] | 1.2 | Implement slot selection, sample previews and details. |
| [x] | 1.3 | Connect the main and pause menus, including Continue, Rename, Delete and Overwrite. |
| [x] | 2.1 | Add IPersistent, stable registration keys, a save manager and validation before restore. |
| [x] | 2.2 | Write versioned JSON files atomically and keep one previous revision per slot. |
| [x] | 2.3.1 | **Metadata and session.** Store the display name, type and scene with the GUID and UTC timestamp. Register game.session to capture and restore elapsed playtime. |
| [x] | 2.3.2 | **Disk catalog.** Replace the sample catalog and mock previews in both menus. Sort primary saves newest first. Skip backups and temporary files. Report damaged or incompatible slots independently. |
| [x] | 2.3.3 | **Save and overwrite.** Create named manual saves, confirm replacements, preserve slot IDs and backups, then refresh and select the written slot. |
| [x] | 2.3.4 | **Rename and delete.** Preserve ID, timestamp and gameplay backup on rename. Confirm deletion and remove the slot and its backup. |
| [x] | 2.3.5 | **Load Game.** Carry the selected GUID across scene changes, wait for participant readiness and restore the session once before resuming. |
| [x] | 2.3.6 | **Continue.** Use the same load flow for the newest compatible save. Disable Continue when none qualify. |
| [x] | 2.4 | Capture gameplay before the pause menu appears. Show thumbnails and a larger selected preview in both menus. Preserve older saves without previews. |
| [x] | 3.1 | **Loading screen layout.** Reuse the full-screen Main Menu and Splash Screen background, cover scaling and menu typography. Add a read-only horizontal slider and a whole-number percentage. |
| [x] | 3.2 | **Progress tracking.** Drive the slider and percentage from one value. Render 0% before loading starts, advance with actual asynchronous progress and reserve 100% for gameplay readiness. Use unscaled time while paused. |
| [x] | 3.3 | **New Game.** Route the existing New Game button through the shared asynchronous scene loader. Keep the screen visible across scene activation and start a fresh session. |
| [x] | 3.4 | **Load Game and Continue.** Use the same screen for Main Menu Load Game, Main Menu Continue and Pause Menu Load Game. Retain the save name and wait for the selected session to finish restoring. |
| [x] | 3.5.1 | **Measure loading stages.** Record real elapsed time and frame gaps to identify where the bar stalls at 90%. |
| [x] | 3.5.2 | **Local timing history.** Store recent successful timings in `loading-history.json` and calculate median durations. |
| [x] | 3.5.3 | **Adaptive progress.** Weight stages by duration. Ease toward each milestone and catch up quickly when work finishes early. |
| [x] | 3.5.4 | **Completion and recovery.** Verify input and duplicate request guards. Show 100% only on success. Clear failed requests, explain the error and return to a usable menu. |
| [x] | 3.6.1 | Measure scene integration, rank startup callbacks and add an optional Editor CPU capture. |
| [x] | 3.6.1.1 | Mark the activation interval, wait for CPU samples and reject frames that do not match the measured gap. |
| [x] | 3.6.1.2 | Compare eight isolated scene variants against two baseline loads in the Editor. |
| [x] | 3.6.2 | Defer baked NavMesh registration and zone crossings until after scene activation. |
| [x] | 3.6.3 | Register tiles in bounded batches. Release ladders, herds and agents after the last tile. |
| [x] | 3.6.4 | Show completed tiles and measure navigation separately in history and benchmarks. |
| [x] | 3.6.5 | Prebake zone crossings in Island Navigation and register saved links during tile startup. |
| [x] | 3.6.6.1 | Measure NavMesh registration by zone and agent profile. Rank the five slowest tiles. |
| [ ] | 3.6.6.2 | Register tiles needed by the player, active NPCs and wildlife first. Defer the rest and keep registered tiles available. |
| [ ] | 3.6.6.3 | Register additional tiles on demand as entities move. Measure gameplay frame gaps and tune preloading. |
| [ ] | 3.6.6.4 | Support distant destinations by preparing routes across zones that have yet to register. |
| [ ] | 3.6.6.5 | Unload unused tiles safely. Protect active routes and verify loading time, memory use and gameplay performance. |
| [x] | 4.1 | Restore calendar and clock alongside existing session playtime. Reuse the existing routine checkpoint logic without duplicating wildlife state. |
| [x] | 4.2 | Restore weather, precipitation and environmental conditions. |
| [x] | 5.1 | Restore player position, body rotation, look pitch and current and maximum health. |
| [x] | 5.2 | Restore inventory, equipment, weapons and ammunition. |
| [x] | 5.3 | Restore traversal, occupied vehicle and camera perspective. |
| [x] | 5.4 | Restore named player waypoints, world markers and friendly NPC Go To destinations. |
| [x] | 6.1 | Restore NPC identity, position, health and death. |
| [x] | 6.2 | Restore NPC inventories and equipment. |
| [x] | 6.3 | Restore NPC mental state, personality changes and recovery rates. Inspect live values in the Editor. |
| [x] | 6.4 | Restore relationships between NPCs and each NPC’s relationship with the player. |
| [x] | 6.4.1 | Inspect live relationships with the keyboard in the Editor mental state overlay. |
| [x] | 6.5 | Restore the NPC behavior stack, targets, patrol and investigation progress, commands and cooldowns. |
| [x] | 7.1 | Restore doors, drawers, gates, manual lights, switches, container pickups and damageable props. |
| [x] | 7.2 | Restore parked and occupied trucks and boats, player driver, fuel, health and cargo. Add fuel consumption and cargo transfers. |
| [x] | 7.2.1 | Share inventory slots, storage and access contracts across characters and vehicles. Separate equipment actions from storage. |
| [x] | 7.2.2 | Validate range, availability, ownership and capacity for the entire transfer before moving items. |
| [x] | 7.2.3 | Reuse the inventory dialog for any storage owner. Show equipment controls only when supported. |
| [x] | 7.2.4 | Open truck inventory with Q at the rear. Keep cab entry separate and allow cargo access on damaged trucks. Retire truck cargo shortcuts once rear access works. |
| [x] | 7.2.5 | Discover nearby trucks from player and friendly NPC dialogs. Measure reach from the cargo access point and verify transfers in both directions. |
| [x] | 7.2.6 | Persist exact cargo slot positions, migrate existing ordered cargo and verify item state, ammunition and ownership across saves. |
| [x] | 7.3 | Restore spawned and dropped pickups and keep collected or destroyed items removed. |
| [ ] | 8.1 | Restore wildlife populations, groups and individual animals. |
| [ ] | 8.2 | Restore wildlife routines, habitats, deaths and awareness. |
| [ ] | 9.1 | Restore missions, objectives and story progression. |
| [ ] | 9.2 | Restore dialogue history, decisions, consequences and world events. |
| [ ] | 10.1 | Implement autosaves and quicksaves. |
| [ ] | 10.2 | Enforce permadeath and save restrictions. |
| [ ] | 11.1 | Migrate older file and component versions. |
| [ ] | 11.2 | Add recovery UI, deeper corruption checks and performance tuning. |
| [ ] | 11.3 | Automate full-game round trips and regression tests in player builds. |

## Phase 2.3 verification

1. Open Save Game with no slots. Verify New Save is selected and blank names cannot be confirmed.
2. Save, restart and open Load Game. Check the name, scene, type, local timestamp and elapsed playtime.
3. Create another save with the same name. Verify a second GUID exists. Overwrite one slot and verify the same slot receives the new timestamp, preview, playtime and world state. Check its backup.
4. Cancel or press Escape during each prompt. Check that selection and pause state are preserved and no files change.
5. Simulate a failed write in an isolated test directory. Verify the prompt remains open, the prior file survives and retry succeeds after correcting the failure.
6. Rename an older save in the Main Menu. Check the new name in the Pause Menu after a restart. Verify its save time, order, slot ID, playtime and backup did not change.
7. Delete one of two identically named slots after checking the confirmation timestamp. Verify only that slot and its backup disappear. Delete the last save and verify Rename and Delete are disabled.
8. In the Main Menu, load the older of two slots with different playtimes. Open Pause → Save Game → New Save and check the live playtime without creating a file. It should include elapsed gameplay since restoration and exclude loading time.
9. Load from the Pause Menu. Verify the saved position (default spawn for legacy slots), movement, physics, sound, cursor lock and no weapon discharge from the confirmation click. Cancel a second load and verify the original session remains paused.
10. With a temporary save list open, remove the selected test file before confirming. Verify the error leaves the menu usable. Reopen the list to refresh it. Start New Game and check that no previous load request is replayed.

11. Create two saves with different playtimes. Restart and choose Continue. Verify the newest save name appears while loading and elapsed playtime resumes. Rename the older save and repeat.
12. Delete the newest slot and return to the Main Menu. Verify Continue loads the next compatible slot. Delete the last compatible slot and verify Continue is disabled.
13. In an isolated test directory, put an incompatible or damaged file ahead of a valid save. Verify Continue skips it. With only backups or temporary files left, Continue must stay disabled.

For each menu operation, test cancellation and failure as well as success. Keep errors visible, preserve the current selection where possible and never report success after a failed operation. Verify that renaming an older save does not change which slot Continue selects.

## Phase 2.4 verification

1. Face a landmark and pause. Open New Save and verify the preview includes the gameplay HUD, excludes the pause menu and matches the orientation and colors of the Game view.
2. Save two different views. Restart and select each slot in the Main Menu. Verify thumbnails match the larger images. Scroll through a long list and check newly visible rows.
3. Resume, move and overwrite a slot. Verify the new view replaces the old one and the backup retains the previous image.
4. Rename, cancel deletion, then delete a slot. Verify the image remains after rename and cancellation. Other slots keep their own images.
5. Open a pre-2.4 save and a test save with invalid preview text. Verify the fallback appears and both slots remain loadable. Repeat at wide and narrow resolutions in Play Mode and a standalone build.

## Phase 3.1–3.4 loading screen

Use **New Game**, **Continue** or **Load Game** to see the screen. The separate Editor preview
has been removed. The screen uses the menu artwork, Arvo font and a copy of the caller's panel
settings. It stays above both scenes until gameplay is ready.

1. New Game starts fresh. Continue and both Load Game dialogs pass a validated save to the same loader.
2. The loader pauses game time and audio, renders 0%, then calls `LoadSceneAsync`. It checks progress
   each frame independently of the time scale. The bar and number share one value capped at 99%.
3. The destination pause controller creates or restores the session in `Start`. After scene activation
   and successful session and navigation setup, the loader shows 100% for a frame and resumes gameplay.

Run `LoadingScreenTests` in Edit Mode to check progress, the initial layout and literal save names.

## Phases 3.5.1 and 3.5.2 — Loading diagnostics

Filter the Unity Console or player log for `[Loading]` after New Game, Continue or a confirmed
Load Game. Each successful transition reports elapsed seconds, recent medians and the longest
gap between loader updates. The clock runs while gameplay is paused. The initial 0% and final
100% display frames, save validation before the transition and history I/O are outside the measurement.

| Measurement | Scope |
| --- | --- |
| `SceneLoading` | From the asynchronous load request until the loader observes 90% and releases scene activation. |
| `SceneActivation` | From activation release until Unity finishes and the session is ready, minus synchronous session setup. Includes other scene startup work. |
| `Navigation` | Tile registration, zone crossings and client startup through the next loader frame. |
| `SessionCreation` | Time to create a fresh session for New Game. |
| `SessionRestore` | Time to apply a prepared session for Continue or Load Game. |

A long activation interval with a short maximum frame gap means the loader continued to update.
A large gap identifies a period to investigate in the Profiler. It cannot identify an individual
system. World, NPC and wildlife startup remain grouped until they expose separate timing boundaries.

The version 2 file at `Application.persistentDataPath/loading-history.json` sits beside `settings.json`.
It stores the last 10 positive, finite durations per stage in seconds, oldest first. The loader
updates it atomically after gameplay resumes. It never writes this data to a save slot.
Version 1 included navigation in activation, so it starts a new history. Save slots are unchanged. Invalid samples are discarded. Read or write
errors can produce a warning without blocking gameplay. Delete this file to reset the medians.
Bump the history version if stage definitions change.

Run `LoadingHistoryTests` in Edit Mode for timing, retention, median and file recovery checks.

## Phase 3.5.3 — Adaptive progress

`LoadingProgress` sets the scene and navigation milestones once per load. Unity's 90% signal confirms
the first milestone and releases activation. The displayed percentage is an estimate of elapsed work.

| Visible stage | Historical estimate | Default without samples |
| --- | --- | --- |
| Scene loading | Median of `SceneLoading` | 10 seconds |
| Activation and startup | Median of `SceneActivation` plus the median of `SessionCreation` for New Game or `SessionRestore` for a save | 5 seconds plus 1 second |
| Navigation | Median of `Navigation` | 24 seconds |

Session setup runs synchronously within startup, so the two durations share one visible stage.
Each missing median uses its own default. Each milestone uses the cumulative share of estimated time.
The first is bounded between 1% and 97%. The second is at least one point higher and at most 98%.
The defaults place activation at 25% and navigation at 40%.
The estimates never add a wait to gameplay.

- During scene loading and activation use unscaled time. Advance one point per step, at most once per frame. Increase the interval toward the end of each stage and vary it by up to 15% using a local random generator.
- Stop one point below the next milestone. With the default estimates the first stage holds at 24% until Unity releases the scene for activation.
- If the scene finishes early, catch up to the milestone at 35 ms per point while activation proceeds.
- Map completed tiles to the interval from the navigation milestone to 99%. Show 100% immediately for one frame, even if the estimate is still catching up.

Run `LoadingProgressTests` for median weighting, milestone limits, early completion and pacing.
Run `LoadingScreenTests` to verify that the number and bar stay synchronized.

## Phase 3.5.4 — Completion and recovery

Only one request can run at a time. While it runs, `InputManager` reports `Loading` and suppresses
gameplay controls, camera switching and pause shortcuts. The loader verifies session setup and
prepares input before showing 100%. Time and audio resume after the full bar has rendered for a frame.
Release the fire button before starting an attack.

| Failure point | Recovery |
| --- | --- |
| A selected save changed or disappeared | Keep the confirmation open and report the validation failure. Cancel to return to the browser. |
| The loading screen or scene request could not start | Show the error in the current menu. Preserve the original pause state and physics step. |
| Unity accepted the scene switch but the session, navigation or input setup failed | Clear the request, return to Main Menu and show the error once in the load browser. The previous gameplay scene cannot safely resume. |

Failed transitions never add a timing sample or modify player saves. Check the Console or player log
for exception details. A slow frame alone does not trigger a failure.

## Phase 3.6.1 — Scene integration profiling

**Baseline.** Before instrumentation, 14 loads of `Game.unity` in the local Editor log had a median
Unity integration time of 23.09 seconds (range 21.56–25.93 seconds). This is the Editor's
`Integration` measurement. Compare it with the same metric on the same machine.

**Every gameplay transition.** Filter the Console or player log for `[Loading]`. The startup report
covers activation release through navigation and client readiness. It splits elapsed time at the loader's
`SceneManager.sceneLoaded` callback. The two intervals include work by Unity, packages and game code.
They overlap the activation, session and navigation diagnostics and must not be added to them.

The report ranks measured callbacks by total self time, with call counts and the slowest individual
self time. A nested measurement is subtracted from its parent. For example, `ZoneCrossings.ConnectEdge`
is separate from the rest of `GroundNavigationSurface.OnEnable`. The scene contains 144 navigation
surfaces. Their count alone does not establish that navigation caused the stall.

Measurements also cover navigation teardown, herd and ground animal registration, characters,
lighting, environment, inventory, codex, settlement preparation and session setup. Only work that
runs in the measurement window appears. Time outside these scopes includes waits, unmeasured scripts
and engine work. A missing entry does not mean a system is free.

## Phase 3.6.1.1 — Capture the blocking frame

The first profiled reload showed a 24.106 s gap. Unity reported 24.049 s for integration, but
the earlier tool ranked an unrelated 825 ms frame. Zone crossings took 3.053 s across 240 edges.
About 22.223 s of activation and startup fell outside the measured scopes.

1. In the Unity Profiler, target the local Editor with CPU Usage enabled.
2. Select **Tools → Saint Aveline → Profile Next Game Load** and use New Game, Continue or Load Game.
3. Keep Play Mode running for a few frames after gameplay appears. Filter the Console for `[Loading]`.
4. Compare the reported peak frame with the activation gap. Inspect the reported frame in the CPU Timeline.

Each capture marks activation release and session readiness before navigation with a unique pair of Profiler markers.
The tool waits for frame delivery, searches between both markers and compares the slowest frame
with the activation gap. The tolerance is 20% or 10 ms, whichever is larger. An incomplete capture
produces a warning instead of a misleading ranking. Check CPU Usage and increase frame history
before retrying. Recording stays on if it was already running.

## Phase 3.6.1.2 — Isolate scene systems

In **Play Mode**, wait for **Main Menu**, then select **Tools → Saint Aveline → Benchmark Game Loading**.
The suite automatically loads ten temporary versions of the saved Game scene and returns to Main Menu
between trials. Allow several minutes. Stop Play Mode to interrupt it. Use this separately from CPU
capture to avoid recording overhead.

| Trial | Change from baseline |
| --- | --- |
| Baseline | No changes |
| Zone crossings | Disable the 144 crossing scripts, leaving Unity navigation surfaces enabled |
| AI Navigation | Deactivate the navigation hierarchy, including crossings |
| Terrain foliage | Disable tree and foliage drawing on 16 terrain components |
| Terrain colliders | Disable the 16 terrain colliders |
| Terrain rendering | Disable the 16 Terrain components, leaving their colliders enabled |
| Settlement groups | Deactivate the 16 active groups with a SettlementDetail component |
| Wildlife | Deactivate the wildlife hierarchy |
| Road system | Deactivate the road hierarchy |
| Repeat baseline | No changes. Compare with the first baseline for drift |

Filter for `[Loading] Benchmark results`. Each row gives scene loading time, activation including
session setup, navigation, combined startup, and peak gaps for activation and navigation in seconds.
Delta compares combined startup against the first baseline and excludes scene loading.
Positive differences mean faster loads. Compare the two baselines before interpreting small differences.
Repeat the suite to confirm large changes. Effects can overlap. For example, disabling terrain can
also reduce navigation sampling. Do not add the differences together.

Each case starts from the same text snapshot. Only the temporary scene under `Assets/LoadBenchmark_*`
is imported. The tool removes it after the suite or upon returning to Edit Mode. Benchmark loads
bypass normal timing history and use fresh sessions. Never save gameplay from a benchmark scene.
Run `StartupProfileTests` and `LoadingBenchmarkTests` for attribution and isolation checks.

## Phases 3.6.2–3.6.4 — Navigation startup

The repeat baseline took 22.604 seconds for activation with a 21.116 second frame gap.
Disabling AI Navigation reduced activation to about 5.65 seconds. These are pre-change Editor measurements.

During New Game, Continue and both Load Game paths, `NavigationStartup` on **AI Navigation** defers
the enabled surfaces before Unity registers them. The loader displays **Navigation 0 / 144** and
counts each completed tile after connecting its loaded neighbors. The count follows the active tiles.
Game time, audio and gameplay input stay paused through client startup. A missing bake reference
or mismatched profile fails the transition through the existing Main Menu recovery path.

Compare the new peak gaps with the original gap and compare combined startup with the original activation.
A single tile or native scene integration can still block a frame. Batching targets shorter freezes
and can increase total load time. Run the suite again and check a standalone build before tuning
the [registration limits](../AI_NAVMESH.md). Direct Play Mode entry bypasses the loader.

## Phase 3.6.5 — Prebake zone crossings

**Bake All Crossings Only** in [Island Navigation](../AI_NAVMESH.md) reuses the existing terrain
and NavMesh tests without rebuilding geometry. Each profile stores 60 shared boundaries, including
blocked ones. A partial tile bake replaces the entries touching that tile, even for unselected neighbors.

When the second neighbor registers, the loader adds the stored bidirectional links in the current
tile batch. Missing or mismatched entries use live sampling. Check the startup profile for
`ZoneCrossings.ConnectEdge` (240 calls on the full grid) and `ZoneCrossings.SampleEdge` (absent on
a fully cached load). Disabling either tile removes its links.

**Editor verification.** After reloading the saved assets, two cached passes took 84 and 86 ms
inside the crossing code. The live pass between them took 3,709 ms sampling and 85 ms registering
links. Each pass connected 240 boundaries in reverse tile order and passed all 32 downtown route
checks. These timings isolate crossings. Compare navigation time, peak frame gap and total load time
with **Benchmark Game Loading** and a standalone build before deciding on streaming.

## Phase 3.6.6 — On-demand navigation (further optimization deferred)

After Phase 3.6.5 the repeat Editor baseline took 31.65 seconds. Navigation took 23.19 seconds,
including 19.14 seconds of tile registration self time and 81 ms of zone crossings. The slowest
registration took 376 ms. A single tile can exceed the current frame budget.

### Phase 3.6.6.1 — Measure registration costs

Start New Game, Continue or Load Game through the shared loader. For repeated measurements, run
**Tools → Saint Aveline → Benchmark Game Loading** from Main Menu in Play Mode.
Search the Console, Editor log or player log for `[Loading] Navigation.RegisterTile breakdown`.
The breakdown appears in each startup report, before the benchmark summary. Direct Play Mode
entry into Game bypasses the loader.

- Each profile shows total, count, mean and peak registration self time in milliseconds.
- The five slowest tiles show the Hierarchy zone name and agent profile.
- The table ranks zones and profile columns by total cost. A dash means the tile was not measured.
- A full load should show 36 zones, four profiles and 144 registrations. The disabled AI Navigation
  benchmark has no registration report. Compare the baseline and repeat baseline before prioritizing tiles.
- Each view describes the same `Navigation.RegisterTile` time. Allow for rounding. The navigation
  stage also includes crossings, client startup and waits between frames. Do not add the breakdown
  to that stage. No tile data is written to saves or timing history.

### Phases 3.6.6.2–3.6.6.5 — Staged registration and unloading

The measurement phase keeps all 144 registrations before gameplay. Use the measurements to choose
which tiles can wait. Preserve routes for distant NPCs and herds, including travelers outside the
player's area. Verify cross-zone travel and watch for gameplay stalls before enabling unloading.
Compare startup and gameplay frame gaps in the Editor and a standalone build at each step.

## Phase 3 acceptance checks

- Test New Game, Continue and both Load Game paths in the Editor and a standalone build. Verify the same background fills wide and narrow windows without stretching or side bars.
- Check fast and slow loads. The bar starts empty at 0%, stays synchronized with the number, never moves backward and visibly reaches 100% before gameplay appears. Avoid artificial delays.
- Load from paused gameplay. Verify progress continues while paused, the old scene never flashes through and gameplay input, audio and time resume only when ready.
- Double-click Continue, press Escape and the camera toggle, and hold fire through the transition. Verify one load, no gameplay input until the overlay closes, and no shot until release and a fresh press.
- Cancel before confirming a load, then test a missing save and a rejected scene request. Verify the original menu remains usable and a paused game stays paused.
- In a disposable test scene, disable the destination pause controller to simulate missing session setup. Verify one Main Menu error, no 100% or timing sample, and no stale restore on a subsequent valid New Game.
- Simulate early and late stage completion. Verify catch-up, the milestone cap and a synchronized label while paused.
- Test missing, corrupt and incompatible history, an unwritable folder and more than 10 successful loads. Verify fallback estimates, sample retention and exclusion of failed loads.

## Phases 4.1 and 4.2 — Calendar and weather

New saves show the elapsed game day, time and weather preset in the selected slot. During
a transition the displayed preset is the target. The saved state also retains the current blend.

- **Clock.** Save elapsed days, fractional minute, day and week lengths and the running flag.
  Restore through the same silent clock seek as the wildlife checkpoint. Derive the week and
  weekday from elapsed days. A different calendar length prevents restoration. The pause menu
  stops gameplay time independently of whether the calendar was running.
- **Weather.** Save rain and snow intensities, cloud cover and offset, precipitation blend,
  wind speed, heading and gust strength, wetness, puddles, snow cover and its maximum.
  The scene recalculates lighting, fog and surface effects from these values. Particles, audio
  playback, individual tracks and temporary gust fluctuations restart. Wildlife is deferred to Phase 8.
- **Compatibility.** The file format remains version 2. Version 2 of `game.session` requires
  both world sections. Session version 1 keeps scene defaults. Saving again writes the new
  sections and overwriting retains the old slot as the backup. Loading alone does not migrate files.
- **Verification.** Run `WorldPersistenceTests` with `SaveManagerTests`. Also compare saves
  near midnight, during rainfall and with accumulated snow using Continue and both Load Game paths.

## Phase 5.1 — Player position, orientation and health

- **Player state.** Save world position, body rotation, vertical look angle, health and maximum
  health in `player.body`. Health is the only player survival statistic currently implemented.
  Add hunger, thirst or stamina when the player has those systems.
- **Load order.** Validate the player section before switching scenes. Bind the new player after
  spawn initialization. Temporarily disable the character controller while applying the pose,
  skip the initial downward move and notify the health bar without applying damage or healing.
- **Compatibility.** The file format stays at version 2. Version 3 of `game.session` requires
  the player and both world sections. Session versions 1 and 2 retain the scene's player defaults.
  Saving again writes the new sections. Loading alone leaves the original file unchanged.

## Phase 5.2 — Player inventory, equipment and ammunition

- **Slots.** Session version 4 adds `player.inventory`. Each occupied slot stores its number
  (1–30), item ID, equipped flag and item properties. Loading replaces starter items, even for
  an empty inventory. Versions 1–3 keep the starter items until the next save.
- **Catalog.** In `Assets/_Game/Persistence/Resources/InventoryCatalog.asset`, each permanent ID
  maps to an existing pickup prefab. Register new items with their prefab GUID and a unique
  `ItemData` asset. Keep the ID stable across renames and prefab replacements. Guns and
  flashlights override the item property methods. Restore the flashlight switch silently.
- **Ammunition.** Set **Magazine Capacity** and **Starting Reserve** on the gun component
  of `Assets/_Game/Items/Pistol1/PF_Pistol1.prefab`. Each pistol starts full with 12 loaded
  and 36 spare by default. Inventory shows loaded/spare. Press **T** to reload. Only a completed
  reload moves spare rounds into the magazine. A load cancels pending shots and reload animations.
  NPCs can still fire without consuming ammunition.
- **Validation.** Reject unknown IDs, duplicate or invalid slots, multiple equipped items and
  invalid ammunition before changing scenes. Continue skips incompatible saves.
- **Scope.** Phase 6.2 uses the same inventory format for NPCs. Phase 7.3 tracks collected and dropped items
  in the world. Older saves have no record of loose pickups.

## Phase 5.3 — Traversal, occupied vehicles and camera perspective

- **Compatibility.** Session version 5 requires `player.traversal`. The file format stays at version 2.
  Sessions 1–4 load on foot with the scene camera defaults. Saving again upgrades the session.
- **On foot.** Restore first- or third-person view, crouch, vertical speed and ladder push-off.
  Movement and sprint follow live input. Press and release C or Left Ctrl to stand when clear.
- **Ladders.** Resume at a stable hold on the saved ladder at the saved height and look angle.
  Mount and dismount animations do not replay.
- **Vehicles.** Restore the occupied truck or boat at its saved position and rotation, at rest.
  Restore the truck's cab or orbit view and zoom, or the helm view. Escape opens Pause.
  Resume returns control to the vehicle. Stop and press Q to exit to the saved on-foot view.
  Phase 7.2 extends this to parked vehicles, fuel, damage and cargo.
- **Scene setup.** Each placed ladder, truck and boat implements `ITraversalTarget`. Assign a unique
  32-digit hexadecimal GUID in **Traversal Id** on each scene instance, including duplicates.
  Keep existing IDs stable. An invalid or duplicate occupied ID prevents saving. If the target
  is missing, ambiguous or cannot accept the player on load, log a warning and return to spawn.

## Phase 5.4 — Player waypoints

Press **,** during gameplay, click the ground, enter a name and confirm. Reusing
the same name moves its marker. Names are case-sensitive. Cancelled previews are
excluded from saves.

- **Storage.** Version 2 of `player.body` stores each confirmed name and world position
  in `Waypoints`. The file and session versions stay unchanged. Version 1 player records
  load with an empty list. Reject blank, untrimmed or duplicate names and invalid coordinates
  before switching scenes.
- **Loading.** Replace the contents of `PlayerEntity.LabeledPoints` with the selected slot's
  waypoints. Reuse the existing area selection prefab for world markers. The friendly NPC
  **Go To** menu reads these names when it opens and is unavailable when the list is empty.
- **NPC commands.** An existing Go To order keeps its saved destination under Phase 6.5.
  Moving the marker affects future orders.

## Phase 6 — NPC persistence

Restore NPC identities and physical state first, then inventories and equipment. Complete
the following steps before NPCs make their first decision after loading.

### Phase 6.1 — NPC identity, position, health and death

- **Scene setup.** Each placed `BaseNPC` needs a unique **Persistent Id**. Use a 32-digit
  hexadecimal GUID without hyphens. Set it on the scene instance. Assign a new ID when
  duplicating an NPC. Keep the ID when renaming or moving the same character.
  The Game scene has eight IDs, including six inactive guards.
- **Loading.** Session version 6 adds `npc.bodies`. Each record stores the ID, world position,
  rotation, active flag, health and maximum health. Restore after the navigation tiles are ready.
  Active agents use `NavMeshAgent.Warp`. A failed warp logs a warning and keeps the spawn.
- **Death.** Zero health records death even after the body fades. Loading removes the dead
  character without replaying damage or the death animation. New Game uses scene defaults.
- **Compatibility.** Versions 1–5 use the scene NPCs until the next save. New NPCs keep
  scene defaults. Preserve saved records for absent IDs. Invalid or duplicate scene IDs
  stop session initialization. Invalid save records fail validation before switching scenes.
- **Scope.** The roster covers NPCs present at session startup. Runtime spawning and
  reconstruction of corpses are outside this phase.

### Phase 6.2 — NPC inventories and equipment

- **Format.** Session version 6 stays unchanged. Version 2 of `npc.bodies` stores each
  living NPC’s inventory with its permanent ID. Phase 6.1 records keep the scene's
  starter items and upgrade on the next save.
- **Shared inventory.** `CharacterInventory` uses the player item catalog, slot validation
  and equipment hooks for both players and NPCs. Preserve slot gaps, duplicate items,
  the equipped slot, flashlight state and each weapon's loaded and spare rounds.
  Unknown items or invalid saved slots fail validation before the scene changes.
- **Transfers.** A transferred item belongs to its new owner. NPCs still use unlimited
  ammunition. Returning a pistol to the player restores its stored ammunition counts.
- **Inactive NPCs.** A character that has never initialized its inventory keeps the
  authored starter items on first activation. An explicitly emptied inventory stays empty.
  Activating an NPC after a load does not add a second set of starter items.
- **Scope.** Preserve inventories for temporarily absent NPC IDs. Dead NPCs stay dead.
  This phase does not recreate loot or dropped world items. See Phase 7.3.

### Phase 6.3 — NPC mental state and personality

- **Saved values.** Version 3 of `npc.bodies` stores Comfort, Calmness and Composure for each
  living NPC by permanent ID. The session remains at version 6. Older NPC records keep the
  destination scene’s initial mental state and upgrade on the next save.
- **Overrides.** Compare Trusting, Empathy, Courage, Dutifulness, `BaseComfortRate`,
  `BaseCalmRate` and `ReturnToBaseComposureRate` with the profile at session binding.
  Save only changed settings. Unchanged settings follow the destination scene defaults.
  Emotions and traits range from −1 to +1. Rates range from 0 to 1.
- **Recovery.** Restore values on the existing profile before applying the NPC's active
  state. Reset the one-second timer and retain only the callbacks configured on the
  destination NPC. A rate alone does not enable recovery. No callbacks or timers are saved.
  Repeated sound and mission events cannot reduce Composure below −1.
- **Editor only.** In Play Mode, press **Q** on an interactable NPC and choose
  **View Mental State**. The lower-left overlay shows the NPC name, current behavior,
  three live values with bars and recovery rates, and four personality traits.
  The center of each bar is zero. Walk away to keep watching. Select another NPC to
  switch, or choose **Hide Mental State** on the tracked NPC. Loading a scene clears
  the selection. The overlay and menu command are excluded from Player builds.
- **Scope.** The overlay reads the current behavior. Restoring that behavior is Phase 6.5.

### Phase 6.4 — Relationships

- **Format.** Version 4 of `npc.bodies` adds a `Relationships` array. Session version 6
  stays unchanged. Each entry records `From`, `To` and the existing `RelationshipTraits`
  values for trust, affection, fear and suspicion. NPCs use permanent IDs. The player
  uses `player`. Each direction is independent.
- **Loading.** Register the player and NPCs, including inactive characters. Apply physical
  state, inventory and mental state first. Then rebuild each saved NPC's
  `Profile.Relationships` dictionary with the new scene objects. Skip dead participants.
  Keep links to temporarily absent characters in the save so they can return in a later scene revision.
- **Defaults.** Earlier saves keep the scene relationships until the next save. A friendly
  NPC creates a default player relationship only when missing. The son's first Follow
  decision uses his restored traits. Phase 6.5 covers the behavior that was running at save time.
- **Validation.** Reject duplicate directions, self references, IDs outside the saved roster
  and trait values outside the Inspector range of −1 to +1 before changing scenes.

### Phase 6.4.1 — Editor relationship inspector

In Editor Play Mode, press **Q** near an interactable NPC and choose **View Mental State**.
All three sections start open with **Relationships** selected. Press **↓** to select
the first person, then **→** to see details. The player appears first when present.
An empty list shows **No relationships**.

- **↑ / ↓** move between headings and people. The list scrolls to keep the selection visible.
- **← / →** collapse or expand Mental State, Personality and Relationships independently.
  Expanding a person closes the previous person's details. Press **←** on a collapsed
  person to return to the Relationships heading.
- **WASD** still moves the player on foot. Menus, ladders and vehicles retain their controls.
  Use **Q** to switch NPCs or choose **Hide Mental State** on the tracked NPC.

Trust, affection, fear and suspicion describe how the tracked NPC feels about the
selected person. Compare all four values before saving and after loading by reopening
the overlay. Track the other NPC to check the reverse direction separately.
The overlay and its keyboard controls are excluded from Player builds.

### Phase 6.5 — NPC behavior, objectives and cooldowns

Version 5 of `npc.bodies` stores each living NPC's behavior stack from the oldest
suspended objective to the active state. Session version 6 stays unchanged. Earlier
saves use scene defaults for behavior and upgrade on the next save.

- **Combat.** A guard can resume attacking the same player or NPC. Moving out of attack
  range resumes pursuit. Losing the target resumes the previous patrol or guard post.
  Loading and resuming an existing pursuit do not replay its initial warning.
- **Routines.** Restore the patrol waypoint index, guard post and facing, scan progress,
  idle turn phase, queued sound investigation, investigation point and return leg.
  Keep the authored order of patrol points stable across scene revisions.
- **Friendly commands.** Resume Stay, Follow or Go To without repeating the original
  obedience decision. Follow uses permanent character IDs. Go To uses the saved world position.
- **Timing.** Store the remaining firing, follow and path refresh delays in seconds.
  The shared guard warning retains its real-time cooldown. NPC decisions wait while
  game time is paused. Navigation rebuilds paths from objectives after tiles are ready.
- **Restore order.** Apply bodies, inventories, minds and relationships first. Bind targets
  from the same character registry as relationships. Resume only the active state after
  movement initializes. Inactive actors wait for activation. Dead actors stay dead.
- **Compatibility.** Validate state keys, target IDs, coordinates and timers before changing
  scenes. If a saved target has died or disappeared, or a waypoint no longer exists,
  resume the last usable objective or use the scene default. The separate movement
  machine rebuilds traversal from the objective. Exact ladder poses and animation frames
  are outside this save format.

To add a behavior, implement its capture and resume hooks and register its stable key
and constructor in `NPCBehavior`. Keep initial actions such as voice lines in `Enter`.

## Phase 7.1 — Placed world objects

Session version 7 adds `world.objects`. Each save contains only changes from the
scene defaults captured when the player binds. Previous sessions load the authored
world. The next save writes the new section. An object missing in a later scene
revision keeps its saved change for a future revision.

### Scene setup

1. Place controls in the gameplay scene. After adding or duplicating them, run
   **Tools → Saint Aveline → Assign World Object IDs** and save the scene.
   Each placed component needs its own permanent GUID, including inactive children
   and repeated prefab instances. Renaming or moving an object retains its ID.
   The save system finds supported components automatically. Run the tool once
   for the whole scene before testing. Missing or duplicate IDs prevent the
   save session from starting.
2. For a lootable drawer or cabinet, add `WorldContainer` to the parent of the
   pickup objects. Check **Items** for the child `ItemEntity` components. Keep their
   slot order stable and append new slots. The container remembers removed pickups.
   Player and NPC inventories restore items they own. Free-standing pickups and
   items dropped elsewhere belong to Phase 7.3.
3. For a breakable prop, attach `WorldDestructible` to the collider object or its
   parent and set **Health**. At zero health the prop becomes inactive. Loading
   restores its remaining health or keeps it inactive without replaying damage.

### Behavior

- Hinged doors, paired leaves, drawers, capsule sliders and the temple gate restore
  the requested endpoint, even when saved during movement.
- Office switches restore the rocker, fixtures and housing materials together.
  Manual lamps restore their switch setting silently. Temporary distance culling,
  flicker and automatic day/night brightness do not represent player changes.
- Use `WorldSwitch` for binary controls or implement `IWorldObject` on an existing
  class with its own base class. Keep capture side-effect free and apply saved values
  directly, without invoking the interaction menu.

## Phase 7.2 — Vehicles and cargo

While on foot, aim within interaction range. The cab and helm show fuel and
health. The tailgate shows cargo occupancy.

| Target | Key | Action |
| --- | --- | --- |
| Truck cab | Q | Enter the truck. Stop before exiting. |
| Truck tailgate | Q | Open Truck Inventory, even at zero health. |
| Boat helm | Q | Start piloting with empty hands. |
| Boat helm | X | Store the equipped item. A full hold leaves the item equipped. |
| Boat helm | B | Select the next cargo item, skipping empty slots. |
| Boat helm | Y | Take the selected item into the first free inventory slot. A full inventory leaves cargo unchanged. |

- **Setup.** Give each placed truck or boat a unique **Traversal Id** (32 hexadecimal
  digits). Retain existing IDs across edits. Set **Fuel Percent** (default 100),
  **Minutes Per Tank** (60 minutes at full throttle) and **Cargo Capacity** (12 items
  by default) on Truck Entity or Boat Driver. Reducing capacity preserves saved cargo.
- **Fuel and damage.** Forward and reverse consume fuel in proportion to throttle.
  Pausing and parking stop consumption. Fuel stops at 0%. Driving on empty remains
  possible until refueling is implemented. Zero health disables propulsion. A seated
  player can still exit. NPC drivers and passengers are outside this phase.
- **Persistence.** Session version 8 adds `game.vehicles`. It restores all placed
  vehicle poses at rest, fuel, health and ordered cargo before `player.traversal`
  restores the driver and camera. The inventory catalog validates cargo item IDs
  and properties such as ammunition. Missing vehicles keep their records for a
  later scene revision. New vehicles use scene defaults. Versions 1–7 keep their
  previous traversal behavior and gain vehicle records on the next save.

### Phases 7.2.1–7.2.3 — Shared inventory dialog and transfers

- **Open inventory.** Press **I** for the player or choose **View Inventory** from
  a friendly NPC's interaction menu. The existing layout supports drag-and-drop,
  Shift selection and Ctrl or Command selection. Use **Transfer** to move the
  selection to a nearby player, friendly NPC or parked truck.
- **Storage.** `IStorageContainer` exposes `InventorySlots` and delegates item
  handling to the owner. `IInventoryAccess` supplies labels, availability and
  the position used for reach. `InventoryUI.ShowInventory` accepts a storage
  owner. Only `IEquipmentUser` owners show equipment controls and shortcuts.
  Items opt into **Use** through `CanUseFromInventory`, currently the flashlight.
- **Transfer rules.** `InventoryTransferService` checks the 7.5 m limit again
  on confirmation. It rejects self-transfers, disabled owners, duplicate or
  stale items and insufficient space before changing equipment or ownership.
  Items move in selection list order into the first available slots.

### Phases 7.2.4–7.2.6 — Truck inventory and cargo slots

- **Rear access.** The ZIL130_Cover prefab uses the existing box collider on
  Truck_Zil130_TrailerDoor as a trigger. Its `InventoryAccessPoint` opens the
  shared inventory dialog. The chassis retains driver entry and exit. The truck
  no longer uses **X**, **B** or **Y**. The boat retains those shortcuts.
- **Transfers.** In the player or friendly NPC inventory, select one or more items,
  choose **Truck** and press **Transfer**. Open the tailgate inventory to transfer
  items back. The 7.5 m limit runs from the character to the tailgate trigger
  center. The truck must be unoccupied. Drag items to reorder them or use **Drop**
  to place them behind the truck. Equipment actions are hidden for cargo.
- **Scene setup.** The existing prefab already links **Cargo Access** to the
  tailgate. Give additional trucks distinct **Cargo Name** labels and unique
  **Traversal Id** values. Access points register when enabled and unregister
  when disabled. Drawers remain outside this inventory system.
- **Persistence.** Session version 8 introduced version 2 of `game.vehicles`.
  Each occupied slot retains its one-based index and item properties, including
  ammunition and flashlight state. Version 1 loads its original consecutive slots
  and upgrades on the next save. Reducing capacity keeps high occupied slots
  accessible and blocks new transfers while the hold is full.

### Phase 7.3 — World pickups

- Session version 9 adds `world.items`. Older saves start with the scene's original
  pickups and upgrade on the next save. Earlier collections cannot be inferred.
- After placing or duplicating pickups, run **Tools → Saint Aveline → Assign World Object IDs**
  and save the scene. Keep IDs on scene instances. Register each pickup prefab in
  `InventoryCatalog`. Unkeyed loose items are treated as runtime spawns.
- Collected and destroyed scene pickups stay removed. New placements keep their defaults.
  Inventory, cargo and container slots remain responsible for items they hold.
- Active loose spawns and drops restore from the catalog with their instance ID, position,
  rotation, ammunition and flashlight state. They resume with pickup physics at rest.
  This covers inventory items. Phase 7.1 handles breakable props.
- Loading rejects duplicate IDs, unknown definitions, invalid poses and invalid item properties
  before switching scenes.

## Integration contract

- Continue rechecks availability at menu startup, on focus, after closing a dialog and on click. `SessionLoad.PrepareLatest` checks primary slots by descending saved UTC time, then ascending GUID for ties. The save type, display name and file modification time do not affect ordering. Skip any slot that fails normal load validation. The click passes the prepared request to the shared scene loader.
- Both menus call `SceneLoader.LoadSave`. `SessionLoad` reads the selected GUID once at confirmation, checks the saved scene, timestamp and name, and prepares restoration through the session manager. The only supported gameplay scene is `Game`. Validation must succeed before the asynchronous scene switch starts.
- `PauseMenuController.Start` consumes the prepared session once before resuming gameplay, or creates a fresh session for a normal start. Gameplay registers `game.session`, `game.vehicles`, `npc.bodies`, `player.body`, `player.inventory`, `player.traversal`, `world.clock`, `world.items`, `world.objects` and `world.weather`. When adding participants that depend on scene objects, separate preflight checks from binding those objects in the destination scene. The session uses scaled Unity time so pausing stops the counter. Tests and simulations can inject their own storage or directory. Run capture and restore synchronously on the main thread with gameplay paused.
- Implement `SaintAveline.Shared.IPersistent` or derive a plain C# adapter from `JsonPersistent<T>` with a serializable state class. Use a permanent ID such as `world.clock`. Use authored or persisted GUIDs for individual objects. Never derive IDs from display names, scene order or runtime instance IDs.
- Register each participant once and unregister it on teardown. IDs must stay fixed while registered. Group dynamic populations under stable system IDs so a different animal count does not change the set of sections.
- `GameSession.Save(name, kind)` returns a new slot GUID. `GameSession.Overwrite(slot)` keeps its GUID, name and type while recording the current scene and playtime. The manager rejects empty registries. Capture must be side-effect free. Store data and stable references instead of Unity objects.
- `Load(slot)` requires matching IDs. Each participant must parse and validate without mutation in `PrepareRestore`. The manager then runs the returned actions in ordinal ID order. An exception during application does not roll back earlier actions. Resolve cross-system references after all data is available in a future integration phase.
- Version 2 stores the slot GUID, UTC ticks, metadata and an array of ID/JSON pairs at `Application.persistentDataPath/Saves/<guid>.json`. The GUID uses 32 hexadecimal digits. Display names remain separate from filenames. Version 1 development files lack metadata and are reported as incompatible. The catalog validates the envelope and session. Each additional participant validates its own data on load.
- Phase 2.4 adds optional `Metadata.PreviewJpeg` to version 2. Each pause captures one frame at the end of rendering before the pause UI appears. The image retains its aspect ratio, with a maximum long edge of 640 pixels. JPEG quality is 80. Base64 storage keeps the image and gameplay state together in the same atomic write and backup. The browser decodes textures for visible rows and the selection only. A failed capture leaves the new revision without a preview.
- Writes flush a temporary file in the same directory and move or replace it. Overwrites check the previous envelope before rotating it to `.json.bak`. This check cannot validate gameplay semantics. `Load(slot, backup: true)` reads the previous revision without changing disk files. Save recovered state to a new slot if the original is corrupt.
- Both browsers use `ISaveCatalog` to manage slots by GUID. Rename atomically updates primary metadata without rotating the backup. Delete temporarily moves the primary aside and restores it if backup removal fails. This two-file operation is not crash-atomic.
- File and validation errors propagate to the caller. Phase 2.3 must report them without dismissing the dialog or indicating success. Settings remain in `settings.json` and reuse only the atomic file writer.

## Verification

Run `SaveManagerTests` and `WorldPersistenceTests` in the Unity Edit Mode Test Runner.
The storage tests use temporary directories. Also change a volume setting, restart and confirm the saved preference survives.

Run the persistence, menu and overlay cases with Unity’s JSON serializer. Verify the live overlay in Editor Play Mode. Check NPC relationships, mental state, inventory transfers, equipment, navigation, death, ladders, vehicle controls, camera perspective, inventory, reloading, player placement, movement, the health bar, lighting, weather, save previews and both
menu paths in Play Mode and in a standalone build.
