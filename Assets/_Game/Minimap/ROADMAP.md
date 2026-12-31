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

Dynamic follows the target each frame. Static samples on enable. Call `RefreshPose()` after relocating a cached marker. EventDriven also accepts `SetEventPose(Pose)` from gameplay events. Set `Visible` to hide or reveal an icon without disabling its source. Use VehicleMapMarker on a PoweredVehicle or its child.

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

- [ ] Extend vehicle rules and add character, mission, landmark and hazard markers.
- [ ] Support indoor rules, temporary markers and event-driven appearance changes.

## Phase 5 — Discovery and persistence

- [ ] Reveal markers by proximity, scripted events and dialogue.
- [ ] Use existing persistent IDs and save/load. Reset discovery on a new game.

## Phase 6 — Waypoints

- [ ] Place, name and remove waypoints from the world map. Support custom icons.
- [ ] Show minimap edge and distance cues. Support optional removal on arrival and save/load.

## Phase 7 — Performance and authoring tools

- [ ] Profile 100, 500 and 1,000 markers. Check steady-state allocations and UI rebuilds.
- [ ] Evaluate distance-based update scheduling, additional caching and low-zoom clustering.
- [ ] Add discovery gizmos, prefab validation, profiler markers and author documentation.
