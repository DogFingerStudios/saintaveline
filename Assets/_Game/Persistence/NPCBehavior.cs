// AI: Store NPC objectives from the bottom of the behavior stack through the active state.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Persistence
{
    [Serializable]
    internal sealed class NPCBehavior
    {
        public string Kind;
        public string Target;
        public Vector3 Point;
        public Vector3 Origin;
        public int Waypoint;
        public float ScanElapsed;
        public float IdleElapsed;
        public float FireIn;
        public float FollowFor;
        public float RefreshIn;
        public bool HasDestination;
        public bool Returning;

        // AI: Only registered constructors can run. Save files never supply CLR type names.
        private sealed class Factory
        {
            public bool NeedsTarget;
            public Func<BaseNPC, NPCBehavior, GameEntity, NPCState> Create;
        }

        private static Factory For<T>(Func<T, NPCBehavior, GameEntity, NPCState> create, bool targeted = false)
            where T : BaseNPC
        {
            return new Factory
            {
                NeedsTarget = targeted,
                Create = (actor, frame, target) => actor is T owner ? create(owner, frame, target) : null
            };
        }

        private static readonly Dictionary<string, Factory> _factories = new()
        {
            [EnemyIdleState.Key] = For<EnemyNPC>((npc, frame, _) => new EnemyIdleState(npc, frame)),
            [EnemyPatrolState.Key] = For<EnemyNPC>((npc, frame, unused) =>
                frame.Waypoint < npc.PatrolPoints.Length && npc.PatrolPoints[frame.Waypoint]
                    ? new EnemyPatrolState(npc, frame) : null),
            [EnemyInvestigateState.Key] = For<EnemyNPC>((npc, frame, _) => new EnemyInvestigateState(npc, frame)),
            [EnemyFollowState.Key] = For<EnemyNPC>((npc, frame, target) => new EnemyFollowState(npc, target, frame), true),
            [EnemyPursueState.Key] = For<EnemyNPC>((npc, frame, target) => new EnemyPursueState(npc, target, frame), true),
            [EnemyAttackState.Key] = For<EnemyNPC>((npc, frame, target) => new EnemyAttackState(npc, target, frame), true),
            [NPCIdleState.Key] = For<FriendlyNPC>((npc, _, _) => new NPCIdleState(npc)),
            [NPCFollowState.Key] = For<FriendlyNPC>((npc, _, target) => new NPCFollowState(npc, target.transform), true),
            [NPCGoToState.Key] = For<FriendlyNPC>((npc, frame, unused) =>
                npc.TryGetComponent<NavMeshAgent>(out _) ? new NPCGoToState(npc, frame.Point) : null)
        };

        public static float Remaining(float deadline) => Mathf.Max(0f, deadline - Time.time);

        public static NPCBehavior[] Capture(NPCStateMachine machine, NPCRelationships actors)
        {
            var frames = new List<NPCBehavior>();
            foreach (var state in machine.StateStack)
            {
                frames.Add(state.Capture(actors));
            }
            frames.Reverse();
            var current = machine.CurrentState;
            if (current != null)
            {
                frames.Add(current.Capture(actors));
                // AI: A sound can queue an investigation between Update and the save request.
                if (current.Pending != null)
                {
                    frames.Add(current.Pending.Capture(actors));
                }
            }
            // AI: A destroyed target can disappear between the last decision and a save.
            int lost = frames.FindIndex(frame => _factories[frame.Kind].NeedsTarget && string.IsNullOrEmpty(frame.Target));
            if (lost >= 0)
            {
                frames.RemoveRange(lost, frames.Count - lost);
            }
            return frames.ToArray();
        }

        public static void Validate(NPCBehavior[] frames, string owner, HashSet<string> ids)
        {
            if (frames == null)
            {
                throw new InvalidDataException("Missing NPC behavior stack.");
            }
            foreach (var frame in frames)
            {
                if (frame == null || string.IsNullOrEmpty(frame.Kind) ||
                    !_factories.TryGetValue(frame.Kind, out var factory) ||
                    factory.NeedsTarget != !string.IsNullOrEmpty(frame.Target) ||
                    (factory.NeedsTarget && (!NPCRelationships.Known(frame.Target, ids) ||
                        ids.Comparer.Equals(owner, frame.Target))) ||
                    frame.Waypoint < 0 || !float.IsFinite(frame.Point.sqrMagnitude) ||
                    !float.IsFinite(frame.Origin.sqrMagnitude) || !ValidTime(frame.ScanElapsed) ||
                    !ValidTime(frame.IdleElapsed) || !ValidTime(frame.FireIn) ||
                    !ValidTime(frame.FollowFor) || !ValidTime(frame.RefreshIn))
                {
                    throw new InvalidDataException($"Invalid behavior or target for NPC {owner}.");
                }
            }
        }

        private static bool ValidTime(float value) => float.IsFinite(value) && value >= 0f;

        public static void Restore(BaseNPC npc, NPCBehavior[] frames, NPCRelationships actors)
        {
            var states = new List<NPCState>(frames.Length);
            foreach (var frame in frames)
            {
                var factory = _factories[frame.Kind];
                var target = actors.Resolve(frame.Target);
                var state = factory.NeedsTarget && !target ? null : factory.Create(npc, frame, target);
                if (state == null)
                {
                    // AI: Dependent objectives above this frame cannot run. Resume the last valid one.
                    Debug.LogWarning($"Cannot resume {npc.name} / {frame.Kind}. Check the actor, target '{frame.Target}' and route.", npc);
                    break;
                }
                states.Add(state);
            }
            if (states.Count > 0)
            {
                npc.StateMachine.Restore(states, !Application.isPlaying || npc.didStart && npc.isActiveAndEnabled);
            }
        }
    }
}
