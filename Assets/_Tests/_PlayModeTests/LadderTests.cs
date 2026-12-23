#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class LadderTests
{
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
