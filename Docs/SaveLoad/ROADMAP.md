<!-- AI: Track Saint Aveline save and load phases, implementation boundaries and verification steps. -->
# Save and load roadmap

Phases 2.1 and 2.2 provide the persistence API and disk storage. The menus still use
`SampleSaveCatalog`. No gameplay systems register yet. Starting a new session still resets the sample saves.

| Done | Phase | Description |
| --- | --- | --- |
| [x] | 1.1 | Select the save browser design. |
| [x] | 1.2 | Implement slot selection, sample previews and details. |
| [x] | 1.3 | Connect the main and pause menus, including Continue, Rename, Delete and Overwrite. |
| [x] | 2.1 | Add IPersistent, stable registration keys, a save manager and validation before restore. |
| [x] | 2.2 | Write versioned JSON files atomically and keep one previous revision per slot. |
| [ ] | 2.3 | Replace the sample catalog with disk-backed metadata, slot listing, naming, deletion and Continue. Create the session manager, register participants, wait for scene readiness and surface storage failures in the UI. |
| [ ] | 2.4 | Capture gameplay screenshots before the menu appears and display them in slot previews. |
| [ ] | 3.1 | Restore calendar, clock and elapsed playtime. Reuse the existing routine checkpoint logic without duplicating wildlife state. |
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

## Integration contract

- Create one `SaveManager(new SaveFileStorage())` per game session. Tests and simulations can inject their own storage or directory. Run capture and restore synchronously on the main thread with gameplay paused.
- Implement `SaintAveline.Shared.IPersistent` or derive a plain C# adapter from `JsonPersistent<T>` with a serializable state class. Use a permanent ID such as `world.clock`. Use authored or persisted GUIDs for individual objects. Never derive IDs from display names, scene order or runtime instance IDs.
- Register each participant once and unregister it on teardown. IDs must stay fixed while registered. Group dynamic populations under stable system IDs so a different animal count does not change the set of sections.
- `Save()` returns a new slot GUID. `Save(slot)` overwrites it. The manager rejects empty registries. Capture must be side-effect free. Store data and stable references instead of Unity objects.
- `Load(slot)` requires matching IDs. Each participant must parse and validate without mutation in `PrepareRestore`. The manager then runs the returned actions in ordinal ID order. An exception during application does not roll back earlier actions. Resolve cross-system references after all data is available in a future integration phase.
- Version 1 stores the slot GUID, UTC ticks and an array of ID/JSON pairs at `Application.persistentDataPath/Saves/<guid>.json`. The GUID uses 32 hexadecimal digits. Display names will remain separate from filenames.
- Writes flush a temporary file in the same directory and move or replace it. Overwrites check the previous envelope before rotating it to `.json.bak`. This check cannot validate gameplay semantics. `Load(slot, backup: true)` reads the previous revision without changing disk files. Save recovered state to a new slot if the original is corrupt.
- File and validation errors propagate to the caller. Phase 2.3 must report them without dismissing the dialog or indicating success. Settings remain in `settings.json` and reuse only the atomic file writer.

## Verification

Run `SaveManagerTests` in the Unity Edit Mode Test Runner. These tests use temporary directories.
Also change a volume setting, restart and confirm the saved preference survives.

The Player and Editor assemblies compiled during implementation. Six test bodies passed outside Unity
with a temporary JSON adapter. Native Edit Mode execution remains pending because the sandbox blocked
the Unity Package Manager socket. Verify Unity JSON handling and backup rotation on each target platform.
