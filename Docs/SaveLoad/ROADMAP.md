<!-- AI: Track Saint Aveline save and load phases, implementation boundaries and verification steps. -->
# Save and load roadmap

Use **Pause → Save Game → New Save → Save** to name a manual save. Select an existing slot
and choose **Overwrite** to replace it after confirmation. Both menus list the same files.
Select a saved slot in either menu to **Rename** it or **Delete** it and its backup after confirmation.
Use **Load Game → select a slot → Load** from either menu and confirm the scene restart.
**Only elapsed playtime resumes.** The player starts at the default spawn with the initial world state.
Choose **Main Menu → Continue** to load the newest compatible save directly, without a slot picker or confirmation.
The loading screen shows the selected name. Continue is disabled when no compatible primary save is available.
Neither loading path writes to disk.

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
| [ ] | 2.4 | Capture gameplay screenshots before the menu appears and display them in slot previews. |
| [ ] | 3.1 | Restore calendar and clock alongside existing session playtime. Reuse the existing routine checkpoint logic without duplicating wildlife state. |
| [ ] | 3.2 | Restore weather, precipitation and environmental conditions. |
| [ ] | 4.1 | Restore player position, orientation, health and survival statistics. |
| [ ] | 4.2 | Restore inventory, equipment, weapons and ammunition. |
| [ ] | 4.3 | Restore traversal, occupied vehicle and camera perspective. |
| [ ] | 5.1 | Restore NPC identity, position, health and death. |
| [ ] | 5.2 | Restore NPC inventories and equipment. |
| [ ] | 5.3 | Restore NPC behavior, routines, relationships and objectives. |
| [ ] | 6.1 | Restore doors, lights, switches, containers and destructible objects. |
| [ ] | 6.2 | Restore vehicles, fuel, damage, occupants and cargo. |
| [ ] | 6.3 | Reconcile spawned, collected and destroyed objects. |
| [ ] | 7.1 | Restore wildlife populations, groups and individual animals. |
| [ ] | 7.2 | Restore wildlife routines, habitats, deaths and awareness. |
| [ ] | 8.1 | Restore missions, objectives and story progression. |
| [ ] | 8.2 | Restore dialogue history, decisions, consequences and world events. |
| [ ] | 9.1 | Implement autosaves and quicksaves. |
| [ ] | 9.2 | Enforce permadeath and save restrictions. |
| [ ] | 10.1 | Migrate older file and component versions. |
| [ ] | 10.2 | Add recovery UI, deeper corruption checks and performance tuning. |
| [ ] | 10.3 | Automate full-game round trips and regression tests in player builds. |

## Phase 2.3 verification

1. Open Save Game with no slots. Verify New Save is selected and blank names cannot be confirmed.
2. Save, restart and open Load Game. Check the name, scene, type, local timestamp and elapsed playtime.
3. Create another save with the same name. Verify a second GUID exists. Overwrite one slot and verify only its timestamp, playtime and backup change.
4. Cancel or press Escape during each prompt. Check that selection and pause state are preserved and no files change.
5. Simulate a failed write in an isolated test directory. Verify the prompt remains open, the prior file survives and retry succeeds after correcting the failure.
6. Rename an older save in the Main Menu. Check the new name in the Pause Menu after a restart. Verify its save time, order, slot ID, playtime and backup did not change.
7. Delete one of two identically named slots after checking the confirmation timestamp. Verify only that slot and its backup disappear. Delete the last save and verify Rename and Delete are disabled.
8. In the Main Menu, load the older of two slots with different playtimes. Open Pause → Save Game → New Save and check the live playtime without creating a file. It should include elapsed gameplay since restoration and exclude loading time.
9. Load from the Pause Menu. Verify the default spawn, movement, physics, sound, cursor lock and no weapon discharge from the confirmation click. Cancel a second load and verify the original session remains paused.
10. With a temporary save list open, remove the selected test file before confirming. Verify the error leaves the menu usable. Reopen the list to refresh it. Start New Game and check that no previous load request is replayed.

