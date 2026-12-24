#if UNITY_EDITOR
using System.Collections;
using UnityEngine.AI;
using UnityEngine.TestTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// AI: Exercise BaseNPC movement without registering a test character with the scene's group manager.
public sealed class LadderTestNPC : BaseNPC
{
    protected override void Awake()
    {
        Profile = new EntityProfile { MentalState = new MentalState() };
    }
}

public sealed class LadderTests
{
    private sealed class TestTrackingState : NPCTrackingState
    {
        public TestTrackingState(BaseNPC npc) : base(npc)
        {
        }

        public override void Enter()
        {
        }

        public override void Exit()
        {
        }

        protected override NPCStateReturnValue UpdateOnGround()
        {
            return null;
        }
    }

    [UnityTest]
    public IEnumerator FollowerClimbsBehindPlayerAndReversesOnJump()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_ThirdParty/Buildings/AI_Built_Models/RadioTower/RadioTower.prefab");
        var link = Object.Instantiate(prefab.GetComponentInChildren<LadderNavigation>(),
            Vector3.up * 1400f, Quaternion.identity);
        var body = new GameObject("Test follower");
        var player = new GameObject("Test leader");
        var floor = new GameObject("Test floor");
        try
        {
            link.DebugFastClimb = true;
            var rail = link.Rail;
            floor.transform.position = rail.Bottom - Vector3.up * 0.5f;
            floor.AddComponent<BoxCollider>().size = new Vector3(5f, 1f, 5f);
            player.transform.position = rail.Bottom + Vector3.up - rail.Forward * 0.5f;
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.885299f;
            controller.radius = 0.3f;
            controller.skinWidth = 0.04f;
            Physics.SyncTransforms();
            controller.Move(Vector3.down * 0.2f);
            var movement = player.AddComponent<FPSMovement>();
            movement.enabled = false;
            var leader = movement.Climber;

            body.transform.position = link.Lower - rail.Forward + Vector3.up;
            var agent = body.AddComponent<NavMeshAgent>();
            agent.baseOffset = 1f;
            var npc = body.AddComponent<LadderTestNPC>();
            npc.Target = player.transform;
            yield return null;
            var behavior = new TestTrackingState(npc);
            npc.setState(behavior);
            npc.Movement.StandStill(player.transform);
            var waiting = npc.Movement;
            Assert.IsInstanceOf<NPCStationaryState>(waiting);
            Assert.IsTrue(agent.isStopped);
            npc.Movement.StandStill();
            npc.Movement.StandStill(player.transform);
            Assert.AreSame(waiting, npc.Movement);
            npc.Movement.MoveTo(link.Lower);
            Assert.IsInstanceOf<NPCWalkingState>(npc.Movement);
            Assert.IsFalse(agent.isStopped);
            npc.Movement.StandStill(player.transform);
            Assert.AreSame(waiting, npc.Movement);
            Assert.AreSame(behavior, npc.StateMachine.CurrentState);
            Assert.IsTrue(leader.TryMount(rail));
            float deadline = Time.time + 10f;
            while (Time.time < deadline && body.transform.position.y < link.Lower.y + 15f)
            {
                leader.Tick(leader.Height < 25f ? 1f : 0f, 30f, Time.deltaTime);
                yield return null;
            }

            Assert.IsTrue(leader.Attached);
            Assert.IsInstanceOf<NPCClimbLadderState>(npc.Movement);
            Assert.IsFalse(agent.updatePosition);
            float peak = body.transform.position.y;
            Assert.Greater(peak, link.Lower.y + 10f);
            Assert.GreaterOrEqual(leader.Feet.y - peak + agent.baseOffset, 2f);

            // AI: Jump releases the rail while the player is still high above the landing.
            leader.Release();
            deadline = Time.time + 5f;
            while (npc.IsTraversing && Time.time < deadline)
            {
                yield return null;
                Assert.LessOrEqual(body.transform.position.y, peak + 0.05f);
            }
            Assert.AreSame(behavior, npc.StateMachine.CurrentState);
            Assert.IsInstanceOf<NPCWalkingState>(npc.Movement);
            Assert.IsTrue(agent.updatePosition && agent.updateRotation && agent.isOnNavMesh);
            Assert.IsFalse(agent.isOnOffMeshLink);
            Assert.Less(Vector3.Distance(body.transform.position, link.Lower + Vector3.up), 0.4f);
            Assert.AreSame(rail, Ladder.Nearby(rail.Bottom));
        }
        finally
        {
            Object.Destroy(body);
            Object.Destroy(player);
            Object.Destroy(floor);
            Object.Destroy(link.gameObject);
        }
    }

    [UnityTest]
    public IEnumerator NpcTowerRoundTrip()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_ThirdParty/Buildings/AI_Built_Models/RadioTower/RadioTower.prefab");
        var link = Object.Instantiate(prefab.GetComponentInChildren<LadderNavigation>(),
            Vector3.up * 1400f, Quaternion.Euler(0f, 35f, 0f));
        var body = new GameObject("Test NPC");
        try
        {
            Assert.IsTrue(link.isActiveAndEnabled);
            link.DebugFastClimb = true;
            body.transform.position = link.Lower - link.Rail.Forward + Vector3.up;
            var agent = body.AddComponent<NavMeshAgent>();
            agent.baseOffset = 1f;
            var npc = body.AddComponent<LadderTestNPC>();
            yield return null;
            Assert.IsTrue(agent.isOnNavMesh);
            foreach (var goal in new[] { link.Upper, link.Lower })
            {
                Assert.IsTrue(agent.SetDestination(goal));
                float deadline = Time.time + 22f;
                bool onRail = false;
                while (Time.time < deadline)
                {
                    yield return null;
                    if (npc.IsTraversing)
                    {
                        Assert.IsFalse(agent.updatePosition);
                        float height = body.transform.position.y - link.Lower.y;
                        onRail |= height > 100f && height < 200f;
                    }
                    else if (onRail)
                    {
                        break;
                    }
                }
                Assert.IsTrue(onRail, "Agent never climbed through the middle of the ladder.");
                Assert.IsFalse(npc.IsTraversing);
                Assert.IsTrue(agent.updatePosition && agent.updateRotation && agent.isOnNavMesh);
                Assert.IsFalse(agent.isOnOffMeshLink);
                Assert.Less(Vector3.Distance(body.transform.position, goal + Vector3.up), 0.4f);
            }
        }
        finally
        {
            Object.Destroy(body);
            Object.Destroy(link.gameObject);
        }
    }

    [Test]
    public void OppositeEndsShareOneLadder()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_ThirdParty/Buildings/AI_Built_Models/RadioTower/RadioTower.prefab");
        var rail = Object.Instantiate(prefab.GetComponentInChildren<Ladder>(), Vector3.up * 1400f, Quaternion.identity);
        var first = new GameObject("First climber");
        var second = new GameObject("Second climber");
        try
        {
            first.transform.position = rail.Bottom + Vector3.up;
            second.transform.position = rail.Deck + Vector3.up;
            var ascending = new LadderClimber(first.transform, 1f);
            var descending = new LadderClimber(second.transform, 1f);
            Assert.IsTrue(ascending.TryMount(rail));
            Assert.IsFalse(descending.TryMount(rail));
            Assert.IsNull(Ladder.Nearby(rail.Deck));
            ascending.Release();
            Assert.IsTrue(descending.TryMount(rail));
            rail.enabled = false;
            Assert.IsFalse(descending.Attached);
            rail.enabled = true;
            Assert.AreSame(rail, Ladder.Nearby(rail.Bottom));
        }
        finally
        {
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
            Object.DestroyImmediate(rail.gameObject);
        }
    }

    [TestCase(100f, -55f, true)]
    [TestCase(-100f, 65f, true)]
    [TestCase(0f, 0f, true)]
    [TestCase(101f, 0f, false)]
    [TestCase(-101f, 0f, false)]
    [TestCase(0f, -56f, false)]
    [TestCase(0f, 66f, false)]
    [TestCase(180f, 0f, false)]
    public void LadderAimLimits(float yaw, float pitch, bool allowed)
    {
        Assert.AreEqual(allowed, PlayerPistolPose.WithinLadderAim(yaw, pitch));
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void TowerRoundTrip(bool fast, bool debug)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_ThirdParty/Buildings/AI_Built_Models/RadioTower/RadioTower.prefab");
        var mast = Object.Instantiate(prefab.GetComponentInChildren<Ladder>(), Vector3.up * 1400f, Quaternion.identity);
        var floor = new GameObject("Test floor");
        var player = new GameObject("Test climber");
        try
        {
            floor.transform.position = mast.Bottom - Vector3.up * 0.5f;
            floor.AddComponent<BoxCollider>().size = new Vector3(5f, 1f, 5f);
            player.transform.position = mast.Bottom + Vector3.up - mast.Forward * 0.5f;
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.885299f;
            controller.radius = 0.3f;
            controller.skinWidth = 0.04f;
            Physics.SyncTransforms();
            controller.Move(Vector3.down * 0.2f);
            var movement = player.AddComponent<FPSMovement>();
            var climber = movement.Climber;
            var pistol = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Items/Pistol1/PF_Pistol1.prefab").GetComponent<Pistol1Entity>();
            var light = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Items/Flashlight/PF_Flashlight.prefab").GetComponent<FlashlightEntity>();
            var knife = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Items/RustyKnife/PF_RustyKnife.prefab").GetComponentInChildren<ItemEntity>(true);
            Assert.IsNotNull(knife);
            Assert.IsTrue(movement.CanEquip(knife));
            Assert.IsTrue(climber.TryMount(mast));
            Assert.IsFalse(movement.CanEquip(pistol));
            float speed = mast.Speed(fast, debug);
            const float dt = 1f / 30f;
            int limit = Mathf.CeilToInt((mast.Height / speed + 5f) / dt);
            for (int i = 0; i < 60; i++)
            {
                climber.Tick(1f, speed, dt);
            }
            Assert.IsFalse(movement.CanEquip(light));
            float height = climber.Height;
            Assert.Greater(height, 1f);
            climber.Tick(0f, speed, dt);
            Assert.AreEqual(height, climber.Height);
            Assert.IsTrue(movement.CanEquip(pistol));
            Assert.IsTrue(movement.CanEquip(light));
            Assert.IsFalse(movement.CanEquip(knife));
            climber.Tick(-1f, speed, dt);
            Assert.IsFalse(movement.CanEquip(pistol));
            Assert.Less(climber.Height, height);
            for (int i = 0; i < limit && climber.Attached; i++)
            {
                climber.Tick(1f, speed, dt);
            }
            Assert.IsFalse(climber.Attached);
            Assert.IsTrue(movement.CanEquip(knife));
            Assert.Less(Vector3.Distance(climber.Feet, mast.Deck), 0.1f);
            controller.Move(Vector3.down * 0.15f);
            Assert.IsFalse(climber.TryMount(mast));
            // AI: A second climber can use the landing immediately without the first one's cooldown.
            climber = new LadderClimber(controller);
            Assert.IsTrue(climber.TryMount(mast));
            for (int i = 0; i < limit && climber.Attached; i++)
            {
                climber.Tick(-1f, speed, dt);
            }
            Assert.IsFalse(climber.Attached);
            Assert.AreEqual(mast.Bottom.y, climber.Feet.y, 0.1f);
        }
        finally
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(floor);
            Object.DestroyImmediate(mast.gameObject);
        }
    }
}
#endif
