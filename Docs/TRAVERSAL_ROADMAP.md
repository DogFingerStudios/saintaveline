<!-- AI: Track NPC travel across walking paths, doors, vehicles and water. -->
# NPC traversal and transportation

See [AI navigation](AI_NAVMESH.md) for zone bakes and automatic ground crossings.

Keep the NPC's intent active while its movement state changes. A follower can walk to a pier, board a boat and resume following after landing. Use the [shared ground profiles](Wildlife/README.md#phase-614--shared-navigation) for walking.

## T1 — Movement and traversal

- [x] Separate NPC movement from behavior. Reuse NPCMovementState, NPCWalkingState and NPCStationaryState.
- [x] Use INPCTraversalLink and NPCClimbLadderState for ladders.
- [ ] Define shared traversal outcomes for completion, cancellation, blocked routes and retry. Release reservations on death or interruption.

## T2 — Doors and access

- [ ] Reuse the door interaction system. Check locks, permissions, keys and clearance before committing to a doorway.
- [ ] Link both landings. Prevent a direct walking path through a closed door. Queue users and hold the door until the last user clears it.
- [ ] Replan when access changes. Test a follower, a locked alternate route and a door blocked from the other side.

## T3 — Route planning

- [ ] Connect walkable destinations, stops and docks. Compare complete trips using travel time, waiting time, access and vehicle availability.
- [ ] Keep the active task when a leg changes. Replan from the last safe location after a missed connection.

## T4 — Boarding and ground vehicles

- [ ] Share seat reservations, boarding and safe exit across the truck and boat. Distinguish drivers from passengers.
- [ ] Suspend walking while mounted. Restore navigation at a validated exit. Handle full seats, destroyed vehicles and interrupted boarding.
- [ ] Add road driving, parking and pickup behavior using existing vehicle controls.

## T5 — Water travel

- [ ] Define docks, approach points and water routes. Check depth, draft, clearance, obstacles and turning radius.
- [ ] Reuse boat controls to approach, dock, board and depart. Reserve a safe berth and handle a missing boat or blocked landing.

## T6 — Integration and simulation

- [ ] Test a downtown-to-lighthouse trip and return with a following family member. Verify door use, boarding, disembarkation and resumed walking.
- [ ] Persist the current leg and reservations across save/load and distant simulation. Verify cancellation and death release every seat and berth.
