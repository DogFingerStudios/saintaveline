<!-- AI: Track zone selection, discovery notifications, persistence and map integration for Saint Aveline. -->
# Zone discovery roadmap

**Unity 6000.x · Phases 1–4 implemented · Unity verification pending**

The highest-priority active zone identifies the player's location. Notification settings control what the player sees. They never change which zone wins.

## Phase 1 — Nested zones and HUD notifications

### 1.1 — Select the current location

- [x] Keep trigger membership and priority on each `Zone`. Extend `ZoneManager` to reevaluate all active zones on entry, exit and removal.
- [x] Keep the current winner on a tie. If several candidates tie without an incumbent, use a stable scene hierarchy order. Never rely on HashSet iteration order.
- [x] Audit scene overrides against the live prefab component. Restore priority 10 on both Xa piers and Lowmark Island, assign Lowmark Island data and preserve valid overrides.
- [x] Publish current-zone changes independently of the HUD. Cancel pending notifications when the winner changes. Clear the label when no zone remains.

### 1.2 — Track discovery and revisits

- [x] Track visits by shared `ZoneData` for the session. Multiple volumes representing one location share discovery and cooldown state.
- [x] Require the same location to win for the entry delay before recording discovery. Emit one discovery event even if the HUD is disabled.
- [x] Expose notification mode, entry delay, discovery duration, revisit duration, revisit cooldown and optional discovery sound on `ZoneData`.
- [x] Support disabled, discovery only, every entry and discovery with revisits. Every entry uses the standard name strip. Discovery with revisits adds the heading on first visit.
- [x] Apply cooldown per location to repeat notifications only. Returning to a parent always restores its selection, even during cooldown.

Defaults are discovery with revisits, a 0.5-second entry delay, a 60-second revisit cooldown and no sound.

### 1.3 — Display the approved design

- [x] Add `ZoneNotificationUI` above the minimap, clear of the compass. Reuse the existing HUD palette and typography. Keep the name strip fixed as the heading appears or disappears.
- [x] Use a mint left bar, bold ivory name and translucent dark green background fading to the right. Fade the notification in and out.
- [x] Replace only the zone call to `BottomTypewriter`. Leave mission, task and inventory messages unchanged.

| Visit | Heading above strip | Name | Hold time |
| --- | --- | --- | --- |
| First | LOCATION DISCOVERED | Xa-1 Pier | 4 seconds |
| Return | None | Xa-1 Pier | 2 seconds |

### 1.4 — Acceptance checks

- [x] Compile GameCore and EditorTests with Unity 6000.3.10f1 project references and verify all eight scene zone bindings.
- [x] Run the eight ZoneManagerTests cases in a standalone .NET harness with substitute Unity objects.
- [ ] Run ZoneManagerTests in the Unity Test Runner. The sandbox blocked the Package Manager socket during batch startup.

The following checks require Play Mode. The example priorities and volumes are a test setup. The current scene has Downtown and both piers at priority 10. Downtown and Steward’s Rest Park (20) provide an existing nested pair.

Use Downtown (0), Xa-1 Pier (10) and Waterfront Pub (20) as an illustrative nested test. Set cooldown to zero for the first check.

- [ ] Walk Downtown → pier → pub → pier → Downtown. Show three discoveries followed by two name-only returns.
- [ ] Enter a lower-priority zone while inside the pub. Confirm it stays undiscovered until it wins and the delay expires.
- [ ] Test equal priorities, overlapping volumes with shared data, a disabled winner and exit from all zones.
- [ ] Cross a boundary faster than the delay, then revisit during cooldown. Verify no stale labels, duplicate discoveries or missed location changes.
- [ ] Check long names, HUD scaling, contrast at night and simultaneous mission messages in Play Mode.

## Phase 2 — Save discovery history

- [x] Store the Unity asset GUID on each `ZoneData`. New and duplicated assets receive their own IDs on import. Keep the asset’s .meta file when moving or renaming it.
- [x] Save sorted, unique discovery IDs in `player.body` version 3. Validate them before applying the save and preserve unknown valid IDs.
- [x] Start new games and legacy player versions 1–2 with empty discovery history. Replace history, pending entries and cooldowns on load.
- [x] Restore before applying the player pose and defer zone evaluation during loading. Rebuild overlap membership from physics callbacks and select the highest priority as in Phase 1.
- [x] Verify all ten asset IDs and compile GameCore and EditorTests. Standalone checks passed for nested visits, history replacement, player data round trips, legacy migration and invalid IDs using substitute Unity APIs.

