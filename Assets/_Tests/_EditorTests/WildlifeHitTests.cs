// AI: Verify goat hit regions, wildlife range, physical cover, first hits and versioned entity bindings in an isolated test world.
using SaintAveline.Shared;
using NUnit.Framework;
using SaintAveline.Wildlife;
using Unity.Entities;
using UnityEditor;
using UnityEngine;

public sealed class WildlifeHitTests
{
    private World _world;
    private GameObject _root;
    private Entity _first;
    private Entity _second;
    private AnimalHitbox _body;
    private Vector3 _origin;
    private EntityManager Manager => _world.EntityManager;

    [SetUp]
    public void SetUp()
    {
        _world = new World("Wildlife hits");
        _root = new GameObject("Test muzzle");
        _origin = _root.transform.position = Vector3.up * 5000;
        _first = Manager.CreateEntity(typeof(AnimalDamage));
        _second = Manager.CreateEntity(typeof(AnimalDamage));
        _body = AnimalHitbox.Create(_root.transform, _origin + Vector3.forward * 3, 0.25f);
        _body.Bind(_world, _first);
    }

    [TearDown]
    public void TearDown()
    {
        WeaponTrace.Unequip(_root.transform);
        Object.DestroyImmediate(_root);
        _world.Dispose();
    }

    [Test]
    public void GameEntitiesAndAnimalHitboxesShareTheDamageContract()
    {
        Assert.IsTrue(typeof(IDamageable).IsAssignableFrom(typeof(GameEntity)));
        Assert.IsTrue(typeof(IDamageable).IsAssignableFrom(typeof(AnimalHitbox)));
    }

    [Test]
    public void RangeTracksTheEquippedMuzzle()
    {
        WeaponTrace.Equip(_root.transform, 3);
        Assert.IsTrue(WeaponTrace.InRange(_body.transform.position));
        Assert.IsFalse(WeaponTrace.InRange(_body.transform.position + Vector3.forward));
        WeaponTrace.Unequip(_root.transform);
        Assert.IsFalse(WeaponTrace.InRange(_origin));
    }

    [Test]
    public void CoverBlocksTheNearestBirdAndOrdinaryTriggersDoNot()
    {
        Assert.AreEqual(WeaponTrace.WildlifeLayer, LayerMask.NameToLayer("Wildlife"));
        var far = AnimalHitbox.Create(_root.transform, _origin + Vector3.forward * 4, 0.25f);
        far.Bind(_world, _second);
        var cover = new GameObject("Cover").AddComponent<BoxCollider>();
        cover.transform.SetParent(_root.transform, false);
        cover.transform.localPosition = Vector3.forward;
        Physics.SyncTransforms();
        var end = _origin + Vector3.forward * 5;
        Assert.IsTrue(WeaponTrace.Linecast(_origin, end, out var hit, 1));
        Assert.AreEqual(cover, hit.collider);
        cover.isTrigger = true;
        Physics.SyncTransforms();
        Assert.IsTrue(WeaponTrace.Linecast(_origin, end, out hit, 1));
        Assert.AreEqual(_body.gameObject, hit.collider.gameObject);
        var target = hit.collider.GetComponentInParent<IDamageable>();
        Assert.IsTrue(float.IsNaN(target.TakeDamage(20)));
        Assert.AreEqual(20, Manager.GetComponentData<AnimalDamage>(_first).Total);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(_second).Hits);
        Assert.IsFalse(WeaponTrace.Linecast(_origin, _origin + Vector3.forward * 2, out _, 1));
    }

    [Test]
    public void GoatRegionsFollowBonesShareOneDamageRecordAndReleaseTogether()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GroundAnimal>(
            "Assets/_Game/Environment/Wildlife/Goats/GrazingGoat.prefab");
        _root.SetActive(false);
        var goat = Object.Instantiate(prefab, _root.transform, false);
        goat.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
        _root.SetActive(true);
        WeaponTrace.Equip(_root.transform, 10);
        goat.BindHitboxes(_world, _first);
        var regions = goat.GetComponentsInChildren<AnimalHitbox>();
        Assert.AreEqual(5, regions.Length);

        // AI: Trace through overlapping torso regions. One shot must reach just one receiver.
        Physics.SyncTransforms();
        var aim = _origin + new Vector3(0, 0.67f, -0.16f);
        Assert.IsTrue(WeaponTrace.Linecast(aim + Vector3.left, aim + Vector3.right, out var hit, 1));
        Assert.IsTrue(hit.transform.IsChildOf(goat.transform));
        hit.collider.GetComponent<IDamageable>().TakeDamage(20);
        Assert.AreEqual(1, Manager.GetComponentData<AnimalDamage>(_first).Hits);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(_second).Hits);

        var head = System.Array.Find(regions, part => part.transform.parent.name == "Goat_Neck_TopSHJnt");
        Assert.IsNotNull(head);
        var before = head.transform.position;
        head.transform.parent.position += Vector3.down * 0.3f;
        Assert.AreEqual(before.y - 0.3f, head.transform.position.y, 0.001f);
        head.TakeDamage(20);
        Assert.AreEqual(40, Manager.GetComponentData<AnimalDamage>(_first).Total);

        WeaponTrace.Unequip(_root.transform);
        goat.BindHitboxes(_world, _first);
        foreach (var region in regions)
        {
            Assert.IsFalse(region.GetComponent<Collider>().enabled);
            region.TakeDamage(20);
        }
        WeaponTrace.Equip(_root.transform, 10);
        goat.BindHitboxes(_world, _second);
        Assert.AreEqual(regions.Length, goat.GetComponentsInChildren<AnimalHitbox>().Length);
        head.TakeDamage(20);
        Assert.AreEqual(1, Manager.GetComponentData<AnimalDamage>(_second).Hits);
        Assert.AreEqual(2, Manager.GetComponentData<AnimalDamage>(_first).Hits);
    }

    [Test]
    public void RebindingAndDestroyingAnEntityCannotRedirectDamage()
    {
        _body.TakeDamage(20);
        _body.Unbind();
        Assert.IsFalse(_body.GetComponent<Collider>().enabled);
        _body.TakeDamage(20);
        _body.Bind(_world, _second);
        _body.TakeDamage(12);
        Assert.AreEqual(20, Manager.GetComponentData<AnimalDamage>(_first).Total);
        Assert.AreEqual(12, Manager.GetComponentData<AnimalDamage>(_second).Total);
        Manager.DestroyEntity(_second);
        var replacement = Manager.CreateEntity(typeof(AnimalDamage));
        _body.TakeDamage(20);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(replacement).Hits);
        Assert.IsFalse(_body.GetComponent<Collider>().enabled);
    }
}
