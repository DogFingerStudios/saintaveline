<!-- AI: Prioritize acceptance tests for the shared map system across phases 1–7. -->
# Map testing roadmap

Use a disposable save slot. Record the commit, platform, build type and result for each check. Tick only after observing the expected result. Run the MapMarkerTests Edit Mode suite first.

## Pass 1 — Navigation and persistence

- [ ] **1. HUD alignment (1–2).** Walk from the pier to the circle, turn 90°, switch map orientation and zoom. Check heading, player centring, objective pulse, edge clamping and distance limits against the baked streets.
- [ ] **2. Chart interaction (3).** Open M, pan, zoom, hover and pin. Check the topmost overlapping icon wins. Hide vehicles and missions independently. The HUD stays unchanged. Reopen the chart and check filters persist.
- [ ] **3. Discovery (5).** Start outside 25 m, approach, leave, save and reload. Expect one reveal, persistent visibility and no repeated reward. Start fresh and check hidden state. Repeat with radius zero using a scripted reveal and a linked dialogue node.
- [ ] **4. Waypoints (6).** Right-click after panning and zooming. Create, rename, change the icon and reject a duplicate. Confirm the world ring, HUD metres and NPC Go To destination agree. Reload and approach within 5 m. Only clear-on-arrival points disappear. Delete the retained point.

## Pass 2 — Gameplay and lifecycle

- [ ] **5. Vehicles and objectives (2–4).** Enter and exit the truck and boat. Check occupied icons hide and return, low fuel alerts appear and inactive objectives vanish on success or failure. Check both maps.
- [ ] **6. Visibility and reuse (1, 4).** Disable and re-enable markers, renew a temporary hazard and let it expire. Check for duplicate icons and stale legend rows. Check overnight hours, roof transitions and health alerts. Verify static refresh and event-driven pose changes.

## Pass 3 — Scale and authoring

- [ ] **7. Overview groups (3, 7).** Place three businesses of equal priority within one cell. Verify ×3, pan, filter and restore. Click to zoom and select individually. Test Never Cluster, an alert and an overlapping waypoint. Verify no HUD grouping.
- [ ] **8. Pose scheduling (1, 5, 7).** Compare moving icons with Throttle Distant on and off across 100 m and 300 m. Check the 0.1 s and 0.25 s intervals, immediate near updates and accurate discovery even during throttling.
- [ ] **9. Authoring tools (5, 7).** Move a discovery target with an offset and check its cyan radius. Set radius to zero. Validate a prefab with no sprite and an inverted distance range, then correct both and rerun. Check inactive children too.
- [ ] **10. Performance (1–7).** Run the Editor benchmark from the main roadmap at all three sizes. Expect no recurring stationary icon allocations or dirty requests after warm-up. Repeat the pier walk in a development build with the chart closed, open and panning. Capture CPU, GC and Canvas rebuilds. Confirm closed chart samples stop and pooled counts stabilize.
