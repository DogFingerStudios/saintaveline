<!-- AI: Define the GitHub issue for wildlife scheduling, simulation detail, presentation costs and profiling. -->
# [Phase 10.x] Wildlife — Simulation LODs, Scheduled Updates and Performance Optimization

## Goal

Support hundreds or thousands of animals on Saint Aveline while keeping nearby wildlife responsive. A distant sleeping flock should require little processing until something changes. Offscreen animals must continue traveling, eating, resting and following schedules.

## Existing architecture

The Unity 6000.x project uses ECS, Burst jobs, spatial hashing, pooled GameObject views and managed ground navigation. Start in `Assets/_Game/Environment/Wildlife`.

- **Simulation:** `PopulationSystem`, `AnimalGroup`, `AnimalScheduleSystem`, `AnimalNeeds`, `HabitatRegistrySystem`, `WildlifeThreatSystem` and `AnimalDeathSystem`.
- **Movement:** `GroupSteeringSystem`, `GroupNeighborhood`, `BirdMovementSystem`, `BirdAvoidanceSystem`, `GroundMovementSystem` and `NavMeshRoute`.
- **Presentation:** `BirdPresentationSystem`, `AnimalVisualPool` and `AnimalCalls`.

Review `Docs/AI_NAVMESH.md` and the current Phase 9 implementation. Preserve resource consumption and weather responses where implemented. Keep scheduling reusable for future humanoid NPCs.

## Implementation plan

### 10.1 — Establish a baseline

Profile before changing behavior. Record hardware, build type, graphics settings, population sizes, camera route, time of day and weather. Use repeatable scenarios in WildlifeTesting and on the island.

Measure main-thread and worker time, ECS systems, spatial and physics queries, navigation, animation, IK, audio, rendering, memory and recurring allocations. Capture typical frame times and spikes. Agree on measurable budgets from the baseline before optimizing.

### 10.2 — Shared simulation detail levels

Use the following as starting values for profiling. Keep simulation detail independent of rendering detail.

| Level | Distance | Initial behavior |
| --- | --- | --- |
| 0 — Full | 0–40 m | Full movement, sensing, animation, physics and interaction |
| 1 — Nearby | 40–120 m | Reduce perception and decision frequency |
| 2 — Distant | 120–400 m | Simplify movement and simulate appropriate decisions by group |
| 3 — Remote | Beyond 400 m | Schedule decisions, arrivals and other events |

Support species settings, group and individual overrides, visibility, combat, separate entry and exit thresholds, configurable update rates and per-frame processing budgets.

### 10.3 — Scheduled decisions and elapsed time

Let activities determine their next meaningful update. Use a due-time scheduler that avoids scanning every remote animal every frame. Invalidate stale work when an animal dies, changes activity or leaves a population.

| Activity | Next useful update |
| --- | --- |
| Sleep | Wake time |
| Feed | Resource depletion, satisfaction or end of visit |
| Travel | Arrival or route checkpoint |
| Rest | Fatigue recovery |
| Regroup | Rendezvous |
| Escape | Frequent checks until safe |

Wake early for player approach, audible shots or explosions, group alarms, changed weather, depleted resources, invalid habitats, schedule changes, damage and death. Respect pauses, accelerated time and clock changes. Handle multiple crossed events in order without applying elapsed time twice.

### 10.4 — Reduced-detail movement

For distant birds, use group destinations, centers, velocities and arrival estimates. Preserve membership and approximate dispersion. Restore individuals without synchronized teleportation.

For ground animals, reduce NavMeshAgent work using validated routes and route progress. Preserve zone crossings and navigation constraints. Prevent travel through buildings, water or disconnected areas. Keep individual identity, health, needs, activity, destination and reservations authoritative while views are inactive.

### 10.5 — Presentation and physics

Profile pooling, animation cadence, procedural IK, skinned meshes, shadows, audio aggregation, physical collision, weapon hitboxes, sight and obstacle rays. Reduce unnecessary work independently. Keep visible animals within weapon range targetable. Preserve any Phase 8.3 collision behavior when interaction becomes possible.

### 10.6 — Predictive activation

Use player position, velocity, travel mode and plausible approach speed to estimate time until interaction. Account for walking, sprinting, trucks, boats, sightlines, weapon range, camera changes and teleportation. Budget restoration across frames and provide a safe immediate path for sudden arrivals.

Avoid visible spawning, position jumps, synchronized animation starts, duplicate entities, lost reservations and activation spikes.

### 10.7 — Persistence and regression tools

Expose simulation and presentation levels, last and next update, activity, estimated arrival, activation reason, population counts by level and system costs. Add forced detail levels to WildlifeTesting. Restore remote populations and pending decisions from checkpoints without duplicating events.

## Acceptance checklist

- [ ] Comparable before-and-after profiles demonstrate reduced remote CPU cost against the agreed baseline.
- [ ] Sleeping groups remain dormant until due or interrupted. Remote travel and daily routines continue.
- [ ] Needs and available Phase 9 resource quantities agree with full-detail reference runs within documented tolerances.
- [ ] Rapid approach, camera changes and teleportation restore interaction before the player can observe missing animals.
- [ ] Visible wildlife remains targetable. Injury, death and cleanup survive transitions.
- [ ] Repeated transitions and checkpoint reloads preserve identities, routes, claims and population counts.
- [ ] Steady-state updates avoid recurring allocations where practical. Document remaining costs and spike measurements.
- [ ] Save benchmark instructions and results. Reserve large-scale stress testing and population tuning for Phase 11.

## Delivery

Start with 10.1. Deliver each subphase independently. Prefer filtered ECS queries, reusable state-driven scheduling and jobs where profiling supports them. Avoid species-specific schedulers. Update `Docs/Wildlife/README.md` and `Docs/Wildlife/ROADMAP.md`. Provide a Git commit message containing the subphase number and five priority tests per implementation. Separate measured results from estimates and pending Unity checks.
