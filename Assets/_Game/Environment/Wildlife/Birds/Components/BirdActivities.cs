using System;
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace SaintAveline.Birds
{
    // AI: Keep serialized Inspector values stable. Only the authoring boundary knows the policy options.
    public enum BirdActivity
    {
        Automatic = 0, FlightOnly = 1, Perch = 2, Hop = 3, Feed = 4, Preen = 5, Rest = 6, Sleep = 7
    }

    public static class BirdActivities
    {
        public static void Request(EntityManager manager, Entity bird, BirdActivity activity)
        {
            var intent = manager.GetComponentData<BirdIntent>(bird);
            intent.State.Request(BirdRoutine.For(activity));
            manager.SetComponentData(bird, intent);
        }
    }

    internal readonly struct BirdRoutine
    {
        public readonly BirdPose Pose;
        public readonly bool Hops;
        private readonly float _activeSeconds;

        private BirdRoutine(BirdPose pose, float activeSeconds = 4, bool hops = false)
        {
            Pose = pose;
            Hops = hops;
            _activeSeconds = activeSeconds;
        }

        public BirdPose PoseAt(float elapsed)
        {
            return elapsed % 4 < _activeSeconds ? Pose : BirdPose.Idle;
        }

        public static BirdRoutine For(BirdActivity activity)
        {
            return activity switch
            {
                BirdActivity.Perch => new BirdRoutine(BirdPose.Idle),
                BirdActivity.Hop => new BirdRoutine(BirdPose.Idle, hops: true),
                BirdActivity.Feed => new BirdRoutine(BirdPose.Peck, 1.4f),
                BirdActivity.Preen => new BirdRoutine(BirdPose.Preen, 2.5f),
                BirdActivity.Rest => new BirdRoutine(BirdPose.Rest),
                BirdActivity.Sleep => new BirdRoutine(BirdPose.Sleep),
                _ => throw new ArgumentOutOfRangeException(nameof(activity))
            };
        }
    }

    internal struct BirdIntent : IComponentData
    {
        private static readonly BirdActivity[] _daytime =
        {
            BirdActivity.Perch, BirdActivity.Hop, BirdActivity.Feed, BirdActivity.Preen, BirdActivity.Rest
        };

        public ActivityState<BirdRoutine> State;
        private Random _random;

        public static BirdIntent Create(in BirdSpawner area, int slot)
        {
            var intent = new BirdIntent
            {
                _random = Random.CreateFromIndex(math.hash(new uint2(area.Seed, (uint)slot)) % uint.MaxValue)
            };
            intent.State.Wait(intent._random.NextFloat(0.5f, math.max(1, area.Visits.FlightSeconds.y)));
            return intent;
        }

        public bool TryChoose(in BirdVisitSettings settings, out BirdRoutine routine)
        {
            routine = State.Pending;
            if (settings.Surfaces.value == 0 || (!State.HasRequest && settings.Activity == BirdActivity.FlightOnly))
            {
                State.Wait(float.MaxValue);
                return false;
            }

            State.Wait(_random.NextFloat(2, 5));
            if (!State.HasRequest)
            {
                BirdActivity choice = settings.Activity == BirdActivity.Automatic
                    ? _daytime[_random.NextInt(_daytime.Length)] : settings.Activity;
                routine = BirdRoutine.For(choice);
            }
            return true;
        }

        public void Arrive(in BirdVisitSettings settings)
        {
            State.Arrive(_random.NextFloat(settings.StaySeconds.x, settings.StaySeconds.y));
        }

        public void Complete(in BirdVisitSettings settings)
        {
            State.Complete(_random.NextFloat(settings.FlightSeconds.x, settings.FlightSeconds.y));
        }
    }
}
