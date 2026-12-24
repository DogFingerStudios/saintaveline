# Saint Aveline pier retexturing

| Phase | Status | Scope |
| --- | --- | --- |
| 1. Retexturing | Completed | The shader mutes the original Wooden_House_Texture_1.png timber on 13 deck sections and two stairs under `== PIER ==`, plus 24 deck sections under `== PIER2 ==`. |
| 2. Surface detail | Completed | The shader generates grain, surface relief, splits, board seams and uneven staining without extra texture files. |
| 3. Environmental weathering | Completed | The shader darkens damp wood and adds mottled algae around the sea surface at world Y = −5 m. |
| 4. Unity visual check | Pending | Check shader compilation, deck seams at a distance, stair grain, and the waterline on both piers in daylight and under night lighting. |

The material overrides live in `Assets/_Game/Scenes/Game.unity`. The two materials in `Assets/_Game/PierTimber` share the shader and original texture atlas. The source prefabs, meshes and colliders are unchanged.

The shader projects grain in world space for these fixed pier orientations. Moving the sea level or rotating the piers will require adjusting the projection or height in `PierTimber.shader`. Smoothness and seam occlusion are calculated in the shader. No separate ambient occlusion bake or general-purpose weathering tool is included.