11. Create two saves with different playtimes. Restart and choose Continue. Verify the newest save name appears while loading and elapsed playtime resumes. Rename the older save and repeat.
12. Delete the newest slot and return to the Main Menu. Verify Continue loads the next compatible slot. Delete the last compatible slot and verify Continue is disabled.
13. In an isolated test directory, put an incompatible or damaged file ahead of a valid save. Verify Continue skips it. With only backups or temporary files left, Continue must stay disabled.

For each menu operation, test cancellation and failure as well as success. Keep errors visible, preserve the current selection where possible and never report success after a failed operation. Verify that renaming an older save does not change which slot Continue selects.

## Integration contract

- Continue rechecks availability at menu startup, on focus, after closing a dialog and on click. `SessionLoad.PrepareLatest` checks primary slots by descending saved UTC time, then ascending GUID for ties. The save type, display name and file modification time do not affect ordering. Skip any slot that fails normal load validation. The click passes the prepared request to the shared scene loader.
- Both menus call `SceneLoader.LoadSave`. `SessionLoad` reads the selected GUID once at confirmation, checks the saved scene, timestamp and name, and prepares restoration through the session manager. The only supported gameplay scene is `Game`. Validation must succeed before the asynchronous scene switch starts.
- `PauseMenuController.Start` consumes the prepared session once before resuming gameplay, or creates a fresh session for a normal start. The only registered participant today is `game.session`. When adding participants that depend on scene objects, separate preflight checks from binding those objects in the destination scene. The session uses scaled Unity time so pausing stops the counter. Tests and simulations can inject their own storage or directory. Run capture and restore synchronously on the main thread with gameplay paused.
- Implement `SaintAveline.Shared.IPersistent` or derive a plain C# adapter from `JsonPersistent<T>` with a serializable state class. Use a permanent ID such as `world.clock`. Use authored or persisted GUIDs for individual objects. Never derive IDs from display names, scene order or runtime instance IDs.
- Register each participant once and unregister it on teardown. IDs must stay fixed while registered. Group dynamic populations under stable system IDs so a different animal count does not change the set of sections.
- `GameSession.Save(name, kind)` returns a new slot GUID. `GameSession.Overwrite(slot)` keeps its GUID, name and type while recording the current scene and playtime. The manager rejects empty registries. Capture must be side-effect free. Store data and stable references instead of Unity objects.
- `Load(slot)` requires matching IDs. Each participant must parse and validate without mutation in `PrepareRestore`. The manager then runs the returned actions in ordinal ID order. An exception during application does not roll back earlier actions. Resolve cross-system references after all data is available in a future integration phase.
- Version 2 stores the slot GUID, UTC ticks, metadata and an array of ID/JSON pairs at `Application.persistentDataPath/Saves/<guid>.json`. The GUID uses 32 hexadecimal digits. Display names remain separate from filenames. Version 1 development files lack metadata and are reported as incompatible. The catalog validates the envelope and session. Each additional participant validates its own data on load.
- Writes flush a temporary file in the same directory and move or replace it. Overwrites check the previous envelope before rotating it to `.json.bak`. This check cannot validate gameplay semantics. `Load(slot, backup: true)` reads the previous revision without changing disk files. Save recovered state to a new slot if the original is corrupt.
- Both browsers use `ISaveCatalog` to manage slots by GUID. Rename atomically updates primary metadata without rotating the backup. Delete temporarily moves the primary aside and restores it if backup removal fails. This two-file operation is not crash-atomic.
- File and validation errors propagate to the caller. Phase 2.3 must report them without dismissing the dialog or indicating success. Settings remain in `settings.json` and reuse only the atomic file writer.

## Verification

Run `SaveManagerTests` in the Unity Edit Mode Test Runner. These tests use temporary directories.
Also change a volume setting, restart and confirm the saved preference survives.

The Player and Editor assemblies compiled during implementation. All 26 persistence test bodies passed outside Unity
with a temporary JSON adapter. Native Edit Mode execution remains pending because the sandbox blocked
the Unity Package Manager socket. Verify Unity JSON handling and backup rotation on each target platform.
