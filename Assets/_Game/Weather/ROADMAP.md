<!-- AI: Plans spatial weather, atmospheric rendering and verification for Saint Aveline. -->
# Saint Aveline weather roadmap

**Status** — Proposed for Unity 6000.x and URP. All ten phases are pending.

From Second Xa Pier, the player should be able to watch rain fall over the sea, see the storm cross downtown and hear it reach the pier. Driving away from the storm should take the player back into sunlight while the storm continues behind them.

## Before implementation

- [ ] Trace how `WeatherController`, `WeatherSurfaces`, `CloudField`, `EnvironmentController` and `GameTimeController` share time, lighting, wind and saved conditions. Identify which system owns each value before adding new effects.
- [ ] Record clear and rainy baselines in a standalone build at fixed resolution and quality. Use the pier-to-roundabout walk and a stationary offshore view. Record median and P95 frame times, CPU and GPU cost where available, and allocations. Repeat after each phase.

## Phase 1 — Spatial weather simulation

- [ ] Define moving cells with world positions, footprints, cloud base and depth, precipitation, wind and lifetime. Use a repeatable seed and game time. Keep the existing weather presets available for testing.
- [ ] Provide a shared location-based weather query and matching data for shaders. Blend overlapping cells smoothly. Keep storm movement independent of the camera.
- [ ] Run a repeatable crossing with probes offshore, downtown and at the pier. Verify arrival order, pause and time acceleration.

## Phase 2 — Volumetric clouds

- [ ] Render cloud density from the cell data in URP. Prototype reduced-resolution ray marching, temporal reprojection and a cheaper sky fallback using the existing sky shader.
- [ ] Check cloud silhouettes from sea level and the caldera rim. Check for ghosting during fast turns and camera changes.

## Phase 3 — Cloud shadows

- [ ] Project cloud coverage along the sun direction onto terrain, buildings and sea. Reconcile this with existing direct-light attenuation to avoid darkening surfaces twice.
- [ ] Track a cloud and its shadow across both Xa piers at noon and late afternoon.

## Phase 4 — Sun shafts and atmospheric scattering

- [ ] Add volumetric sun shafts through cloud gaps, with terrain and building occlusion. Blend coastal haze and caldera fog with the day/night lighting.
- [ ] Check sunrise, noon, sunset and night. Verify that roofs block shafts and the horizon stays stable during camera movement.

## Phase 5 — Local rain and distant rain curtains

- [ ] Anchor distant precipitation to cloud bases and drift it with wind. Fade into nearby rain using the same precipitation footprint. Reuse existing rain effects and shelter checks.
- [ ] Approach a storm by boat, cross its edge by truck and take shelter on foot. Check for gaps, double rain, indoor leakage and rain on the dry side of the front.

## Phase 6 — Lightning, thunder and rain audio

- [ ] Place lightning within active storms. Schedule thunder from strike distance and blend existing rain clips by local intensity and shelter.
- [ ] Verify that an offshore flash precedes thunder while the pier is dry. Check indoor and truck cabin transitions.

**Waterfront checkpoint** — Complete [waterfront Phase 5](../Environment/Harbor/ROADMAP.md#phase-5--lighting-and-atmosphere) under the new sky before tuning wet surfaces.

## Phase 7 — Surface wetness and drying

- [ ] Extend existing road, ground and terrain weather effects with local accumulation, shelter, drainage and gradual drying. Preserve snow cover, melting and tracks.
- [ ] Compare a covered stall, an exposed dock and a dry district before and after a storm. Confirm wetness survives camera and LOD changes.

## Phase 8 — Wind and environmental response

- [ ] Share wind and gust samples across vegetation, waves, flags and loose objects. Reduce distant animation work.
- [ ] Verify wave response, boat motion, hull masks, ropes and foam together. Recheck the low approaches at finger piers 5 and 8.

## Phase 9 — Forecasting, persistence and gameplay

- [ ] Derive forecasts from cell trajectories. Expose local conditions for navigation, repair jobs and NPC perception.
- [ ] Extend existing weather saves with simulation state and local accumulation. Provide defaults for older saves.
- [ ] Reload mid-storm and compare the next landfall with uninterrupted play. Verify a new game clears prior storm state.

## Phase 10 — Quality presets and performance

- [ ] Scale cloud resolution, sampling, shadows, shafts and precipitation independently. Keep storm timing and gameplay consistent across presets.
- [ ] Repeat the baseline routes in clear weather and heavy rain. Document frame costs, memory, visual compromises and recommended settings for each tested device.

**Final integration** — Complete waterfront Phases 6 and 7 using the shared wind and wetness data. Repeat the pier crossing and verify transitions from offshore to indoors.
