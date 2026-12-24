# Saint Aveline | C# changes on dev/car · 13–24 December 2026

**25 existing scripts changed · 147 new scripts · 1 deletion**

The Git reflog confirms that `dev/car` branched from `master` at `4459f847` on 13 December 2026. The first commit, `018a71a7`, added the truck from Lost Signal. The comparison starts at its parent to include that work. Of 61 commits through local tip `e70ddf4b`, 33 touched C# files. All 61 list Addy as author, so the report includes all branch changes regardless of who wrote individual lines.

The committed changes cover **22 existing scripts and 145 additions**. The lists also include local work as of 24 December. New means absent from the branch baseline, including code adapted from Lost Signal and imported asset packs.

**Working copy** marks uncommitted changes. Three existing scripts changed only in the working copy. Of the new scripts, 145 were committed and two were untracked. Three of those 145 also have local edits. Commit IDs run newest first.

The deletion was `Assets/Editor/EnvironmentalLightingMenu.cs`, removed in `75de152f` during the day/night controller integration. It is excluded from both lists. The new `CapsuleControl.cs` appears once at its final location after its move in `95cd43bf`.

## 1. Existing scripts changed (25)

| File | What changed | Git history |
|---|---|---|
| [BaseNPC.cs](../Assets/_Game/Scripts/CommonNPC/BaseNPC.cs)<br>`Assets/_Game/Scripts/CommonNPC/` | Hands movement to the ladder controller during climbs and applies the pose after animation. | **Working copy** |
| [BoatDriver.cs](../Assets/_ThirdParty/HQ%20Boats/6.scripts/BoatDriver.cs)<br>`Assets/_ThirdParty/HQ Boats/6.scripts/` | Keeps the player active at the helm, swaps in the seated pose and stabilizes the camera against hull roll. | `585d4295`, `d0fc8095`, `e8e79719` |
| [BoatPilotStation.cs](../Assets/_ThirdParty/HQ%20Boats/6.scripts/BoatPilotStation.cs)<br>`Assets/_ThirdParty/HQ Boats/6.scripts/` | Uses the shared interaction system for helm focus, reach and visibility checks. | `d0fc8095` |
| [BottomTypewriter.cs](../Assets/_Game/Prefabs/HUD/BottomTypewriter.cs)<br>`Assets/_Game/Prefabs/HUD/` | Moves the message and its background together as the player aims. | `f00642e9` |
| [CameraToggle.cs](../Assets/_Game/Scripts/PlayerCharacter/CameraToggle.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Integrates Cinemachine follow, collision avoidance, shoulder aiming and truck and boat camera transitions. | `e70ddf4b`, `d9b3c578`, `f00642e9`, `d0fc8095`, `e8e79719` |
| [CharacterEntity.cs](../Assets/_Game/Scripts/CommonNPC/CharacterEntity.cs)<br>`Assets/_Game/Scripts/CommonNPC/` | Sets a 30-slot inventory, preserves equipment across swaps, checks climbing restrictions and corrects player spawn height. | `e70ddf4b`, `d9b3c578`, `e6487541`, `fdbb20ae` |
| [CodexOverlayController.cs](../Assets/_Game/UI/CodexOverlay/CodexOverlayController.cs)<br>`Assets/_Game/UI/CodexOverlay/` | Adds a tabbed map with world and harbour layers, zoom, a legend and mission markers. | `f00642e9` |
| [DoorMech.cs](../Assets/_ThirdParty/Buildings/FreeOpenBuilding_1.1.2/FOB_1/Scripts/DoorMech.cs)<br>`Assets/_ThirdParty/Buildings/FreeOpenBuilding_1.1.2/FOB_1/Scripts/` | Stops door rotation within a small tolerance and snaps to the exact final angle. | `e6f15e74` |
| [EnemyNPC.cs](../Assets/_Game/Scripts/EnemyNPCs/EnemyNPC.cs)<br>`Assets/_Game/Scripts/EnemyNPCs/` | Skips the gunshot reaction while climbing. | **Working copy** |
| [FootstepAudio.cs](../Assets/_Game/Scripts/PlayerCharacter/FootstepAudio.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Times footsteps to animated foot contacts and adds boot and hand sounds for ladder rungs. | `d9b3c578`, `2e95626f` |
| [FPSMovement.cs](../Assets/_Game/Scripts/PlayerCharacter/FPSMovement.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Adjusts crouch height and checks overhead clearance. Connects movement to animation, aiming, ladder controls, free look and equipment restrictions. | `e70ddf4b`, `d9b3c578`, `f00642e9`, `2e95626f`, `e8e79719`, `64fea740` |
| [FriendlyNPC.cs](../Assets/_Game/Scripts/FriendlyNPCs/FriendlyNPC.cs)<br>`Assets/_Game/Scripts/FriendlyNPCs/` | Delays opening inventory until the interaction menu restores the cursor and crosshair. | `e6487541` |
| [InputManager.cs](../Assets/_Game/Scripts/InputManager.cs)<br>`Assets/_Game/Scripts/` | Prevents inventory clicks from firing weapons and the opening M press from closing the map. | `f00642e9`, `e6487541` |
| [InventoryItemHelper.cs](../Assets/_Game/Prefabs/InvetoryDlg/InventoryItemHelper.cs)<br>`Assets/_Game/Prefabs/InvetoryDlg/` | Adds drag-and-drop, shortcut updates and automatic scrolling at the grid edges. | `e6487541` |
| [InventoryUI.cs](../Assets/_Game/Items/InventoryUI.cs)<br>`Assets/_Game/Items/` | Rebuilt the inventory grid with multi-selection, slot rearrangement and transfers between characters. | `e70ddf4b`, `d9b3c578`, `b78816fa`, `e6487541` |
| [ItemEntity.cs](../Assets/_Game/Items/ItemEntity.cs)<br>`Assets/_Game/Items/` | Allows mirrored pickups to use a collider on a child with positive scale. | `e8e79719` |
| [LampEntity.cs](../Assets/_Game/Scripts/Interactions/LampEntity.cs)<br>`Assets/_Game/Scripts/Interactions/` | Schedules flicker updates by distance while preserving the lamp’s switch state. | `2b87b2c5` |
| [MainMenuController.cs](../Assets/_Game/Scripts/UI/MainMenuController.cs)<br>`Assets/_Game/Scripts/UI/` | Opens the shared settings screen and restores menu focus when it closes. | `cd82bba1` |
| [MissionManager.cs](../Assets/_Game/Missions/MissionManager.cs)<br>`Assets/_Game/Missions/` | Exposes the current mission’s tasks for map markers. | `f00642e9` |
| [MoveObjectController.cs](../Assets/_ThirdParty/Buildings/FurnishedCabin/Scripts/MoveObjectController.cs)<br>`Assets/_ThirdParty/Buildings/FurnishedCabin/Scripts/` | Retains cabin prefab references and idle animation while disabling the legacy interaction logic. | `2b87b2c5` |
| [NPCDeathState.cs](../Assets/_Game/Scripts/CommonNPC/NPCDeathState.cs)<br>`Assets/_Game/Scripts/CommonNPC/` | Checks for an animator and controller before playing the death animation. | **Working copy** |
| [OilLampFlicker.cs](../Assets/Finished/3D-Models/DeKinderspelen/3D%20-%20Wall%20Lamp/3D%20-%20Wall%20Lamp/Prefab/OilLampFlicker.cs)<br>`Assets/Finished/3D-Models/DeKinderspelen/3D - Wall Lamp/3D - Wall Lamp/Prefab/` | Blends two flicker rates, updates distant lamps less often and respects daylight dimming. | `b8d3921f`, `2b87b2c5` |
| [PauseMenuController.cs](../Assets/_Game/UI/PauseMenu/PauseMenuController.cs)<br>`Assets/_Game/UI/PauseMenu/` | Opens settings while paused and clears the overlay on resume. | `cd82bba1` |
| [Pistol1Entity.cs](../Assets/_Game/Items/Pistol1Entity.cs)<br>`Assets/_Game/Items/` | Fits the pistol to the hand and handles recoil, magazine movement and interrupted reloads. | `e70ddf4b`, `f00642e9`, `2b87b2c5` |
| [PlayerInteractor.cs](../Assets/_Game/Scripts/Interactions/PlayerInteractor.cs)<br>`Assets/_Game/Scripts/Interactions/` | Routes input to vehicles, checks reach and visibility from the player’s eyes, resolves child colliders and displays prompts. | `e70ddf4b`, `d9b3c578`, `f00642e9`, `e6487541`, `e8e79719`, `5b69739f`, `ee699464`, `018a71a7` |

## 2. New scripts (147)

### Project scripts, tools and tests (47)

| File | Purpose | Git history |
|---|---|---|
| [BreakwaterRocks.cs](../Assets/_Game/Environment/Harbor/BreakwaterRocks.cs)<br>`Assets/_Game/Environment/Harbor/` | Places rocks along the breakwater and renders fewer small stones at a distance. | `e808a525` |
| [CapsuleControl.cs](../Assets/_ThirdParty/Buildings/AI_Built_Models/HarbourCapsule/CapsuleControl.cs)<br>`Assets/_ThirdParty/Buildings/AI_Built_Models/HarbourCapsule/` | Toggles capsule lights and animates sliding doors and curtains. | `95cd43bf`, `fa07f98e` |
| [CarAudio.cs](../Assets/_Game/Vehicles/CarAudio.cs)<br>`Assets/_Game/Vehicles/` | Mixes vehicle sounds according to speed, load and cabin view and plays collision sounds. | `018a71a7` |
| [CarMotion.cs](../Assets/_Game/Vehicles/CarMotion.cs)<br>`Assets/_Game/Vehicles/` | Calculates steering, acceleration, braking and turning from driver input and traction. | `018a71a7` |
| [CloudField.cs](../Assets/_Game/DayNight/CloudField.cs)<br>`Assets/_Game/DayNight/` | Samples cloud cover along the sun direction to adjust direct light and shadows. | `75de152f` |
| [DaylightLightController.cs](../Assets/_Game/Scripts/DaylightLightController.cs)<br>`Assets/_Game/Scripts/` | Adjusts lights and glowing materials with daylight and supports lamp flicker and editor previews. | `b8d3921f` |
| [DayNightTests.cs](../Assets/_Tests/_PlayModeTests/DayNightTests.cs)<br>`Assets/_Tests/_PlayModeTests/` | Checks clock rates, sunset, midnight rollover, calendar events and fractional time accuracy. | `75de152f` |
| [DayPlan.cs](../Assets/NPCSimulation/Core/DayPlan.cs)<br>`Assets/NPCSimulation/Core/` | Builds resident schedules and finds the current activity and next event for the simulation clock. | `3f9072ba` |
| [EnvironmentController.cs](../Assets/_Game/DayNight/EnvironmentController.cs)<br>`Assets/_Game/DayNight/` | Updates the sky, sunlight, shadows and ambient lighting as time and weather change. | `b8d3921f`, `84a8ed7f`, `75de152f` |
| [GameClock.cs](../Assets/_Game/DayNight/GameClock.cs)<br>`Assets/_Game/DayNight/` | Tracks calendar dates and fractional minutes with independent day and night speeds. | `84a8ed7f`, `75de152f` |
| [GameNavigationMenu.cs](../Assets/Editor/GameNavigationMenu.cs)<br>`Assets/Editor/` | Adds the Rebake Game Navigation command for active NavMesh surfaces in the Game scene. | `64fea740` |
| [GameSettings.cs](../Assets/_Game/Scripts/UI/GameSettings.cs)<br>`Assets/_Game/Scripts/UI/` | Loads, validates and saves preferences in settings.json. | `cd82bba1` |
| [GameTimeController.cs](../Assets/_Game/DayNight/GameTimeController.cs)<br>`Assets/_Game/DayNight/` | Drives the scene clock, exposes dawn and dusk and dispatches time changes. | `84a8ed7f`, `75de152f` |
| [GameTimeControllerEditor.cs](../Assets/Editor/GameTimeControllerEditor.cs)<br>`Assets/Editor/` | Adds Inspector time controls and keeps scene lighting previews active across selection changes. | `84a8ed7f`, `75de152f` |
| [InteractionPanel.cs](../Assets/_Game/Scripts/Interactions/InteractionPanel.cs)<br>`Assets/_Game/Scripts/Interactions/` | Displays interaction keys, action text and vehicle hints in the upper-right HUD. | `e70ddf4b`, `5b69739f` |
| [Ladder.cs](../Assets/_Game/Scripts/PlayerCharacter/Ladder.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Defines mount points, speeds, occupancy and interaction checks at both ends. | **Working copy**, `d9b3c578` |
| [LadderClimber.cs](../Assets/_Game/Scripts/PlayerCharacter/LadderClimber.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Moves players and NPCs through mounting, climbing, crossing the ledge and stepping off. | **Working copy**, `e70ddf4b`, `d9b3c578` |
| [LadderNavigation.cs](../Assets/_Game/Scripts/PlayerCharacter/LadderNavigation.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Connects the base and deck with local navigation surfaces and a ladder link, with a SonNPC test command. | **Working copy** |
| [LadderPose.cs](../Assets/_Game/Scripts/PlayerCharacter/LadderPose.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Places hands and feet on rungs and turns the upper body as the climber looks around. | `e70ddf4b`, `d9b3c578` |
| [LadderTests.cs](../Assets/_Tests/_PlayModeTests/LadderTests.cs)<br>`Assets/_Tests/_PlayModeTests/` | Checks climbing speeds, occupancy, aim limits and NPC round trips on the tower. | **Working copy**, `e70ddf4b`, `d9b3c578` |
| [LighthouseBeacon.cs](../Assets/_Game/Offshore/LighthouseBeacon.cs)<br>`Assets/_Game/Offshore/` | Rotates the lighthouse spotlight and builds a visible beam with adjustable range and spread. | `e07ec42c` |
| [NPCLadderTraversal.cs](../Assets/_Game/Scripts/CommonNPC/NPCLadderTraversal.cs)<br>`Assets/_Game/Scripts/CommonNPC/` | Takes over from the NavMesh agent at ladder links, coordinates climbing and restores navigation. | **Working copy** |
| [OfficeDoorHandle.cs](../Assets/_ThirdParty/Buildings/POLYGON_OfficeBuilding/scripts/OfficeDoorHandle.cs)<br>`Assets/_ThirdParty/Buildings/POLYGON_OfficeBuilding/scripts/` | Forwards focus and interaction from the handle to its parent door mechanism. | `f06587d8` |
| [OfficeLightSwitch.cs](../Assets/_Game/Environment/OfficeLightSwitch.cs)<br>`Assets/_Game/Environment/` | Toggles linked fixtures and the switch rocker while allowing distant lights to be culled. | `f06587d8` |
| [PistolGrip.cs](../Assets/_Game/Scripts/PlayerCharacter/PistolGrip.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Calculates palm orientation and curls fingers around the pistol during aiming and recoil. | `d9b3c578`, `f00642e9` |
| [PlayerAnimation.cs](../Assets/_Game/Scripts/PlayerCharacter/PlayerAnimation.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Drives directional movement, running and crouching on the Survivalist animator. | `d9b3c578`, `f00642e9`, `2e95626f`, `fdbb20ae` |
| [PlayerPistolPose.cs](../Assets/_Game/Scripts/PlayerCharacter/PlayerPistolPose.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Positions the arms and weapon for aiming, crouching, reloading and one-handed ladder use. | `e70ddf4b`, `d9b3c578`, `f00642e9` |
| [PopulationViewer.cs](../Assets/NPCSimulation/PopulationViewer.cs)<br>`Assets/NPCSimulation/` | Displays residents and their activities on the interactive Unity simulation map. | `3f9072ba` |
| [Program.cs](../tools/NPCSimulator/Server/Program.cs)<br>`tools/NPCSimulator/Server/` | Hosts the NPC simulator API for maps, schedules, clock snapshots and playback controls. | `3f9072ba` |
| [SettingsDialog.cs](../Assets/_Game/Scripts/UI/SettingsDialog.cs)<br>`Assets/_Game/Scripts/UI/` | Builds the shared tabbed settings interface for the main and pause menus. | `cd82bba1` |
| [SettlementDetail.cs](../Assets/_Game/Environment/SettlementDetail.cs)<br>`Assets/_Game/Environment/` | Switches buildings between detailed interiors and cheaper exteriors based on distance. | `fbbc59aa`, `f06587d8`, `2b87b2c5`, `95cd43bf` |
| [SettlementDetailEditor.cs](../Assets/Editor/SettlementDetailEditor.cs)<br>`Assets/Editor/` | Prepares building exteriors and provides tools to refresh detail groups and compare rendering costs. | `9f28e7e9`, `5b69739f`, `e808a525`, `33927882`, `f06587d8`, `2b87b2c5`, `95cd43bf` |
| [SettlementExteriorLights.cs](../Assets/_Game/Environment/SettlementExteriorLights.cs)<br>`Assets/_Game/Environment/` | Keeps exterior lighting separate from fixtures hidden with distant interiors. | `fbbc59aa` |
| [SimulationMapBaker.cs](../Assets/NPCSimulation/SimulationMapBaker.cs)<br>`Assets/NPCSimulation/` | Renders map layers from the Unity scene and saves them for the map viewers. | `3f9072ba` |
| [SnapDown.cs](../Assets/Editor/SnapDown.cs)<br>`Assets/Editor/` | Moves selected objects onto the nearest solid surface below, ignoring their own colliders. | `920cbf28` |
| [SnowTracks.cs](../Assets/_Game/Weather/SnowTracks.cs)<br>`Assets/_Game/Weather/` | Records tracks in a moving texture used by the snow shader. | `8733e854` |
| [StoneManager.cs](../Assets/_Game/Sablelight/StoneManager.cs)<br>`Assets/_Game/Sablelight/` | Controls illumination, colour and blink rate for one stone. | `e07ec42c` |
| [StonesManager.cs](../Assets/_Game/Sablelight/StonesManager.cs)<br>`Assets/_Game/Sablelight/` | Applies lighting, colour and blink settings to a selected stone or all seven stones. | `e07ec42c` |
| [TempleGateButton.cs](../Assets/_ThirdParty/Buildings/AI_Built_Models/FinalDawn/TempleGateButton.cs)<br>`Assets/_ThirdParty/Buildings/AI_Built_Models/FinalDawn/` | Raises and lowers the temple gate and checks for obstructions in the passage. | `5b69739f` |
| [TruckEffects.cs](../Assets/_Game/Vehicles/TruckEffects.cs)<br>`Assets/_Game/Vehicles/` | Animates wheels and body lean and produces skid marks and tire sounds. | `018a71a7` |
| [TruckEntity.cs](../Assets/_Game/Vehicles/TruckEntity.cs)<br>`Assets/_Game/Vehicles/` | Handles driving, collisions, seating and airborne recovery. Uses actual speed to decide when the driver can exit. | `fdbb20ae`, `e8e79719`, `5b69739f`, `8733e854`, `018a71a7` |
| [TruckGround.cs](../Assets/_Game/Vehicles/TruckGround.cs)<br>`Assets/_Game/Vehicles/` | Samples wheel contacts to determine road type, suspension lift and truck orientation and records tire tracks. | `5b69739f`, `8733e854`, `018a71a7` |
| [TwoBoneIK.cs](../Assets/_Game/Scripts/PlayerCharacter/TwoBoneIK.cs)<br>`Assets/_Game/Scripts/PlayerCharacter/` | Solves elbow or knee positions from limb lengths and a target without stretching the bones. | `d9b3c578` |
| [VegetationGroup.cs](../Assets/_Game/Environment/VegetationGroup.cs)<br>`Assets/_Game/Environment/` | Organizes terrain vegetation by group and tile and rebakes the selected vegetation into terrain data. | `2b63bf92` |
| [VehicleEntity.cs](../Assets/_Game/Vehicles/VehicleEntity.cs)<br>`Assets/_Game/Vehicles/` | Manages vehicle entry, driver controls, seat positioning, camera changes and safe exit. | `d0fc8095`, `5b69739f`, `018a71a7` |
| [WeatherController.cs](../Assets/_Game/Weather/WeatherController.cs)<br>`Assets/_Game/Weather/` | Coordinates precipitation, surface wetness, puddles and snow accumulation. | `75de152f`, `8733e854` |
| [WeatherSurfaces.cs](../Assets/_Game/Weather/WeatherSurfaces.cs)<br>`Assets/_Game/Weather/` | Manages terrain and road materials, grass settings and ground detection for weather effects. | `8733e854` |

### Sun Temple imports (93)

These scripts arrived with the asset pack. Their presence does not establish that the game uses them.

| File | Purpose | Git history |
|---|---|---|
| [AmbientOcclusionComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/AmbientOcclusionComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies contact shading in corners and creases. | `e6f15e74` |
| [AmbientOcclusionModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/AmbientOcclusionModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for contact shading in corners and creases. | `e6f15e74` |
| [AmbientOcclusionModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/AmbientOcclusionModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for contact shading in corners and creases. | `e6f15e74` |
| [AntialiasingModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/AntialiasingModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for edge smoothing. | `e6f15e74` |
| [AntialiasingModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/AntialiasingModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for edge smoothing. | `e6f15e74` |
| [BloomComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/BloomComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies glow around bright highlights. | `e6f15e74` |
| [BloomModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/BloomModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for glow around bright highlights. | `e6f15e74` |
| [BloomModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/BloomModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for glow around bright highlights. | `e6f15e74` |
| [BuiltinDebugViewsComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/BuiltinDebugViewsComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies diagnostic render views. | `e6f15e74` |
| [BuiltinDebugViewsEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/BuiltinDebugViewsEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for diagnostic render views. | `e6f15e74` |
| [BuiltinDebugViewsModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/BuiltinDebugViewsModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for diagnostic render views. | `e6f15e74` |
| [CharController_Motor.cs](../Assets/Sun_Temple/Scripts/FPSController/CharController_Motor.cs)<br>`Assets/Sun_Temple/Scripts/FPSController/` | Moves the pack’s first-person demo character. | `e6f15e74` |
| [ChromaticAberrationComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/ChromaticAberrationComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies colour separation at image edges. | `e6f15e74` |
| [ChromaticAberrationEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/ChromaticAberrationEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for colour separation at image edges. | `e6f15e74` |
| [ChromaticAberrationModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/ChromaticAberrationModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for colour separation at image edges. | `e6f15e74` |
| [CircularLerp.cs](../Assets/Sun_Temple/Scripts/Doors/CircularLerp.cs)<br>`Assets/Sun_Temple/Scripts/Doors/` | Interpolates angles across the wraparound point for door motion. | `e6f15e74` |
| [ColorGradingComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/ColorGradingComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies colour and tone adjustments. | `e6f15e74` |
| [ColorGradingCurve.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Utils/ColorGradingCurve.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Utils/` | Samples colour correction curves. | `e6f15e74` |
| [ColorGradingModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/ColorGradingModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for colour and tone adjustments. | `e6f15e74` |
| [ColorGradingModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/ColorGradingModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for colour and tone adjustments. | `e6f15e74` |
| [CullDistances.cs](../Assets/Sun_Temple/Scripts/Culling/CullDistances.cs)<br>`Assets/Sun_Temple/Scripts/Culling/` | Sets camera visibility distances by layer. | `e6f15e74` |
| [CullDistanceVolume.cs](../Assets/Sun_Temple/Scripts/Culling/CullDistanceVolume.cs)<br>`Assets/Sun_Temple/Scripts/Culling/` | Changes camera culling distances when the player enters or leaves a volume. | `e6f15e74` |
| [CursorLock.cs](../Assets/Sun_Temple/Scripts/FPSController/CursorLock.cs)<br>`Assets/Sun_Temple/Scripts/FPSController/` | Controls mouse capture for the demo controller. | `e6f15e74` |
| [CursorManager.cs](../Assets/Sun_Temple/Scripts/Doors/CursorManager.cs)<br>`Assets/Sun_Temple/Scripts/Doors/` | Controls the demo interaction cursor. | `e6f15e74` |
| [CurveEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Utils/CurveEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Utils/` | Edits curves used in colour grading. | `e6f15e74` |
| [DefaultPostFxModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/DefaultPostFxModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws default Inspector fields for effects without a dedicated editor. | `e6f15e74` |
| [DepthOfFieldComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/DepthOfFieldComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies focus and lens blur. | `e6f15e74` |
| [DepthOfFieldModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/DepthOfFieldModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for focus and lens blur. | `e6f15e74` |
| [DepthOfFieldModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/DepthOfFieldModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for focus and lens blur. | `e6f15e74` |
| [DisableRenderer.cs](../Assets/Sun_Temple/Scripts/DisableRenderer.cs)<br>`Assets/Sun_Temple/Scripts/` | Hides editor helper meshes when play starts. | `e6f15e74` |
| [DistanceHide.cs](../Assets/Sun_Temple/Scripts/Culling/DistanceHide.cs)<br>`Assets/Sun_Temple/Scripts/Culling/` | Hides selected objects beyond a configured distance. | `e6f15e74` |
| [DitheringComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/DitheringComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies dithering to reduce colour banding. | `e6f15e74` |
| [DitheringModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/DitheringModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for dithering to reduce colour banding. | `e6f15e74` |
| [DitheringModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/DitheringModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for dithering to reduce colour banding. | `e6f15e74` |
| [Door.cs](../Assets/Sun_Temple/Scripts/Doors/Door.cs)<br>`Assets/Sun_Temple/Scripts/Doors/` | Handles opening and closing the pack’s demo doors. | `e6f15e74` |
| [EditorGUIHelper.cs](../Assets/Sun_Temple/PostProcessing/Editor/Utils/EditorGUIHelper.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Utils/` | Provides reusable controls for effect Inspectors. | `e6f15e74` |
| [EditorResources.cs](../Assets/Sun_Temple/PostProcessing/Editor/Utils/EditorResources.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Utils/` | Loads shared editor resources for the effect controls. | `e6f15e74` |
| [ExampleWheelController.cs](../Assets/Sun_Temple/PostProcessing/Utilities/CustomMotionTexture/ExampleWheelController.cs)<br>`Assets/Sun_Temple/PostProcessing/Utilities/CustomMotionTexture/` | Demonstrates wheel movement for the motion texture sample. | `e6f15e74` |
| [ExposureArea.cs](../Assets/Sun_Temple/Scripts/ExposureManager/ExposureArea.cs)<br>`Assets/Sun_Temple/Scripts/ExposureManager/` | Signals indoor and outdoor exposure changes at trigger boundaries. | `e6f15e74` |
| [ExposureManager.cs](../Assets/Sun_Temple/Scripts/ExposureManager/ExposureManager.cs)<br>`Assets/Sun_Temple/Scripts/ExposureManager/` | Blends sunlight intensity between interior and exterior settings. | `e6f15e74` |
| [EyeAdaptationComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/EyeAdaptationComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies automatic exposure. | `e6f15e74` |
| [EyeAdaptationModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/EyeAdaptationModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for automatic exposure. | `e6f15e74` |
| [EyeAdaptationModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/EyeAdaptationModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for automatic exposure. | `e6f15e74` |
| [FogComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/FogComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies distance fog. | `e6f15e74` |
| [FogModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/FogModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for distance fog. | `e6f15e74` |
| [FogModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/FogModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for distance fog. | `e6f15e74` |
| [FxaaComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/FxaaComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies fast approximate anti-aliasing. | `e6f15e74` |
| [FxStyles.cs](../Assets/Sun_Temple/PostProcessing/Editor/Utils/FxStyles.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Utils/` | Defines styles for post-processing controls. | `e6f15e74` |
| [GetSetAttribute.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Attributes/GetSetAttribute.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Attributes/` | Identifies a property setter for Inspector changes. | `e6f15e74` |
| [GetSetDrawer.cs](../Assets/Sun_Temple/PostProcessing/Editor/PropertyDrawers/GetSetDrawer.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/PropertyDrawers/` | Routes Inspector edits through a property setter. | `e6f15e74` |
| [GrainComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/GrainComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies film grain. | `e6f15e74` |
| [GrainModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/GrainModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for film grain. | `e6f15e74` |
| [GrainModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/GrainModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for film grain. | `e6f15e74` |
| [GraphicsUtils.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Utils/GraphicsUtils.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Utils/` | Provides shared textures and full-screen rendering helpers. | `e6f15e74` |
| [HistogramMonitor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Monitors/HistogramMonitor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Monitors/` | Plots the distribution of image brightness or colour values. | `e6f15e74` |
| [MaterialFactory.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Utils/MaterialFactory.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Utils/` | Creates and caches shader materials. | `e6f15e74` |
| [MinAttribute.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Attributes/MinAttribute.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Attributes/` | Declares the lower limit for a numeric field. | `e6f15e74` |
| [MinDrawer.cs](../Assets/Sun_Temple/PostProcessing/Editor/PropertyDrawers/MinDrawer.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/PropertyDrawers/` | Enforces a minimum numeric value in the Inspector. | `e6f15e74` |
| [MotionBlurComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/MotionBlurComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies motion blur. | `e6f15e74` |
| [MotionBlurModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/MotionBlurModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for motion blur. | `e6f15e74` |
| [MotionBlurModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/MotionBlurModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for motion blur. | `e6f15e74` |
| [MoveToLayer.cs](../Assets/Sun_Temple/Scripts/MoveToLayer.cs)<br>`Assets/Sun_Temple/Scripts/` | Assigns a layer to an object and optionally its children at startup. | `e6f15e74` |
| [ParadeMonitor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Monitors/ParadeMonitor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Monitors/` | Displays the red, green and blue channels side by side. | `e6f15e74` |
| [PostProcessingBehaviour.cs](../Assets/Sun_Temple/PostProcessing/Runtime/PostProcessingBehaviour.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/` | Runs the post-processing pipeline on a camera. | `e6f15e74` |
| [PostProcessingBehaviourEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/PostProcessingBehaviourEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/` | Draws the camera post-processing component Inspector. | `e6f15e74` |
| [PostProcessingComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/PostProcessingComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/` | Defines the shared lifecycle for rendering effects. | `e6f15e74` |
| [PostProcessingContext.cs](../Assets/Sun_Temple/PostProcessing/Runtime/PostProcessingContext.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/` | Shares camera, profile and rendering resources between effects. | `e6f15e74` |
| [PostProcessingFactory.cs](../Assets/Sun_Temple/PostProcessing/Editor/PostProcessingFactory.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/` | Creates post-processing profile assets in the Editor. | `e6f15e74` |
| [PostProcessingInspector.cs](../Assets/Sun_Temple/PostProcessing/Editor/PostProcessingInspector.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/` | Organizes effect settings and monitors in the profile Inspector. | `e6f15e74` |
| [PostProcessingModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/PostProcessingModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/` | Defines the base settings and enabled state for an effect. | `e6f15e74` |
| [PostProcessingModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/PostProcessingModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/` | Provides common Inspector controls for effect settings. | `e6f15e74` |
| [PostProcessingModelEditorAttribute.cs](../Assets/Sun_Temple/PostProcessing/Editor/Attributes/PostProcessingModelEditorAttribute.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Attributes/` | Associates a settings model with its custom Inspector editor. | `e6f15e74` |
| [PostProcessingMonitor.cs](../Assets/Sun_Temple/PostProcessing/Editor/PostProcessingMonitor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/` | Provides the shared interface for image-analysis monitors. | `e6f15e74` |
| [PostProcessingProfile.cs](../Assets/Sun_Temple/PostProcessing/Runtime/PostProcessingProfile.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/` | Stores a reusable collection of camera effect settings. | `e6f15e74` |
| [ReflectionUtils.cs](../Assets/Sun_Temple/PostProcessing/Editor/Utils/ReflectionUtils.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Utils/` | Finds fields and properties used by custom editors. | `e6f15e74` |
| [RenderTextureFactory.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Utils/RenderTextureFactory.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Utils/` | Allocates and releases temporary render targets. | `e6f15e74` |
| [ScreenSpaceReflectionComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/ScreenSpaceReflectionComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies reflections using visible scene data. | `e6f15e74` |
| [ScreenSpaceReflectionModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/ScreenSpaceReflectionModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for reflections using visible scene data. | `e6f15e74` |
| [ScreenSpaceReflectionModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/ScreenSpaceReflectionModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for reflections using visible scene data. | `e6f15e74` |
| [TaaComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/TaaComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies temporal anti-aliasing. | `e6f15e74` |
| [TrackballAttribute.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Attributes/TrackballAttribute.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Attributes/` | Marks a colour field for a grading wheel. | `e6f15e74` |
| [TrackballGroupAttribute.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Attributes/TrackballGroupAttribute.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Attributes/` | Groups colour wheels in the Inspector. | `e6f15e74` |
| [TrackballGroupDrawer.cs](../Assets/Sun_Temple/PostProcessing/Editor/PropertyDrawers/TrackballGroupDrawer.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/PropertyDrawers/` | Draws grouped colour grading wheels. | `e6f15e74` |
| [TriggerArea.cs](../Assets/Sun_Temple/Scripts/Culling/TriggerArea.cs)<br>`Assets/Sun_Temple/Scripts/Culling/` | Toggles a group of objects when the player crosses a trigger. | `e6f15e74` |
| [UserLutComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/UserLutComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies colour mapping with a lookup texture. | `e6f15e74` |
| [UserLutModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/UserLutModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for colour mapping with a lookup texture. | `e6f15e74` |
| [UserLutModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/UserLutModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for colour mapping with a lookup texture. | `e6f15e74` |
| [VectorscopeMonitor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Monitors/VectorscopeMonitor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Monitors/` | Plots image hue and saturation. | `e6f15e74` |
| [VignetteComponent.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Components/VignetteComponent.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Components/` | Applies darkening around the image edges. | `e6f15e74` |
| [VignetteModel.cs](../Assets/Sun_Temple/PostProcessing/Runtime/Models/VignetteModel.cs)<br>`Assets/Sun_Temple/PostProcessing/Runtime/Models/` | Stores settings for darkening around the image edges. | `e6f15e74` |
| [VignetteModelEditor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Models/VignetteModelEditor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Models/` | Draws Inspector controls for darkening around the image edges. | `e6f15e74` |
| [WaveformMonitor.cs](../Assets/Sun_Temple/PostProcessing/Editor/Monitors/WaveformMonitor.cs)<br>`Assets/Sun_Temple/PostProcessing/Editor/Monitors/` | Plots image levels across the width of the frame. | `e6f15e74` |
| [WindSwaySimple.cs](../Assets/Sun_Temple/Scripts/WindSwaySimple.cs)<br>`Assets/Sun_Temple/Scripts/` | Simulates wind-driven swaying. | `e6f15e74` |

### Survivalist Starter Assets imports (7)

These scripts arrived with the asset pack. Their presence does not establish that the game uses them.

| File | Purpose | Git history |
|---|---|---|
| [BasicRigidBodyPush.cs](../Assets/Survivalist/StarterAssets/ThirdPersonController/Scripts/BasicRigidBodyPush.cs)<br>`Assets/Survivalist/StarterAssets/ThirdPersonController/Scripts/` | Pushes physics bodies when the character controller hits them. | `3b928292` |
| [PackageChecker.cs](../Assets/Survivalist/StarterAssets/Editor/PackageChecker/PackageChecker.cs)<br>`Assets/Survivalist/StarterAssets/Editor/PackageChecker/` | Checks package dependencies for Starter Assets. | `3b928292` |
| [ScriptingDefineUtils.cs](../Assets/Survivalist/StarterAssets/Editor/ScriptingDefineUtils.cs)<br>`Assets/Survivalist/StarterAssets/Editor/` | Manages conditional compilation symbols for Starter Assets. | `3b928292` |
| [StarterAssetsDeployMenu.cs](../Assets/Survivalist/StarterAssets/Editor/StarterAssetsDeployMenu.cs)<br>`Assets/Survivalist/StarterAssets/Editor/` | Provides shared editor setup commands for Starter Assets. | `3b928292` |
| [StarterAssetsInputs.cs](../Assets/Survivalist/StarterAssets/InputSystem/StarterAssetsInputs.cs)<br>`Assets/Survivalist/StarterAssets/InputSystem/` | Collects movement, look, sprint and jump inputs. | `3b928292` |
| [ThirdPersonController.cs](../Assets/Survivalist/StarterAssets/ThirdPersonController/Scripts/ThirdPersonController.cs)<br>`Assets/Survivalist/StarterAssets/ThirdPersonController/Scripts/` | Implements the sample character’s movement, rotation, jumping and gravity. | `3b928292` |
| [ThirdPersonStarterAssetsDeployMenu.cs](../Assets/Survivalist/StarterAssets/Editor/ThirdPersonStarterAssetsDeployMenu.cs)<br>`Assets/Survivalist/StarterAssets/Editor/` | Sets up the sample third-person controller through the Editor menu. | `3b928292` |
