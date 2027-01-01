<!-- AI: Track the mission HUD redesign, notification rules and Unity acceptance checks. -->
# Mission and task UI roadmap

**Unity 6000.x · Phases 1–4 implemented · Play Mode verification pending**

Keep the player's view clear. Use the upper-left tracker for ongoing guidance, a cinematic title for mission events and a compact strip for task results.

| Event | Presentation | Accent | Default hold |
| --- | --- | --- | --- |
| Mission started | Top center, diamond | Gold | 5 s |
| Mission complete | Top center, circled check | Mint | 5 s |
| Mission failed | Top center, circled cross | Coral | 6 s |
| Task started | Tracker row with NEW | Gold | 3 s highlight |
| Task complete | Bottom center, checked square | Mint | 3 s |
| Task failed | Bottom center, crossed square | Coral | 4 s |

The tracker uses a three-second hold and a 0.25-second fade. Adjust these defaults in the Timing section of MissionOverlayController. A task failure currently ends the mission in both task handlers. The mission result takes precedence. A standalone failure strip applies only if gameplay permits a nonterminal failure in the future. This work preserves mission rules.

## Phase 1 — Upper-left tracker

- [x] Reuse MissionOverlayController, TaskLabelController, the task prefab and HudPanelStyle. Use the mission name as the heading, followed by the short description and a divider. Omit empty descriptions.
- [x] Use a translucent pine gradient, mint left border and ivory lettering. Replace continuous pulsing with a gold diamond and temporary NEW highlight. Keep active rows readable after the highlight ends.
- [x] Show all active parallel tasks. Mark finished rows with a mint check or coral cross and fade them out after three seconds. Remove retired rows from the layout and task dictionary.
- [x] Preserve the countdown and map markers. Completing an unrelated parallel task must leave the active countdown visible.
- [x] Reset the tracker between missions. Keep existing message delivery until each replacement is ready.

### Phase 1 implementation notes

The tracker uses the existing task prefab, the Arvo title font and the same gradient helper as zone notifications. The mission factory now accepts concurrent timed objectives. The HUD shows the nearest active deadline, rounded up to whole seconds. A failed mission cancels remaining rows immediately while the failed row finishes its fade. Phase 1 retained BottomTypewriter for both mission and task messages.

GameCore, EditorTests and PlayModeTests compiled against Unity 6000.3.10f1. Nine isolated countdown checks passed. The new MissionTrackerTests still need a Play Mode run.

## Phase 2 — Cinematic mission announcements

- [x] Use MissionManager's start and completion events. Replace its BottomTypewriter calls with a top-center view showing a status icon, short horizontal rules, uppercase status, large ivory title and optional message.
- [x] Read StartMessage, SuccessMessage and FailureMessage from existing mission data. Show the title and status when the message is blank.
- [x] Reserve room for a visible countdown, health bar and tracker. Use a soft dark gradient and text shadow. Keep the horizon clear.
- [x] On mission end, briefly mark the final row and fade the tracker as the result appears. Prioritize a result over a still-visible start announcement.

### Phase 2 implementation notes

One top-center announcement replaces the previous one immediately. Starts and successes hold for five seconds, failures for six. The heading and mission name remain visible without a message. The announcement uses the tracker title font and shared HUD colors. The map and mission symbols share the same drawing primitives.

The announcement sits below an active countdown and moves up when it clears. At mission end the tracker holds the final result for 0.9 seconds and fades over 0.4 seconds. Starting another mission resets the fade.

GameCore, EditorTests and PlayModeTests compiled. Six isolated content checks and nine countdown checks passed. Play Mode verification is pending for announcement placement, blank messages, result replacement and tracker fading.

## Phase 3 — Task updates and result priority

- [x] Route task presentation through the existing task callbacks. Remove the three direct BottomTypewriter calls in Task.cs. Keep inventory, observations and other messages unchanged.
- [x] Show authored task start instructions under the highlighted tracker row. Display task results in a dark bottom-center strip with a status icon, label, thin divider and task name. Allow an optional second line for result text.
- [x] Resolve task results after the owning mission finishes its update. Serial handlers report a task before starting the next task or ending the mission. Concurrent handlers can defer the mission result until the end of ManualUpdate.
- [x] Queue distinct results in order. When a mission ends, suppress its redundant final strip and discard stale queued results for that mission. Preserve a useful final task explanation if the mission result has no message.
- [x] Defer strips during dialogue and avoid vehicle prompts. Keep the new objective visible in the tracker while the previous result is displayed.

### Phase 3 implementation notes

Authored instructions remain below the active objective after NEW fades. Task results become eligible for display after ManualUpdate returns. Distinct tasks appear in callback order, including tasks with identical names. A mission result clears the visible strip and pending queue. The final task explanation fills a blank mission result only when the outcomes match.

Dialogue pauses the visible strip and defers queued results. The strip moves above overlapping interaction hints, including truck controls. Task failure currently ends the mission, so the standalone failure strip is available for future nonterminal failures. Inventory and observation messages retain their existing delivery.

GameCore, EditorTests and PlayModeTests compiled. Isolated checks passed for serial and concurrent success and failure, queue order, duplicate suppression and reset. Play Mode coverage includes tracker instructions, dialogue, prompt overlap and fallback messages. Visual verification remains pending.

## Phase 4 — Timing, layout and verification

- [x] Share animation, text measurement and timing logic across views. Expose hold durations, fade and slide settings through the Inspector. Freeze notification time while paused.
- [x] Wrap mission text at approximately 45% of available width. Show up to four lines per page and crossfade longer messages under a fixed heading. Extend holds by reading length. Wrap or paginate long task text without clipping.
- [x] Clear pending notifications on session changes. Test event ordering, empty messages, cancellation and timing independently of rendering.

### Phase 4 implementation notes

Select MissionOverlayCanvas and expand **MissionOverlayController → Timing**. The event holds above are minimums per page. The default reading rate is 18 characters per second, counting the title on the first page. Both views use scaled time, including a 0.18-second entrance, 0.35-second exit, 0.3-second crossfade and 12 canvas units of slide. Set slide distance or individual fade durations to zero to disable them.

TextMeshPro measures actual line breaks. Mission and task bodies share a four-line page limit and reserve the tallest page height so headings stay fixed. Very long task names join the paginated body. The tracker keeps its own row and final-result fade settings. Starting another mission cancels visible and queued results. Scene teardown clears the queue and detaches mission callbacks.

GameCore, EditorTests and PlayModeTests compiled against Unity 6000.3.10f1. Five isolated NUnit tests passed for timing, pause, cancellation, reading length, zero-duration transitions and result ordering. Isolated serial, concurrent, announcement and countdown regression checks also passed. Unity Package Manager could not open its local socket in the sandbox, so the Play Mode checks below remain open.

### Top five Play Mode checks

1. [ ] Start Welcome Home. Verify the tracker, first objective, title and countdown fit together without a lower-left notice.
2. [ ] Finish a nonfinal task. Verify one bottom strip, a fading completed row and a highlighted next objective.
3. [ ] Complete or fail the final task in both serial and concurrent missions. Verify one mission result and no duplicate task strip.
4. [ ] Finish several parallel objectives together. Verify result order, remaining rows, map markers and the active timer.
5. [ ] Use a six-line message and an empty message. Pause during the page crossfade, resume, open dialogue, enter a vehicle and reload. Check the fixed heading, prompt clearance and absence of stale text at different aspect ratios.
