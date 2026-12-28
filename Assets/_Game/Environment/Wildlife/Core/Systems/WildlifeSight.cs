// AI: Batch sight checks to two points on the player's current capsule for nearby, facing observers.
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    internal sealed class WildlifeSight
    {
        private const int _solids = DeathSurface.Solids & ~(1 << 6);
        private readonly List<(Entity Id, bool Partial)> _observers = new List<(Entity, bool)>();
        private readonly List<RaycastCommand> _rays = new List<RaycastCommand>();
        private float3 _torso;
        private float3 _head;
        private int _phase;

        public static Bounds Body(Vector3 origin, CharacterController controller)
        {
            return controller && controller.enabled ? controller.bounds :
                new Bounds(origin + Vector3.up * 0.9f, new Vector3(0.5f, 1.8f, 0.5f));
        }

        public float Begin(Vector3 origin, CharacterController controller)
        {
            _phase = (_phase + 1) % 3;
            _observers.Clear();
            _rays.Clear();
            Bounds body = Body(origin, controller);
            _torso = body.center;
            _head = body.center + Vector3.up * (body.extents.y * 0.8f);
            return WildlifeConcealment.VisibilityAt(body.center);
        }

        public void Consider(Entity entity, in AnimalThreat threat, float3 position, quaternion rotation,
            float3 offset, float distanceSquared, float radius)
        {
            if (entity.Index % 3 != _phase || radius <= 0 || distanceSquared > radius * radius ||
                !threat.Faces(math.forward(rotation), offset))
            {
                return;
            }
            float3 eye = position + math.up() * threat.Settings.EyeHeight;
            _observers.Add((entity, distanceSquared <= radius * radius * 0.25f));
            Aim(eye, _torso);
            Aim(eye, _head);
        }

        private void Aim(float3 eye, float3 target)
        {
            float3 delta = target - eye;
            var query = new QueryParameters(_solids, hitTriggers: QueryTriggerInteraction.Ignore);
            _rays.Add(new RaycastCommand(eye, math.normalizesafe(delta, math.up()), query, math.length(delta)));
        }

        public void Resolve(Allocator allocator, List<Entity> seen)
        {
            seen.Clear();
            if (_rays.Count == 0)
            {
                return;
            }
            var commands = CollectionHelper.CreateNativeArray<RaycastCommand>(_rays.Count, allocator);
            var hits = CollectionHelper.CreateNativeArray<RaycastHit>(_rays.Count, allocator);
            for (int i = 0; i < commands.Length; i++)
            {
                commands[i] = _rays[i];
            }
            RaycastCommand.ScheduleBatch(commands, hits, 16, 1).Complete();
            for (int i = 0; i < _observers.Count; i++)
            {
                int clear = (hits[2 * i].colliderEntityId == default ? 1 : 0) +
                    (hits[2 * i + 1].colliderEntityId == default ? 1 : 0);
                var observer = _observers[i];
                if (clear == 2 || (clear == 1 && observer.Partial))
                {
                    seen.Add(observer.Id);
                }
            }
        }
    }
}
