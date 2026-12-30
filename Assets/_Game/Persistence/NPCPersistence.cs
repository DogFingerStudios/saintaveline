// AI: Restore NPC bodies, inventories, minds, relationships and behavior in dependency order.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Persistence
{
    internal sealed class NPCPersistence : JsonPersistent<NPCPersistence.State>
    {
        [Serializable]
        internal sealed class State
        {
            public int Version;
            public Body[] Members;
            public NPCRelationships.Link[] Relationships;
        }

        [Serializable]
        internal sealed class Body
        {
            public string Id;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Health;
            public float MaxHealth;
            public bool Active;
            public NPCMind Mind;
            public NPCBehavior[] Behavior;
            public float WarningIn;
            public bool UseInitialMind;
            [NonSerialized] public NPCMind.Baseline Baseline;
            public bool UseInitialInventory;
            public InventoryPersistence.State Inventory;
            public bool HasSavedInventory => Health > 0 && !UseInitialInventory;

            public void Capture(BaseNPC npc, CharacterInventory inventory)
            {
                npc.transform.GetPositionAndRotation(out Position, out Rotation);
                Health = npc.Health;
                MaxHealth = npc.MaxHealth;
                Behavior = Array.Empty<NPCBehavior>();
                WarningIn = 0f;
                Mind = npc.IsAlive ? Baseline.Capture(npc.Profile) : null;
                Active = npc.IsAlive && npc.gameObject.activeSelf;
                UseInitialInventory = npc.IsAlive && !npc.InventoryInitialized;
                Inventory = HasSavedInventory ? inventory.Capture(npc) : null;
            }

            public void Apply(BaseNPC npc, CharacterInventory inventory)
            {
                // AI: Do not replay damage, death animations or their side effects.
                if (Health > 0 && !UseInitialMind)
                {
                    Mind.Apply(npc.Profile);
                }
                npc.RestoreHealth(Health, MaxHealth);
                npc.gameObject.SetActive(Active);
                if (Health == 0)
                {
                    if (Application.isPlaying)
                    {
                        UnityEngine.Object.Destroy(npc.gameObject);
                    }
                    return;
                }

                if (HasSavedInventory)
                {
                    inventory.Restore(npc, Inventory);
                }

                if (npc.TryGetComponent<NavMeshAgent>(out var agent) && agent.isActiveAndEnabled)
                {
                    if (!agent.Warp(Position))
                    {
                        Debug.LogWarning($"Cannot place {npc.name} at {Position}. Keeping the scene spawn.", npc);
                        return;
                    }
                    npc.transform.rotation = Rotation.normalized;
                    return;
                }
                npc.transform.SetPositionAndRotation(Position, Rotation.normalized);
            }
        }

        private readonly CharacterInventory _inventory = new();
        private readonly NPCRelationships _relationships = new();
        private const int _currentVersion = 5;

        public override string PersistenceId => "npc.bodies";
        private readonly Dictionary<string, BaseNPC> _actors = new(StringComparer.OrdinalIgnoreCase);
        private readonly SortedDictionary<string, Body> _records = new(StringComparer.OrdinalIgnoreCase);

        public void Bind(PlayerEntity player)
        {
            var members = new List<BaseNPC>();
            foreach (var root in player.gameObject.scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, members);
                foreach (var npc in members)
                {
                    Bind(npc);
                }
            }
            _relationships.Bind(player, _actors.Values);
        }

        private void Bind(BaseNPC npc)
        {
            string id = npc.PersistentId;
            if (!Guid.TryParseExact(id, "N", out var guid) || guid == Guid.Empty || !_actors.TryAdd(id, npc))
            {
                throw new InvalidDataException($"NPC '{npc.name}' needs a unique persistent ID. Found '{id}'.");
            }

            var body = new Body
            {
                Id = id,
                Baseline = new NPCMind.Baseline(npc.Profile)
            };
            _records.Add(id, body);
            // AI: The normal death state destroys the GameObject before the next save can run.
            npc.OnHealthChanged += health =>
            {
                if (health == 0)
                {
                    body.Capture(npc, _inventory);
                }
            };
        }

        protected override State Capture()
        {
            foreach (var pair in _actors)
            {
                if (pair.Value)
                {
                    var body = _records[pair.Key];
                    var npc = pair.Value;
                    body.Capture(npc, _inventory);
                    if (npc.IsAlive)
                    {
                        body.Behavior = NPCBehavior.Capture(npc.StateMachine, _relationships);
                        body.WarningIn = npc.Group?.Remaining(EnemyFollowState.Warning) ?? 0f;
                    }
                }
            }
            var members = new Body[_records.Count];
            _records.Values.CopyTo(members, 0);
            return new State
            {
                Version = _currentVersion,
                Members = members,
                Relationships = _relationships.Capture(_actors.Values)
            };
        }

        protected override void Validate(State state)
        {
            if (state.Version < 1 || state.Version > _currentVersion || state.Members == null)
            {
                throw new InvalidDataException("Invalid NPC roster.");
            }
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var body in state.Members)
            {
                if (body == null || !Guid.TryParseExact(body.Id, "N", out var id) ||
                    id == Guid.Empty || !ids.Add(body.Id) || !float.IsFinite(body.Position.sqrMagnitude) ||
                    !(Mathf.Abs(Quaternion.Dot(body.Rotation, body.Rotation) - 1f) < .001f) ||
                    !(body.MaxHealth > 0 && float.IsFinite(body.MaxHealth)) ||
                    !(body.Health >= 0 && body.Health <= body.MaxHealth) || (body.Active && body.Health == 0))
                {
                    throw new InvalidDataException("Invalid NPC identity, pose or health.");
                }
                if (state.Version >= 3 && body.Health > 0 && !body.UseInitialMind)
                {
                    (body.Mind ?? throw new InvalidDataException("Missing NPC mental state.")).Validate();
                }
                if (state.Version >= 2 && body.HasSavedInventory)
                {
                    _inventory.Validate(body.Inventory);
                }
            }
            if (state.Version >= 4)
            {
                NPCRelationships.Validate(state.Relationships, ids);
            }
            if (state.Version >= 5)
            {
                foreach (var body in state.Members)
                {
                    NPCBehavior.Validate(body.Behavior, body.Id, ids);
                    if (!float.IsFinite(body.WarningIn) || body.WarningIn < 0 || (body.Health == 0 && body.Behavior.Length > 0))
                    {
                        throw new InvalidDataException("Invalid NPC cooldown or death state.");
                    }
                }
            }
        }

        protected override void Restore(State state)
        {
            SceneLoader.WhenNavigationReady(() =>
            {
                foreach (var body in state.Members)
                {
                    // AI: Phase 6.1 saved only physical state. Keep the authored loadout.
                    if (state.Version == 1)
                    {
                        body.UseInitialInventory = true;
                    }
                    // AI: An absent legacy NPC has no authored profile until it returns to the scene.
                    if (state.Version < 5)
                    {
                        body.Behavior = Array.Empty<NPCBehavior>();
                        body.WarningIn = 0f;
                    }
                    body.UseInitialMind |= state.Version < 3;
                    if (_actors.TryGetValue(body.Id, out var npc))
                    {
                        body.Apply(npc, _inventory);
                        continue;
                    }
                    // AI: Preserve records for NPCs temporarily absent from this scene revision.
                    _records[body.Id] = body;
                }
                // AI: Resolve links only after every actor has its saved life and activation state.
                if (state.Version >= 4)
                {
                    _relationships.Restore(state, _actors);
                }
                if (state.Version >= 5)
                {
                    foreach (var body in state.Members)
                    {
                        if (body.Health > 0 && _actors.TryGetValue(body.Id, out var npc) && npc)
                        {
                            npc.Group?.RestoreCooldown(EnemyFollowState.Warning, body.WarningIn);
                            NPCBehavior.Restore(npc, body.Behavior, _relationships);
                        }
                    }
                }
            });
        }
    }
}
