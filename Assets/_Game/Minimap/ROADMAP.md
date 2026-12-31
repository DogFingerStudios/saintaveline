<!-- AI: Track development and validation of Saint Aveline's shared map markers. -->
# Map markers

Use the baked atlas for both views. Each view owns a pool of UI images. Markers register on enable and unregister on disable. Keep scene searches and per-marker frame callbacks out of the rendering path.

## Phase 1 — Shared components

- [x] Add MapMarker, MapMarkerRegistry and an abstract MapMarkerRenderer.
- [x] Group Inspector settings by appearance, pulse, visibility and tracking.
- [x] Support runtime visibility, target overrides, local offsets and dynamic, static and event-driven poses.
- [x] Pool images by visible count and order markers by priority.

## Phase 2 — Baked minimap

- [x] Draw icons on the HUD through MinimapMarkerRenderer.
- [x] Support tint, size, zoom scaling, heading, rotation offset, distance limits, edge clamping and pulsing.
- [x] Migrate player, truck and mission icons. Add the pilotable boat. Hide occupied vehicles by default.
- [x] Remove individual marker updates and mission camera dependencies.

### Authoring

Attach MapMarker to a GameObject and assign **Minimap Icon**. Use an upward-facing sprite for heading. Higher priority draws last. The player uses 100, objectives 50 and vehicles 0. Set priority before enabling the component. Size uses canvas units at initial zoom. Maximum distance of zero means unlimited. Distance is horizontal and measured in metres. Clamping keeps distant objectives visible within those limits.

Dynamic follows the target each frame by default. Static samples on enable. Call `RefreshPose()` after relocating a cached marker. EventDriven also accepts `SetEventPose(Pose)` from gameplay events. Set `Visible` to hide or reveal an icon without disabling its source. Use VehicleMapMarker on a PoweredVehicle or its child.

### Play Mode verification

- [ ] Verify heading and zoom in both map orientations.
- [ ] Verify objective pulses, edge placement and cleanup on success and failure.
- [ ] Enter, drive, exit and reload each vehicle type.
- [ ] Check custom markers, priority, distance filters and pooled reuse.
- [ ] Profile the downtown walk with the minimap camera disabled.

## Phase 3 — World map

- [x] Integrate WorldMapMarkerRenderer into CodexOverlay and suspend it when closed.
- [x] Add independent visibility, sprite fallback, names, labels, descriptions, tooltips and selection.
- [x] Add category filters and a dynamic legend. Migrate player and objective overlays.

### Chart controls and authoring

Press **M** to open the map. Hover for details, click to pin a marker, and click it again or click empty space to clear selection. Drag to pan and scroll to zoom. Panning a selected marker out of view clears selection. Click a legend row to hide or restore that category. Filters apply only to the chart and persist while the overlay controller lives.

Set **Show On World Map** independently of **Show On Minimap**. **World Map Icon** defaults to **Minimap Icon**. Set **Category**, **Display Name**, **Description** and **Show Label** on the marker. Active objectives take their name and description from the task. The chart uses the marker's actual position and ignores HUD distance limits and edge clamping. Both views respect runtime visibility and vehicle occupancy.

### Play Mode verification

- [ ] Check marker alignment during pan, zoom and recentering.
- [ ] Check selection, hover, labels and legend toggles with overlapping markers.
- [ ] Check objective and vehicle changes across close, reopen and tab switches.

## Phase 4 — Gameplay visibility

- [x] Extend vehicle rules and add character, mission, landmark and hazard markers.
- [x] Support indoor rules, temporary markers and event-driven appearance changes.

### Gameplay rules

Use one marker per icon. The specialized components inherit the same appearance, category, tracking and map settings. Both views apply gameplay rules before projection. Hidden markers also leave the chart legend when no other marker represents that category.

