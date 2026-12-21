# Adding buildings to Settlement Detail

Place the original prefab under a GameObject with **Settlement Detail**. The editor registers supported building prefabs automatically. Some use a separate exterior and others reuse their own meshes. Placing both models in the scene will cause overlapping walls and doors.

## Choose a prefab

| Package | Drag into the scene | Automatic exterior |
| --- | --- | --- |
| AI Built Models | `DowntownChurch` | Church shell with closed door panels |
| AI Built Models | `Schoolhouse` | School and washroom shell with closed doors, veranda and walkway. Stonework and window trim drop out beyond the facade distance. |
| FurnishedCabin | `PFB_Building_Base` or `PFB_Building_Full` | Matching exterior with doors and curtains |
| POLYGON OfficeBuilding | `PF_OfficeBuilding` | Facade, windows and doors |
| Wooden Houses | `Wooden_House` and numbered variants 1–9 | Original meshes combined by material |
| Village Buildings | `Village_House_V1` through `V4`, `Village_WindMill` | Original meshes grouped by material |
| VillagePack | `BigHousePrefab`, `OldHousePrefab`, `Well` | Original meshes grouped by material |
| Abandoned Buildings | `house_*` prefabs | Original geometry with distant shadow cutoff |
| Open Residential Buildings | ORB 1–8 complete buildings | Native details and furniture culling |
| Round Lighthouse | `17495_Round_Lighthouse_NEW` | Original tower with distant shadow cutoff |
| Old Clinic | `Old_Clinic/prefabs/clinic.prefab` | Two lower-detail meshes generated from the clinic at runtime |
| Desert Buildings | `Desert_Building_V1` through `Desert_Building_V5` | Same prefab, shared mesh and material |
| Free Open Building | `FOB_LOD` | `FOB_LOD_Exterior` |
| AI Built Models | `FOB_Pub_LOD` | Two exterior LODs with the pub sign at medium distance and the original exterior lights |
| Country house | `House_Prefab` | `House_Prefab_Exterior` |
| Country house | `House_Green_Prefab` | `House_Green_Prefab_Exterior` |
| Sun Temple | `Bld_Medium_A_Interior_A` and other furnished variants | Matching solid prefab such as `Bld_Medium_A` |
| Sun Temple storage | `Bld_Storage_A_Interior` | `Bld_Storage_A` |

## Building packs and custom models

Under `Assets/_ThirdParty/Buildings/AI_Built_Models`, the church is in `DowntownChurch/DowntownChurch.prefab` and the modern home is in `HarbourCapsule/HarbourCapsule.prefab`. The modern home deliberately stays outside Settlement Detail and needs no registration.

For Open Residential Buildings, use the assembled prefabs in the `CompleteBuilding` or `CompleteBuildings` folders. Choose the full model for interaction. The separate `_Detail_2` and `_Detail_3` assets are already simplified. Loose floors, elevators, doors and furniture do not register as buildings.

Find both apartment prefabs in `Assets/_ThirdParty/Buildings/FreeOpenBuilding_1.1.2/FOB_1/Prefab/Building`. Drag **FOB_LOD** into **ApartmentBuildings** or another group with **Settlement Detail**. Leave **FOB_LOD_Exterior** in the Project window.

Find the country houses in `Assets/_ThirdParty/ALP_Assets/country house01/Prefabs`. Sun Temple buildings live in `Assets/Sun_Temple/Prefabs/Buildings_Prefabbed`. Keep the asset names and paths intact. Hierarchy instances can be renamed.

## Place and register

1. Open the Game scene in Edit Mode. Select the intended parent and check for **Settlement Detail** in the Inspector. Existing groups include **Sun Temple - Downtown**, **Sun Temple - Sablelight Beach**, **Downtown**, **Houses**, **Beach village**, **OceanFront**, **== HARDIGIN BEACH ==**, **== CANUHMAN LIVE BEACH ==** and **==LOGNOM_LAKE==**. For a new settlement, create an empty GameObject and add **Settlement Detail**.
2. Drag an original prefab into the group or one of its subgroups. Position and rotate it. You can also duplicate an existing instance. Keep the prefab link intact.
3. Select the closest parent with **Settlement Detail**. Expand **Buildings** and verify that the read-only entry references the scene instance and its matching exterior. Save the scene.

All supported packages can share a group. Moving a building between groups transfers registration. Deleting it removes its entry. For a manual refresh, click **Rebuild Building Registry** on the group and check the Console for missing asset paths.

## Check the result in Play Mode

Approach the house, open its door and walk inside. Walk away and return. Check alignment at each transition and confirm that the original door still responds. The country house exterior shows a closed front door at a distance. The real door keeps its gameplay state and colliders.

| Distance when approaching | Country house | Sun Temple |
| --- | --- | --- |
| Beyond 250 m | Walls, roof, glass and closed front door | Simplified exterior |
| 90–250 m | Simplified exterior with some window frames | Simplified exterior |
| 18–90 m | Complete exterior with window detail | Solid exterior with facade details |
| Within 18 m | Original interactive house | Original furnished building |

The controller measures distance from the building bounds to the nearer of the player and the main camera. The default 6 m margin delays switching back when moving away. Tune **Interior Distance**, **Facade Distance**, **Silhouette Distance** and **Margin** on the group in Edit Mode. The silhouette setting controls the final country house simplification and the apartment and Desert Buildings shadow cutoffs.

### Phase 2 performance testing

