<!-- AI: Define the GitHub issue for weather-driven wildlife decisions, renewable resources and population ecology. -->
# [Phase 9.x] Wildlife — Weather, Food Availability and Population Ecology

## Goal

Make Saint Aveline wildlife respond to environmental pressures even when the player is elsewhere. A depleted grazing site should send goats to another suitable patch. Rain and strong winds should change when and where birds feed, fly and roost. Phase 9 can proceed independently of Phase 8.3 collision work.

## Existing architecture

In this Unity 6000.x project, start in `Assets/_Game/Environment/Wildlife`. Review `AnimalSpecies`, `AnimalGroup`, `AnimalNeeds`, `AnimalSchedule`, `AnimalScheduleSystem`, `WildlifeHabitat`, `WildlifeHabitatAuthoring`, `HabitatRegistrySystem`, `PopulationSystem` and `RoutineCheckpoint`.

The game already provides a clock, species routines, habitat reservations, individual needs, threat interruptions and mortality. Reuse `Assets/_Game/Weather/WeatherController.cs` for weather. Inspect its current exposed values and assembly boundaries before designing the integration.

## Implementation plan

### 9.1 — Environmental data and species preferences

- Publish one shared snapshot of current conditions to ECS. Include rain, snow intensity and accumulation, wind strength and direction, daylight and time of day. Include temperature only if available.
- Combine global conditions with locally authored exposure and shelter. Provide a predictable fallback for scenes without weather or a clock, including WildlifeTesting.
- Configure tolerances and preferences on species assets. Avoid per-animal calls to managed weather controllers.

### 9.2 — Weather-dependent decisions

Use existing activity selection and schedule interruption paths. Allow delayed departure, early roosting, shelter and resumption of the current routine. Add threshold hysteresis or minimum dwell times to prevent repeated reversals.

Use these proposed starting behaviors for playtesting.

| Condition | Sparrows | Crows | Goats |
| --- | --- | --- | --- |
| Light rain | Limit exposed activity | Continue feeding | Continue grazing |
| Heavy rain | Seek cover | Seek sheltered perches | Seek shelter |
| Strong wind | Reduce flight | Adjust flight and route choice | Prefer protected ground |
| Snow | Seek accessible food | Expand food search | Seek sheltered grazing |

### 9.3 — Consumable habitat resources

Add resource type, capacity, remaining quantity, consumption rate, regeneration rate and delay, environmental modifiers and an unlimited option. Preserve existing habitats by default. Keep quantity separate from occupancy and reservation limits.

Consume resources only during the relevant activity. Handle simultaneous consumers without negative stocks or double counting. Eight feeding goats should deplete a patch faster than one. Apply elapsed simulation time so the same model works with Phase 10.

### 9.4 — Habitat selection and competition

Extend existing searches with reachability, distance, capacity, remaining resources, shelter, exposure, species preferences, individual needs, recent threats and competition. Retain a suitable destination when alternatives are nearly equal.

Release invalid claims, find reachable alternatives and report the reason when none exist. Preserve manual commands and existing emergency responses. A commanded activity may require a different site.

### 9.5 — Population ecology

Estimate carrying capacity from usable resources. Track demand, competition and redistribution between habitats. Evaluate configurable consequences of prolonged hunger, dehydration and exposure. Preserve player-caused population losses instead of automatically replacing every dead animal.

Keep reproduction, migration, disease, aging and natural mortality as separate future features unless explicitly approved.

### 9.6 — Persistence and diagnostics

Persist stocks, regeneration timing, population losses and relevant decisions with stable habitat identifiers. Account for elapsed time exactly once on restore. Show resource quantities, weather effects and destination-selection reasons in the Inspector. Add weather overrides and accelerated depletion and recovery to WildlifeTesting without changing island assets.

## Acceptance checklist

- [ ] Sparrows, crows and goats use configurable responses to the same conditions.
- [ ] Severe weather can interrupt routines. Improving conditions allow recovery without repeated switching.
- [ ] Arriving, reserving or pausing does not consume food. Actual consumption scales with feeding animals.
- [ ] Stocks stay within limits, regenerate correctly and support unlimited habitats.
- [ ] Competing groups select valid alternatives when a site runs out. Unreachable sites produce useful diagnostics.
- [ ] Accelerated time, midnight and checkpoint restoration preserve stocks, claims and population losses.
- [ ] Manual commands, combat, escape and death still work. The range remains usable without island weather.
- [ ] Compare one and eight consumers and verify that many short updates agree with a longer elapsed-time update.

## Delivery

Begin with 9.1 and deliver each subphase independently. Reuse existing assets, activity states and shared decision policies. Keep environmental data, simulation and presentation separate. Avoid hardcoded species checks. Update `Docs/Wildlife/README.md` and `Docs/Wildlife/ROADMAP.md`. Provide a Git commit message with the subphase number and five priority tests per implementation. Record what was verified in Unity.
