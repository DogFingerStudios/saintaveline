<!-- AI: Explain tile selection, navigation builds, zone connections and route checks in Unity 6. -->
# AI navigation

## Rebuild a local area

1. Open **Game** alone in Edit Mode. Close any open SubScenes. Save scene edits and bake changed vegetation first.
2. Expand **AI Navigation** in the Hierarchy. Select a zone to see its cyan 1,000 × 1,000 m outline with Gizmos enabled. Select both neighbors for edits near a border. A change near a corner can affect four cells.
3. Open **Tools → Saint Aveline → Rebake Game Navigation**. The **Island Navigation** window uses the selected zones or defaults to **Waterfront (4)**. Hover over grid cells to see their scene names. North is up.
4. Check the profiles that need the change. Use **Humanoid** for walking NPCs and **Medium Quadruped** for goats. Choose a **Gameplay Zone**, click **Select Visible Tiles**, or select individual cells on the grid.
5. Click **Bake Selected** to force a rebuild. Use **Bake Changed in Selection** for routine updates. It compares source and settings hashes with the last successful local bake in `Library/NavigationZones`. Uncached cells bake on the first run. Shared terrain changes can affect multiple cells. Force a bake after restoring assets or changing classification code.
6. Keep the window open. The Editor collects sources, then builds one zone and profile at a time. **Cancel Bake** discards the current candidate. Completed assets stay saved.
7. Run **Check Downtown Crossings**. Check the Console for `[Navigation]` and test the edited route in Play Mode. Commit changed data files with their metadata and any related scene edits. Leave the local cache out of Git.

For example, to update only the southwest goat zone, check only **Medium Quadruped**, click **Clear**, select **0,0** and click **Bake Selected**. The expected output is `Assets/_Game/Scenes/Game/Navigation/Zone_0_0/Zone_0_0_MediumQuadruped.asset`.

### Bake crossings without rebuilding tiles

Open **Game** alone in Edit Mode with the island terrain enabled. Select **Tools → Saint Aveline → Rebake Game Navigation → Bake All Crossings Only**. This button ignores the zone and profile selection. Check for four Console messages reporting 60 boundaries each. Each profile has a separate `*Crossings.asset` under `Assets/_Game/Scenes/Game/Navigation`. Commit the generated assets, their metadata and the profile references.

Both normal bake commands update the shared edges of each tile they save, including edges with unselected neighbors. Skipped tiles retain their existing data. Use **Bake All Crossings Only** after changing the crossing algorithm or replacing tile data outside Island Navigation. A change to walkable geometry still requires a tile bake.

Use **All Zones** and all four profiles for a complete rebuild of the existing grid. This queues 144 jobs and can take a long time. The standard NavMesh Surface Bake button bypasses the island classification and crossing checks. A player build uses the saved assets. It does not require a runtime bake.

## Select visible tiles

Frame the work area in the Scene view, then click **Select Visible Tiles** below the grid. The button replaces the cell selection and keeps your checked profiles. It uses the last active Scene view, including in orthographic mode. Click it again after panning or zooming.

The camera checks the 3D bounds of each 1 km cell. Partly visible cells and cells behind scenery can be selected. Use a top-down view for a smaller selection, then adjust individual cells before baking.

## Scene and assets

The **AI Navigation** GameObject owns 36 zone markers. Each marker has four children, one each for Humanoid, Small Quadruped, Medium Quadruped and Large Quadruped. Each child has a NavMeshSurface, a GroundNavigationSurface and its own saved NavMeshData. All enabled tiles are registered before gameplay starts. Splitting the files reduces the scope of a rebake. It does not stream zones or reduce total geometry.

**Runtime loading.** The root has a `NavigationStartup` component. Menu and saved-game transitions register the existing bakes in batches. **Tiles Per Frame** defaults to 4. **Frame Budget Ms** defaults to 8. A batch ends after either limit. One tile and its crossings must finish before the loader can yield, so a frame can exceed the budget. Ladders, herds and agents resume after the final tile. Direct Play Mode entry and Edit Mode use normal Unity registration. Changing these limits requires no rebake.

| Downtown marker | Grid cell | Position |
| --- | --- | --- |
| NavMeshZone | 0,1 | Northwest |
| NavMeshZone (1) | 0,0 | Southwest |
| NavMeshZone (2) | 1,1 | Northeast |
| NavMeshZone (3) | 1,0 | Southeast |

The original selection outlines overlap. The saved surfaces divide the ground along complete Unity tile edges for each agent type. Their bounds can differ slightly from the outlines. Keep the shared origin, transforms, volume sizes and profile assignments intact.