In Play Mode, stand outdoors with several buildings in view. Wait for loading to settle. With Profiler recording off, choose **Tools → Settlement Performance → Run Phase 2 Comparison**. Leave the camera and player still, keep Game view focused and wait for the Console to report that the previous mode has been restored. Allow about one minute. Filter the Console by `[Settlement]`.

| Mode | What changes |
| --- | --- |
| Original | Suppress original renderers at distance and rebuild instancing lists every frame. This approximates the post-Phase 1 setup. |
| Cached | Reuse the instance matrices between distance checks. Refresh every 0.15 seconds or after the camera or player moves more than 4 m from the last check. |
| DisabledRenderers | Also disable eligible original mesh renderers behind shells. |
| VisualBranches | Also deactivate mesh-only subtrees behind shells. Branches containing colliders or scripts stay active. |
| Optimized | Also skip inactive lamp flicker and reduce distant intensity updates. This is the default. |
| ShellsOnly | Force the lowest detail on every building with a replacement shell, including nearby ones. This diagnostic can hide entrances and interiors. Native and instanced buildings keep their usual rules. |
| Original | Repeat the initial measurement to check for drift. |

Each pass allows two seconds to settle, then samples at least six seconds and 20 frames. Lower median and p95 frame times are better. If the two Original passes differ by more than the apparent gain, repeat the test. For a second viewpoint, face away from town and repeat.

For manual comparisons use **All settlements** on any active **Settlement Detail** component in Play Mode. The dropdown affects every group. Return to **Optimized** before playing. For a CPU capture, look for `Settlement.Refresh` and `Settlement.Submit` under LateUpdate. Compare camera culling separately. Mesh or material edits to instanced buildings can take until the next refresh to appear.

Check an open door and a switched lamp after leaving and returning. Confirm collision still works and the building returns to full detail before entry. Lamp intensity updates run every frame within 30 m of the camera, at most ten times per second out to 90 m, then at most twice per second. Switching a lamp remains immediate.

### Church, cabins, office and other packs

The church, cabins and office switch to their adjacent `_Exterior` assets outside the near range. Place only the original. The controller combines exterior geometry by material and leaves gameplay objects and colliders in the scene. The cabin curtains and some office door details drop out past **Facade Distance**.

For wooden and village buildings the registry can show the same source prefab in **Exterior**. Keep Read/Write enabled on meshes used for combining. A model with separate materials may still require several draws. Check the Console for mesh or material warnings if a building stays at full detail.

Residential buildings hide selected furniture outside the near range and use available native detail levels at the facade and silhouette distances. The lighthouse keeps its beacon and original geometry at every distance. Abandoned houses also keep their original geometry. These packs stop casting building shadows past **Silhouette Distance**. The margin delays changes when moving away.

### Old Clinic

Drag `Assets/_ThirdParty/Buildings/Old_Clinic/prefabs/clinic.prefab` into a group with **Settlement Detail**, such as **Old Clinic**. Keep the prefab’s uniform scale of 28. This gives roughly 2.1 m of doorway clearance. The furniture prefabs are separate assets.

The clinic prefab uses separate structure and entrance meshes. The original `assets/clinic.fbx` contains a fixed door, so use the prefab for gameplay. Its hinged entrance uses **Q** through `DoorMech`. Keep Read/Write enabled on `assets/Structure/clinic.fbx` and Static Batching off on the clinic instance. The controller shares reduced meshes within each group. By default, it switches at 18 m and 90 m and stops casting shadows beyond 250 m. It retains the four material slots. The original mesh is restored at close range.

### Desert Buildings

Drag any of the five original prefabs from `Assets/_ThirdParty/Buildings/Desert Buildings/Prefabs` under a **Settlement Detail** group. The **Interior** slot points to the placed transform and **Exterior** points to the same model in the Project window. Each model is already a single textured mesh. No additional exterior asset is needed.

- Within 18 m, the original renderer handles the building.
- Farther away, the controller groups eligible copies by model and settlement for GPU instancing. It keeps the full geometry, so **Facade Distance** has no effect on these buildings.
- Beyond 250 m, the instanced copies stop casting shadows. The usual 6 m margin applies when retreating.
- Colliders stay on the original objects. Inactive buildings and disabled renderers stay hidden.

Keep GPU instancing enabled on the supplied materials. Copies with a baked lightmap, a different material, a material property block or incompatible rendering settings keep their original renderer. To check batching, inspect instanced draws in the Frame Debugger.

### FOB_LOD apartments

The original apartment keeps its doors, colliders, scripts and built-in detail settings. Outside the near range the controller hides its renderers and suspends its managed lights. The exterior uses two meshes from the original asset, one at a time.

| Distance when approaching | Apartment appearance |
| --- | --- |
| Beyond 250 m | Low-detail shell with shadow casting off |
| 90–250 m | Low-detail shell (`FOB_OutWall_LOD2`) |
| 18–90 m | Detailed shell (`FOB_OutWall_LOD1`) |
| Within 18 m | Original apartment with its own LOD groups |

To check a new apartment, approach the entrance in Play Mode and then back away. Verify that the interior appears before entry and the exterior stays aligned. The shells have no interactive doors or independent collision.

## Troubleshooting

- **Missing entry** — Check the nearest group, prefab link and package path. Sun Temple solid and hollow variants and country house exterior copies are skipped.
- **Missing exterior** — Restore its prefab in the same folder as the original and rebuild. A skipped house stays at full detail.
- **Unexpected appearance** — The exterior is a separate visual asset. Rebuilding the registry updates references only. If you remodel the original facade, update its exterior too.
- **Door does not open** — Check the original enterable prefab for the door interaction component and collider. The exterior copies contain no gameplay components.
