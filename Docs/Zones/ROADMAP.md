<!-- AI: Track zone selection, discovery notifications, persistence and map integration for Saint Aveline. -->
# Zone discovery roadmap

**Unity 6000.x · Phase 1 implemented · Play Mode verification pending**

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

- [ ] Give each location a stable identifier. Store discovered IDs per save slot through the existing save system.
- [ ] Restore history before announcing the loaded location. Test new games, older saves, slot changes and loading inside nested zones.

## Phase 3 — Optional map markers

- [ ] Configure marker visibility, icon and position per location. Reveal enabled markers on discovery through the existing map system.
- [ ] Restore markers from saved discoveries. Verify one marker per location across revisits, shared volumes and reloads.

## Phase 4 — Optional world reactions

- [ ] Allow ambience, scripted encounters and character observations to subscribe to location changes or first discovery.
- [ ] Verify that leaving a nested zone restores the enclosing ambience without replaying one-time events.
