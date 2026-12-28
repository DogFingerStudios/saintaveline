<!-- AI: Define the GitHub issue for physical wildlife collisions, posture changes and vehicle impacts. -->
# [Phase 8.3.x] Wildlife — Physical Collision and Environmental Interaction

## Goal

In Saint Aveline, the player can shoot a goat but can also walk through it. Give wildlife appropriate physical boundaries while preserving weapon targeting, navigation and procedural animation. Start with goats. A sparrow must never block a person from moving forward.

## Existing architecture

The Unity 6000.x project uses ECS for simulation and GameObjects for presentation. Start in `Assets/_Game/Environment/Wildlife`. Review `AnimalBody`, `AnimalHitbox`, `WeaponTrace`, `GroundAnimal`, `GroundPosture`, `NavMeshRoute`, `GroundMovementSystem`, `GroupSteeringSystem`, `AnimalDamage` and `AnimalDeathSystem`.

Weapon hitboxes are animated triggers on the Wildlife layer (11). The pistol checks solid geometry separately from those triggers. A solid torso collider could intercept shots before they reach the correct damage region. Review query masks for weapons, sight, foot placement and death poses before enabling physical collision. Check `Docs/AI_NAVMESH.md` for navigation constraints.

## Implementation plan

### 8.3 — Shared collision and standing goats

- Define a reusable physical collision abstraction with a quadruped implementation. Start with one torso capsule. Configure size, offset and blocking policy by species.
- Evaluate a dedicated collision layer and document its interaction matrix. Preserve existing damage triggers and regional damage. Exclude the physical body from queries that must reach the animated hitboxes or terrain.
- Test the player CharacterController and NPC navigation separately. Verify how NPC agents avoid stationary and moving goats. Avoid adding dynamic Rigidbodies to living animals controlled by navigation.
- Handle overlap when spawning, standing up or reactivating a pooled animal. Keep exits usable in tight spaces.

### 8.3.1 — Posture and death

- Derive shape changes from existing posture and animation state. Cover standing, walking, running, grazing, kneeling, resting, sleeping, collapsing and death.
- Blend the collider with the body. Keep the corpse boundary until cleanup. Restore the original shape and layer on reuse.
- Deliver 8.3 and 8.3.1 first. Validate both before changing herd movement.

### 8.3.2 — Animal separation

Reuse spatial queries, group steering and NavMesh avoidance. Account for species size and personal space. Test crowded feeding patches, narrow routes and opposing movement. Prevent jitter, pushing, deadlocks and permanent loss of a destination.

### 8.3.3 — Vehicle impacts

Use relative impact speed and configurable species settings to determine injury, death and directional knockback. Route damage through the existing damage interface and mortality systems. Deduplicate sustained contact and multiple colliders from one impact. Check vehicle stability and consider driver feedback. Restore navigation after a nonlethal displacement.

### 8.3.4 — Grounded birds

Evaluate escape or gentle displacement for small birds. Make physical response configurable by species. Verify takeoff, landing and pooling transitions. Keep flying birds out of ground collision processing.

## Acceptance checklist

- [ ] The player cannot walk through a standing goat or become trapped when a goat stands up.
- [ ] NPCs can pass goats and reach destinations across navigation zones.
- [ ] Resting and dead animals have low boundaries that follow their poses and disappear on cleanup.
- [ ] Pistol shots still hit the intended region. Cover still blocks shots. Animals do not obstruct their own sight or ground probes.
- [ ] Crowded herds separate without persistent jitter or navigation stalls.
- [ ] One vehicle impact produces one appropriate damage response. Survivors resume movement.
- [ ] Small birds never block player movement. Respawned animals have the correct collision state.
- [ ] Add repeatable checks to `Assets/_Game/Scenes/WildlifeTesting.unity` and verify NPC and vehicle interaction on the island.

## Delivery

Implement one subphase at a time, starting with 8.3. Reuse existing code and assets. Prefer reusable policies and state behavior over species or type checks. Keep ECS authoritative and allow distant collision work to be reduced in Phase 10. Follow project conventions. Update `Docs/Wildlife/README.md` and `Docs/Wildlife/ROADMAP.md`. For each subphase, provide a numbered Git commit message and five priority tests. Distinguish completed validation from outstanding Unity checks.
