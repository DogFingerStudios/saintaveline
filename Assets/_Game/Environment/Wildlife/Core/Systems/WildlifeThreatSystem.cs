// AI: Receive game threats, update individual reactions and relay one local alarm per affected group.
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

        public static Transform Player
        {
            get => _player;
            set
            {
                _player = value;
                _source = value ? value.GetComponent<IDetectable>() : null;
            }
        }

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

        public float2 PlayerRanges(in AnimalThreat animal)
        {
            return animal.DetectionRanges(WildlifeSignals.PlayerSignature);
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
            foreach (var (animal, pose, reaction) in SystemAPI.Query<RefRO<Animal>, RefRO<LocalTransform>, RefRW<AnimalThreat>>())
            {
                ref var state = ref reaction.ValueRW;
                state.Advance(dt);
                float3 position = pose.ValueRO.Position;
                var settings = state.Settings;
                float3 source = origin;
                bool approach = true;
                float nearest = float.MaxValue;
                foreach (var sound in WildlifeSignals.Sounds)
                {
                    float distance = math.distancesq(position, sound.xyz);
                    if (distance < nearest && state.Hears(distance, sound.w))
                    {
                        nearest = distance;
                        source = sound.xyz;
                        approach = false;
                    }
                }
                if (approach && (!present || state.Escaping || !state.Detects(math.distancesq(position, origin), signature)))
                {
                    continue;
                }
                state.Interrupt(position, source, animal.ValueRO.Slot);
                Entity group = animal.ValueRO.Group;
                if (settings.AlarmRadius > 0 && !_cooldowns.ContainsKey(group) &&
                    (!_alarms.TryGetValue(group, out var prior) || (prior.Approach && !approach)))
                {
                    _alarms[group] = new Alarm
                    {
                        Caller = position, Danger = source, Radius = settings.AlarmRadius,
                        Owner = animal.ValueRO.Population, Approach = approach
                    };
                }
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
