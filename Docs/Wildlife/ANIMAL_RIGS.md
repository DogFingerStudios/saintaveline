<!-- AI: Identify animal models that can support procedural movement. -->
# Animal rig assessment

The project contains 25 animal rig FBXs and 36 skinned prefab variants in `Assets/Animal pack deluxe`. The assessment uses FBX joint parents, local offsets and skin weights, plus Unity prefab bone bindings. A weighted joint has at least one vertex with more than 1% influence. This is a structural screen. Gait, deformation, joint limits and terrain contact still need Play Mode tests.

## Recommended first rig

Start with [goat_prefab](../../Assets/Animal%20pack%20deluxe/Prefabs/goat_prefab.prefab) for the beach herd. Each leg has six named joints with weights through the toes.

Check reuse with [Deer_prefab](../../Assets/Animal%20pack%20deluxe/Prefabs/Deer_prefab.prefab) or [Deer_male_prefab](../../Assets/Animal%20pack%20deluxe/Prefabs/Deer_male_prefab.prefab). Both have a 48-bone body binding. The [deer FBX](../../Assets/Animal%20pack%20deluxe/Models/Deer_Rig.fbx) has 46 weighted joints. All four legs have weighted hip, knee 1, knee 2, ankle, ball and toe joints. For example, the left foreleg starts at `Deer_l_FrontLeg_HipSHJnt`.

Test a multi-joint leg chain with a hoof target and a preferred bend direction. Start with level ground, then slopes and steps. Keep planted hooves fixed while the body moves. IK still needs a gait to decide when each hoof should lift, swing and plant.

## Other candidates

| Models | Evidence and caveats |
| --- | --- |
| Goat, ibex | Four named six-joint legs. Weighted through the toes. Closest match to the deer. |
| Bear, wild rabbit | Four named five-joint legs weighted through the toes. Rabbit locomotion requires a different gait. |
| Wolf, cattle, wild boar | Four named leg chains. Weighted through the ball of each foot. Some terminal toes have no direct skin weights. |
| Crocodile, fire salamander | Four named joint chains. Use a low body posture and account for spine movement. |
| Chicken, scorpion | Named chains for two or eight legs. Chicken feet need extra inspection because the ball and toe do not directly deform the mesh. |
| Rat, Iron Age pig, common frog, crab, swan goose | Skinned, articulated candidates with numbered or mirrored bones. Map each limb and verify its axes before reuse. |
| Viper, octopus, shark, perch, pike, salmon | Candidates for body, tail or tentacle movement. These need different solvers from leg placement. |
| Butterfly, snail | Limited joint counts. Low priority for a leg IK prototype. |

No rigged domestic cat surfaced in the project search. The wolf and wild rabbit offer existing alternatives for testing a solitary ground animal. The source models, imported rigs and prefabs are unchanged.
