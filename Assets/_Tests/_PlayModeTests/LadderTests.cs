#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class LadderTests
{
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
            var climber = new LadderClimber(controller);
            Assert.IsTrue(climber.TryMount(mast));
            float speed = mast.Speed(fast, debug);
            const float dt = 1f / 30f;
            int limit = Mathf.CeilToInt((mast.Height / speed + 5f) / dt);
            for (int i = 0; i < 60; i++)
            {
                climber.Tick(1f, speed, dt);
            }
            float height = climber.Height;
            Assert.Greater(height, 1f);
            climber.Tick(0f, speed, dt);
            Assert.AreEqual(height, climber.Height);
            climber.Tick(-1f, speed, dt);
            Assert.Less(climber.Height, height);
            for (int i = 0; i < limit && climber.Attached; i++)
            {
                climber.Tick(1f, speed, dt);
            }
            Assert.IsFalse(climber.Attached);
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