| Component | Behaviour |
| --- | --- |
| CharacterMapMarker | Attach to a character or child. Health events update the alert tint at 25% by default. Death hides the icon by default. Character name and description are optional. |
| VehicleMapMarker | Shares health rules. Hides occupied vehicles by default. Fuel at or below 15% triggers an alert. Hiding empty vehicles is optional. |
| MissionMapMarker | Bind through the task's Minimap Icon prefab. Only active objectives appear. Timed tasks alert in the final 15 seconds by default. |
| LandmarkMapMarker | Opening hour is inclusive and closing hour exclusive. Equal hours mean always open. Overnight hours are supported. Disable Hide When Closed to use the alert appearance after closing. |
| HazardMapMarker | Starts hidden by default. Connect a UnityEvent to `SetHazardActive(bool)`. True renews the warning for Duration seconds, false clears it. Zero duration keeps it active until cleared. |

Choose **Initial Visibility** to override the component default. Gameplay events can call `SetVisible(bool)`, `SetAlert(bool)` or `ShowForSeconds(float)`. Timers use scaled Unity time. Explicit visibility cancels the timer and other gameplay rules still apply. Alerts use **Alert Color** and optionally override both sprites with **Alert Icon**.

**Player Location** defaults to Anywhere. Indoors Only and Outdoors Only share a lazy upward shelter check at the player's position every 0.15 seconds using weather collision layers. This approximates indoor space. An awning may count as indoors and ceilings more than 10 metres above the probe may be missed.

The player and the two objective prefabs use the new components. The truck and boat inherit the extended rules. Place landmarks and hazards explicitly and assign their sprites and gameplay events.

### Play Mode verification

- [ ] Damage and heal a character. Check the alert, death and restored health on both maps.
- [ ] Check occupied, low-fuel, empty and damaged vehicles.
- [ ] Check objective countdown, success, failure and concurrent task cleanup.
- [ ] Test indoor visibility and overnight landmark hours while panning the chart.
- [ ] Trigger, renew, expire and clear a hazard. Verify icon and legend cleanup.

## Phase 5 — Discovery and persistence

- [x] Reveal markers by proximity, scripted events and dialogue.
- [x] Use existing persistent IDs and save/load. Reset discovery on a new game.

### Authoring discoveries

1. Add **Map Discovery** to the same scene object as a marker. Keep one marker per object. Existing markers without this component retain their visibility rules.
2. Set **Radius** in horizontal metres. The default is 25. Zero allows only scripted or dialogue reveals. Proximity uses the player's position and the marker's tracked pose, including offsets. Both components must be active for proximity.
3. Drag one or more **DialogNodeSO** assets into **Reveal On Dialogue**. Entering a linked node after its script succeeds reveals the marker. Listing a reply as an option does not reveal it. Dialogue may discover inactive locations.
4. For scripted events, call `MapDiscovery.Discover()` from C# or a UnityEvent after session initialization. Use **On Discovered** for a one-time notification. Repeated reveals and restoring a save do not replay the event.
5. Save the scene. The editor assigns permanent world IDs to placed discoveries on scene save and before Play Mode. The existing **Tools > Saint Aveline > Assign World Object IDs** command also covers them. Keep scene IDs on instances.

Discovery is a prerequisite for both maps and the legend. Visibility, hours, category filters and other gameplay rules still apply. The existing `world.objects` section stores discoveries as switches. A new game or a save without a discovery starts it hidden until a trigger fires. Place persistent discoveries in the scene before session binding. Transient objective prefabs should keep their task lifecycle.

### Play Mode verification

- [ ] Approach a marker with the chart closed. Verify the radius boundary and continued discovery after leaving.
- [ ] Check dialogue branches, event-only markers and repeated calls to Discover.
- [ ] Load slots from before and after discovery. Check new-game reset and notification counts.
- [ ] Duplicate a location, save the scene and verify independent discovery IDs.

## Phase 6 — Waypoints

- [x] Place, name and remove waypoints from the world map. Support custom icons.
- [x] Show minimap edge and distance cues. Support optional removal on arrival and save/load.

### Placing and editing

Press **M** and right-click the chart to create a waypoint. Enter a unique name, cycle **Icon**, choose **Keep on arrival** or **Clear on arrival**, then save. Right-click the icon again to rename it, change settings or remove it. **Esc** cancels editing. Left-click selection, dragging and zoom still work outside the editor. Saving a waypoint enables the Waypoint legend category.

