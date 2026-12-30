<!-- AI: Track the remaining Saint Aveline save and load work and its acceptance criteria in one GitHub issue. -->
# Save/Load Phases 8–11 — Persist wildlife and story progress, add save rules and verify recovery

## Where to resume

Start with **8.1**. Phase 7.3 is implemented. Manual saves already cover the clock, weather, player, NPCs, waypoints, placed objects, vehicles, cargo and loose pickups. The current file format is version 2 and the game session is version 9. Use `Docs/SaveLoad/ROADMAP.md` for the full integration contract.

Before extending the format, keep a version 9 save as a regression fixture. Run `SaveManagerTests` and `WorldPersistenceTests` for a baseline. Phase 7.3 passed 140 Edit Mode checks. Still verify pickup ownership, dropped weapon ammunition and repeated loads in Play Mode.

## Implementation checklist

### Phase 8 — Wildlife

- [ ] **8.1 — Populations and identity.** Reconcile authored and spawned flocks, herds and individual animals by stable IDs. Save species, group membership, position and orientation. Bind after the wildlife scene and ECS world are ready. Coordinate with initial spawning so loading never creates a second population. Start with one flock and the Downtown Goats.
- [ ] **8.2 — Behavior and survival.** Restore routine progress, current activity, habitat destinations and reservations, health, deaths and awareness. Use the restored game clock. Rebuild paths and transient ECS references. Define a safe fallback for a missing habitat or group.

**Verify** by saving with goats traveling, birds fleeing and one animal dead. Reload twice. Compare counts, membership, destinations and awareness. Confirm dead animals stay dead and habitat slots are reserved only once.

### Phase 9 — Missions and story

- [ ] **9.1 — Missions and objectives.** Inspect `MissionManager`, its initial mission setup and task timers. Persist active and completed missions, objective progress, failure state and remaining time. Refresh the HUD and map without restarting the initial mission or granting rewards again.
- [ ] **9.2 — Dialogue and consequences.** Give persistent story content stable IDs. Record visited dialogue nodes, decisions, resulting flags and triggered world events. Reconnect NPC and world references after loading. Reuse existing NPC relationship and world object records instead of applying consequences twice.

**Verify** by saving midway through a timed objective and after a consequential choice. Reload from both menus. Check the timer, available dialogue, NPC relationships and event outcomes.

### Phase 10 — Save policy

- [ ] **10.1 — Autosaves and quicksaves.** Reuse `SaveKind`, the existing session, storage, previews and save browser. Agree on triggers, bindings and slot rotation. Protect manual slots, prevent overlapping writes and verify Continue selects the latest eligible save.
- [ ] **10.2 — Permadeath and restrictions.** Agree on restricted situations, death handling and recovery rules before implementation. Centralize eligibility across manual saves, automatic saves, quick actions, Continue, Load and backup recovery. Explain blocked actions in the UI.

**Verify** that rotating saves never replaces a manual slot, interrupted writes retain a valid revision and every entry point applies the agreed death policy after restart.

### Phase 11 — Compatibility and reliability

- [ ] **11.1 — Migrations.** Version the file and individual sections independently. Test supported legacy fixtures, including version 9 sessions without wildlife or mission data. Supply documented defaults. Reject unsupported future versions without modifying the original.
- [ ] **11.2 — Recovery and performance.** Surface valid backups in the browser. Validate corrupt, incomplete and inconsistent records before leaving the current scene. Preserve the original during recovery. Measure save time, load time, file size and allocation pressure with representative populations.
- [ ] **11.3 — Player build regression tests.** Automate save, exit, restart, load, overwrite and reload in a standalone player using isolated storage. Compare persistent state across all systems. Include legacy saves, corrupt primaries, backup recovery and repeated loads.

**Verify** that a failed load leaves the current game intact, a recovered save opens after restart and repeated loads preserve item ownership, population counts and one-time story events.

## Integration notes

- Start in `Assets/_Game/Persistence/`. Reuse `JsonPersistent<T>`, `GameSession.RegisterSections`, `SaveCatalog`, `SessionLoad` and `SaveManager`. Keep version checks consistent between discovery, preflight and scene binding.
- Group dynamic entities under stable section IDs. Never serialize Unity instance IDs, ECS handles, scene order or display names as identities.
- Validate before mutation. Restore dependencies before resuming simulation. Add explicit post-restore reconciliation where section ordering alone cannot resolve references.
- Update the roadmap and add regression tests with each phase. Record decisions about save rotation, permadeath and recovery there.

## Separately deferred navigation work

These unchecked roadmap items are **not prerequisites for Phase 8**. Keep the existing startup behavior unless profiling justifies reopening optimization. Use **Tools → Saint Aveline → Benchmark Game Loading** to compare against the current 144 tile registrations.

- [ ] **3.6.6.2** — Register tiles near the player, active NPCs and wildlife first. Defer the rest and retain registered tiles.
- [ ] **3.6.6.3** — Preload tiles as entities move and measure gameplay frame gaps.
- [ ] **3.6.6.4** — Prepare routes to distant destinations across unregistered zones.
- [ ] **3.6.6.5** — Unload unused tiles without breaking active routes. Compare startup time, memory and frame gaps.

Close the persistence work when Phases 8–11 pass their checks. If navigation remains deferred, carry those four items forward in the roadmap.
