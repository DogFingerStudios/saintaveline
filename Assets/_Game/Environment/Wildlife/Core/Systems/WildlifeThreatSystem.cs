// AI: Accumulate stationary footstep pulses and continuous player cues per animal and bypass suspicion for urgent sounds, then update reactions and relay local group warnings.
using System.Collections.Generic;
using SaintAveline.Shared;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public static class WildlifeSignals
    {
        internal static readonly Queue<float4> Sounds = new Queue<float4>();
        private static Transform _player;
        private static IDetectable _source;
        private static IMovementContactSource _contacts;
        public static string LastSurface => LastContact.Surface;
        internal static MovementContact LastContact => _contacts?.Contact ?? default;

        public static Transform Player
        {
            get => _player;
            set
            {
                _player = value;
                Controller = value ? value.GetComponent<CharacterController>() : null;
                _contacts = value ? value.GetComponent<IMovementContactSource>() : null;
                _source = value ? value.GetComponent<IDetectable>() : null;
            }
        }

        internal static CharacterController Controller { get; private set; }
        internal static DetectionSignature PlayerSignature => _source?.Signature ?? new DetectionSignature(1, 0);
        public static System.Action<Vector3, float> OnAlarm { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Sounds.Clear();
            Player = null;
            OnAlarm = null;
        }

        public static void Report(Vector3 position, float range)
        {
            if (range <= 0)
            {
                return;
            }
            if (Sounds.Count >= 32)
            {
                Sounds.Dequeue();
            }
            Sounds.Enqueue(new float4((float3)position, range));
        }
    }

    // AI: An absent filter leaves the species settings intact, including any zero multipliers.
    public struct WildlifeSenseFilter : IComponentData
    {
        public bool MuteHearing;
        public bool MuteSight;
        public bool MuteAlarms;

        public static WildlifeSenseFilter Read(EntityManager manager, Entity owner)
        {
            return manager.HasComponent<WildlifeSenseFilter>(owner)
                ? manager.GetComponentData<WildlifeSenseFilter>(owner) : default;
        }

        public float2 Ranges(in AnimalThreat observer, in DetectionSignature signature)
        {
            var ranges = observer.DetectionRanges(signature);
            return new float2(MuteSight ? 0 : ranges.x, MuteHearing ? 0 : ranges.y);
        }

        public float ContactRange(in AnimalThreat observer, float noise)
        {
            return MuteHearing ? 0 : observer.Settings.PlayerRadius * observer.Settings.HearingMultiplier * noise;
        }

        // AI: Compare relative cue strength without dividing by a disabled sense's zero range.
        public static bool PreferContact(float distanceSquared, float radius, float contactSquared, float reach)
        {
            return reach > 0 && contactSquared <= reach * reach &&
                (radius <= 0 || contactSquared * radius * radius < distanceSquared * reach * reach);
        }

        public bool Hears(in AnimalThreat observer, float distanceSquared, float range)
        {
            return !MuteHearing && observer.Hears(distanceSquared, range);
        }
    }

    [UpdateBefore(typeof(HabitatRegistrySystem))]
    public partial class WildlifeThreatSystem : SystemBase
    {
        private struct Alarm
        {
            public float3 Caller;
            public float3 Danger;
            public float Radius;
            public bool Approach;
            public Entity Owner;
        }

        private readonly WildlifeSight _sight = new WildlifeSight();
        private readonly Dictionary<Entity, Alarm> _alarms = new Dictionary<Entity, Alarm>();
        private readonly Dictionary<Entity, double> _cooldowns = new Dictionary<Entity, double>();
        private readonly List<Entity> _expired = new List<Entity>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private Unity.Mathematics.Random _random = new Unity.Mathematics.Random(721);

        public bool ReactionsEnabled { get; set; } = true;

        public void ResetAlarm(Entity group)
        {
            _cooldowns.Remove(group);
        }

        public float2 PlayerRanges(Entity owner, in AnimalThreat animal)
        {
            var filter = WildlifeSenseFilter.Read(EntityManager, owner);
            var ranges = filter.Ranges(animal, WildlifeSignals.PlayerSignature);
            ranges.y = math.max(ranges.y, filter.ContactRange(animal, WildlifeSignals.LastContact.NoiseAt(UnityEngine.Time.timeAsDouble)));
            var player = WildlifeSignals.Player;
            if (player)
            {
                ranges.x *= WildlifeConcealment.VisibilityAt(WildlifeSight.Body(player.position, WildlifeSignals.Controller).center);
            }
            return ranges;
        }

        protected override void OnUpdate()
        {
            if (!ReactionsEnabled)
            {
                WildlifeSignals.Sounds.Clear();
                _cooldowns.Clear();
                foreach (var reaction in SystemAPI.Query<RefRW<AnimalThreat>>())
                {
                    reaction.ValueRW.Calm();
                }
                return;
            }

            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }
            double now = SystemAPI.Time.ElapsedTime;
            _alarms.Clear();
            _expired.Clear();
            foreach (var pair in _cooldowns)
            {
                if (pair.Value <= now)
                {
                    _expired.Add(pair.Key);
                }
            }
            foreach (var key in _expired)
            {
                _cooldowns.Remove(key);
            }

            var player = WildlifeSignals.Player;
            bool present = player && player.gameObject.activeInHierarchy;
            var signature = present ? WildlifeSignals.PlayerSignature : default;
            float3 origin = present ? (float3)player.position : default;
            var contact = present ? WildlifeSignals.LastContact : default;
            float noise = contact.NoiseAt(UnityEngine.Time.timeAsDouble);
            float3 point = new float3(contact.X, contact.Y, contact.Z);
            float cover = present ? _sight.Begin(origin, WildlifeSignals.Controller) : 1;
            var filters = SystemAPI.GetComponentLookup<WildlifeSenseFilter>(true);
            if (present)
            {
                foreach (var (animal, pose, reaction, entity) in SystemAPI.Query<RefRO<Animal>, RefRO<LocalTransform>, RefRW<AnimalThreat>>().WithEntityAccess())
                {
                    if (!_sight.Due(entity))
                    {
                        continue;
                    }
                    ref var observer = ref reaction.ValueRW;
                    observer.Exposure = 0;
                    if (!observer.Escaping)
                    {
                        filters.TryGetComponent(animal.ValueRO.Population, out var senses);
                        float3 offset = origin - pose.ValueRO.Position;
                        _sight.Consider(entity, observer, pose.ValueRO.Position, pose.ValueRO.Rotation, offset,
                            math.lengthsq(offset), senses.Ranges(observer, signature).x * cover);
                    }
                }
                _sight.Resolve(World.UpdateAllocator.ToAllocator, SystemAPI.GetComponentLookup<AnimalThreat>());
            }
            foreach (var (animal, pose, reaction) in SystemAPI.Query<RefRO<Animal>, RefRO<LocalTransform>, RefRW<AnimalThreat>>())
            {
                ref var state = ref reaction.ValueRW;
                state.Advance(dt);
                filters.TryGetComponent(animal.ValueRO.Population, out var filter);
                float3 position = pose.ValueRO.Position;
                float3 source = origin;
                bool approach = true;
                float nearest = float.MaxValue;
                foreach (var sound in WildlifeSignals.Sounds)
                {
                    float distance = math.distancesq(position, sound.xyz);
                    if (distance < nearest && filter.Hears(state, distance, sound.w))
                    {
                        nearest = distance;
                        source = sound.xyz;
                        approach = false;
                    }
                }
                if (approach)
                {
                    if (!present || filter.MuteSight)
                    {
                        state.Exposure = 0;
                    }
                    var ranges = filter.Ranges(state, signature);
                    float radius = math.max(ranges.y, ranges.x * cover * state.Exposure);
                    float distance = math.distancesq(origin, position);
                    float reach = filter.ContactRange(state, noise);
                    float contactDistance = math.distancesq(point, position);
                    if (WildlifeSenseFilter.PreferContact(distance, radius, contactDistance, reach))
                    {
                        source = point;
                        distance = contactDistance;
                        radius = reach;
                    }
                    if (state.Escaping || !state.Observe(source, distance, radius, dt))
                    {
                        continue;
                    }
                }
                React(animal.ValueRO, ref state, position, source, approach);
            }
            WildlifeSignals.Sounds.Clear();
            if (_alarms.Count == 0)
            {
                return;
            }

            // AI: Only direct witnesses emit alarms. Recipients cannot relay them again.
            foreach (var (animal, pose, reaction) in SystemAPI.Query<RefRO<Animal>, RefRO<LocalTransform>, RefRW<AnimalThreat>>())
            {
                if (_alarms.TryGetValue(animal.ValueRO.Group, out var alarm) &&
                    reaction.ValueRO.RespondsToAlarm(pose.ValueRO.Position, alarm.Caller, alarm.Radius))
                {
                    reaction.ValueRW.Interrupt(pose.ValueRO.Position, alarm.Danger, animal.ValueRO.Slot);
                }
            }
            foreach (var pair in _alarms)
            {
                _cooldowns[pair.Key] = now + 3;
                Alarm alarm = pair.Value;
                var species = EntityManager.GetComponentData<AnimalGroup>(alarm.Owner).Species.Value;
                if (species && species.Volume > 0)
                {
                    var clip = species.PickAlarm(ref _random);
                    if (clip)
                    {
                        Play(species, clip, alarm);
                        if (alarm.Approach)
                        {
                            WildlifeSignals.OnAlarm?.Invoke(alarm.Caller, math.min(alarm.Radius, species.AudibleRange));
                        }
                    }
                }
            }
        }

        private void React(in Animal animal, ref AnimalThreat state, float3 position, float3 source, bool approach)
        {
            state.Interrupt(position, source, animal.Slot);
            Entity group = animal.Group;
            if (state.Settings.AlarmRadius > 0 && !_cooldowns.ContainsKey(group) &&
                !WildlifeSenseFilter.Read(EntityManager, animal.Population).MuteAlarms &&
                (!_alarms.TryGetValue(group, out var prior) || (prior.Approach && !approach)))
            {
                _alarms[group] = new Alarm
                {
                    Caller = position, Danger = source, Radius = state.Settings.AlarmRadius,
                    Owner = animal.Population, Approach = approach
                };
            }
        }

        private void Play(AnimalSpecies species, AudioClip clip, Alarm alarm)
        {
            var source = _voices.Find(voice => voice && !voice.isPlaying);
            if (!source)
            {
                _voices.RemoveAll(voice => !voice);
                if (_voices.Count >= 8)
                {
                    return;
                }
                var root = GameObject.Find("/== WILDLIFE ==");
                source = new AnimalCalls.Voice(root ? root.transform : null).Source;
                _voices.Add(source);
            }
            source.transform.position = alarm.Caller;
            source.maxDistance = math.min(species.AudibleRange, alarm.Radius);
            source.volume = species.Volume;
            source.pitch = _random.NextFloat(1.06f, 1.15f);
            source.clip = clip;
            source.Play();
        }

        protected override void OnDestroy()
        {
            WildlifeSignals.Sounds.Clear();
            foreach (var source in _voices)
            {
                if (source)
                {
                    Object.Destroy(source.gameObject);
                }
            }
        }
    }
}
