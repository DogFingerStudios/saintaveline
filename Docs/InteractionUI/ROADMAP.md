<!-- AI: Track the Saint Aveline interaction and conversation UI redesign and its acceptance tests. -->
# Interaction and conversation UI roadmap

**Target** — Unity 6000.x. Keep the world visible while choosing a command or answering a character. Use the compact panel from conversation concept #2 and the target-relative interaction menu. Phases 1–5 are implemented. Play Mode and packaged player acceptance checks remain open.

## Player experience

| State | Position | Content |
| --- | --- | --- |
| In range | Beside the target | Connect the prompt to the target with a mint diamond and line. Prefer the right side, switch sides near edges and fade on focus loss. |
| Driving or climbing | Bottom center | Keep status and control hints fixed. Use the same fallback for an accessible ladder endpoint outside the camera view. |
| Player health | Upper right | Keep the heart red. Change the length and color of the fill inside a fixed rectangular track. |
| Interaction menu | Beside the target | Freeze the marker when Q opens the list so the commands remain stationary. Keep long lists scrollable. |
| Speaking | Bottom center | Show the speaker’s uppercase mint name above bold ivory dialogue. Use a subtle dark outline and a mint left edge. |
| Choosing a reply | Bottom center | Replace the spoken line and name with left-aligned replies. Highlight one row at a time. |

Use a translucent deep teal panel, a fine sage border and consistent padding. Size panels to their content within the screen safe area. Wrap long text and scroll long lists to keep the selected row visible. Keep the gameplay camera unchanged.

| Role | Save/Load color |
| --- | --- |
| Panel | `#0D2323` |
| Border | `#71998F` |
| Speaker, target, accent and selection fill | `#A3D7BB` |
| Selected text | `#09201E` |
| Body text | `#F4F2E4` |
| Secondary text | `#B0CFC1` |

Use `Assets/_Game/Scripts/UI/Resources/SaveGameDialog.uss` as the palette reference. Keep the existing uGUI and TextMeshPro HUD. Share styles and selection behavior between the two panels. Leave Save/Load unchanged.

## Implementation phases

Checkboxes track implementation. Run the checks below in Play Mode before signing off each phase. Phases 1–3 deliver the interaction menu independently of the conversation changes.

**Verification** — GameCore compiles with Unity 6000.3.10f1 Editor and standalone player settings. Eleven isolated NUnit tests pass. Four cover shared selection, two check callout placement and five cover dialogue timing, branching, terminal lines and reply labels. The scene references and four FlavaPop paths were checked against the serialized assets. Full Unity UI and build verification is pending.

### Phase 1 — Shared panel and selection

- [x] 1.1 Create reusable panel, heading, keycap and row styles. Keep positioning and sizing configurable per view.
- [x] 1.2 Reuse choice rows across openings. Clear old listeners and selection when rebinding. Support disabled entries, an empty list and more than four choices.
- [x] 1.3 Route keyboard and pointer input through one selection model. Let the active input state own confirmation so a click or key cannot dispatch twice.

- [ ] **Play Mode** — Bind five rows, then one, then none. Verify no stale commands. Navigate around disabled rows and dismiss an all-disabled list.

### Phase 2 — Approach prompt and commands

- [x] 2.1 Restyle `InteractionPanel` in place. Preserve `PlayerInteractor` focus, distance and line-of-sight checks, direct actions and vehicle status messages.
- [x] 2.2 Extend `InteractionManager.OpenMenu` to accept a display name from `BaseNPC` and `ItemEntity`. Use player-facing names such as “Son”. Keep command order, keys and availability in the existing providers.
- [x] 2.3 Update `InteractMenus.prefab` and `InteractionButton.prefab`. Replace the prompt while open, hide the crosshair and select the first enabled command. The mockup shows Follow after navigation.

- [ ] **Play Mode** — Approach the Son, open with Q and verify Stay, Follow, Go To and View Inventory. Go To requires a labeled map point. View Mental State changes to Hide Mental State when active and remains Editor-only. Open an item next and verify its own title and actions.

### Phase 3 — Input and menu transitions