Only discoveries persist. The first visit to a known location after loading uses the return style immediately after the entry delay. The configured revisit cooldown applies again after that announcement.

### Unity acceptance checks

- [ ] Run ZoneManagerTests and WorldPersistenceTests in Edit Mode, including the two-slot save and load test.
- [ ] Save at Xa-1 Pier and continue. Confirm the name appears without the discovery heading or sound.
- [ ] Load inside Steward’s Rest Park and verify Downtown remains suppressed until the player leaves the park.
- [ ] Alternate slots with different discoveries, then start a new game. Check for leaked history or pending labels.
- [ ] Load an older save, verify its existing waypoints, discover a zone, save and reload.

## Phase 3 — Optional map markers

- [x] Add independent world map and minimap options, a sprite and a position offset to each `ZoneData` asset.
- [x] Reuse the shared `MapMarker` registry, Landmark category, labels, filters and clustering. Keep off-screen pier icons off the minimap edge.
- [x] Build one inactive marker per configured location under `ZoneRoot`. Reveal it on discovery independently of HUD notifications.
- [x] Synchronize markers after history restoration and when the layer is re-enabled. Reuse Phase 2 save IDs without replaying discovery events.
- [x] Enable Xa-1 Pier and Xa-2 Pier on both maps using the existing boat sprite. Leave other zone markers off.
- [x] Compile GameCore and EditorTests, check both pier bindings and run the standalone marker cases with substitute Unity APIs.

### Configuring a location

Select the location's `ZoneData` asset before entering Play Mode. Under **Discovery marker**, assign **Marker Icon** and enable **Show On World Map**, **Show On Minimap** or both. A missing icon or two unchecked options disables the marker.

**Marker Offset** uses world metres from the centre of the first matching trigger under `ZoneRoot` in hierarchy order. Use X and Z to move the pin. The location name and description come from the same asset. The map layer indexes authored zones at startup.

### Unity acceptance checks

- [ ] Start a new game. Verify both pier icons remain hidden until discovery.
- [ ] Discover Xa-1 Pier. Check the nearby minimap, world map details and Landmark filter. Xa-2 Pier should stay hidden.
- [ ] Revisit and cross shared volumes. Verify one stationary marker per location even with notifications disabled.
- [ ] Switch between saves with different discoveries and start a new game. Check that old markers disappear without replaying discovery events.
- [ ] Test each map separately, a custom icon, a position offset and an unassigned icon.

## Phase 4 — Optional world reactions

- [x] Crossfade local ambience when priority selection changes. Reuse two looping AudioSources routed through the Ambience mixer group.
- [x] Expose confirmed entry, exit and first discovery as scene UnityEvents. Keep the entry delay independent of HUD settings and revisit cooldown.
- [x] Reuse saved discovery IDs for one-time encounters and character observations. Suppress exit actions when replacing history.
- [x] Verify parent restoration, interrupted fades and first-discovery behavior in standalone tests with substitute Unity APIs.

### Authoring reactions

Set **Ambience** and **Ambience Volume** on a ZoneData asset. The winning zone controls the local loop immediately. An empty clip fades local audio out. Weather and other sound sources continue independently. Both Xa piers use the existing waves recording at 18% volume. Adjust the shared 1.25-second fade on ZoneRoot → ZoneAmbience.

Add a ZoneReaction component to an active scene object for each location that needs scripted actions. Assign the player’s ZoneManager and the ZoneData asset. Wire scene methods in the Inspector.

| Event | Timing |
| --- | --- |
| On Enter | Each time the location stays selected for its entry delay, including returns and loaded locations |
| On Exit | When a confirmed location loses priority or the player leaves it |
| On First Discovery | Once per saved discovery history, after On Enter |

Use On First Discovery for one-time encounters. For a text observation, select ZoneReaction → Observe and enter the line. Steward’s Rest Park uses this hook to queue a comment about its monument through BottomTypewriter. No new save fields are required.

### Unity acceptance checks

- [ ] Enter and leave both Xa piers. Check the fade, pause and Ambience mixer volume.
- [ ] Temporarily assign distinct loops to Downtown and Steward’s Rest Park. Walk in and out and reverse mid-fade. Confirm Downtown returns.
- [ ] Discover the park and verify its observation appears once. Revisit during and after the HUD cooldown.
- [ ] Save inside the park, reload and switch slots. Check that one-time reactions follow each slot’s history.
- [ ] Bind an encounter to the entry and exit events. Check short crossings, shared volumes and disabled HUD notifications.