During gameplay, press **comma (,)** and left-click a surface to open the same **New waypoint** dialog. Choose the icon and arrival behaviour, then click **Save** or press **Enter** in the name field. **Esc** cancels either placement or naming. Duplicate names leave the existing point untouched.

The map projects the clicked point onto the first surface hit from above using the player's ground layers. A roof or elevated road may be hit. For an NPC destination, choose a walkable spot or use the existing **comma** tool to mark a specific surface in person. Both tools share the player's named points, world rings, NPC **Go To** destinations and save data.

The minimap clamps waypoints to its edge and shows horizontal distance. Permanent points stay until removed. Temporary points clear when the player comes within **Arrival Radius** (5 m by default) during gameplay. The player's **Map Labeler** component holds this radius and **Waypoint Icons**. Append sprites to the palette to keep existing save indices stable. Older points default to the first icon and remain on arrival.

### Play Mode verification

- [ ] Place a point after panning and zooming. Check that typing M leaves the editor open and Esc cancels.
- [ ] Rename a waypoint, change its icon and check duplicate name handling and deletion.
- [ ] Check edge distance and orientation while moving, rotating and zooming.
- [ ] Compare permanent and temporary points before and after save/load and arrival.
- [ ] Confirm the comma tool and NPC Go To menu share chart destinations.

## Phase 7 — Performance and authoring tools

- [x] Benchmark managed projection and clustering at 100, 500 and 1,000 markers.
- [x] Add an isolated Unity benchmark for pooled icon draws, allocations and UI dirty requests.
- [ ] Verify Unity allocations and Canvas rebuilds in the Editor and a development player.
- [x] Evaluate distance-based update scheduling, additional caching and low-zoom clustering.
- [x] Add discovery gizmos, prefab validation, profiler markers and author documentation.

### Tuning and authoring

- **Throttle Distant** is opt-in for dynamic poses. Within 100 horizontal metres the icon samples every draw. Beyond 100 m it samples every 0.1 seconds and beyond 300 m every 0.25 seconds, using unscaled time. Leave it off for precise or fast-moving targets. Proximity discovery always uses the original pose. Visibility and alert checks still run every draw.
- At chart zoom ≤3×, visible landmarks, businesses and services of equal category and priority share a 36-unit world-anchored grid scaled to the chart. The first icon shows a count. Click it to centre and zoom to 4×. Alerts and **Never Cluster** markers stay individual. The HUD never groups icons.
- Select a **Map Discovery** object with Scene gizmos enabled to see its horizontal radius at the tracked offset. A zero radius draws no ring.
- Select prefab assets or scene roots and run **Tools > Saint Aveline > Map Markers > Validate Selection**. Check Console warnings for missing sprites, inverted distances, missing entity parents, ambiguous discovery components and missing or duplicate discovery IDs among selected scene objects. Runtime-supplied sprites may need manual review.

### Performance checks

Run **Tools > Saint Aveline > Map Markers > Benchmark** outside Play Mode. The preview scene measures the HUD, chart and grouped overview with 100, 500 and 1,000 stationary markers. Each case warms up ten draws and reports average draw time, thread allocations and Image vertex/material dirty requests over 100 draws. This excludes Codex labels, normal frame rendering and Canvas rebuild cost.

A standalone .NET 9 run of the chart projection and grouping loop produced 79, 219 and 243 visible groups respectively with zero managed bytes over 1,000 warmed iterations per size. The synthetic layout matches the benchmark. Unity Package Manager could not open its local socket in the isolated test environment. Unity UI measurements remain pending.

In the Unity Profiler inspect CPU samples under `Map.MinimapMarkerRenderer`, `Map.WorldMapMarkerRenderer`, `Map.ChartUI` and `Map.MapDiscoveryTracker`. Compare GC.Alloc, Canvas.BuildBatch and UI rebuilds while stationary, moving and opening the chart. Pulses and changing distances can legitimately dirty graphics.

Follow the [testing roadmap](TESTING_ROADMAP.md) for the ten cross-phase checks.