- [x] 3.1 Support Up/Down or W/S to navigate, Enter/Space to confirm, and mouse hover/click. Hide the pointer during keyboard use and reveal it on deliberate mouse movement. Keep one highlight.
- [x] 3.2 Preserve Q or Escape to dismiss the interaction menu. Consume the opening input once. Cancel safely if the target disappears and validate availability before dispatch.
- [x] 3.3 Preserve action flags, close callbacks and deferred actions. Transfer input, cursor and crosshair ownership directly to the next UI. Restore gameplay only when no other UI owns input.

- [ ] **Play Mode** — Exercise Follow, Go To, View Inventory, Converse and an item action. Verify one action per confirmation, no movement during selection and no stray click, jump from Space, crosshair flash or immediate reopening on return.

### Phase 4 — Conversation presentation

Use **Q → Converse** on FlavaPop. Press Space or Enter to advance each line. Text remains visible after audio ends. Choose a reply with Up/Down or W/S and Enter/Space, or click a row. Escape ends the conversation during speech or selection.

**Implementation** — `PanelManager` displays speech and reuses `ChoicePanel` without a heading for replies. `ConversationManager` enters each node once per visit, runs MiniScript and selects one phrasing. `ConversationFlow` determines the next step. The player label defaults to **Father** when no name is set. Ignore ends immediately because its node has no line.

- [x] 4.1 Replace the four fixed buttons in `PanelManager` with the shared rows. Update `==ConversationHUD==` in `Game.unity`. Keep `ConversationManager` responsible for node traversal, speaker selection and MiniScript.
- [x] 4.2 Pick one phrasing per node and keep its audio and subtitle paired. Show the spoken line first. Wait for Space or Enter before revealing replies, even after playback ends. Never confirm a reply with the same input that reveals it.
- [x] 4.3 Use authored option titles. Honor `AutoAdvance` for a single continuation, including the untitled follow-up in FlavaPop’s disrespectful branch. Never auto-select between multiple replies. Provide a Continue fallback for a blank label.
- [x] 4.4 End terminal lines on explicit advance. Escape exits from either state. Stop voice playback, cancel pending transitions and restore gameplay once.

- [ ] **Play Mode** — Let FlavaPop finish speaking. Check that the line stays visible until Space or Enter, then select a reply with the mouse. Run every branch. Verify speaker changes, randomized audio, untitled continuation, one script execution per node, terminal exit and Escape mid-line. Test an unvoiced line and five replies with temporary test data.

### Phase 5 — Release verification

- [x] 5.1 Share one confirmation path across mouse and keyboard. Check live availability, reject opening-frame input and consume the callback before dispatch. Cover disabled rows, rebinding, reentrant callbacks and conversation transitions.
- [x] 5.2 Reserve space for the health bar and test tall command lists against the minimap at 1280×720, 1920×1080 and 3440×1440. Keep wrapped selections visible and show the start of an oversized row.
- [x] 5.3 Validate prefab links and remove the two inactive menus, old panel frames, unused layout components and obsolete Game scene overrides. Preserve the crosshair and help-text bindings. Check the standalone macOS GameCore assembly for Editor diagnostics.

**Automated results** — All 16 focused NUnit checks passed under Unity Mono. Editor and standalone GameCore compiled. The mental-state overlay, toggle handler, action key and menu label were present only in the Editor assembly. The three new ChoicePanelTests compiled against the production panel and button types. Unity batch startup was blocked by local IPC and licensing initialization.

**Release checks still required**

- [ ] Run ChoicePanelTests in Editor Play Mode. Test physical keyboard, mouse and mixed input on the Son and an item. Verify disabled commands, reuse, scrolling and one action per confirmation.
- [ ] Converse with FlavaPop. Wait for audio to finish, advance with Space or Enter, click a reply and cancel from both states with Escape. Check that movement and the crosshair return once.
- [ ] At all three resolutions, inspect long names, multiline speech and scrolling in daylight, at night and against bright water. Check the health bar, minimap and frozen target marker after resizing.
- [ ] Exercise doors, ladder endpoints, pickup and kick, vehicle and cargo prompts, inventory handoff and Save/Load. Check for stuck input or leftover panels.
- [ ] Launch a packaged standalone player. Verify that the Son and FlavaPop retain gameplay commands and expose no mental-state command or overlay.

**Done when** — Both panels use the same styling and controls, every existing command remains reachable under its original conditions, and closing either panel leaves the correct screen in control.

## Deferred

Conversation camera changes, new dialogue content, controller bindings and programmable NPC commands are separate work.