[GameNavigationMenu](../Assets/Editor/GameNavigationMenu.cs) controls the queue. [IslandNavigationSources](../Assets/Editor/IslandNavigationSources.cs) collects nearby geometry and classifies terrain in 12 m cells. Use NavMesh Modifier Volumes for local corrections and rebake affected profiles. Changing species travel costs alone needs no bake. See [wildlife settings](Wildlife/README.md#phase-614--shared-navigation).

## Gameplay Zone lookup

Choose **Gameplay Zone** in **Tools → Saint Aveline → Rebake Game Navigation**. This replaces the grid selection with all cells whose checked agent surfaces overlap the Zone. Multiple triggers with one display label contribute to the same selection. Changing profiles recalculates the selection. Clicking a cell switches to **Manual selection**. Review the highlighted cells before clicking **Bake Selected**.

**Downtown** — Choose **Saint Aveline (Downtown)** for `0,2` and `1,2`. **Waterfront (4)** selects the original four cells around the piers in rows 0 and 1.

### Add or update a Zone

1. In Game, place a Zone prefab under **ZoneRoot**. Assign a Zone Data asset with **Name** set to **Bob's House**. Fit the Box Collider to the property and enable **Is Trigger**. Save the scene.
2. Choose **Tools → Saint Aveline → Update NavMesh Zone Names** after adding, renaming, moving or removing Zones. The command opens or refreshes the bake window. It does not bake anything. Opening **Rebake Game Navigation** also scans the scene.
3. Select **Bob's House** from **Gameplay Zone**. The label includes the asset name in parentheses when it differs. A Zone without a display name uses its GameObject name. A Zone Data asset alone has no position and will not appear.

The scanner includes inactive Zone objects. If no cells match, check that the Zone has a trigger Box Collider on the same GameObject and that a checked profile covers the location.

### Scene reference

The table lists **X,Z** cells by 1 km grid outline. The selector uses the actual tile-aligned surface bounds, so the exceptions below apply automatically. A selected cell does not guarantee walkable ground.

| Gameplay Zone | GameObject under ZoneRoot | Grid cells |
| --- | --- | --- |
| Saint Aveline (Downtown) | `Downtown` | `0,2` · `1,2` |
| Holly's House | `HollysHouse` | `1,2` |
| Steward's Rest Park | `StewardsRestPark` | `1,2` |
| Xa-1 Pier | `FirstXaPier` | `0,0` |
| Xa-2 Pier | `SecondXaPier` | `1,0` |
| Sablelight Beach | `SablelightBeach`, `SablelightBeach2` | Both in `0,0` |
| Lognom's Island | `LognomsIsland` | `2,3` · `3,3` |
| Lognom's Pond | `LognomsPond1` | `2,3` · `3,3` · `2,4` · `3,4` |
| Lognom's Pond | `LognomsPond2` | `2,3` · `3,3` · `2,4` · `3,4` |
| Lowmark Island | `LowmarkIsland` | West of the grid |
| Pride Rock Beach | No trigger in Game | Unmapped |

**Profile-specific boundaries**

- **Lognom's Pond** — For Medium Quadruped edits along the southern edge of `LognomsPond2`, include `2,2` and `3,2`. Those surfaces extend about 2 m into the trigger.
- **Lowmark Island** — Only the Large Quadruped surface bounds in `0,1` and `0,2` reach part of this trigger. No profile covers the full trigger. Its Zone Data field is unassigned. Pride Rock Beach has a Zone Data asset but no placed trigger to locate it.

The menu refreshes the live selector only. Update this reference table separately if the scene changes.

## Crossing a boundary

When neighboring surfaces for the same profile load, [GroundNavigationSurface](../Assets/_Game/Environment/Wildlife/Movement/Ground/GroundNavigationSurface.cs) registers bidirectional ground links. Disabling the zone removes its links. The first of the two tiles to load waits for its neighbor. The second installs each saved link once. A successful rebake refreshes the affected connections. Links do not add objects to the Hierarchy.

During baking, [ZoneCrossings](../Assets/_Game/Environment/Wildlife/Movement/Ground/ZoneCrossings.cs) samples terrain at 1 m intervals. It checks walkable landings, height differences and paths to the edge. It keeps one level strip per interval of samples, up to 64 links per shared edge. The 60 internal edges across four profiles can use at most 15,360 generated links. Unity also uses links for other traversal.

The bake records both NavMesh assets, bounds, agent type, radius and climb limit. An empty result means the edge is blocked. If an entry is missing or its inputs no longer match, the loader samples that edge as before. The startup profile reports this work under `ZoneCrossings.SampleEdge`. A fully cached load should show only `ZoneCrossings.ConnectEdge` for the crossings.

A continuous path can cross several zones. Narrow passages, elevated decks, submerged terrain and disconnected islands may require a designed route. See the [NPC traversal roadmap](TRAVERSAL_ROADMAP.md) for doors, ladders and boats.

## Diagnose a route

- **Downtown** tests four routes in both directions per checked profile, including the grazing and sleeping sites. All four profiles give 32 checks. A failed downtown path check rejects the candidate and restores the previous surface. Restore missing downtown data from version control before rebuilding a damaged grid.
- **Remote zones** can have empty assets. Phase 6.1.6 reused existing coverage. Small Quadruped had downtown coverage and Large Quadruped had regional coverage. Bake the start, destination and intervening zones before relying on a new route. The downtown test does not cover them.
- **Waiting — No reachable path**. Read the wildlife warning for the animal, target, coordinates, agent type and area mask. Check both marker centers and the boundary in the Scene view. Confirm both zones are active, their agent types match and allowed areas include the route. Test both directions with a live agent.
- **Allocation errors**. Clear old Console entries after recompilation. Reopen Game and run the checks. If new errors appear, inspect duplicate surfaces, other generated links and additional loaded scenes.
